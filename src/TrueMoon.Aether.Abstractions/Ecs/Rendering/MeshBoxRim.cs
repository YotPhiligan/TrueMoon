namespace TrueMoon.Aether.Ecs.Rendering;

/// <summary>Soft environment rim on a transformed unit cube centered at the origin in Forward.</summary>
/// <param name="Strength">Linear contribution from zero (disabled) to one, quantized to eight bits.</param>
public readonly record struct MeshBoxRim(float Strength);
