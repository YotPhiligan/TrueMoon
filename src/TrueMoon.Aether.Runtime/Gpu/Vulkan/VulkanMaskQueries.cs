using Silk.NET.Vulkan;
using static TrueMoon.Aether.Runtime.Gpu.Vulkan.VulkanRenderResourceBackend;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal static class VulkanMaskProfiles
{
    internal static bool Visibility(this EnvironmentProfile profile) =>
        profile is EnvironmentProfile.MaskVisibility or EnvironmentProfile.MaskVisibilityCount;

    internal static bool IdControl(this EnvironmentProfile profile) =>
        profile is EnvironmentProfile.MaskIdOff or EnvironmentProfile.MaskIdOn;

    // These flags occupy spare bits in the environment header, read only by -light shaders.
    internal static uint FastLightBits(this EnvironmentProfile profile) => profile switch
    {
        EnvironmentProfile.MaskFastOpen => 1u << 6,
        EnvironmentProfile.MaskFastSkyMap => 1u << 7,
        EnvironmentProfile.MaskFastNoDda => 1u << 8,
        EnvironmentProfile.MaskFastFlatUpper => 1u << 9,
        EnvironmentProfile.MaskFastNoTransmission => 1u << 10,
        _ => 0
    };

    internal static bool FastLight(this EnvironmentProfile profile) =>
        profile is EnvironmentProfile.MaskFastReference or EnvironmentProfile.MaskFastOpen
            or EnvironmentProfile.MaskFastSkyMap or EnvironmentProfile.MaskFastNoDda
            or EnvironmentProfile.MaskFastHard or EnvironmentProfile.MaskFastFilter
            or EnvironmentProfile.MaskFastNoGtao or EnvironmentProfile.MaskFastNoAir
            or EnvironmentProfile.MaskFastFlatUpper or EnvironmentProfile.MaskFastNoTransmission;

    internal static bool SortDepthOnly(this EnvironmentProfile profile) =>
        profile.FastDepth() || profile is EnvironmentProfile.MaskDepthFront or EnvironmentProfile.MaskDepthFrontCount;

    // Specialization ID 0 in the diagnostic packet shader only.
    internal static uint PacketStage(this EnvironmentProfile profile) => profile switch
    {
        EnvironmentProfile.MaskPacketHeaders => 1,
        EnvironmentProfile.MaskPacketBoxes => 2,
        EnvironmentProfile.MaskPacketIndices => 3,
        EnvironmentProfile.MaskPacketVertices => 4,
        EnvironmentProfile.MaskPacketBounds => 5,
        EnvironmentProfile.MaskPacketScan => 6,
        EnvironmentProfile.MaskPacketLegacy => 7,
        _ => 0
    };

    internal static bool CellAddresses(this EnvironmentProfile profile) =>
        profile is EnvironmentProfile.MaskSunAddress or EnvironmentProfile.MaskSunPacked;

    internal static bool Resident(this EnvironmentProfile profile) =>
        profile.CellAddresses() || profile is EnvironmentProfile.MaskSunResident or EnvironmentProfile.MaskSunUnified;

    internal static bool PacketCull(this EnvironmentProfile profile) =>
        profile.Resident() || profile is EnvironmentProfile.MaskSunCull or EnvironmentProfile.MaskSunCullCount or EnvironmentProfile.MaskSunStream;

    internal static bool AdaptiveSun(this EnvironmentProfile profile) =>
        profile.PacketCull() || profile.PacketStage() != 0 || profile is EnvironmentProfile.MaskSunAdaptive or EnvironmentProfile.MaskSunAdaptiveCount
            or EnvironmentProfile.MaskSunFour or EnvironmentProfile.MaskSunSmooth or EnvironmentProfile.MaskSunBlend
            or EnvironmentProfile.MaskSunThin;

    internal static bool FocusedSun(this EnvironmentProfile profile) =>
        profile.AdaptiveSun() || profile is EnvironmentProfile.MaskSunFocus or EnvironmentProfile.MaskSunFocusCount
            or EnvironmentProfile.MaskSunDirect;

    internal static bool SunCounters(this EnvironmentProfile profile) =>
        profile is EnvironmentProfile.MaskSunCount or EnvironmentProfile.MaskSunFocusCount or EnvironmentProfile.MaskSunRays or EnvironmentProfile.MaskSunAdaptiveCount or EnvironmentProfile.MaskSunCullCount;

    internal static bool FastDepth(this EnvironmentProfile profile) =>
        profile.FastLight() || profile.SunCounters() || profile.FocusedSun() || profile is EnvironmentProfile.MaskDepthFast or EnvironmentProfile.MaskDepthFastCount;

    internal static bool MeasureMasks(this EnvironmentProfile profile) =>
        profile is EnvironmentProfile.MaskCount or EnvironmentProfile.MaskDepthCount or EnvironmentProfile.MaskVisibilityCount
            or EnvironmentProfile.MaskDepthFrontCount or EnvironmentProfile.MaskDepthFastCount;
}

