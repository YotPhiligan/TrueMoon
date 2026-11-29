using TrueMoon.Aether.Runtime.Rendering.Resources;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering.Resources;

public sealed class RenderTextureMipsTests
{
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
