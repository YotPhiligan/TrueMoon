using System.Numerics;
using TrueMoon.Aether.Rendering;
using static TrueMoon.Aether.Runtime.Gpu.Vulkan.VulkanDdaGrid;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

// Each receiver cell contains a conservative mask of neighboring probe indices.
internal sealed class VulkanDdaProbeNeighborhood
{
    private const int HeaderWords = 8;
    private const int MaximumCells = 256 * 1024;
    private const int MinimumIndexedProbeCount = 64;
    private const int CandidateFractionDenominator = 8;
    private readonly Cell _minimum;
    private readonly Cell _size;
    private readonly float _inverseCellSize;
    private readonly uint[] _words;
    private readonly int _wordsPerCell;
    private readonly ushort[] _candidateCounts;
    private readonly int _probeCount;

    internal VulkanDdaProbeNeighborhood(ReadOnlySpan<Vector3> positions, float radius)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(positions.Length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(positions.Length, VulkanDdaProbes.MaximumProbes);
        if (!(radius is > 0 and <= 256)) throw new ArgumentOutOfRangeException(nameof(radius));
        var lower = new Vector3(float.PositiveInfinity);
        var upper = new Vector3(float.NegativeInfinity);
        foreach (var position in positions)
        {
            if (!Vector3.LessThanOrEqualAll(Vector3.Abs(position), new(1_000_000)))
                throw new ArgumentOutOfRangeException(nameof(positions));
            lower = Vector3.Min(lower, position);
            upper = Vector3.Max(upper, position);
        }

        var extent = new Vector3(radius);
        // Power-of-two cells keep CPU/GPU cell coordinates in agreement and bound sparse extents.
        var inverseSize = 1f;
        Cell minimum, size;
        while (true)
        {
            minimum = Locate(lower - extent, inverseSize);
            size = Locate(upper + extent, inverseSize) - minimum + 1;
            if (1 / inverseSize >= radius * .5f && (long)size.X * size.Y * size.Z <= MaximumCells) break;
            inverseSize *= .5f;
        }
        _minimum = minimum;
        _size = size;
        _inverseCellSize = inverseSize;
        _probeCount = positions.Length;
        var count = size.X * size.Y * size.Z;
        _wordsPerCell = (positions.Length + 31) / 32;
        _words = new uint[HeaderWords + count * _wordsPerCell];
        _candidateCounts = new ushort[count];
        WriteVector(_words, 0, new(minimum.X, minimum.Y, minimum.Z));
        _words[3] = (uint)size.X; _words[4] = (uint)size.Y; _words[5] = (uint)size.Z;
        _words[6] = BitConverter.SingleToUInt32Bits(inverseSize);
        _words[7] = (uint)_wordsPerCell;
        for (var index = 0; index < positions.Length; index++)
        {
            var first = Locate(positions[index] - extent, inverseSize) - minimum;
            var last = Locate(positions[index] + extent, inverseSize) - minimum;
            var word = index / 32;
            var bit = 1u << (index % 32);
            for (var z = first.Z; z <= last.Z; z++)
                for (var y = first.Y; y <= last.Y; y++)
                    for (var x = first.X; x <= last.X; x++)
                        _words[HeaderWords + Flatten(new(x, y, z)) * _wordsPerCell + word] |= bit;
        }

        for (var cell = 0; cell < count; cell++)
        {
            var offset = HeaderWords + cell * _wordsPerCell;
            var candidates = 0;
            for (var word = 0; word < _wordsPerCell; word++)
                candidates += BitOperations.PopCount(_words[offset + word]);
            _candidateCounts[cell] = (ushort)candidates;
            MaxCandidates = Math.Max(MaxCandidates, candidates);
        }
    }

    internal ReadOnlySpan<uint> Words => _words;
    internal int MaxCandidates { get; }

    // Test the whole draw, so its fragments share one lookup path even on cell boundaries.
    internal bool PrefersCells(RenderBounds bounds)
    {
        if (_probeCount < MinimumIndexedProbeCount) return false;
        var maximum = _minimum + _size - 1;
        var first = Locate(bounds.Minimum, _inverseCellSize);
        var last = Locate(bounds.Maximum, _inverseCellSize);
        var candidateLimit = _probeCount / CandidateFractionDenominator;
        for (var z = Math.Max(first.Z, _minimum.Z); z <= Math.Min(last.Z, maximum.Z); z++)
            for (var y = Math.Max(first.Y, _minimum.Y); y <= Math.Min(last.Y, maximum.Y); y++)
                for (var x = Math.Max(first.X, _minimum.X); x <= Math.Min(last.X, maximum.X); x++)
                    if (_candidateCounts[Flatten(new Cell(x, y, z) - _minimum)] > candidateLimit)
                        return false;
        return true;
    }

    internal int GetCandidates(Vector3 position, Span<int> indices)
    {
        var cell = Locate(position, _inverseCellSize) - _minimum;
        if ((uint)cell.X >= (uint)_size.X || (uint)cell.Y >= (uint)_size.Y || (uint)cell.Z >= (uint)_size.Z) return 0;
        var offset = HeaderWords + Flatten(cell) * _wordsPerCell;
        var written = 0;
        for (var word = 0; word < _wordsPerCell; word++)
        {
            var bits = _words[offset + word];
            while (bits != 0)
            {
                indices[written++] = word * 32 + BitOperations.TrailingZeroCount(bits);
                bits &= bits - 1;
            }
        }
        return written;
    }

    private int Flatten(Cell cell) => (cell.Z * _size.Y + cell.Y) * _size.X + cell.X;

    private static Cell Locate(Vector3 position, float inverseSize) => new(
        (int)MathF.Floor(position.X * inverseSize), (int)MathF.Floor(position.Y * inverseSize), (int)MathF.Floor(position.Z * inverseSize));

    private readonly record struct Cell(int X, int Y, int Z)
    {
        public static Cell operator -(Cell left, Cell right) => new(left.X - right.X, left.Y - right.Y, left.Z - right.Z);
        public static Cell operator +(Cell left, Cell right) => new(left.X + right.X, left.Y + right.Y, left.Z + right.Z);
        public static Cell operator -(Cell left, int amount) => new(left.X - amount, left.Y - amount, left.Z - amount);
        public static Cell operator +(Cell cell, int amount) => new(cell.X + amount, cell.Y + amount, cell.Z + amount);
    }
}
