using TrueMoon.Aether.Rendering;

namespace TrueMoon.Aether.Ecs.Rendering;

/// <summary>Optional local Forward sky response. Does not change shadow casting or direct lights.</summary>
/// <param name="Minimum">Minimum fraction of unoccluded sky irradiance for the surface normal, from zero to one.</param>
public readonly record struct MeshSkyVisibility(float Minimum)
{
    /// <summary>Optional hint for flat +Y faces in this draw. A nonzero minimum takes precedence.</summary>
    public VoxelSkyProbe Probe { get; init; }
}
