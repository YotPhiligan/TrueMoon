using System.Numerics;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Aether.Runtime.Rendering;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

public sealed class MaskLightProfileTests
{
    private static uint[] Pack(EnvironmentProfile profile, bool screen = true)
    {
        var grid = new VulkanDdaGrid([new(Vector3.Zero, Vector3.UnitX, Vector3.UnitY, 0)]);
        var light = new EnvironmentLighting([new DirectionalLight(Vector3.UnitY, Vector3.One, .018f)],
            Vector3.One, 1, true, false)
        {
            Volume = new ForwardVolume(Vector3.Zero, new Vector3(5), .024f, Vector3.One, .65f, .65f)
                { ScreenSpace = screen, Shafts = new(.8f, .15f, 1) }
        };
        return VulkanDdaPixelLighting.Pack(grid, [], [], Matrix4x4.CreateOrthographic(15, 10, .1f, 80),
            Matrix4x4.Identity, 1, view: DdaLightingView.Direct, environment: light,
            directionalShadowCascades: 2, profile: profile, rayBounds: true);
    }

    [Fact]
    public void AdaptiveSunUsesFocusedLayoutInAllProfiles()
    {
        var expected = Pack(EnvironmentProfile.MaskSunFocus);
        foreach (var profile in new[] { EnvironmentProfile.MaskSunAdaptive, EnvironmentProfile.MaskSunAdaptiveCount,
                     EnvironmentProfile.MaskSunFour, EnvironmentProfile.MaskSunSmooth, EnvironmentProfile.MaskSunBlend,
                     EnvironmentProfile.MaskSunThin })
        {
            Assert.True(profile.AdaptiveSun() && profile.FocusedSun() && profile.FastDepth());
            Assert.Equal(profile == EnvironmentProfile.MaskSunAdaptiveCount, profile.SunCounters());
            Assert.Equal(expected, Pack(profile));
            Assert.Throws<InvalidOperationException>(() => Pack(profile, false));
        }
        Assert.False(EnvironmentProfile.MaskSunRays.AdaptiveSun());
        Assert.False(EnvironmentProfile.MaskSunFocus.AdaptiveSun());
    }

    [Fact]
    public void PacketStagesKeepTheThinProfileLayoutAndRequireScreenDepth()
    {
        var stages = new[]
        {
            EnvironmentProfile.MaskPacketHeaders,
            EnvironmentProfile.MaskPacketBoxes,
            EnvironmentProfile.MaskPacketIndices,
            EnvironmentProfile.MaskPacketVertices,
            EnvironmentProfile.MaskPacketBounds,
            EnvironmentProfile.MaskPacketScan,
            EnvironmentProfile.MaskPacketLegacy,
        };
        var expected = Pack(EnvironmentProfile.MaskSunThin);
        for (int i = 0; i < stages.Length; i++)
        {
            var profile = stages[i];
            Assert.Equal((uint)i + 1, profile.PacketStage());
            Assert.True(profile.AdaptiveSun() && profile.FocusedSun() && profile.FastDepth());
            Assert.False(profile.SunCounters() || profile.MeasureMasks());
            Assert.Equal(expected, Pack(profile));
            Assert.Throws<InvalidOperationException>(() => Pack(profile, false));
        }
        Assert.Equal(0u, EnvironmentProfile.MaskSunThin.PacketStage());
        Assert.Equal(0u, EnvironmentProfile.SkyScan.PacketStage());
    }

    [Fact]
    public void PacketCullKeepsSizeAndPreservesBoxTagsAndSharedGridPlanes()
    {
        var t = new DdaTriangle(new(-1, .251f, -1), new(1, .25f, 0), new(0, .25f, 1), 0);
        var grid = VulkanDdaGrid.TakeOwnership(Enumerable.Repeat(t, 12).ToArray(), false, null,
            Enumerable.Repeat(12, 12).ToArray());
        var plain = grid.PackGeometry(0, out _, pixelRays: true);
        var tagged = grid.PackGeometry(0, out _, pixelRays: true, packetCull: true);
        Assert.Equal(plain.Length, tagged.Length);
        Assert.Equal(4, grid.RayBoxes);
        for (int cell = 0; cell < 4; cell++)
        {
            uint at = tagged[6] + tagged[12 + cell];
            Assert.Equal(plain[at], tagged[at]);
            uint box = tagged[at] & 0x7fffffffu;
            uint flags = (3u << 23) | ((uint)cell << 21);
            Assert.Equal(flags, tagged[box]);
            Assert.Equal(flags | 11u, tagged[at + 11]);
        }
        Assert.Equal(plain, grid.PackGeometry(0, out _, pixelRays: true));
    }

