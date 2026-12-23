namespace TrueMoon.Aether.Runtime.Execution;

/// <summary>Completed local submissions and measured parallel recording. Overlap is in Stopwatch ticks.</summary>
public sealed record VulkanWorkReport(bool ParallelRecording, bool DedicatedSubmission, long RecordedPairs,
    long OverlappingPairs, long OverlapTicks, long Submits, long DedicatedSubmits, long Returns, long Uploads);

internal sealed class VulkanWork(bool parallelRecording, bool dedicatedSubmission)
{
    internal bool ParallelRecording => parallelRecording;
    internal bool DedicatedSubmission => dedicatedSubmission;
    private long _pairs, _overlapping, _ticks, _submits, _dedicated, _returns, _uploads;

    internal void Recorded(long overlap)
    {
        Interlocked.Increment(ref _pairs);
        if (overlap > 0) Interlocked.Increment(ref _overlapping);
        Interlocked.Add(ref _ticks, overlap);
    }

    internal void Submitted(bool dedicated, bool returned, bool upload)
    {
        Interlocked.Increment(ref _submits);
        if (dedicated) Interlocked.Increment(ref _dedicated);
        if (returned) Interlocked.Increment(ref _returns);
        if (upload) Interlocked.Increment(ref _uploads);
    }

    internal void Reset() => _pairs = _overlapping = _ticks = _submits = _dedicated = _returns = _uploads = 0;
    internal VulkanWorkReport Report() => new(parallelRecording, dedicatedSubmission, _pairs,
        _overlapping, _ticks, _submits, _dedicated, _returns, _uploads);
}
