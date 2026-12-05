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

    [Theory]
    [InlineData(36u, (1UL << 36) - 30)]
    [InlineData(48u, (1UL << 48) - 30)]
    [InlineData(64u, ulong.MaxValue - 29)]
    public void ElapsedMillisecondsHandlesTimestampCounterWrap(uint validBits, ulong start)
    {
        Assert.Equal(.0001, VulkanTimestampQuery.ElapsedMilliseconds(start, 20, validBits, 2));
    }
}
