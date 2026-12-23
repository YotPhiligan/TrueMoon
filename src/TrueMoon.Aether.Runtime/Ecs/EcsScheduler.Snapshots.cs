using System.Diagnostics;
using TrueMoon.Aether.Runtime.Execution;

namespace TrueMoon.Aether.Runtime.Ecs;

/// <summary>Cumulative snapshot execution counters, read by the owner after a tick. Times are Stopwatch units.</summary>
public sealed class EcsSnapshotStatistics
{
    internal EcsSnapshotStatistics(int rangeSize, int workers) { RangeSize = rangeSize; Workers = workers; }
    /// <summary>Requested rows per partition.</summary>
    public int RangeSize { get; }
    /// <summary>Effective App worker ceiling, zero for direct calls.</summary>
    public int Workers { get; }
    /// <summary>Completed computation groups.</summary>
    public long Groups { get; internal set; }
    /// <summary>Groups with at least two overlapping computation intervals.</summary>
    public long OverlappingGroups { get; internal set; }
    /// <summary>Completed ranges, including direct work.</summary>
    public long Ranges { get; internal set; }
    /// <summary>Total input rows.</summary>
    public long Rows { get; internal set; }
    /// <summary>Commands recorded before phase playback.</summary>
    public long Recorded { get; internal set; }
    /// <summary>Per-system accumulated range times, excluding owner capture, dispatch and merge.</summary>
    public Dictionary<string, long> ComputeTicks { get; } = new(StringComparer.Ordinal);
}

public sealed partial class EcsScheduler
{
    private readonly AetherWorkers? _workers;
    /// <summary>Work submitted through the snapshot path for this scheduler generation.</summary>
    public EcsSnapshotStatistics Snapshots { get; }

    private sealed class Partition(EcsScheduler scheduler, EcsSnapshotSystem system, int start, int count)
    {
        internal long Start, End, Bytes;
        internal CancellationToken Token;
        internal void Execute()
        {
            if (Volatile.Read(ref scheduler._stopRequested) != 0) return;
            Token.ThrowIfCancellationRequested();
            long before = GC.GetAllocatedBytesForCurrentThread();
            Start = Stopwatch.GetTimestamp();
            try { system.Run(start, count, Token); }
            finally
            {
                End = Stopwatch.GetTimestamp();
                Bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            }
        }
    }

    // Only group a contiguous, dependency-free prefix. Legacy callbacks and phase changes
    // are hard barriers. Never move a system past a reader/writer to fill another lane.
    private int RunSnapshots(int first, ulong tick, TimeSpan delta, CancellationToken token)
    {
        var nodes = TaskTrace.Graph.Nodes;
        int end = first + 1;
        while (end < _entries.Length && _entries[end].System is EcsSnapshotSystem &&
               nodes[end].Phase == nodes[first].Phase &&
               (nodes[end].Dependencies.IsEmpty || nodes[end].Dependencies[^1].From < first))
            end++;

        try
        {
            _jobCount = 0;
            TaskTrace.BeginRanges();
            for (int i = first; i < end; i++)
            {
                token.ThrowIfCancellationRequested();
                if (Volatile.Read(ref _stopRequested) != 0) return end;
                var entry = _entries[i];
                var system = (EcsSnapshotSystem)entry.System!;
                _world.BeginSystem(this, entry.Registration.Plan);
                _world.CapturingSnapshot = true;
                int count;
                try { count = system.Prepare(_world, tick, delta); }
                finally { _world.CapturingSnapshot = false; _world.EndSystem(); }
                if (entry.Rows != count)
                {
                    entry.Rows = count;
                    int parts = (int)Math.Min(64, (count + (long)Snapshots.RangeSize - 1) / Snapshots.RangeSize);
                    entry.Parts = new Partition[parts];
                    for (int p = 0; p < parts; p++)
                    {
                        int start = (int)((long)p * count / parts);
                        int limit = (int)((long)(p + 1) * count / parts);
                        entry.Parts[p] = new(this, system, start, limit - start);
                    }
                    entry.Jobs = Array.ConvertAll(entry.Parts, p => new WorkerJob(WorkPriority.Tick, p.Execute));
                }
                foreach (var part in entry.Parts) part.Token = token;
                if (_jobCount + entry.Jobs.Length > _jobs.Length)
                    Array.Resize(ref _jobs, Math.Max(_jobs.Length * 2, _jobCount + entry.Jobs.Length));
                entry.Jobs.CopyTo(_jobs, _jobCount);
                _jobCount += entry.Jobs.Length;
            }

            _world.ComputingSnapshot = true;
            try
            {
                if (_workers is { WorkerCount: > 0 } && _jobCount > 1)
                {
                    for (int at = 0; at < _jobCount; at += 1024)
                        _workers.RunBatch(_jobs.AsSpan(at, Math.Min(1024, _jobCount - at)), token);
                }
                else for (int i = 0; i < _jobCount; i++) _jobs[i].Execute();
            }
            finally { _world.ComputingSnapshot = false; }

            int before = Commands.Count;
            if (_intervals.Length < _jobCount) Array.Resize(ref _intervals, _jobCount);
            int interval = 0;
            for (int i = first; i < end; i++)
            {
                token.ThrowIfCancellationRequested();
                if (Volatile.Read(ref _stopRequested) != 0) return end;
                var entry = _entries[i];
                long start = Stopwatch.GetTimestamp(), finish = 0, bytes = 0, work = 0;
                foreach (var part in entry.Parts)
                {
                    start = Math.Min(start, part.Start);
                    finish = Math.Max(finish, part.End);
                    bytes += part.Bytes;
                    work += part.End - part.Start;
                    _intervals[interval++] = (part.Start, part.End);
                }
                Snapshots.ComputeTicks[nodes[i].Id] = Snapshots.ComputeTicks.GetValueOrDefault(nodes[i].Id) + work;
                Snapshots.Rows += entry.Rows;
                TaskTrace.RecordRanges(start, Math.Max(start, finish), bytes);
                _world.BeginSystem(this, entry.Registration.Plan);
                try
                {
                    _world.RecordingSnapshot = true;
                    entry.Context.Activate(tick, delta, token);
                    ((EcsSnapshotSystem)entry.System!).Merge(entry.Context.Commands);
                }
                finally { _world.RecordingSnapshot = false; entry.Context.Deactivate(); _world.EndSystem(); }
            }
            Snapshots.Groups++;
            if (_workers is { WorkerCount: > 1 })
            {
                _intervals.AsSpan(0, interval).Sort();
                for (int j = 1; j < interval; j++)
                    if (_intervals[j].Start < _intervals[j - 1].End) { Snapshots.OverlappingGroups++; break; }
            }
            Snapshots.Ranges += _jobCount;
            Snapshots.Recorded += Commands.Count - before;
            return end;
        }
        finally
        {
            Array.Clear(_jobs, 0, _jobCount);
            for (int i = first; i < end; i++)
            {
                foreach (var part in _entries[i].Parts) part.Token = default;
                ((EcsSnapshotSystem)_entries[i].System!).Release();
            }
        }
    }
    private (long Start, long End)[] _intervals = [];
    private WorkerJob[] _jobs = [];
    private int _jobCount;
}
