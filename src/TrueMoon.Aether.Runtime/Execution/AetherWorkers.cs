using System.Diagnostics;
using System.Runtime.ExceptionServices;

namespace TrueMoon.Aether.Runtime.Execution;

/// <summary>One isolated synchronous operation. Publish results on the owner after joining the batch.</summary>
public readonly record struct WorkerJob(WorkPriority Priority, Action Execute);

/// <summary>Totals per class. Timing fields are Stopwatch ticks, not CPU cycles.</summary>
public sealed record WorkStatistics(string Priority, long Accepted, long Completed, long Failed, long Cancelled,
    int Pending, int PeakPending, long Admission, long Wait, long Work, long MaximumWait, long AllocatedBytes);

/// <summary>Point-in-time counters for one start/stop generation.</summary>
public sealed record WorkerReport(string Backend, int CpuBudget, int Workers, int Capacity, int TransformGrain,
    int PeakRunning, long DirectBatches, long Frequency, WorkStatistics[] Queues)
{
    /// <summary>Counts of completed CPU render preparation groups and admitted batches.</summary>
    public FramePreparationReport? Preparation { get; init; }
    /// <summary>Local Player Vulkan activity since worker startup.</summary>
    public VulkanWorkReport? Vulkan { get; init; }
}

/// <summary>One App-owned bounded executor. FIFO within each class, weighted round robin across classes.</summary>
public sealed class AetherWorkers : IStartable, IStoppable, IAsyncDisposable
{
    private sealed class Item(WorkerJob job, CancellationToken token)
    {
        internal readonly WorkerJob Job = job;
        internal readonly CancellationToken Token = token;
        internal readonly TaskCompletionSource Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal long Ready;
    }

    internal FramePreparation Preparation { get; }
    internal VulkanWork Vulkan { get; }
    private sealed class Lane
    {
        internal readonly Queue<Item> Queue = new();
        internal long Accepted, Completed, Failed, Cancelled, Admission, Wait, Work, MaximumWait, AllocatedBytes;
        internal int Peak;
    }

    private static readonly int[] Rotation = [0, 0, 1, 0, 0, 1, 2];
    [ThreadStatic] private static AetherWorkers? _current;
    private readonly object _gate = new();
    private readonly AetherWorkerOptions _options;
    private Lane[] _lanes = [new(), new(), new()];
    private Thread[] _threads = [];
    private int _cursor, _pending, _pumps, _running, _peak;
    private long _direct;
    private bool _accepting, _disposed;
    private TaskCompletionSource? _drained;
    private Task? _stopping;

    internal AetherWorkers(AetherWorkerOptions options)
    {
        _options = options.Snapshot();
        Vulkan = new VulkanWork(_options.ParallelRecording, _options.DedicatedSubmission);
        Preparation = new FramePreparation(this, _options.FrameGrain);
        CpuBudget = options.CpuBudget == 0 ? Environment.ProcessorCount : Math.Min(Environment.ProcessorCount, options.CpuBudget);
        WorkerCount = options.Backend == WorkerBackend.Inline ? 0 :
            Math.Min(options.WorkerCount == 0 ? 4 : options.WorkerCount, Math.Max(0, CpuBudget - 3));
    }

