using System.Numerics;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Resources;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering;

public sealed class LitMaterialTests
{
    [Fact]
    public void ThinSurfaceTransmissionIsOptionalAndCanonical()
    {
        var key = new BaseColorTextureDefinition(1,1,[1,2,3,255]).CreateKey(Guid.NewGuid(), Guid.NewGuid());
        byte[] Bytes(float value) => RenderContentCodec.Encode(new OpaqueLitMaterialDefinition(
            Vector3.One, key, null, RenderTextureSampler.LinearClampMip, new(.7f,0,1,default,null,value)));
        var opaque = Bytes(0);
        var thin = Bytes(.6f);
        Assert.Equal(160, opaque.Length);
        Assert.Equal(164, thin.Length);
        Assert.Equal(.6f, Assert.IsType<OpaqueLitMaterialDefinition>(RenderContentCodec.Decode(thin)).Surface!.Transmission);
        foreach (float invalid in new[] { -.1f, 1.01f, float.NaN, float.PositiveInfinity })
            Assert.Throws<RenderContentException>(() => Bytes(invalid));
        Array.Clear(thin, 160, 4);
        Assert.Throws<RenderContentException>(() => RenderContentCodec.Decode(thin));
    }

    [Fact]
    public void MaskedBaseColorIsExplicitAndSurvivesContentTransfer()
    {
        byte[] texels = [20, 120, 45, 0, 10, 70, 25, 255];
        Assert.Throws<RenderContentException>(() => new BaseColorTextureDefinition(2, 1, texels));
        Assert.Throws<RenderContentException>(() => new NormalTextureDefinition(2, 1, texels));
        var masked = new BaseColorTextureDefinition(2, 1, texels, alphaCutout: true);
        var bytes = RenderContentCodec.Encode(masked);
        var copy = Assert.IsType<BaseColorTextureDefinition>(RenderContentCodec.Decode(bytes));
        Assert.True(copy.AlphaCutout);
        Assert.True(copy.Pixels.AsSpan().SequenceEqual(texels));
        bytes[6] = 4;
        Assert.Throws<RenderContentException>(() => RenderContentCodec.Decode(bytes));
        texels[3] = 255;
        var opaque = new BaseColorTextureDefinition(2, 1, texels);
        Assert.False(opaque.AlphaCutout);
        Assert.False(RenderContentCodec.Encode(opaque).AsSpan().SequenceEqual(
            RenderContentCodec.Encode(new BaseColorTextureDefinition(2, 1, texels, true))));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ColorAndNormalRemainDistinctAndPinnedAcrossSerialization(bool mapped)
    {
        var project = Guid.NewGuid();
        byte[] texel = [128, 128, 255, 255];
        var color = new BaseColorTextureDefinition(1, 1, texel);
        var normal = new NormalTextureDefinition(1, 1, texel);
        texel[0] = 0;
        var c = color.CreateKey(project, Guid.NewGuid());
        var n = normal.CreateKey(project, Guid.NewGuid());
        Assert.NotEqual(c.Revision, n.Revision);
        Assert.Equal(4, RenderResourceAccounting.ResidentBytes(normal));
        var decoded = Assert.IsType<NormalTextureDefinition>(RenderContentCodec.Decode(RenderContentCodec.Encode(normal)));
        Assert.Equal(128, decoded.Pixels[0]);
        var material = new OpaqueLitMaterialDefinition(Vector3.One, c, mapped ? n : null);
        var restored = Assert.IsType<OpaqueLitMaterialDefinition>(RenderContentCodec.Decode(RenderContentCodec.Encode(material)));
        Assert.Equal(c, restored.BaseColorTexture);
        Assert.Equal(mapped ? n : (RenderAssetKey?)null, restored.NormalTexture);
        Assert.Equal(material.Revision, restored.Revision);
        var m = new RenderAssetEntry(restored.CreateKey(project, Guid.NewGuid()), restored);
        var id = RenderContentHash.Compute("test"u8);
        var entries = new List<RenderAssetEntry> { m, new(c, color) };
        if (mapped)
        {
            Assert.Throws<RenderContentException>(() => new RenderContentManifest(project, id, Guid.NewGuid(), entries));
            entries.Add(new(n, decoded));
        }
        var manifest = new RenderContentManifest(project, id, Guid.NewGuid(), entries);
        Assert.Same(restored, manifest.Resolve(m.Key).Definition);
    }

    [Fact]
    public void RejectsWrongMapSemanticsAndColorOnlyMipPolicyForNormals()
    {
        var project = Guid.NewGuid();
        var c = new BaseColorTextureDefinition(1, 1, [255, 255, 255, 255]).CreateKey(project, Guid.NewGuid());
        var n = new NormalTextureDefinition(1, 1, [128, 128, 255, 255]).CreateKey(project, Guid.NewGuid());
        Assert.Throws<RenderContentException>(() => new OpaqueLitMaterialDefinition(Vector3.One, n));
        Assert.Throws<RenderContentException>(() => new OpaqueLitMaterialDefinition(Vector3.One, c, c));
        Assert.Throws<RenderContentException>(() => new OpaqueLitMaterialDefinition(Vector3.One, c, n,
            RenderTextureSampler.LinearClampMip));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void SurfaceFactorsAndOptionalMapKeysRoundTrip(bool normals, bool packed)
    {
        var project = Guid.NewGuid();
        var color = new BaseColorTextureDefinition(1, 1, [128, 128, 255, 255]);
        var normal = new NormalTextureDefinition(1, 1, [128, 128, 255, 255]);
        var mask = new SurfaceTextureDefinition(1, 1, [32, 90, 150, 7]);
        var c = color.CreateKey(project, Guid.NewGuid());
        var n = normal.CreateKey(project, Guid.NewGuid());
        var t = mask.CreateKey(project, Guid.NewGuid());
        var surface = new LitSurface(.6f, .5f, .7f, new(2, 1, .2f), packed ? t : null);
        var material = new OpaqueLitMaterialDefinition(Vector3.One, c, normals ? n : null, RenderTextureSampler.LinearRepeat, surface);
        var bytes = RenderContentCodec.Encode(material);
        var restored = Assert.IsType<OpaqueLitMaterialDefinition>(RenderContentCodec.Decode(bytes));
        Assert.Equal(3, restored.LayoutVersion);
        Assert.Equal(surface, restored.Surface);
        Assert.Equal(material.NormalTexture, restored.NormalTexture);
        Assert.Equal(material.Revision, restored.Revision);
        var entries = new List<RenderAssetEntry> { new(c, color), new(material.CreateKey(project, Guid.NewGuid()), restored) };
        if (normals) entries.Add(new(n, normal));
        var id = RenderContentHash.Compute("test"u8);
        if (packed)
        {
            Assert.Throws<RenderContentException>(() => new RenderContentManifest(project, id, Guid.NewGuid(), entries));
            var map = Assert.IsType<SurfaceTextureDefinition>(RenderContentCodec.Decode(RenderContentCodec.Encode(mask)));
            Assert.Equal(7, map.Pixels[3]);
            entries.Add(new(t, map));
        }
        Assert.Equal(entries.Count, new RenderContentManifest(project, id, Guid.NewGuid(), entries).Entries.Length);
        bytes[132] |= 4;
        Assert.Throws<RenderContentException>(() => RenderContentCodec.Decode(bytes));
    }

    [Fact]
    public void InvalidSurfaceInputsFailBeforeUpload()
    {
        var project = Guid.NewGuid();
        var c = new BaseColorTextureDefinition(1, 1, [255, 255, 255, 255]).CreateKey(project, Guid.NewGuid());
        var t = new SurfaceTextureDefinition(1, 1, [255, 255, 255, 0]).CreateKey(project, Guid.NewGuid());
        Assert.Throws<RenderContentException>(() => new LitSurface(float.NaN, 0));
        Assert.Throws<RenderContentException>(() => new LitSurface(1, 1.1f));
        Assert.Throws<RenderContentException>(() => new LitSurface(1, 1, -1));
        Assert.Throws<RenderContentException>(() => new LitSurface(1, 1, emissive: new(0, -1, 0)));
        Assert.Throws<RenderContentException>(() => new LitSurface(1, 1, emissive: new(float.PositiveInfinity)));
        Assert.Throws<RenderContentException>(() => new LitSurface(1, 1, texture: c));
        Assert.Throws<RenderContentException>(() => new OpaqueLitMaterialDefinition(Vector3.One, c, t));
        Assert.Throws<RenderContentException>(() => new OpaqueLitMaterialDefinition(Vector3.One, c, null,
            RenderTextureSampler.LinearClampMip, new(1, 1, texture: t)));
    }
}
