namespace TrueMoon.Aether.Runtime.Execution;

/// <summary>Completed work per App generation. Jobs count logical partitions, including direct execution.</summary>
public sealed record FramePreparationReport(int Grain, long DecodedAssets, long RendererRows, long DrawRanges,
    long ShadowRanges, long PointLights, long DirectionalLights, long Batches, long Jobs);

internal sealed class FramePreparation(AetherWorkers workers, int grain)
{
    private long _assets, _rows, _draws, _shadows, _points, _directions, _batches, _jobs;
    internal void Reset() => _assets = _rows = _draws = _shadows = _points = _directions = _batches = _jobs = 0;
    internal FramePreparationReport Report() => new(grain, _assets, _rows, _draws, _shadows, _points, _directions, _batches, _jobs);
    internal void Decoded(int count) => Interlocked.Add(ref _assets, count);
    internal void Extracted(int rows, int draws, int shadows, int points, int directions)
    {
        Interlocked.Add(ref _rows, rows);
        Interlocked.Add(ref _draws, draws);
        Interlocked.Add(ref _shadows, shadows);
        Interlocked.Add(ref _points, points);
        Interlocked.Add(ref _directions, directions);
    }

    // Only detached input and disjoint output storage may be captured by these callbacks.
    internal static void Run(FramePreparation? target, int count, Action<int, int> range, CancellationToken token,
        Action? companion = null, bool decode = false)
    {
        token.ThrowIfCancellationRequested();
        int parts = target is { Parallel: true } ?
            Math.Min(target.Lanes, count / (decode ? 4 : target.Grain)) : 0;
        if (parts < 2)
        {
            range(0, count);
            companion?.Invoke();
        }
        else
        {
            var jobs = new WorkerJob[parts + (companion == null ? 0 : 1)];
            for (int i = 0; i < parts; i++)
            {
                int first = i * count / parts, end = (i + 1) * count / parts;
                jobs[i] = new(WorkPriority.Frame, () => range(first, end));
            }
            if (companion != null) jobs[^1] = new(WorkPriority.Frame, companion);
            target!.Submit(jobs, token);
            Interlocked.Increment(ref target._batches);
            Interlocked.Add(ref target._jobs, jobs.Length);
        }
        token.ThrowIfCancellationRequested();
    }

    private int Grain => grain;
    private int Lanes => workers.WorkerCount;
    private bool Parallel => grain > 0 && Lanes > 1;
    private void Submit(WorkerJob[] jobs, CancellationToken token) => workers.RunBatch(jobs, token);
}
