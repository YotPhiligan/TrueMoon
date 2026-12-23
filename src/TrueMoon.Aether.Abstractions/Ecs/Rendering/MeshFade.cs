namespace TrueMoon.Aether.Ecs.Rendering;

/// <summary>Optional local visibility mask. It has no effect on simulation, GI or shadow casting.</summary>
/// <param name="Amount">Fraction of covered pixels discarded, from zero (opaque) to one (hidden).</param>
public readonly record struct MeshFade(float Amount)
{
    /// <summary>Use the active camera's local mask in Forward. Amount remains the fallback without a mask.</summary>
    public bool UseCameraCutaway { get; init; }
}
