using System.Diagnostics;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

// One instance per diagnostic frame. Record raw Stopwatch ticks so even short
// ranges contribute before rounding. All intervals are disjoint on the CPU.
internal sealed class DdaStageTimings
{
    private long _start;
    internal void Begin() => _start = Stopwatch.GetTimestamp();

    private long Lap()
    {
        long previous = _start;
        _start = Stopwatch.GetTimestamp();
        return _start - previous;
    }

    public long TransformTicks { get; private set; }
    public long ProjectionTicks { get; private set; }
    public long CountTicks { get; private set; }
    public long PrefixTicks { get; private set; }
    public long FillTicks { get; private set; }
    public long AllocateTicks { get; private set; }
    public long ListsTicks { get; private set; }
    public long BoxesTicks { get; private set; }
    public long TrianglesTicks { get; private set; }
    public int ChangedLists { get; internal set; }
    public int CopiedReferences { get; internal set; }
    public int MembershipChanges { get; internal set; }
    public bool Remapped { get; internal set; }
    public bool DenseFill { get; internal set; }
    public int CellScratchBytes { get; internal set; }
    public int SkippedReferences { get; internal set; }
    internal bool CacheRayBoxes { get; init; }
    public int BoxHits { get; internal set; }
    public int ReusedBoxReferences { get; internal set; }
    public int BoxCandidates { get; internal set; }
    public long BoxCacheBytes { get; internal set; }
    internal bool ReprojectSkyline { get; init; }
    public long SkylineTicks { get; private set; }
    public int SkylineReusedTriangles { get; private set; }
    public int DynamicRanges { get; private set; }
    public int References { get; private set; }
    public int PacketBytes { get; private set; }

    internal void Transformed()
    {
        TransformTicks += Lap();
        DynamicRanges++;
    }

    internal void Projected() => ProjectionTicks += Lap();
    internal void Counted() => CountTicks = Lap();
    internal void Indexed() => PrefixTicks = Lap();
    internal void Filled(int references)
    {
        FillTicks = Lap();
        References = references;
    }

    internal void Allocated(int words)
    {
        AllocateTicks = Lap();
        PacketBytes = checked(words * sizeof(uint));
    }

    internal void Listed() => ListsTicks = Lap();
    internal void Boxed() => BoxesTicks = Lap();
    internal void PackedTriangles() => TrianglesTicks = Lap();
    internal void WroteSkyline(int reusedTriangles)
    {
        SkylineTicks = Lap();
        SkylineReusedTriangles = reusedTriangles;
    }
}