internal readonly record struct MaskFragmentCounters(
    ulong PrepassInvocations, ulong PrepassSamples, ulong ColorInvocations, ulong ColorSamples);

// Per-slot query pairs. Only bracket eligible indexed draws, never intervening opaque work.
// Pipeline statistics can include helper invocations. Precise occlusion counts passing samples.
internal sealed unsafe class VulkanMaskQueries(Vk vk, Device device) : IDisposable
{
    private QueryPool _invocations, _samples;
    private ulong[] _values = [];
    private uint _next, _count, _prepass;

    internal void Reset(CommandBuffer command, int draws, bool twoPass)
    {
        _next = 0;
        _prepass = twoPass ? checked((uint)draws) : 0;
        _count = checked(_prepass + (uint)draws);
        if (_count == 0) return;
        if (_values.Length < _count)
        {
            Dispose();
            var info = new QueryPoolCreateInfo { SType = StructureType.QueryPoolCreateInfo, QueryCount = _count,
                QueryType = QueryType.PipelineStatistics, PipelineStatistics = QueryPipelineStatisticFlags.FragmentShaderInvocationsBit };
            Check(vk.CreateQueryPool(device, in info, null, out _invocations), "CreateMaskInvocations");
            info.QueryType = QueryType.Occlusion;
            info.PipelineStatistics = 0;
            Check(vk.CreateQueryPool(device, in info, null, out _samples), "CreateMaskSamples");
            _values = new ulong[_count];
        }
        vk.CmdResetQueryPool(command, _invocations, 0, _count);
        vk.CmdResetQueryPool(command, _samples, 0, _count);
    }

    internal void Begin(CommandBuffer command)
    {
        if (_next >= _count) throw new InvalidOperationException("Mask query count exceeded.");
        vk.CmdBeginQuery(command, _invocations, _next, 0);
        vk.CmdBeginQuery(command, _samples, _next, QueryControlFlags.PreciseBit);
    }

    internal void End(CommandBuffer command)
    {
        vk.CmdEndQuery(command, _samples, _next);
        vk.CmdEndQuery(command, _invocations, _next++);
    }

    internal MaskFragmentCounters ReadAfterFence()
    {
        if (_next != _count) throw new InvalidOperationException("Missing mask draw queries.");
        if (_count == 0) return default;
        var invocations = Read(_invocations);
        var samples = Read(_samples);
        return new(invocations.Depth, samples.Depth, invocations.Color, samples.Color);
    }

    private (ulong Depth, ulong Color) Read(QueryPool pool)
    {
        fixed (ulong* data = _values)
            Check(vk.GetQueryPoolResults(device, pool, 0, _count, (nuint)_count * sizeof(ulong),
                data, sizeof(ulong), QueryResultFlags.Result64Bit), "ReadMaskQueries");
        ulong depth = 0, color = 0;
        for (int i = 0; i < _count; i++)
            if (i < _prepass) depth += _values[i]; else color += _values[i];
        return (depth, color);
    }

    public void Dispose()
    {
        if (_samples.Handle != 0) vk.DestroyQueryPool(device, _samples, null);
        if (_invocations.Handle != 0) vk.DestroyQueryPool(device, _invocations, null);
        _samples = _invocations = default;
        _values = [];
    }
}
