using System.Collections.Immutable;

namespace TrueMoon.Aether.Rendering;

/// <summary>Supported base-color sampling policies.</summary>
public enum RenderTextureSampler
{
    /// <summary>Nearest texel, clamp to edge, mip level zero and normalized coordinates.</summary>
    NearestClamp = 1,
    /// <summary>Linear texel filtering, clamp to edge, mip level zero and normalized coordinates.</summary>
    LinearClamp = 2,
    /// <summary>Nearest texel, repeat on both axes, mip level zero and normalized coordinates.</summary>
    NearestRepeat = 3,
    /// <summary>Linear texel and mip filtering, clamp to edge and normalized coordinates.</summary>
    LinearClampMip = 4,
    /// <summary>Linear filtering across the tile seam on both axes at mip level zero.</summary>
    LinearRepeat = 5
}

/// <summary>Immutable single-level opaque or alpha-tested base-color texture in tightly packed sRGB RGBA8.</summary>
public sealed class BaseColorTextureDefinition : RgbaTextureDefinition
{
    /// <summary>Copies the supplied texels. The first row corresponds to V=0.</summary>
    /// <param name="width">Width within the profile limit.</param>
    /// <param name="height">Height within the profile limit.</param>
    /// <param name="pixels">Row-major RGBA bytes with alpha 255.</param>
    public BaseColorTextureDefinition(int width, int height, ReadOnlySpan<byte> pixels)
        : this(width, height, pixels, false) { }

    /// <summary>Copies sRGB RGBA8 texels. With alpha cutout, UV fragments below 0.5 coverage are discarded.
    /// Supply independent occlusion geometry for ray and directional shadows.</summary>
    public BaseColorTextureDefinition(int width, int height, ReadOnlySpan<byte> pixels, bool alphaCutout)
        : base(RenderContentProfile.BaseColorTextureKindId, width, height, pixels, alphaCutout) { }

    /// <summary>True when the UV surface uses binary coverage instead of opaque alpha.</summary>
    public bool AlphaCutout => Masked;
}

/// <summary>Linear tangent-space XYZ, +Y along increasing V. RGB 128,128,255 represents a flat surface.</summary>
public sealed class NormalTextureDefinition : RgbaTextureDefinition
{
    /// <summary>Copies opaque row-major UNORM texels, starting at V=0.</summary>
    public NormalTextureDefinition(int width, int height, ReadOnlySpan<byte> pixels)
        : base(RenderContentProfile.NormalTextureKindId, width, height, pixels) { }
}

/// <summary>Immutable single-level RGBA8 data. The asset kind specifies the transfer function.</summary>
public abstract class RgbaTextureDefinition : RenderAssetDefinition
{
    private protected bool Masked { get; }

    private protected RgbaTextureDefinition(Guid kind, int width, int height, ReadOnlySpan<byte> pixels, bool alphaCutout = false)
        : base(kind, RenderContentProfile.SchemaVersion)
    {
        ContentValidation.Require(width is > 0 and <= RenderContentProfile.MaximumTextureDimension &&
            height is > 0 and <= RenderContentProfile.MaximumTextureDimension,
            RenderContentError.LimitExceeded, "Texture dimensions exceed the profile bounds.");
        ContentValidation.Require(pixels.Length == width * height * 4, RenderContentError.InvalidPayload, "Invalid RGBA8 texture byte count.");
        Masked = alphaCutout;
        if (!alphaCutout && kind != RenderContentProfile.SurfaceTextureKindId)
        {
            for (var alpha = 3; alpha < pixels.Length; alpha += 4)
                ContentValidation.Require(pixels[alpha] == 255, RenderContentError.InvalidPayload, "Texture texels must be opaque.");
        }
        Width = width;
        Height = height;
        Pixels = ImmutableArray.Create(pixels);
        Complete();
    }

    /// <summary>Width in texels.</summary>
    public int Width { get; }
    /// <summary>Height in texels.</summary>
    public int Height { get; }
    /// <summary>Copied tightly packed RGBA8 texels.</summary>
    public ImmutableArray<byte> Pixels { get; }
}
