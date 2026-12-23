using System.Numerics;
using TrueMoon.Aether.Rendering;

namespace TrueMoon.Aether.Ecs.Rendering;

/// <summary>Local Forward cutaway around a world-space vertical capsule. Attach to the active camera.</summary>
/// <param name="Center">World-space midpoint.</param>
/// <param name="HalfLength">Half of the vertical segment between cap centers. Zero gives a sphere.</param>
/// <param name="Radius">Fully clear radius in world units.</param>
/// <param name="Feather">Extra width of the soft edge, in world units.</param>
public readonly record struct CameraCutaway(Vector3 Center, float HalfLength, float Radius, float Feather)
{
    /// <summary>Shape the feather with coherent world-space coverage instead of a screen pattern.</summary>
    public bool SpatialFeather { get; init; }

    /// <summary>Rejects invalid geometry before publishing a frame.</summary>
    public void Validate() =>
        ContentValidation.Require(float.IsFinite(Center.X) && float.IsFinite(Center.Y) && float.IsFinite(Center.Z)
            && HalfLength >= 0 && Radius > 0 && Feather > 0 && float.IsFinite(HalfLength + Radius + Feather)
            && Radius + Feather > Radius, RenderContentError.InvalidComponent, "Invalid camera cutaway.");
}
