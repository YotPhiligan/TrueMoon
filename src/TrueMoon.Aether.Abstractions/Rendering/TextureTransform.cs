using System.Numerics;

namespace TrueMoon.Aether.Rendering;

/// <summary>Rotate UV0 around the center of the unit tile, then translate in tile units. Default is identity.</summary>
public readonly record struct TextureTransform(int QuarterTurns, Vector2 Offset)
{
    internal void Validate() =>
        ContentValidation.Require(QuarterTurns is >= 0 and <= 3 && float.IsFinite(Offset.X) && float.IsFinite(Offset.Y),
            RenderContentError.InvalidComponent, "UV rotation must be 0..3 quarter turns and translation must be finite.");
}
