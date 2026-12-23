using TrueMoon.Aether.Runtime.Rendering.Resources;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering.Resources;

public sealed class RenderTextureMipsTests
{
    [Fact]
    public void CutoutKeepsThinFeaturesWithoutGrowingEmptyTexels()
    {
        // Four 2x2 footprints have 4, 1, 0 and 1 covered texels. Choose a
        // distinct cutoff for the partially covered pixels by varying their alpha.
        byte[] source = new byte[8*2*4];
        foreach (int i in new[] {0,1,8,9,2,6}) source[4*i+3] = 255;
        source[4*3+3] = 100;
        var mips = new RenderTextureMips(8,2,true);
        var tail = new byte[mips.ByteCount - source.Length];
        mips.WriteTail(source,tail,CancellationToken.None,true);
        Assert.Equal(255,tail[3]);
        Assert.True(tail[7] >= 128);
        Assert.Equal(0,tail[11]);
        Assert.True(tail[15] < 128);
    }

    [Fact]
    public void MaskedMipChainPreservesCoverageAndRejectsInvisibleColour()
    {
        var mips = new RenderTextureMips(4, 1, generateMips: true);
        byte[] source = [0, 170, 55, 255, 255, 0, 0, 0, 255, 255, 255, 0, 255, 255, 255, 0];
        var tail = new byte[12];
        mips.WriteTail(source, tail, CancellationToken.None);
        Assert.Equal(new byte[] { 0, 170, 55, 128, 0, 0, 0, 0, 0, 170, 55, 64 }, tail);
    }

    [Fact]
    public void Layout_PacksOddRectangularLevelsDownToOneTexel()
    {
        var mips = new RenderTextureMips(5, 3, generateMips: true);

        Assert.Equal(new RenderTextureMipLevel[] { new(5, 3, 0), new(2, 1, 60), new(1, 1, 68) }, mips.Levels);
        Assert.Equal(72, mips.ByteCount);
    }

    [Theory]
    [InlineData(7, 3, false, 84)]
    [InlineData(1, 1, true, 4)]
    public void Layout_UsesOnlyBaseWhenDisabledOrAlreadyAtOneTexel(int width, int height, bool enabled, int bytes)
    {
        var mips = new RenderTextureMips(width, height, enabled);

        Assert.Equal(new RenderTextureMipLevel(width, height, 0), Assert.Single(mips.Levels));
        Assert.Equal(bytes, mips.ByteCount);
    }

    [Fact]
    public void WriteTail_AveragesLinearLightAndIncludesLastOddColumn()
    {
        var mips = new RenderTextureMips(3, 1, generateMips: true);
        byte[] pixels = [0, 0, 0, 255, 0, 255, 0, 255, 255, 255, 0, 255];
        var tail = new byte[4];

        mips.WriteTail(pixels, tail, CancellationToken.None);

        Assert.Equal(new byte[] { 156, 213, 0, 255 }, tail);
    }

    [Fact]
    public void WriteTail_UsesPreviousLevelAndKeepsOpaqueAlpha()
    {
        var mips = new RenderTextureMips(1, 4, generateMips: true);
        byte[] pixels = [0, 0, 0, 255, 0, 0, 0, 255, 255, 255, 255, 255, 255, 255, 255, 255];
        var tail = new byte[12];

        mips.WriteTail(pixels, tail, CancellationToken.None);

        Assert.Equal(new byte[] { 0, 0, 0, 255, 255, 255, 255, 255, 188, 188, 188, 255 }, tail);
    }
}
