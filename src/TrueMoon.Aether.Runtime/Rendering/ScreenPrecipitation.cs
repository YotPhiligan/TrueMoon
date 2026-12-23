using System.Numerics;

namespace TrueMoon.Aether.Runtime.Rendering;

/// <summary>Experimental orthographic Forward pass. Units are world blocks and fixed simulation ticks.</summary>
/// <param name="Center">Centre of the horizontal square in XZ.</param>
/// <param name="HalfExtent">Outer half-width in blocks.</param>
/// <param name="InnerExtent">Half-width reserved for spatial particles, zero for full coverage.</param>
/// <param name="Bottom">Lowest layer height. The falling volume spans twelve world units.</param>
/// <param name="Snow">Use slow, drifting flakes instead of narrow streaks.</param>
/// <param name="Seed">Stable pattern seed.</param>
public readonly record struct ScreenPrecipitation(Vector2 Center, float HalfExtent, float InnerExtent,
    float Bottom, bool Snow, uint Seed)
{
    /// <summary>Optional precipitation barrier (min X, min Z, max X, max Z), zero disables it.</summary>
    public Vector4 Shelter { get; init; }
    /// <summary>World Y at the top of the barrier.</summary>
    public float Roof { get; init; }

    /// <summary>Horizontal displacement in XZ per unit of fall. Zero means still air.</summary>
    public Vector2 Wind { get; init; }
    /// <summary>Width of streaks or radius of flakes relative to their nominal size.</summary>
    public float Size { get; init; } = 1;

    internal void Validate()
    {
        if (!(Wind.LengthSquared() <= 1) || Size is < .5f or > 2 || !float.IsFinite(Size) ||
            !float.IsFinite(Center.X) || !float.IsFinite(Center.Y) || !float.IsFinite(Bottom) ||
            !(HalfExtent > 0 && float.IsFinite(HalfExtent) && InnerExtent >= 0 && InnerExtent < HalfExtent) ||
            !float.IsFinite(Roof) || (Shelter != default && !(float.IsFinite(Shelter.X) &&
            float.IsFinite(Shelter.Y) && float.IsFinite(Shelter.Z) && float.IsFinite(Shelter.W) &&
            Shelter.X < Shelter.Z && Shelter.Y < Shelter.W)))
            throw new ArgumentOutOfRangeException(nameof(ScreenPrecipitation));
    }
}
