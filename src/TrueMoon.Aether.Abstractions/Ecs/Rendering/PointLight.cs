using System.Numerics;

namespace TrueMoon.Aether.Ecs.Rendering;

/// <summary>Omnidirectional light at the entity's world position, with linear RGB color and inverse-square falloff.</summary>
public readonly record struct PointLight(Vector3 ColorLinear, float Intensity, bool Enabled = true)
{
    /// <summary>Upper intensity bound of the experimental software-lighting profile.</summary>
    public const float MaximumIntensity = 65_536;
    /// <summary>Upper disk radius in world units for the experimental direct shadow profile.</summary>
    public const float MaximumShadowRadius = 4;

    /// <summary>Radius of the disk used for direct visibility. Zero selects a single ray to the center.</summary>
    public float ShadowRadius { get; init; }

    /// <summary>Maximum direct-light distance in world units, including at a GI bounce surface. Zero selects unbounded falloff.</summary>
    public float InfluenceRadius { get; init; }

    /// <summary>Validates authored or game-supplied values before extraction.</summary>
    public void Validate()
    {
        if (!(Intensity is >= 0 and <= MaximumIntensity &&
            ColorLinear.X is >= 0 and <= 1 && ColorLinear.Y is >= 0 and <= 1 && ColorLinear.Z is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(PointLight), "Point light requires finite linear RGB in [0,1] and intensity in [0,65536].");
        if (!(ShadowRadius is >= 0 and <= MaximumShadowRadius))
            throw new ArgumentOutOfRangeException(nameof(ShadowRadius), "Shadow radius must be finite and in [0,4] world units.");
        var influenceSquared = InfluenceRadius * InfluenceRadius;
        if (InfluenceRadius != 0 && (!(InfluenceRadius > 0) || !(influenceSquared > 0) || !float.IsFinite(influenceSquared)))
            throw new ArgumentOutOfRangeException(nameof(InfluenceRadius), "Influence radius must be zero or positive with a finite, nonzero square.");
    }
}
