using System.Numerics;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

public sealed class SunCoverageTests
{
    [Fact]
    public void SolarCountersSeparateRaysFromRequestsAndKeepVolumeIndependent()
    {
        var words = new uint[VulkanSkyCounters.Words];
        words[0] = 4;
        words[63] = 1;
        words[64] = words[128] = words[192] = words[256] = words[320] = 1;
        words[448] = 14;
        int volume = 4 * 48 * 64;
        words[volume] = words[volume+192] = words[volume+448] = 7;
        var rows = VulkanSunCounters.Decode(words);
        Assert.Equal(5, rows[0].Requests);
        Assert.Equal(3, rows[0].Fallbacks);
        Assert.Equal(14, rows[0].Rays);
        Assert.Equal(0, rows[1].Requests);
        Assert.Equal(7, rows[4].Rays);
        words[volume+448]--;
        Assert.Throws<InvalidDataException>(() => VulkanSunCounters.Decode(words));
        words[31 * 64 + 63] = 1;
        Assert.Throws<OverflowException>(() => VulkanSunCounters.Decode(words));
        Assert.Throws<InvalidDataException>(() => VulkanSunCounters.Decode(words.AsSpan(1)));
    }

    [Fact]
    public void SpecularRefinementIsAnIndependentSurfaceFallback()
    {
        var words = new uint[VulkanSkyCounters.Words];
        words[0] = 3;
        words[5 * 64] = 1;
        words[11 * 64 + 63] = 2;
        words[7 * 64] = 24;
        var terrain = VulkanSunCounters.Decode(words)[0];
        Assert.Equal(2, terrain.Specular);
        Assert.Equal(1, terrain.Penumbra);
        Assert.Equal(3, terrain.Fallbacks);
        Assert.Equal(0, terrain.SavedRays);

        const int volume = 4 * 48 * 64;
        words[volume] = words[volume + 11 * 64] = words[volume + 7 * 64] = 1;
        Assert.Throws<InvalidDataException>(() => VulkanSunCounters.Decode(words));
    }

    [Fact]
    public void AdaptiveCountsRequireEligibleFrontDisksAndAccountForLiveRays()
    {
        var words = new uint[VulkanSkyCounters.Words];
        int row = 48 * 64;
        words[row] = words[row + 4*64] = 5;
        words[row + 7*64] = 16;
        words[row + 9*64 + 13] = 2;
        words[row + 10*64 + 41] = 3;
        var needles = VulkanSunCounters.Decode(words)[1];
        Assert.Equal(24, needles.SavedRays);
        Assert.Equal(8 * needles.Grazing, needles.Rays + needles.SavedRays);
        words[row + 7*64]--;
        Assert.Throws<InvalidDataException>(() => VulkanSunCounters.Decode(words));
        words[row + 7*64] = 32;
        words[row + 10*64]++;
        Assert.Throws<InvalidDataException>(() => VulkanSunCounters.Decode(words));
    }

    [Fact]
    public void ProjectionUsesReceiverDepthOnCameraAxisAndPreservesBothPitches()
    {
        var original = new DirectionalShadowLayout(2, 1024, Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitY,
            new(8, 22), 14, new Vector3(3,5,7));
        var receivers = new RenderDrawRange[] {
            new() { Bounds = new RenderBounds(new(1,2,-10),new(2,5,-8)) },
            new() { Bounds = new RenderBounds(new(3,4,-8),new(5,6,-2)) }
        };
        var vp = Matrix4x4.CreateOrthographic(12, 8, .1f, 60);
        var focused = original.CenterSunOnReceivers(receivers, vp);
        Assert.Equal(0, focused.Center.X);
        Assert.Equal(-6, focused.Center.Y, 4);
        Assert.Equal(original, focused with { Center = original.Center });
        Assert.Equal(original, original.CenterSunOnReceivers([], vp));
        Assert.Equal(original, original.CenterSunOnReceivers(receivers, default));
        var a = new uint[64];
        var b = new uint[64];
        original.Write(a, skyBounds: true);
        focused.Write(b, skyBounds: true);
        var first = SunProjectionSample.Read(a);
        var second = SunProjectionSample.Read(b);
        Assert.Equal(first.InnerPitch, second.InnerPitch);
        Assert.Equal(first.OuterPitch, second.OuterPitch);
        Assert.InRange(MathF.Abs(second.OuterY + 6), 0, second.OuterPitch / 2);
    }
}
