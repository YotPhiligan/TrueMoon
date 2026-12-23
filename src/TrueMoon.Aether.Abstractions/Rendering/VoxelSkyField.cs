using System.Numerics;

namespace TrueMoon.Aether.Rendering;

/// <summary>Occupancy for sky queries. Partial includes thin faces, foliage and moving caster envelopes.</summary>
public enum SkyOccupancy : byte
{
    /// <summary>No resident data.</summary>
    Missing,
    /// <summary>Empty volume.</summary>
    Air,
    /// <summary>Possibly occupied. Requires geometric refinement.</summary>
    Partial,
    /// <summary>Completely opaque unit cube.</summary>
    Solid,
    /// <summary>Foliage envelope. Only a density-aware query can resolve this volume.</summary>
    Foliage
}

/// <summary>Directional sky result for the entire horizontal unit square. Zero delegates to geometry.</summary>
public readonly record struct VoxelSkyProbe
{
    /// <summary>Open directions in Forward order (+Y, +X, -X, +Z, -Z). Side directions rise 3 for 4 across.</summary>
    public byte Open { get; internal init; }
    /// <summary>An opaque roof covers the entire square.</summary>
    public bool Roof { get; internal init; }
    /// <summary>Mask of directions with fractional transmittance in the four corners.</summary>
    public byte Filtered { get; internal init; }
    private readonly ushort _nw, _ne, _sw, _se;
    /// <summary>Five three-bit transmission samples per corner, in NW, NE, SW, SE order.</summary>
    public Vector4 PackedTransmission
    {
        get => new(_nw, _ne, _sw, _se);
        internal init => (_nw, _ne, _sw, _se) = ((ushort)value.X, (ushort)value.Y, (ushort)value.Z, (ushort)value.W);
    }

    /// <summary>Get NW, NE, SW and SE transmittance. Only defined for a filtered direction.</summary>
    public Vector4 Transmission(int direction)
    {
        if ((uint)direction >= 5 || (Filtered & (1 << direction)) == 0)
            throw new ArgumentOutOfRangeException(nameof(direction));
        float Decode(float bits) => (((int)bits >> (direction * 3)) & 7) / 7f;
        var p = PackedTransmission;
        return new(Decode(p.X), Decode(p.Y), Decode(p.Z), Decode(p.W));
    }
}

/// <summary>
/// Read-only Y-up sky volume in local integer coordinates. The upper boundary must be above all casters.
/// Cells are X-fastest, then Z, then Y. Horizontal boundaries represent unknown neighbours.
/// </summary>
public sealed class VoxelSkyField
{
    private readonly int _width, _height, _depth;
    private readonly SkyOccupancy[] _cells;
    private readonly float[]? _extinction;

    /// <summary>Copy extinction per unit length. Multiple overlapping volumes contribute additively.</summary>
    public VoxelSkyField(int width, int height, int depth, ReadOnlySpan<SkyOccupancy> cells,
        ReadOnlySpan<float> extinction) : this(width, height, depth, cells)
    {
        if (extinction.Length != cells.Length) throw new ArgumentException("Invalid volume size.", nameof(extinction));
        for (int i = 0; i < extinction.Length; i++)
        {
            float k = extinction[i];
            if (!float.IsFinite(k) || k < 0 || (k > 0 && cells[i] != SkyOccupancy.Foliage))
                throw new ArgumentException("Expected nonnegative extinction in foliage cells only.", nameof(extinction));
        }
        _extinction = extinction.ToArray();
    }

    /// <summary>Copy a bounded resident window. Unloaded columns must contain Missing.</summary>
    public VoxelSkyField(int width, int height, int depth, ReadOnlySpan<SkyOccupancy> cells)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(depth);
        if (checked(width * height * depth) != cells.Length) throw new ArgumentException("Invalid volume size.", nameof(cells));
        (_width, _height, _depth) = (width, height, depth);
        _cells = cells.ToArray();
    }

    /// <summary>Classify rays from the bottom face of the given cell. Any uncertainty retains the exact path.</summary>
    public VoxelSkyProbe Sample(int x, int y, int z)
    {
        if ((uint)x >= _width || (uint)y >= _height || (uint)z >= _depth) return default;
        int candidates = 31, leaves = 0;
        bool roof = false;
        for (int layer = y; layer < _height && (candidates != 0 || !roof); layer++)
        {
            var center = At(x, layer, z);
            if (center == SkyOccupancy.Solid) roof = true;
            Visit(center, 1);
            // Sweep a full unit square through the layer. The interval of horizontal
            // displacements is [4*h/3, 4*(h+1)/3], not a single centre ray.
            int first = (layer - y) * 4 / 3;
            int last = ((layer - y + 1) * 4 + 2) / 3;
            for (int d = first; d <= last && candidates > 1; d++)
            {
                if ((candidates & 2) != 0) Visit(At(x + d, layer, z), 2);
                if ((candidates & 4) != 0) Visit(At(x - d, layer, z), 4);
                if ((candidates & 8) != 0) Visit(At(x, layer, z + d), 8);
                if ((candidates & 16) != 0) Visit(At(x, layer, z - d), 16);
            }
        }
        var result = new VoxelSkyProbe { Open = (byte)(candidates & ~leaves), Roof = roof };
        if (_extinction == null || (leaves & candidates) == 0) return result;
        Vector4 packed = default;
        int filtered = 0;
        for (int i = 0; i < 5; i++)
        {
            if ((leaves & candidates & (1 << i)) == 0) continue;
            var t = Integrate(x, y, z, i);
            // An empty envelope or a grazing path below quantization precision
            // cannot prove that the animated silhouette is absent.
            if (t == new Vector4(7)) continue;
            packed += t * (1 << (i * 3));
            filtered |= 1 << i;
        }
        return result with { Filtered = (byte)filtered, PackedTransmission = packed };

        void Visit(SkyOccupancy value, int bit)
        {
            if (value == SkyOccupancy.Foliage) leaves |= bit;
            else if (value != SkyOccupancy.Air) candidates &= ~bit;
        }
    }

    private Vector4 Integrate(int x, int y, int z, int direction)
    {
        // Midpoint integration of the cell-centred extinction field. A slanted
        // ray travels 5/3 world units per layer, versus one straight up.
        int dx = direction == 1 ? 1 : direction == 2 ? -1 : 0;
        int dz = direction == 3 ? 1 : direction == 4 ? -1 : 0;
        float ds = direction == 0 ? 1f : 5f / 3;
        Vector4 sum = default;
        for (int layer = y; layer < _height; layer++)
        {
            float d = (layer - y + .5f) * (4f / 3);
            float u = x + dx * d - .5f, v = z + dz * d - .5f;
            int a = (int)MathF.Floor(u), b = (int)MathF.Floor(v);
            float fx = u - a, fz = v - b;
            for (int j = 0; j < 4; j++)
            {
                int col = a + (j & 1), row = b + (j >> 1);
                sum[j] += float.Lerp(float.Lerp(K(col, row), K(col + 1, row), fx),
                    float.Lerp(K(col, row + 1), K(col + 1, row + 1), fx), fz);
            }
            float K(int col, int row) => (uint)col < _width && (uint)row < _depth
                ? _extinction![(layer * _depth + row) * _width + col] : 0;
        }
        for (int j = 0; j < 4; j++) sum[j] = MathF.Round(7 * MathF.Exp(-ds * sum[j]));
        return sum;
    }

    private SkyOccupancy At(int x, int y, int z) =>
        (uint)x < _width && (uint)z < _depth ? _cells[(y * _depth + z) * _width + x] : SkyOccupancy.Missing;
}
