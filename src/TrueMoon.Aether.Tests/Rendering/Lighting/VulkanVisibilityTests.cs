using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

public sealed class VulkanVisibilityTests
{
    [Fact]
    public void SeparateDrawsHaveContiguousIdsAndZeroRemainsBackground()
    {
        uint next = VulkanVisibilityBuffer.NextBase(1, 6);
        Assert.Equal(3u, next);
        Assert.Equal(8u, VulkanVisibilityBuffer.NextBase(next, 15));
        Assert.Equal(16_777_217u, VulkanVisibilityBuffer.NextBase(16_777_216, 3));
    }

    [Theory]
    [InlineData(0u, 3)]
    [InlineData(1u, 0)]
    [InlineData(1u, 5)]
    [InlineData(16_777_217u, 3)]
    public void RejectsAmbiguousIdsOrPartialTriangles(uint first, int count) =>
        Assert.Throws<InvalidDataException>(() => VulkanVisibilityBuffer.NextBase(first, count));

    [Fact]
    public void TimingProfilesDoNotRequestCounters()
    {
        Assert.True(EnvironmentProfile.MaskVisibility.Visibility());
        Assert.False(EnvironmentProfile.MaskVisibility.MeasureMasks());
        Assert.False(EnvironmentProfile.MaskDepth.Visibility());
        Assert.False(EnvironmentProfile.MaskDepth.MeasureMasks());
        Assert.True(EnvironmentProfile.MaskVisibilityCount.Visibility());
        Assert.True(EnvironmentProfile.MaskVisibilityCount.MeasureMasks());
        Assert.True(EnvironmentProfile.MaskDepthCount.MeasureMasks());
        Assert.False(EnvironmentProfile.MaskDepthCount.Visibility());
        Assert.True(EnvironmentProfile.MaskCount.MeasureMasks());
        Assert.False(EnvironmentProfile.Full.MeasureMasks());
    }
}
