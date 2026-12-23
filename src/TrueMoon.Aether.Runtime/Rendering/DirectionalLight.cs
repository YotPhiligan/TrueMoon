using System.Collections.Immutable;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using TrueMoon.Configuration;

namespace TrueMoon.Aether.Runtime.Rendering;

/// <summary>A distant source in the Y-up world of the local mesh renderer.</summary>
/// <param name="TowardLight">World direction from the receiver to the source. Normalized before upload.</param>
/// <param name="LinearRgb">Linear RGB contribution on a white surface facing the source.</param>
/// <param name="AngularRadius">Half-angle in radians, zero for a hard shadow.</param>
public readonly record struct DirectionalLight(Vector3 TowardLight, Vector3 LinearRgb, float AngularRadius = 0);

/// <summary>Optional singleton ECS component. Supply a complete linear sky and up to four world-space lights per tick.</summary>
/// <remarks>Empty slots are off. Removing this component restores the startup environment.</remarks>
public readonly record struct SceneEnvironment(Vector3 SkyLight, DirectionalLight? First = null,
    DirectionalLight? Second = null, DirectionalLight? Third = null, DirectionalLight? Fourth = null)
{
    /// <summary>Optional screen layer for orthographic Forward views with scene environment capture.</summary>
    public ScreenPrecipitation? Precipitation { get; init; }

    internal void Validate()
    {
        Precipitation?.Validate();
        EnvironmentLighting.ValidateSky(SkyLight);
        if (First is { } a) EnvironmentLighting.ValidateLight(a);
        if (Second is { } b) EnvironmentLighting.ValidateLight(b);
        if (Third is { } c) EnvironmentLighting.ValidateLight(c);
        if (Fourth is { } d) EnvironmentLighting.ValidateLight(d);
    }

    internal EnvironmentLighting Resolve(EnvironmentLighting? profile, ImmutableArray<DirectionalLight> prepared = default)
        => new(prepared.IsDefault ? ResolveDirections() : prepared, SkyLight,
            profile?.Exposure ?? 1, profile?.ToneMapping ?? false, false) { Volume = profile?.Volume };

    internal ImmutableArray<DirectionalLight> ResolveDirections()
    {
        Span<DirectionalLight> lights = stackalloc DirectionalLight[4];
        var count = 0;
        if (First is { } a) lights[count++] = a;
        if (Second is { } b) lights[count++] = b;
        if (Third is { } c) lights[count++] = c;
        if (Fourth is { } d) lights[count++] = d;
        for (var i = 0; i < count; i++)
            lights[i] = lights[i] with { TowardLight = Vector3.Normalize(lights[i].TowardLight) };
        return ImmutableArray.Create(lights[..count]);
    }
}

internal sealed record EnvironmentLighting(ImmutableArray<DirectionalLight> Sources, Vector3 Sky,
    float Exposure, bool ToneMapping, bool RetainBase)
{
    internal ForwardVolume? Volume { get; init; }

    internal static void Validate(AetherRenderPipelineOptions options)
    {
        ArgumentNullException.ThrowIfNull(options.DirectionalLights);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.DirectionalLights.Length, 4);
        foreach (var source in options.DirectionalLights) ValidateLight(source);
        if (options.SkyLight is { } sky) ValidateSky(sky);
        if (!(options.Exposure is > 0 and <= 256))
            throw new ArgumentOutOfRangeException(nameof(options.Exposure));
    }

    internal static void ValidateLight(DirectionalLight source)
    {
        var length = source.TowardLight.LengthSquared();
        if (!float.IsFinite(length) || length < 1e-12f || !ValidColor(source.LinearRgb)
            || !(source.AngularRadius is >= 0 and <= .25f))
            throw new ArgumentOutOfRangeException(nameof(source));
    }

    internal static void ValidateSky(Vector3 sky)
    {
        if (!ValidColor(sky)) throw new ArgumentOutOfRangeException(nameof(sky));
    }

    private static bool ValidColor(Vector3 value) =>
        value.X is >= 0 and <= 65504 && value.Y is >= 0 and <= 65504 && value.Z is >= 0 and <= 65504;

    internal static EnvironmentLighting? Create(AetherRenderPipelineOptions options)
    {
        if (options.SkyLight == null && options.DirectionalLights.Length == 0 &&
            !options.ToneMapping && options.Exposure == 1 && options.Volume is not { Enabled: true }) return null;
        return new(options.DirectionalLights.Select(s => s with
            { TowardLight = Vector3.Normalize(s.TowardLight) }).ToImmutableArray(),
            options.SkyLight ?? Vector3.Zero, options.Exposure, options.ToneMapping,
            options.SkyLight == null && options.DirectionalLights.Length == 0)
            { Volume = options.Volume is { Enabled: true } ? options.Volume : null };
    }
}

internal sealed class LightingCodec<T> : IConfigurationValueCodec<T>
{
    private static readonly JsonSerializerOptions Options = new()
    {
        IncludeFields = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        PropertyNameCaseInsensitive = true,
        AllowDuplicateProperties = false
    };

    public T Read(JsonElement value) => value.ValueKind == JsonValueKind.String
        ? JsonSerializer.Deserialize<T>(value.GetString()!, Options)!
        : value.Deserialize<T>(Options)!;
    public JsonElement Write(T value) => JsonSerializer.SerializeToElement(value, Options);
}