    /// <summary>Effective logical CPU budget, including the owner, window and submission reservations.</summary>
    public int CpuBudget { get; }
    /// <summary>Maximum concurrent worker callbacks. Zero selects direct execution.</summary>
    public int WorkerCount { get; }
    /// <summary>Lower bound for a transform partition.</summary>
    public int TransformGrain => _options.TransformGrain;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_accepting) return Task.CompletedTask;
            if (_stopping is { IsCompleted: false }) throw new InvalidOperationException("Workers are draining.");
            _stopping = null;
            _drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _lanes = [new(), new(), new()];
            Preparation.Reset();
            Vulkan.Reset();
            _direct = _cursor = _peak = 0;
            _accepting = true;
            if (_options.Backend == WorkerBackend.Dedicated)
            {
                _threads = new Thread[WorkerCount];
                int started = 0;
                try
                {
                    for (; started < _threads.Length; started++)
                    {
                        var thread = new Thread(Pump) { IsBackground = true, Name = $"Aether-{started}" };
                        _threads[started] = thread;
                        thread.Start();
                        _pumps++;
                    }
                }
                catch
                {
                    _threads = _threads[..started];
                    StopLocked();
                    throw;
                }
            }
        }
        return Task.CompletedTask;
    }

    /// <summary>Accepts one job or returns false on saturation. Stopped executors reject submissions.</summary>
    /// <param name="job">Synchronous isolated work.</param><param name="completion">Await to observe errors and cancellation.</param>
    /// <param name="token">Checked before execution. Running callbacks finish cooperatively.</param>
    /// <returns>True when the operation was accepted.</returns>
    public bool TrySubmit(WorkerJob job, out Task completion, CancellationToken token = default)
    {
        Validate(job);
        var item = new Item(job, token);
        if (!Admit([item], allowFallback: false, out var direct))
        {
            completion = Task.CompletedTask;
            return false;
        }
        completion = item.Completion.Task;
        if (direct) RunDirect([item]);
        return true;
    }

    /// <summary>Admits a whole batch or executes it directly on saturation. Joins every accepted job before propagating the first error in input order.</summary>
    /// <param name="jobs">Up to 1024 independent jobs. Do not synchronously wait for another job on this executor.</param>
    /// <param name="token">Cooperative cancellation.</param>
    public void RunBatch(ReadOnlySpan<WorkerJob> jobs, CancellationToken token = default)
    {
        if (jobs.Length is < 1 or > 1024) throw new ArgumentOutOfRangeException(nameof(jobs));
        token.ThrowIfCancellationRequested();
        var items = new Item[jobs.Length];
        for (int i = 0; i < items.Length; i++)
        {
            Validate(jobs[i]);
            items[i] = new(jobs[i], token);
        }
        Admit(items, allowFallback: true, out var direct);
        if (direct) RunDirect(items);
        ExceptionDispatchInfo? first = null;
        foreach (var item in items)
        {
            try { item.Completion.Task.GetAwaiter().GetResult(); }
            catch (Exception error) { first ??= ExceptionDispatchInfo.Capture(error); }
        }
        first?.Throw();
    }

    private static void Validate(WorkerJob job)
    {
        ArgumentNullException.ThrowIfNull(job.Execute);
        if (!Enum.IsDefined(job.Priority)) throw new ArgumentOutOfRangeException(nameof(job));
    }

    private bool Admit(ReadOnlySpan<Item> items, bool allowFallback, out bool direct)
    {
        var before = Stopwatch.GetTimestamp();
        if (_current == this) throw new InvalidOperationException("Nested worker submission is not supported.");
        lock (_gate)
        {
            if (!_accepting) throw new InvalidOperationException("Workers are not running.");
            direct = WorkerCount == 0;
            Span<int> counts = stackalloc int[3];
            counts.Clear();
            foreach (var item in items)
            {
                int i = (int)item.Job.Priority;
                if (++counts[i] + _lanes[i].Queue.Count > _options.Capacity)
                {
                    if (!allowFallback) return false;
                    direct = true;
                }
            }
            if (direct)
            {
                _direct++;
                _directRunning++;
                return true;
            }
            if (_pending == 0) _cursor = 0;
            foreach (var item in items)
            {
                var lane = _lanes[(int)item.Job.Priority];
                lane.Queue.Enqueue(item);
                lane.Accepted++;
                lane.Peak = Math.Max(lane.Peak, lane.Queue.Count);
                _pending++;
            }
            if (_options.Backend == WorkerBackend.Dedicated) Monitor.PulseAll(_gate);
            else
            {
                int target = Math.Min(WorkerCount, _pending + _running);
                while (_pumps < target)
                {
                    ThreadPool.UnsafeQueueUserWorkItem(static owner => owner.Pump(), this, preferLocal: false);
                    _pumps++;
                }
            }
            var ready = Stopwatch.GetTimestamp();
            foreach (var item in items) item.Ready = ready;
            for (int i = 0; i < counts.Length; i++)
                _lanes[i].Admission += (ready - before) * counts[i] / items.Length;
            return true;
        }
    }

    private int _directRunning;
    private void RunDirect(ReadOnlySpan<Item> items)
    {
        try { foreach (var item in items) Execute(item, null); }
        finally { lock (_gate) { _directRunning--; CheckDrain(); } }
    }

    private void Pump()
    {
        while (true)
        {
            Lane lane;
            Item item;
            lock (_gate)
            {
                while (_pending == 0 && _accepting && _options.Backend == WorkerBackend.Dedicated)
                    Monitor.Wait(_gate);
                if (_pending == 0)
                {
                    _pumps--;
                    CheckDrain();
                    return;
                }
                do
                {
                    lane = _lanes[Rotation[_cursor]];
                    _cursor = (_cursor + 1) % Rotation.Length;
                } while (lane.Queue.Count == 0);
                item = lane.Queue.Dequeue();
                _pending--;
                _peak = Math.Max(_peak, ++_running);
            }
            Execute(item, lane);
        }
    }

    private void Execute(Item item, Lane? lane)
    {
        var previous = _current;
        _current = this;
        Exception? error = null;
        bool cancelled = false;
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        try { item.Token.ThrowIfCancellationRequested(); item.Job.Execute(); }
        catch (OperationCanceledException) when (item.Token.IsCancellationRequested) { cancelled = true; }
        catch (Exception failure) { error = failure; }
        finally { _current = previous; }
        if (lane != null)
        {
            var elapsed = Stopwatch.GetTimestamp() - start;
            var allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            lock (_gate)
            {
                _running--;
                lane.Wait += start - item.Ready;
                lane.MaximumWait = Math.Max(lane.MaximumWait, start - item.Ready);
                lane.Work += elapsed;
                lane.AllocatedBytes += allocated;
                if (cancelled) lane.Cancelled++;
                else if (error != null) lane.Failed++;
                else lane.Completed++;
            }
        }
        if (cancelled) item.Completion.SetCanceled(item.Token);
        else if (error != null) item.Completion.SetException(error);
        else item.Completion.SetResult();
    }

    /// <summary>Returns a copy of the counters, without retaining any work or game objects.</summary>
    /// <returns>Unscaled timestamps and completed job counts.</returns>
    public WorkerReport Report()
    {
        lock (_gate)
            return new(_options.Backend.ToString(), CpuBudget, WorkerCount, _options.Capacity, TransformGrain,
                _peak, _direct, Stopwatch.Frequency, _lanes.Select((l, i) => new WorkStatistics(
                    ((WorkPriority)i).ToString(), l.Accepted, l.Completed, l.Failed, l.Cancelled, l.Queue.Count,
                    l.Peak, l.Admission, l.Wait, l.Work, l.MaximumWait, l.AllocatedBytes)).ToArray()) { Preparation = Preparation.Report(), Vulkan = Vulkan.Report() };
    }

    /// <summary>Closes admission immediately. Cancellation only cancels waiting for the drain.</summary>
    /// <param name="cancellationToken">Wait cancellation.</param><returns>Completion after all accepted work and thread exits.</returns>
    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (_current == this) throw new InvalidOperationException("A worker cannot join itself.");
        lock (_gate) return StopLocked().WaitAsync(cancellationToken);
    }

    private Task StopLocked()
    {
        if (!_accepting) return _stopping ?? Task.CompletedTask;
        _accepting = false;
        Monitor.PulseAll(_gate);
        CheckDrain();
        return _stopping = JoinAsync(_drained!.Task, _threads);
    }

    private static async Task JoinAsync(Task drain, Thread[] threads)
    {
        await drain.ConfigureAwait(false);
        foreach (var thread in threads) thread.Join();
    }

    private void CheckDrain()
    {
        if (!_accepting && _pumps == 0 && _directRunning == 0) _drained!.TrySetResult();
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        if (_current == this) throw new InvalidOperationException("A worker cannot join itself.");
        lock (_gate) { _disposed = true; return new(StopLocked()); }
    }
}