    [Fact]
    public void CullSaturatesTallCellsAndKeepsDiagnosticAndTimedPayloadsIdentical()
    {
        var grid = new VulkanDdaGrid([new(Vector3.Zero, Vector3.UnitX, 40 * Vector3.UnitY, 0)]);
        var data = grid.PackGeometry(0, out _, pixelRays: true, packetCull: true);
        Assert.Equal(255u, data[data[6]] >> 23);
        Assert.Equal(Pack(EnvironmentProfile.MaskSunCull), Pack(EnvironmentProfile.MaskSunCullCount));
        Assert.Equal(Pack(EnvironmentProfile.MaskSunCull), Pack(EnvironmentProfile.MaskSunStream));
        Assert.False(EnvironmentProfile.MaskSunCull.SunCounters());
        Assert.True(EnvironmentProfile.MaskSunCullCount.SunCounters());
        Assert.Throws<InvalidOperationException>(() => Pack(EnvironmentProfile.MaskSunCull, false));
    }

    [Fact]
    public void CullCountersSeparateNeighborMembershipFromRepeatedLoads()
    {
        var data = new uint[VulkanSkyCounters.Words];
        data[12 * 64] = 15;
        data[13 * 64] = 4;
        data[14 * 64] = 2;
        data[15 * 64] = 5;
        data[16 * 64] = 3;
        var counts = VulkanSunCounters.Decode(data)[0];
        Assert.Equal(4L, counts.VertexLoads);
        Assert.Equal(3L, counts.RepeatedCandidates);
        data[16 * 64] = 7;
        Assert.Throws<InvalidDataException>(() => VulkanSunCounters.Decode(data));
        data[16 * 64] = 0;
        data[12 * 64] = 10;
        Assert.Throws<InvalidDataException>(() => VulkanSunCounters.Decode(data));
    }

    [Fact]
    public void DirectSolarReferencePreservesFocusedLayoutWithoutCounters()
    {
        const EnvironmentProfile profile = EnvironmentProfile.MaskSunDirect;
        Assert.True(profile.FocusedSun() && profile.FastDepth());
        Assert.False(profile.AdaptiveSun() || profile.SunCounters() || profile.MeasureMasks());
        Assert.Equal(Pack(EnvironmentProfile.MaskSunFocus), Pack(profile));
        Assert.Throws<InvalidOperationException>(() => Pack(profile, false));
    }

    [Fact]
    public void ReferencePreservesLightingAndMissingScreenDepthIsRejected()
    {
        Assert.Equal(Pack(EnvironmentProfile.MaskDepthFast), Pack(EnvironmentProfile.MaskFastReference));
        Assert.Throws<InvalidOperationException>(() => Pack(EnvironmentProfile.MaskFastReference, false));
    }

    [Theory]
    [InlineData("Open", 4, 64)]
    [InlineData("SkyMap", 4, 128)]
    [InlineData("NoDda", 4, 256)]
    [InlineData("Hard", 4, 32)]
    [InlineData("Filter", 4, 48)]
    [InlineData("FlatUpper", 4, 512)]
    [InlineData("NoTransmission", 4, 1024)]
    [InlineData("NoGtao", -2, 0)]
    [InlineData("NoAir", -3, 0)]
    public void ControlChangesOnlyOneWordWithoutRepackingGeometry(string name, int offset, int flag)
    {
        var profile = Enum.Parse<EnvironmentProfile>("MaskFast" + name);
        Assert.True(profile.FastLight() && profile.FastDepth() && profile.SortDepthOnly());
        Assert.False(profile.MeasureMasks() || profile.IdControl() || profile.Visibility());
        var expected = Pack(EnvironmentProfile.MaskFastReference);
        int target = checked((int)expected[8] + offset);
        if (offset < 0) Assert.NotEqual(0u, expected[target]);
        expected[target] = offset < 0 ? 0u : expected[target] | (uint)flag;
        Assert.Equal(expected, Pack(profile));
    }
}
