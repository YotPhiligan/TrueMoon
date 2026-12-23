using System.Numerics;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;
using TrueMoon.Configuration;

namespace TrueMoon.Aether.Runtime.Rendering;

/// <summary>Startup choices for the local Player's Forward mesh pipeline. An empty profile is unlit.</summary>
public sealed record AetherRenderPipelineOptions
{
    /// <summary>Reject draws fully outside the camera frustum before snapshot admission.</summary>
    public bool FrustumCulling { get; set; }
    /// <summary>Enable scene point lights with DDA visibility.</summary>
    public bool DirectLighting { get; set; }
    /// <summary>Use the environment in the current snapshot when present.</summary>
    public bool DynamicEnvironment { get; set; }
    /// <summary>Up to four independent distant lights, in addition to scene lamps.</summary>
    public DirectionalLight[] DirectionalLights { get; set; } = [];
    /// <summary>Linear sky irradiance for an unobstructed horizontal surface.</summary>
    public Vector3? SkyLight { get; set; }
    /// <summary>Apply a highlight roll-off after all surface lighting.</summary>
    public bool ToneMapping { get; set; }
    /// <summary>Linear gain before the output transform.</summary>
    public float Exposure { get; set; } = 1;
    /// <summary>Single local volume for atmospheric and short-range sky attenuation.</summary>
    public ForwardVolume? Volume { get; set; }
    /// <summary>Accumulate soft shadow samples across frames.</summary>
    public bool TemporalShadows { get; set; }
    /// <summary>First distant light on orthographic views. Zero uses rays, one a map, two nested maps.</summary>
    public int DirectionalShadowCascades { get; set; }
    /// <summary>Include one diffuse bounce from scene lights.</summary>
    public bool ProbeGi { get; set; }
    /// <summary>Maximum primary and visibility rays for probe updates per frame.</summary>
    public int ProbeRayBudget { get; set; } = VulkanDdaSnapshotLighting.RayBudget;
    /// <summary>Target update interval in frames. Zero disables age scheduling.</summary>
    public int ProbeAgeLimitFrames { get; set; } = VulkanDdaSnapshotLighting.DefaultProbeAgeLimitFrames;

    /// <summary>Register this schema to use the configured pipeline.</summary>
    public static IConfigurationSchema<AetherRenderPipelineOptions> Schema { get; } =
        ConfigurationSchemaDefinitions.Create("Aether:Rendering", () => new AetherRenderPipelineOptions(),
            options => options with { DirectionalLights = [.. options.DirectionalLights] }, options => options.Validate(), fields =>
            {
                fields.Field(nameof(FrustumCulling), x => x.FrustumCulling, (x, v) => x.FrustumCulling = v);
                fields.Field(nameof(DirectLighting), x => x.DirectLighting, (x, v) => x.DirectLighting = v);
                fields.Field(nameof(DynamicEnvironment), x => x.DynamicEnvironment, (x, v) => x.DynamicEnvironment = v);
                fields.Field(nameof(DirectionalLights), x => x.DirectionalLights, (x, v) => x.DirectionalLights = v,
                    codec: new LightingCodec<DirectionalLight[]>());
                fields.Field(nameof(SkyLight), x => x.SkyLight, (x, v) => x.SkyLight = v, codec: new LightingCodec<Vector3?>());
                fields.Field(nameof(ToneMapping), x => x.ToneMapping, (x, v) => x.ToneMapping = v);
                fields.Field(nameof(Volume), x => x.Volume, (x, v) => x.Volume = v, codec: new LightingCodec<ForwardVolume?>());
                fields.Field(nameof(Exposure), x => x.Exposure, (x, v) => x.Exposure = v);
                fields.Field(nameof(TemporalShadows), x => x.TemporalShadows, (x, v) => x.TemporalShadows = v);
                fields.Field(nameof(DirectionalShadowCascades), x => x.DirectionalShadowCascades, (x, v) => x.DirectionalShadowCascades = v);
                fields.Field(nameof(ProbeGi), x => x.ProbeGi, (x, v) => x.ProbeGi = v);
                fields.Field(nameof(ProbeRayBudget), x => x.ProbeRayBudget, (x, v) => x.ProbeRayBudget = v);
                fields.Field(nameof(ProbeAgeLimitFrames), x => x.ProbeAgeLimitFrames, (x, v) => x.ProbeAgeLimitFrames = v);
            });

