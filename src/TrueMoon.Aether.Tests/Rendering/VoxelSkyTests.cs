using System.Numerics;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering;

public sealed class VoxelSkyTests
{
    [Fact]
    public void AttenuationUsesPathLengthAndCompoundsAcrossLayers()
    {
        var cells = Enumerable.Repeat(SkyOccupancy.Foliage, 11 * 11 * 2).ToArray();
        var k = Enumerable.Repeat(.45f, cells.Length).ToArray();
        var field = new VoxelSkyField(11, 2, 11, cells, k);
        Array.Fill(k, .1f);
        var dilute = new VoxelSkyField(11, 2, 11, cells, k);
        var both = field.Sample(5, 0, 5);
        Assert.Equal(31, both.Filtered);
        Assert.Equal(0, both.Open);
        Assert.Equal(3f / 7, both.Transmission(0).X);
        Assert.Equal(2f / 7, both.Transmission(1).X);
        Assert.True(field.Sample(5, 1, 5).Transmission(0).X > both.Transmission(0).X);
        Assert.True(dilute.Sample(5, 0, 5).Transmission(0).X > both.Transmission(0).X);
        Assert.Equal(0, field.Sample(0, 0, 5).Filtered & 4);
        var packed = VulkanPrimitiveRenderer.PackSky(default, 0, both, true);
        Assert.Equal(31, (int)packed.X >> 15);
        Assert.Equal((int)both.PackedTransmission.W, (int)-packed.W >> 7);
        Assert.Equal(new Vector4(1,1,1,0), VulkanPrimitiveRenderer.PackSky(Vector3.One, 0, both, true));
        Assert.Equal(.75f, VulkanPrimitiveRenderer.PackSky(default, .75f, both, true).W);
    }

    [Fact]
    public void FoliageCannotOverrideWallsOrRoofs()
    {
        var cells = Enumerable.Repeat(SkyOccupancy.Foliage, 11 * 11 * 2).ToArray();
        var k = Enumerable.Repeat(.45f, cells.Length).ToArray();
        cells[181] = SkyOccupancy.Solid;
        cells[183] = SkyOccupancy.Partial;
        k[181] = k[183] = 0;
        var probe = new VoxelSkyField(11,2,11,cells,k).Sample(5,0,5);
        Assert.True(probe.Roof);
        Assert.Equal(28, probe.Filtered);
        Assert.Throws<ArgumentOutOfRangeException>(() => probe.Transmission(1));
        k[0] = float.NaN;
        Assert.Throws<ArgumentException>(() => new VoxelSkyField(11,2,11,cells,k));
    }

    [Fact]
    public void FullFootprintCrossesSeamsAndUncertainCellsFallBack()
    {
        var cells = Enumerable.Repeat(SkyOccupancy.Air, 9 * 9 * 2).ToArray();
        var empty = new VoxelSkyField(9, 2, 9, cells);
        cells[81 + 4 * 9 + 7] = SkyOccupancy.Partial;
        cells[81 + 4 * 9 + 2] = SkyOccupancy.Missing;
        cells[81 + 4 * 9 + 4] = SkyOccupancy.Solid;
        var field = new VoxelSkyField(9, 2, 9, cells);
        Assert.Equal(31, empty.Sample(4, 0, 4).Open);
        Assert.Equal(27, empty.Sample(0, 0, 4).Open);
        Assert.Equal(24, field.Sample(4, 0, 4).Open);
        Assert.True(field.Sample(4, 0, 4).Roof);
        Assert.Equal(default, field.Sample(4, 2, 4));
        Assert.Throws<ArgumentException>(() => new VoxelSkyField(9, 1, 9, cells));
    }
}
