using System.Numerics;
using TrueMoon.Aether.Runtime.Rendering;
using TrueMoon.Configuration;

namespace TrueMoon.Aether.Runtime;

/// <summary>Composes the local mesh pipeline without creating a surface or a graphics device.</summary>
public static class RenderPipelineConfigurationExtensions
{
    /// <summary>Registers one explicit pipeline. An explicit pipeline supersedes the legacy Player GI switch.</summary>
    /// <param name="context">Player App.</param><param name="configure">Startup stages and quality.</param>
    /// <returns>The same App context.</returns>
    public static IAppConfigurationContext UseAetherRenderPipeline(this IAppConfigurationContext context,
        Action<AetherRenderPipelineOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(configure);
        var options = new AetherRenderPipelineOptions();
        configure(options);
        return Register(context, options);
    }

    /// <summary>Binds Aether:Rendering before registering the local Player pipeline.</summary>
    /// <param name="context">Player App.</param><param name="configure">Optional explicit overrides after binding.</param>
    /// <returns>The same App context.</returns>
    public static IAppConfigurationContext UseConfiguredAetherRenderPipeline(this IAppConfigurationContext context,
        Action<AetherRenderPipelineOptions>? configure = null)
        => ConfigurationModuleBinding.Configure(context, AetherRenderPipelineOptions.Schema,
            (app, options) => Register(app, options), configure);

    private static IAppConfigurationContext Register(IAppConfigurationContext context, AetherRenderPipelineOptions options)
    {
        var pipeline = new AetherRenderPipeline(options);
        return context.Services(services =>
        {
            if (services.Exist<AetherRenderPipeline>())
                throw new InvalidOperationException("An Aether render pipeline is already registered.");
            services.Instance(pipeline);
        });
    }

    /// <summary>Skip offscreen draws while retaining shadow casters.</summary>
    public static AetherRenderPipelineOptions UseFrustumCulling(this AetherRenderPipelineOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.FrustumCulling = true;
        return options;
    }

    /// <summary>Disable all lighting passes, retaining the configured quality values.</summary>
    /// <param name="options">Pipeline to configure.</param><returns>The same pipeline options.</returns>
    public static AetherRenderPipelineOptions UseUnlit(this AetherRenderPipelineOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.DirectLighting = options.DynamicEnvironment = options.TemporalShadows = options.ProbeGi = false;
        options.DirectionalLights = [];
        options.DirectionalShadowCascades = 0;
        options.SkyLight = null;
        options.Volume = null;
        options.ToneMapping = false;
        options.Exposure = 1;
        return options;
    }

    /// <summary>Enable contact occlusion and local atmospheric scattering in Forward.</summary>
    /// <param name="options">Pipeline to configure.</param>
    /// <param name="volume">Local effect parameters.</param>
    /// <returns>The same pipeline options.</returns>
    public static AetherRenderPipelineOptions UseForwardVolume(this AetherRenderPipelineOptions options, ForwardVolume volume)
    {
        ArgumentNullException.ThrowIfNull(options);
        volume.Validate();
        options.Volume = volume;
        return options.UseDirectLighting();
    }

    /// <summary>Enable Forward point lighting with DDA visibility.</summary>
    /// <param name="options">Pipeline to configure.</param><returns>The same pipeline options.</returns>
    public static AetherRenderPipelineOptions UseDirectLighting(this AetherRenderPipelineOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.DirectLighting = true;
        return options;
    }

    /// <summary>Use one or two depth maps for the first directional light. Zero restores ray visibility.</summary>
    public static AetherRenderPipelineOptions UseDirectionalShadowMaps(this AetherRenderPipelineOptions options, int cascades = 1)
    {
        if (cascades is < 0 or > 2) throw new ArgumentOutOfRangeException(nameof(cascades));
        options.UseDirectLighting();
        options.DirectionalShadowCascades = cascades;
        return options;
    }

    /// <summary>Allow a scene's current sky and distant sources to replace startup lighting.</summary>
    public static AetherRenderPipelineOptions UseDynamicEnvironment(this AetherRenderPipelineOptions options)
    {
        options.UseDirectLighting();
        options.DynamicEnvironment = true;
        return options;
    }

    /// <summary>Append a distant light, enabling direct lighting.</summary>
    public static AetherRenderPipelineOptions AddDirectionalLight(this AetherRenderPipelineOptions options,
        Vector3 towardLight, Vector3 linearRgb, float angularRadius = 0)
    {
        options.UseDirectLighting();
        options.DirectionalLights = [.. options.DirectionalLights, new(towardLight, linearRgb, angularRadius)];
        return options;
    }

    /// <summary>Set diffuse sky illumination with world-space occlusion.</summary>
    public static AetherRenderPipelineOptions UseSkyLight(this AetherRenderPipelineOptions options, Vector3 linearRgb)
    {
        options.UseDirectLighting();
        options.SkyLight = linearRgb;
        return options;
    }

    /// <summary>Apply exposure followed by a soft shoulder in linear RGB.</summary>
    public static AetherRenderPipelineOptions UseToneMapping(this AetherRenderPipelineOptions options, float? exposure = null)
    {
        options.UseDirectLighting();
        options.ToneMapping = true;
        if (exposure.HasValue) options.Exposure = exposure.Value;
        return options;
    }

    /// <summary>Configure history for soft shadows from scene lamps.</summary>
    /// <param name="options">Pipeline to configure.</param><param name="enabled">Enable history.</param>
    /// <returns>The same pipeline options.</returns>
    public static AetherRenderPipelineOptions UseTemporalShadows(this AetherRenderPipelineOptions options, bool enabled = true)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.TemporalShadows = enabled;
        return options;
    }

    /// <summary>Enable the probe update and sampling stages. Omitted values preserve the bound settings.</summary>
    /// <param name="options">Pipeline to configure.</param><param name="rayBudget">Update rays per frame.</param>
    /// <param name="ageLimitFrames">Target maximum age.</param><returns>The same pipeline options.</returns>
    public static AetherRenderPipelineOptions UseProbeGi(this AetherRenderPipelineOptions options,
        int? rayBudget = null, int? ageLimitFrames = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.ProbeGi = true;
        if (rayBudget.HasValue) options.ProbeRayBudget = rayBudget.Value;
        if (ageLimitFrames.HasValue) options.ProbeAgeLimitFrames = ageLimitFrames.Value;
        return options;
    }
}