    internal void Validate()
    {
        EnvironmentLighting.Validate(this);
        Volume?.Validate();
        if (Volume is { ScreenSpace: true, Contact: > 0 } && (TemporalShadows || DirectionalShadowCascades == 0))
            throw new InvalidOperationException("Screen contacts require directional cascades without temporal shadows.");
        if (DirectionalShadowCascades is < 0 or > 2)
            throw new ArgumentOutOfRangeException(nameof(DirectionalShadowCascades));
        if (DirectionalShadowCascades != 0 && !DirectLighting)
            throw new InvalidOperationException("Directional shadows require direct lighting.");
        if (!DirectLighting && (DynamicEnvironment || TemporalShadows || ProbeGi || DirectionalLights.Length != 0 ||
            Volume is { Enabled: true } || SkyLight.HasValue || ToneMapping || Exposure != 1))
            throw new InvalidOperationException("Lighting and output stages require direct lighting.");
        // Even a probe affected by every supported light must be able to advance.
        const int minimum = VulkanDdaSnapshotLighting.Directions * (1 + RenderPointLight.MaximumActiveLights);
        ArgumentOutOfRangeException.ThrowIfLessThan(ProbeRayBudget, minimum);
        ArgumentOutOfRangeException.ThrowIfNegative(ProbeAgeLimitFrames);
    }
}

/// <summary>Immutable local Player pipeline, compiled once before service activation.</summary>
public sealed class AetherRenderPipeline
{
    internal AetherRenderPipeline(AetherRenderPipelineOptions options)
    {
        options.Validate();
        FrustumCulling = options.FrustumCulling;
        if (!options.DirectLighting) return;
        Lighting = DdaSnapshotLightingOptions.PlayerDefaults with
        {
            View = options.ProbeGi ? DdaLightingView.Combined : DdaLightingView.Direct,
            DirectOnly = !options.ProbeGi,
            SplitGrid = !options.ProbeGi,
            AdaptiveDomain = !options.ProbeGi,
            IncrementalCells = !options.ProbeGi,
            SkipShortGroups = !options.ProbeGi,
            Environment = EnvironmentLighting.Create(options),
            DynamicEnvironment = options.DynamicEnvironment,
            TemporalShadows = options.TemporalShadows,
            DirectionalShadowCascades = options.DirectionalShadowCascades,
            ProbeRayBudget = options.ProbeRayBudget,
            ProbeAgeLimitFrames = options.ProbeAgeLimitFrames
        };
    }

    internal DdaSnapshotLightingOptions? Lighting { get; }
    /// <summary>Whether the Player culls offscreen draws during extraction.</summary>
    public bool FrustumCulling { get; }
    /// <summary>Whether Forward uses scene lights.</summary>
    public bool DirectLighting => Lighting != null;
    /// <summary>Whether snapshots can override the startup sky and distant lights.</summary>
    public bool DynamicEnvironment => Lighting?.DynamicEnvironment == true;
    /// <summary>Number of distant sources in the compiled profile.</summary>
    public int DirectionalLightCount => Lighting?.Environment?.Sources.Length ?? 0;
    /// <summary>Whether soft shadows can reuse history.</summary>
    public bool TemporalShadows => Lighting?.TemporalShadows == true;
    /// <summary>Requested orthographic shadow map count, zero for ray visibility.</summary>
    public int DirectionalShadowCascades => Lighting?.DirectionalShadowCascades ?? 0;
    /// <summary>Whether probe placement and updates are enabled.</summary>
    public bool ProbeGi => Lighting is { DirectOnly: false };
}
