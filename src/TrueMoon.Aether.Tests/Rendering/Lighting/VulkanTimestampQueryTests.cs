using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

public sealed class VulkanTimestampQueryTests
{
    [Fact]
    public void ElapsedMillisecondsUsesTheDeviceTickPeriod()
    {
        Assert.Equal(1.25, VulkanTimestampQuery.ElapsedMilliseconds(1_000_000, 3_000_000, 48, .625f));
    }

    [Fact]
    public void MaskStagesUseExecutionOrderAcrossTimestampRollover()
    {
        ulong limit = 1UL << 36;
        ulong[] ticks = [limit - 14, limit - 13, limit - 10, 21, limit - 6, limit - 4, 5];
        var stages = VulkanTimestampQuery.DecodeMask(ticks, 36, 1_000_000);
        Assert.Equal(new MaskStageTimings(4, 2, 9, 16), stages);
        Assert.Equal(VulkanTimestampQuery.ElapsedMilliseconds(ticks[2], ticks[3], 36, 1_000_000),
            stages.OpaqueDepthMs + stages.CaptureDepthMs + stages.MaskPassMs + stages.ColorMs);
    }

    [Fact]
    public void IdControlsNeverResolveAndCounterVariantsKeepTheSameDepthStrategy()
    {
        foreach (var profile in new[] { EnvironmentProfile.MaskIdOff, EnvironmentProfile.MaskIdOn })
        {
            Assert.True(profile.IdControl());
            Assert.False(profile.Visibility());
            Assert.False(profile.MeasureMasks());
        }
        foreach (var (normal, counted) in new[] {
            (EnvironmentProfile.MaskDepthFront, EnvironmentProfile.MaskDepthFrontCount),
            (EnvironmentProfile.MaskDepthFast, EnvironmentProfile.MaskDepthFastCount) })
        {
            Assert.True(normal.SortDepthOnly() && counted.SortDepthOnly());
            Assert.Equal(normal.FastDepth(), counted.FastDepth());
            Assert.False(normal.MeasureMasks());
            Assert.True(counted.MeasureMasks());
        }
        Assert.False(EnvironmentProfile.MaskDepth.SortDepthOnly());
        Assert.False(EnvironmentProfile.MaskDepthFront.FastDepth());
        Assert.True(EnvironmentProfile.MaskDepthFast.FastDepth());
    }

    [Theory]
    [InlineData(36u, (1UL << 36) - 30)]
    [InlineData(48u, (1UL << 48) - 30)]
    [InlineData(64u, ulong.MaxValue - 29)]
    public void ElapsedMillisecondsHandlesTimestampCounterWrap(uint validBits, ulong start)
    {
        Assert.Equal(.0001, VulkanTimestampQuery.ElapsedMilliseconds(start, 20, validBits, 2));
    }
}
