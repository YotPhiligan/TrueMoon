using Silk.NET.Vulkan;
using static TrueMoon.Aether.Runtime.Gpu.Vulkan.VulkanRenderResourceBackend;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal readonly record struct MaskStageTimings(double OpaqueDepthMs, double CaptureDepthMs, double MaskPassMs, double ColorMs);

internal readonly record struct VulkanDrawGpuTiming(double TotalMilliseconds, double? RenderPassMilliseconds = null,
    double? LightListBuildMilliseconds = null, double? LightListTransitionMilliseconds = null, double? DirectionalDepthMilliseconds = null, double? SkyBoundsMilliseconds = null, MaskStageTimings? MaskStages = null);

// The caller serializes recording and reads after the existing submission fence.
internal sealed unsafe class VulkanTimestampQuery(Vk vk, Device device, uint validBits, float periodNanoseconds, uint capacity = 2) : IDisposable
{
    internal const uint LightListEnd = 1;
    internal const uint RenderPassStart = 2;
    internal const uint RenderPassEnd = 3;
    internal const uint SplitDrawCapacity = 4;
    internal const uint OpaqueEnd = 4;
    internal const uint CaptureEnd = 5;
    internal const uint MaskEnd = 6;
    internal const uint MaskDrawCapacity = 7;
    private QueryPool _pool;
    private bool _maskRecorded;

    internal void MarkMaskEnd(CommandBuffer command)
    {
        Write(command, MaskEnd, PipelineStageFlags.BottomOfPipeBit);
        _maskRecorded = true;
    }

    internal void Begin(CommandBuffer command)
    {
        if (_pool.Handle == 0)
        {
            if (validBits is < 36 or > 64 || !float.IsFinite(periodNanoseconds) || periodNanoseconds <= 0)
                throw new NotSupportedException("The selected Vulkan queue does not support GPU timestamps.");
            var info = new QueryPoolCreateInfo { SType = StructureType.QueryPoolCreateInfo, QueryType = QueryType.Timestamp, QueryCount = capacity };
            Check(vk.CreateQueryPool(device, in info, null, out _pool), "CreateGpuTimestampPool");
        }
        _maskRecorded = false;
        vk.CmdResetQueryPool(command, _pool, 0, capacity);
        Write(command, 0, PipelineStageFlags.TopOfPipeBit);
    }

    internal void Write(CommandBuffer command, uint index, PipelineStageFlags stage) => vk.CmdWriteTimestamp(command, stage, _pool, index);
    internal void End(CommandBuffer command, PipelineStageFlags stage) => Write(command, 1, stage);

    internal double ReadMilliseconds()
    {
        Span<ulong> ticks = stackalloc ulong[2];
        Read(ticks);
        return ElapsedMilliseconds(ticks[0], ticks[1], validBits, periodNanoseconds);
    }

    internal VulkanDrawGpuTiming ReadSplitDrawTiming(bool hasLightLists, bool hasDirectionalDepth, bool skyBounds = false)
    {
        // Never read unused query slots (including frames switching out of screen depth).
        Span<ulong> ticks = stackalloc ulong[(int)(_maskRecorded ? MaskDrawCapacity : SplitDrawCapacity)];
        Read(ticks);
        var timing = DecodeSplit(ticks, validBits, periodNanoseconds, hasLightLists, hasDirectionalDepth, skyBounds);
        return _maskRecorded ? timing with { MaskStages = DecodeMask(ticks, validBits, periodNanoseconds) } : timing;
    }

    internal static MaskStageTimings DecodeMask(ReadOnlySpan<ulong> ticks, uint bits, float period) => new(
        ElapsedMilliseconds(ticks[(int)RenderPassStart], ticks[(int)OpaqueEnd], bits, period),
        ElapsedMilliseconds(ticks[(int)OpaqueEnd], ticks[(int)CaptureEnd], bits, period),
        ElapsedMilliseconds(ticks[(int)CaptureEnd], ticks[(int)MaskEnd], bits, period),
        ElapsedMilliseconds(ticks[(int)MaskEnd], ticks[(int)RenderPassEnd], bits, period));

    private static VulkanDrawGpuTiming DecodeSplit(ReadOnlySpan<ulong> ticks, uint validBits, float periodNanoseconds,
        bool hasLightLists, bool hasDirectionalDepth, bool skyBounds)
    {
        var total = ElapsedMilliseconds(ticks[0], ticks[(int)RenderPassEnd], validBits, periodNanoseconds);
        var renderPass = ElapsedMilliseconds(ticks[(int)RenderPassStart], ticks[(int)RenderPassEnd], validBits, periodNanoseconds);
        if (skyBounds)
            return new(total, renderPass,
                DirectionalDepthMilliseconds: ElapsedMilliseconds(ticks[0], ticks[(int)LightListEnd], validBits, periodNanoseconds),
                SkyBoundsMilliseconds: ElapsedMilliseconds(ticks[(int)LightListEnd], ticks[(int)RenderPassStart], validBits, periodNanoseconds));
        if (hasDirectionalDepth)
            return new(total, renderPass, DirectionalDepthMilliseconds:
                ElapsedMilliseconds(ticks[0], ticks[(int)RenderPassStart], validBits, periodNanoseconds));
        if (!hasLightLists) return new(total, renderPass);
        var build = ElapsedMilliseconds(ticks[0], ticks[(int)LightListEnd], validBits, periodNanoseconds);
        var transition = ElapsedMilliseconds(ticks[(int)LightListEnd], ticks[(int)RenderPassStart], validBits, periodNanoseconds);
        return new(total, renderPass, build, transition);
    }

    private void Read(Span<ulong> ticks)
    {
        fixed (ulong* buffer = ticks)
            Check(vk.GetQueryPoolResults(device, _pool, 0, (uint)ticks.Length, (nuint)(ticks.Length * sizeof(ulong)),
                buffer, sizeof(ulong), QueryResultFlags.Result64Bit), "ReadGpuTimestamps");
    }

    internal static double ElapsedMilliseconds(ulong start, ulong end, uint validBits, float periodNanoseconds)
    {
        var mask = validBits == 64 ? ulong.MaxValue : (1UL << (int)validBits) - 1;
        var elapsed = unchecked(end - start) & mask;
        return elapsed * (double)periodNanoseconds / 1_000_000;
    }

    public void Dispose()
    {
        if (_pool.Handle != 0) vk.DestroyQueryPool(device, _pool, null);
        _pool = default;
    }
}
