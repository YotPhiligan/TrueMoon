using System.Numerics;

namespace TrueMoon.Aether.Rendering;

/// <summary>Local vertical offset and linear RGB multiplier of one indexed vertex.</summary>
public readonly record struct VertexAdjustment(float Offset, Vector3 Tint);

/// <summary>Optional unmanaged instance component for small meshes in pixel-lit Forward.
/// Applies per-vertex adjustments or a shared scale to groups of vertices.</summary>
public readonly record struct MeshVertexOverrides
{
    /// <summary>Maximum number of adjustments or groups in this compact component.</summary>
    public const int Capacity = 12;
    private readonly ulong _a, _b, _c, _d, _e, _f;
    /// <summary>Number of adjustments or pivots. Zero selects the standard mesh.</summary>
    public int Count { get; }

    /// <summary>Quantizes Y to signed 1/1024 units and each multiplier to 1/128.</summary>
    public MeshVertexOverrides(ReadOnlySpan<VertexAdjustment> values)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(values.Length, Capacity);
        Count = values.Length;
        Span<ulong> packed = stackalloc ulong[Capacity / 2];
        packed.Clear();
        for (int i = 0; i < Count; i++)
        {
            var v = values[i];
            if (!(MathF.Abs(v.Offset) <= 127f / 1024)) throw new ArgumentOutOfRangeException(nameof(values));
            uint word = Channel(v.Tint.X) | Channel(v.Tint.Y) << 8 | Channel(v.Tint.Z) << 16 |
                unchecked((uint)(int)MathF.Round(v.Offset * 1024)) << 24;
            packed[i / 2] |= (ulong)word << (32 * (i & 1));
        }
        (_a, _b, _c, _d, _e, _f) = (packed[0], packed[1], packed[2], packed[3], packed[4], packed[5]);

        static uint Channel(float x) => x is >= 0 and <= 255f / 128
            ? (uint)MathF.Round(x * 128) : throw new ArgumentOutOfRangeException(nameof(x));
    }

    /// <summary>Vertices per group. Zero selects the original Y/tint override format.</summary>
    public ushort GroupSize { get; }
    /// <summary>Number of trailing vertices scaled within each group.</summary>
    public ushort ScaledTail { get; }
    /// <summary>Scale around each local pivot, in (0,1].</summary>
    public float GroupScale { get; }

    /// <summary>Groups consecutive vertex indices into equal spans. Each span retains its
    /// prefix and scales its tail around a local pivot. X/Z use hundredths, Y uses
    /// five thousandths. Each component must fit signed 10/12/10 bits respectively.</summary>
    public static MeshVertexOverrides ScaleGroups(ReadOnlySpan<Vector3> pivots, int groupSize, int scaledTail, float scale)
        => new(pivots, groupSize, scaledTail, scale);

    private MeshVertexOverrides(ReadOnlySpan<Vector3> pivots, int groupSize, int scaledTail, float scale)
    {
        if (pivots.Length is < 1 or > Capacity) throw new ArgumentOutOfRangeException(nameof(pivots));
        if (groupSize is < 1 or > 32767) throw new ArgumentOutOfRangeException(nameof(groupSize));
        if (scaledTail < 1 || scaledTail > groupSize) throw new ArgumentOutOfRangeException(nameof(scaledTail));
        if (!(scale > 0 && scale <= 1)) throw new ArgumentOutOfRangeException(nameof(scale));
        Count = pivots.Length;
        GroupSize = (ushort)groupSize;
        ScaledTail = (ushort)scaledTail;
        GroupScale = scale;
        Span<ulong> packed = stackalloc ulong[Capacity / 2];
        packed.Clear();
        for (int i = 0; i < Count; ++i)
        {
            var p = pivots[i];
            uint word = Pack(p.X * 100, 512) | Pack(p.Y * 200, 2048) << 10 | Pack(p.Z * 100, 512) << 22;
            packed[i / 2] |= (ulong)word << (32 * (i & 1));
        }
        (_a, _b, _c, _d, _e, _f) = (packed[0], packed[1], packed[2], packed[3], packed[4], packed[5]);

        static uint Pack(float value, int bias)
        {
            float n = MathF.Round(value);
            if (!(n >= -bias && n < bias)) throw new ArgumentOutOfRangeException("pivots");
            return (uint)(n + bias);
        }
    }

    /// <summary>Returns the quantized local pivot for a vertex group.</summary>
    public Vector3 Pivot(int group)
    {
        if (GroupSize == 0) throw new InvalidOperationException("No group pivots.");
        uint p = Packed(group);
        return new(((int)(p & 1023) - 512) * .01f, ((int)((p >> 10) & 4095) - 2048) * .005f,
            ((int)(p >> 22) - 512) * .01f);
    }

    /// <summary>Applies the same positional adjustment as pixel-lit Forward.</summary>
    public Vector3 Adjust(int vertex, Vector3 position)
    {
        if (GroupSize == 0) return position + Vector3.UnitY * Offset(vertex);
        if ((uint)vertex >= Count * GroupSize || vertex % GroupSize < GroupSize - ScaledTail) return position;
        var pivot = Pivot(vertex / GroupSize);
        return position * GroupScale + pivot * (1 - GroupScale);
    }

    /// <summary>Packed RGB/offset or group pivot for upload.</summary>
    public uint Packed(int vertex)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)vertex, (uint)Count);
        ulong pair = (vertex / 2) switch { 0 => _a, 1 => _b, 2 => _c, 3 => _d, 4 => _e, _ => _f };
        return (uint)(pair >> (32 * (vertex & 1)));
    }

    /// <summary>Returns the same offset used for visibility, depth and lighting.</summary>
    public float Offset(int vertex) => GroupSize == 0 && (uint)vertex < (uint)Count ? (unchecked((int)Packed(vertex)) >> 24) / 1024f : 0;
}
