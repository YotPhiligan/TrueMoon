using System.Numerics;

namespace TrueMoon.Aether.Rendering;

/// <summary>Linear factors for the opaque metallic-roughness model. Missing map samples are white.</summary>
public sealed record LitSurface
{
    /// <summary>Creates a surface with unit-range factors and linear HDR emission up to 65504 per channel.</summary>
    public LitSurface(float roughness, float metallic, float ambientOcclusion = 1,
        Vector3 emissive = default, RenderAssetKey? texture = null)
        : this(roughness, metallic, ambientOcclusion, emissive, texture, 0) { }

    /// <summary>Also sets the fraction of back-side directional irradiance scattered by a thin dielectric.</summary>
    public LitSurface(float roughness, float metallic, float ambientOcclusion,
        Vector3 emissive, RenderAssetKey? texture, float transmission)
    {
        ContentValidation.Require(transmission is >= 0 and <= 1, RenderContentError.InvalidPayload,
            "Transmission must be finite and in [0,1].");
        Transmission = transmission;
        RenderColor.Validate(new(ambientOcclusion, roughness, metallic));
        ContentValidation.Require(Valid(emissive.X) && Valid(emissive.Y) && Valid(emissive.Z),
            RenderContentError.InvalidPayload, "Invalid linear emission.");
        texture?.Validate(RenderContentProfile.SurfaceTextureKindId);
        Roughness = roughness;
        Metallic = metallic;
        AmbientOcclusion = ambientOcclusion;
        Emissive = emissive;
        Texture = texture;

        static bool Valid(float value) => value is >= 0 and <= 65504;
    }

    /// <summary>Perceptual roughness. Zero selects the smoothest supported lobe.</summary>
    public float Roughness { get; }
    /// <summary>Zero for dielectrics, one for conductors.</summary>
    public float Metallic { get; }
    /// <summary>Fraction of ambient light reaching the surface.</summary>
    public float AmbientOcclusion { get; }
    /// <summary>Unit-range diffuse backlighting factor. Zero retains one-sided shading.</summary>
    public float Transmission { get; }
    /// <summary>Radiance added before exposure and tone mapping.</summary>
    public Vector3 Emissive { get; }
    /// <summary>Optional pinned linear AO, roughness, metallic and emission mask.</summary>
    public RenderAssetKey? Texture { get; }
}

/// <summary>Linear RGBA8 multipliers for ambient occlusion, roughness, metallic and emission respectively.</summary>
public sealed class SurfaceTextureDefinition : RgbaTextureDefinition
{
    /// <summary>Copies row-major texels starting at V=0. Alpha is data and never controls opacity.</summary>
    public SurfaceTextureDefinition(int width, int height, ReadOnlySpan<byte> pixels)
        : base(RenderContentProfile.SurfaceTextureKindId, width, height, pixels) { }
}
