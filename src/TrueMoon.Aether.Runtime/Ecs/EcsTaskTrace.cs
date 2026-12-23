using System.Diagnostics;

namespace TrueMoon.Aether.Runtime.Ecs;

/// <summary>Optional local game capability for observing sequential task execution.</summary>
public interface IEcsTaskTraceSource
{
    /// <summary>Stable per-session trace. Enable before the first tick and read after execution stops.</summary>
    EcsTaskTrace TaskTrace { get; }
}

/// <summary>Absolute Stopwatch timestamps and managed allocations on the executing thread.</summary>
public readonly record struct EcsTaskTiming(long Ready, long Start, long End, long Bytes);

/// <summary>One attempted tick. Completed excludes faults and cooperative stops.</summary>
public readonly record struct EcsTickTiming(ulong Tick, int Thread, long Start, long End, long Bytes, int Executed, bool Completed);

/// <summary>Owner-thread recorder. Fixed capacity, no file access or per-task allocations on the hot path.</summary>
public sealed class EcsTaskTrace(EcsTaskGraph graph)
{
    private EcsTaskTiming[] _tasks = [];
    private EcsTickTiming[] _ticks = [];
    private int _count, _offset, _index;
    private long _floor, _before, _taskBytes;
    private bool _active;

    /// <summary>Frozen execution plan including the implicit phase boundaries.</summary>
    public EcsTaskGraph Graph { get; } = graph ?? throw new ArgumentNullException(nameof(graph));
    /// <summary>Timer units per second.</summary>
    public long Frequency => Stopwatch.Frequency;
    /// <summary>Finished attempts in order.</summary>
    public ReadOnlyMemory<EcsTickTiming> Ticks => _ticks.AsMemory(0, _count);
    /// <summary>Row-major timestamps indexed by tick ordinal times graph width plus task index.</summary>
    public ReadOnlyMemory<EcsTaskTiming> Tasks => _tasks.AsMemory(0, _count * Graph.Nodes.Length);
    /// <summary>Ticks omitted after exhausting the configured capacity.</summary>
    public long Dropped { get; private set; }

    /// <summary>Reserves bounded trace storage. Off by default.</summary>
    /// <param name="capacity">Maximum recorded attempts, up to 65536 ticks and 1048576 task samples.</param>
    public void Enable(int capacity)
    {
        if (_ticks.Length != 0) throw new InvalidOperationException("Trace already enabled.");
        if (capacity is < 1 or > 65536 || capacity * (long)Graph.Nodes.Length > 1048576)
            throw new ArgumentOutOfRangeException(nameof(capacity));
        _tasks = new EcsTaskTiming[capacity * Graph.Nodes.Length];
        _ticks = new EcsTickTiming[capacity];
    }

    /// <summary>Optional nested snapshot scheduler counters, sampled after completion.</summary>
    public EcsSnapshotStatistics? Snapshots { get; set; }

    internal void BeginRanges()
    {
        if (_active && _index > 0 && Graph.Nodes[_index].Phase != Graph.Nodes[_index - 1].Phase)
            _floor = Stopwatch.GetTimestamp();
    }

    internal void RecordRanges(long start, long end, long bytes)
    {
        if (!_active) return;
        long ready = _floor;
        foreach (var edge in Graph.Nodes[_index].Dependencies)
            ready = Math.Max(ready, _tasks[_offset + edge.From].End);
        _tasks[_offset + _index++] = new(ready, start, end, bytes);
    }

    /// <summary>Starts a serial attempt on the owning thread.</summary>
    /// <param name="tick">Target simulation tick.</param>
    public void BeginTick(ulong tick)
    {
        if (_ticks.Length == 0) return;
        if (_active) throw new InvalidOperationException("Nested trace.");
        if (_count == _ticks.Length) { Dropped++; return; }
        _active = true;
        _offset = _count * Graph.Nodes.Length;
        _index = 0;
        _before = GC.GetAllocatedBytesForCurrentThread();
        _floor = Stopwatch.GetTimestamp();
        _ticks[_count] = new(tick, Environment.CurrentManagedThreadId, _floor, 0, 0, 0, false);
    }

    /// <summary>Marks a node ready after its predecessors and the previous phase's playback.</summary>
    public void BeginTask()
    {
        if (!_active) return;
        var node = Graph.Nodes[_index];
        if (_index > 0 && node.Phase != Graph.Nodes[_index - 1].Phase) _floor = Stopwatch.GetTimestamp();
        long ready = _floor;
        foreach (var edge in node.Dependencies) ready = Math.Max(ready, _tasks[_offset + edge.From].End);
        _taskBytes = GC.GetAllocatedBytesForCurrentThread();
        _tasks[_offset + _index] = new(ready, Stopwatch.GetTimestamp(), 0, 0);
    }

    /// <summary>Ends the current task before command playback, including a failed callback.</summary>
    public void EndTask()
    {
        if (!_active) return;
        ref var entry = ref _tasks[_offset + _index++];
        entry = entry with { End = Stopwatch.GetTimestamp(), Bytes = GC.GetAllocatedBytesForCurrentThread() - _taskBytes };
    }

    /// <summary>Records the full tick including playback and owner overhead.</summary>
    /// <param name="completed">True for successful execution of the whole graph.</param>
    public void EndTick(bool completed)
    {
        if (!_active) return;
        ref var tick = ref _ticks[_count++];
        tick = tick with { End = Stopwatch.GetTimestamp(), Bytes = GC.GetAllocatedBytesForCurrentThread() - _before,
            Executed = _index, Completed = completed };
        _active = false;
    }
}
