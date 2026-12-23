using System.Numerics;

namespace TrueMoon.Aether.Rendering;

/// <summary>World-projected layers for a local unit XZ tile. Default selects ordinary UV mapping.</summary>
public readonly record struct TerrainProjection
{
    // Five four-bit indices per number are exact even after conversion to binary32.
    private readonly uint _first, _second;
    /// <summary>World texture periods per unit, zero for conventional meshes.</summary>
    public float Frequency { get; }
    /// <summary>Layer for cliffs and the underside.</summary>
    public int Substrate => (int)(_second >> 16);
    /// <summary>Row-major neighbourhood from (-1,-1) to (1,1), centre at index four.</summary>
    public int this[int index] => index is >= 0 and < 9
        ? (int)(((index < 5 ? _first : _second) >> (4 * (index % 5))) & 15)
        : throw new ArgumentOutOfRangeException(nameof(index));

    /// <summary>Layers address a three by three palette with a one-texel periodic gutter per tile.</summary>
    public TerrainProjection(ReadOnlySpan<byte> layers, int substrate, float frequency = 1)
    {
        if (layers.Length != 9) throw new ArgumentException("Expected nine layers.", nameof(layers));
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)substrate, 8u);
        if (!(frequency > 0 && frequency <= 256)) throw new ArgumentOutOfRangeException(nameof(frequency));
        Frequency = frequency;
        _first = 0;
        _second = (uint)substrate << 16;
        for (int i = 0; i < layers.Length; i++)
        {
            if (layers[i] > 8) throw new ArgumentOutOfRangeException(nameof(layers));
            if (i < 5) _first |= (uint)layers[i] << (4 * i);
            else _second |= (uint)layers[i] << (4 * (i - 5));
        }
    }

    internal Vector3 Payload => new(_first, _second, -Frequency);

    internal static void Validate(RenderContentManifest content, RenderAssetKey key)
    {
        if (content.Resolve(key).Definition is not OpaqueLitMaterialDefinition
            { BaseColorTexture: { } color, NormalTexture: { } normal, Surface.Texture: { } mask,
                Sampler: RenderTextureSampler.LinearClamp or RenderTextureSampler.LinearRepeat })
            throw new ArgumentException("Terrain requires linear filtering and three lit maps.");
        var map = (RgbaTextureDefinition)content.Resolve(color).Definition;
        ContentValidation.Require(map.Width == map.Height && map.Width >= 9 && map.Width % 3 == 0 &&
            Matches(normal) && Matches(mask), RenderContentError.InvalidComponent, "Terrain palettes must have matching square 3x3 layouts.");

        bool Matches(RenderAssetKey id) => content.Resolve(id).Definition is RgbaTextureDefinition other &&
            other.Width == map.Width && other.Height == map.Height;
    }
}
