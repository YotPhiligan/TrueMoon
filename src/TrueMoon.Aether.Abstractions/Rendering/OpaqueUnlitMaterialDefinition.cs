using System.Numerics;

namespace TrueMoon.Aether.Rendering;


/// <summary>Immutable opaque base color using the built-in unlit family.</summary>
public sealed class OpaqueUnlitMaterialDefinition : OpaqueMaterialDefinition
{
    /// <summary>Creates an opaque material using the built-in family.</summary><param name="baseColorSrgb">Finite stored-sRGB RGB in [0,1].</param>
    public OpaqueUnlitMaterialDefinition(Vector3 baseColorSrgb) : this(baseColorSrgb, RenderContentProfile.UnlitFamilyId) { }
    /// <summary>Creates an exact supported family/layout version.</summary>
    /// <param name="baseColorSrgb">Stored-sRGB RGB.</param><param name="shaderFamilyId">Built-in unlit family.</param>
    /// <param name="layoutVersion">Exact layout one.</param><param name="schemaVersion">Exact material schema one.</param>
    public OpaqueUnlitMaterialDefinition(Vector3 baseColorSrgb, Guid shaderFamilyId, int layoutVersion = 1, int schemaVersion = 1)
        : this(baseColorSrgb, shaderFamilyId, layoutVersion, schemaVersion, null, null) { }

    /// <summary>Creates layout two with one pinned base-color texture multiplied by the supplied color factor.</summary>
    /// <param name="baseColorSrgb">Stored-sRGB RGB factor.</param>
    /// <param name="baseColorTexture">Exact texture key in the same project.</param>
    /// <param name="sampler">Sampling policy for UV0.</param>
    public OpaqueUnlitMaterialDefinition(Vector3 baseColorSrgb, RenderAssetKey baseColorTexture,
        RenderTextureSampler sampler = RenderTextureSampler.NearestClamp)
        : this(baseColorSrgb, RenderContentProfile.UnlitFamilyId, 2, 1, baseColorTexture, sampler) { }

    private OpaqueUnlitMaterialDefinition(Vector3 color, Guid family, int layout, int schema,
        RenderAssetKey? texture, RenderTextureSampler? sampler)
        : base(color, family, layout, schema, texture, sampler, null) { }
}

/// <summary>Forward material with pinned sRGB color and optional linear tangent-space normals.</summary>
public sealed class OpaqueLitMaterialDefinition : OpaqueMaterialDefinition
{
    /// <summary>Uses the same UV0 and sampling mode for both maps. Missing normals use the geometric normal.</summary>
    public OpaqueLitMaterialDefinition(Vector3 baseColorSrgb, RenderAssetKey baseColorTexture,
        RenderAssetKey? normalTexture = null, RenderTextureSampler sampler = RenderTextureSampler.LinearClamp)
        : base(baseColorSrgb, RenderContentProfile.LitFamilyId, normalTexture.HasValue ? 2 : 1,
            1, baseColorTexture, sampler, normalTexture) { }

    /// <summary>Uses the metallic-roughness model and one shared UV0 transform for every map.</summary>
    public OpaqueLitMaterialDefinition(Vector3 baseColorSrgb, RenderAssetKey baseColorTexture,
        RenderAssetKey? normalTexture, RenderTextureSampler sampler, LitSurface surface)
        : base(baseColorSrgb, RenderContentProfile.LitFamilyId, 3, 1, baseColorTexture, sampler, normalTexture,
            surface ?? throw new ArgumentNullException(nameof(surface))) { }
}

/// <summary>Shared opaque material factors and pinned map references.</summary>
public abstract class OpaqueMaterialDefinition : RenderAssetDefinition
{
    private protected OpaqueMaterialDefinition(Vector3 baseColorSrgb, Guid shaderFamilyId, int layoutVersion, int schemaVersion,
        RenderAssetKey? baseColorTexture, RenderTextureSampler? sampler, RenderAssetKey? normalTexture, LitSurface? surface = null)
        : base(RenderContentProfile.MaterialKindId, schemaVersion)
    {
        var lit = shaderFamilyId == RenderContentProfile.LitFamilyId;
        ContentValidation.Require((lit && baseColorTexture.HasValue || shaderFamilyId == RenderContentProfile.UnlitFamilyId) &&
            layoutVersion == (surface != null ? 3 : (lit ? normalTexture.HasValue : baseColorTexture.HasValue) ? 2 : 1) &&
            (!baseColorTexture.HasValue || sampler is RenderTextureSampler.NearestClamp or RenderTextureSampler.LinearClamp or
                RenderTextureSampler.NearestRepeat or RenderTextureSampler.LinearClampMip or RenderTextureSampler.LinearRepeat) &&
            !((normalTexture.HasValue || surface?.Texture != null) && sampler == RenderTextureSampler.LinearClampMip),
            RenderContentError.UnsupportedLayout, "Unsupported opaque material family, layout or sampler.");
        normalTexture?.Validate(RenderContentProfile.NormalTextureKindId);
        NormalTexture = normalTexture;
        Surface = surface;
        baseColorTexture?.Validate(RenderContentProfile.BaseColorTextureKindId);
        BaseColorTexture = baseColorTexture; Sampler = sampler;
        RenderColor.Validate(baseColorSrgb);
        BaseColorSrgb = baseColorSrgb; BaseColorLinear = RenderColor.Decode(baseColorSrgb); ShaderFamilyId = shaderFamilyId; LayoutVersion = layoutVersion;
        Complete();
    }
    /// <summary>Gets the original bounded sRGB color.</summary>
    public Vector3 BaseColorSrgb { get; }
    /// <summary>Gets the decoded immutable linear color.</summary>
    public Vector3 BaseColorLinear { get; }
    /// <summary>Gets the built-in family identity.</summary>
    public Guid ShaderFamilyId { get; }
    /// <summary>Gets the exact layout version.</summary>
    public int LayoutVersion { get; }
    /// <summary>Opt-in layout three. Earlier layouts retain diffuse shading.</summary>
    public LitSurface? Surface { get; }
    /// <summary>Gets the pinned linear tangent-space normal map, if present.</summary>
    public RenderAssetKey? NormalTexture { get; }
    /// <summary>Gets the pinned sRGB texture, if present.</summary>
    public RenderAssetKey? BaseColorTexture { get; }
    /// <summary>Gets the sampling policy for the pinned texture.</summary>
    public RenderTextureSampler? Sampler { get; }
    /// <summary>Applies a renderer-wide linear tint, validating it even when disabled.</summary>
    /// <param name="tintLinear">Finite multiplier in [0,1].</param><param name="tintEnabled">False selects identity without changing stored tint.</param><returns>Linear shader color.</returns>
    public Vector3 EffectiveLinearColor(Vector3 tintLinear, bool tintEnabled = true)
    { RenderColor.Validate(tintLinear); return BaseColorLinear * (tintEnabled ? tintLinear : Vector3.One); }
}
