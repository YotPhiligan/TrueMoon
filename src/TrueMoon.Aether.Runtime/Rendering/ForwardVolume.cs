using System.Numerics;

namespace TrueMoon.Aether.Runtime.Rendering;

/// <summary>Directional scattering from the first source, using the same occluders as surface shadows.</summary>
/// <param name="Intensity">Artistic gain for single scattering, zero for diffuse air only.</param>
/// <param name="HeightFalloff">Exponential density decay per world unit above the box floor.</param>
/// <param name="ShadowWeight">Strength of light occlusion in the air. Zero is an unobstructed control.</param>
public readonly record struct ForwardShafts(float Intensity, float HeightFalloff, float ShadowWeight);

/// <summary>Optional local Forward effects in one world-space box. Zero weights disable both.</summary>
/// <param name="Center">Box centre in world units.</param>
/// <param name="Extent">Positive half sizes in world units.</param>
/// <param name="Density">Extinction per unit distance. Zero disables atmospheric scattering.</param>
/// <param name="Albedo">Linear single-scattering albedo.</param>
/// <param name="Contact">Weight of short range occlusion on skylight.</param>
/// <param name="Radius">Contact ray reach in world units.</param>
public readonly record struct ForwardVolume(Vector3 Center, Vector3 Extent, float Density,
    Vector3 Albedo, float Contact, float Radius)
{
    /// <summary>Use GTAO with orthographic directional cascades. Other views retain geometric contacts.</summary>
    public bool ScreenSpace { get; init; }

    /// <summary>Opt in to height-dependent scattering. Null preserves uniform legacy scattering.</summary>
    public ForwardShafts? Shafts { get; init; }

    /// <summary>Estimate opacity between a surface and a distant orthographic eye for composing existing haze.</summary>
    public float OpacityToward(Vector3 surface, Vector3 towardEye)
    {
        Validate();
        if (!float.IsFinite(surface.LengthSquared())) throw new ArgumentOutOfRangeException(nameof(surface));
        if (!float.IsFinite(towardEye.LengthSquared()) || towardEye.LengthSquared() < 1e-12f)
            throw new ArgumentOutOfRangeException(nameof(towardEye));
        if (Density == 0) return 0;
        var ray = Vector3.Normalize(towardEye);
        var origin = surface - Center;
        float start = 0, end = float.PositiveInfinity;
        for (int i = 0; i < 3; i++)
        {
            if (MathF.Abs(ray[i]) < 1e-7f)
            {
                if (MathF.Abs(origin[i]) >= Extent[i]) return 0;
                continue;
            }
            float a = (-Extent[i] - origin[i]) / ray[i], b = (Extent[i] - origin[i]) / ray[i];
            start = MathF.Max(start, MathF.Min(a, b));
            end = MathF.Min(end, MathF.Max(a, b));
            if (end <= start) return 0;
        }

        // Match forward-volume.glsl, including the smooth outer 28% of the box.
        int steps = Shafts.HasValue ? 24 : 12;
        float ds = (end - start) / steps, sum = 0;
        for (int i = 0; i < steps; i++)
        {
            var p = origin + ray * (start + (i + .5f) * ds);
            var q = Vector3.Abs(p) / Extent;
            float t = Math.Clamp((1 - MathF.Max(q.X, MathF.Max(q.Y, q.Z))) / .28f, 0, 1);
            float weight = t * t * (3 - 2 * t);
            if (Shafts is { } shafts) weight *= MathF.Exp(-shafts.HeightFalloff * MathF.Max(0, p.Y + Extent.Y));
            sum += weight;
        }
        return 1 - MathF.Exp(-Density * ds * sum);
    }

    internal bool Enabled => Density > 0 || Contact > 0;

    internal void Validate()
    {
        if (!float.IsFinite(Center.LengthSquared()) || !float.IsFinite(Extent.LengthSquared()) ||
            Extent.X <= 0 || Extent.Y <= 0 || Extent.Z <= 0 ||
            !(Density is >= 0 and <= 1 && Contact is >= 0 and <= 1 && Radius is >= 0 and <= 4) ||
            Contact > 0 && Radius < .01f ||
            Shafts is { } s && !(s.Intensity is >= 0 and <= 4 && s.HeightFalloff is >= 0 and <= 8 &&
                s.ShadowWeight is >= 0 and <= 1) ||
            !(Albedo.X is >= 0 and <= 1 && Albedo.Y is >= 0 and <= 1 && Albedo.Z is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(ForwardVolume));
    }
}
