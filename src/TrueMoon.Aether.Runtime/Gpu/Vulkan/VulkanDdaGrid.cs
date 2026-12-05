using System.Numerics;
using TrueMoon.Aether.Rendering;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal readonly record struct DdaTriangle(Vector3 A, Vector3 B, Vector3 C, int Material);
internal readonly record struct DdaTriangleUpdate(int Index, DdaTriangle Triangle);
internal readonly record struct DdaRay(Ray3 Segment, double MinimumDistance);
internal readonly record struct DdaHit(float Distance, Vector3 Normal, int Material, int TriangleIndex);

// Bounded unit-cell grid. The CSR lists contain original triangle indices.
internal sealed class VulkanDdaGrid
{
    private const int HeaderWords = 12;
    private const int TriangleWords = 10;
    private const int RayWords = 8;
    private const int HitWords = 6;
    private const int MaximumCells = 256 * 1024;
    private const int MaximumReferences = 2 * 1024 * 1024;
    private const int MaximumTriangles = 64 * 1024;
    private const int CoordinateLimit = 1_000_000;
    internal const int MaximumRays = 4096;

    private readonly DdaTriangle[] _triangles;
    private readonly int[] _offsets;
    private int[] _references;
    private readonly Vector3 _minimum;
    private readonly (int X, int Y, int Z) _size;
    internal RenderBounds? GeometryBounds { get; private set; }
    internal int CellCount => _offsets.Length - 1;
    internal int MaterialAt(int triangleIndex) => _triangles[triangleIndex].Material;

    internal VulkanDdaGrid(ReadOnlySpan<DdaTriangle> triangles, bool reserveMotionCells = false, VulkanDdaGrid? previous = null)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(triangles.Length, MaximumTriangles);
        _triangles = triangles.ToArray();
        var minimum = triangles.IsEmpty ? Vector3.Zero : new Vector3(float.PositiveInfinity);
        var maximum = triangles.IsEmpty ? Vector3.One : new Vector3(float.NegativeInfinity);
        foreach (var triangle in triangles)
        {
            ValidatePoint(triangle.A);
            ValidatePoint(triangle.B);
            ValidatePoint(triangle.C);
            var (lower, upper) = Bounds(triangle);
            minimum = Vector3.Min(minimum, lower);
            maximum = Vector3.Max(maximum, upper);
        }

        if (!triangles.IsEmpty) GeometryBounds = new(minimum, maximum);
        var tightOrigin = CellOrigin(minimum);
        var tightSize = GridSize(maximum, tightOrigin);
        _minimum = tightOrigin;
        _size = tightSize;
        if (reserveMotionCells && GeometryBounds is { } bounds)
        {
            // Preserve a common integer domain for local updates and the rebuild reference.
            if (previous != null && previous.Contains(bounds))
                (_minimum, _size) = (previous._minimum, previous._size);
            else
            {
                _minimum -= Vector3.One;
                _size = (tightSize.X + 2, tightSize.Y + 2, tightSize.Z + 2);
            }
        }
        var counts = CountReferences(out var referenceCount);
        if (counts == null && (_minimum != tightOrigin || _size != tightSize))
        {
            // Drop the reserved border when it would exceed the original bounded profile.
            (_minimum, _size) = (tightOrigin, tightSize);
            counts = CountReferences(out referenceCount);
        }
        if (counts == null) throw new ArgumentOutOfRangeException(nameof(triangles), "DDA cell or reference limit exceeded.");

        _offsets = new int[counts.Length + 1];
        for (var cell = 0; cell < counts.Length; cell++) _offsets[cell + 1] = _offsets[cell] + counts[cell];
        _references = new int[referenceCount];
        Array.Copy(_offsets, counts, counts.Length);
        for (var index = 0; index < _triangles.Length; index++)
        {
            var (begin, end) = Cells(_triangles[index]);
            for (var z = begin.Z; z <= end.Z; z++)
                for (var y = begin.Y; y <= end.Y; y++)
                    for (var x = begin.X; x <= end.X; x++)
                        _references[counts[CellIndex(x, y, z)]++] = index;
        }
    }

    private int[]? CountReferences(out int referenceCount)
    {
        referenceCount = 0;
        var cellCount = (long)_size.X * _size.Y * _size.Z;
        if (cellCount > MaximumCells) return null;
        var counts = new int[(int)cellCount];
        foreach (var triangle in _triangles)
        {
            var cells = Cells(triangle);
            var (begin, end) = cells;
            referenceCount += cells.Count;
            if (referenceCount > MaximumReferences) return null;
            for (var z = begin.Z; z <= end.Z; z++)
                for (var y = begin.Y; y <= end.Y; y++)
                    for (var x = begin.X; x <= end.X; x++)
                        counts[CellIndex(x, y, z)]++;
        }
        return counts;
    }

    internal bool TryUpdate(ReadOnlySpan<DdaTriangleUpdate> updates, RenderBounds bounds, out int changedCells)
    {
        changedCells = 0;
        if (!Contains(bounds)) return false;

        long referenceCount = _references.Length;
        foreach (var (index, triangle) in updates)
        {
            ValidatePoint(triangle.A);
            ValidatePoint(triangle.B);
            ValidatePoint(triangle.C);
            referenceCount += Cells(triangle).Count - Cells(_triangles[index]).Count;
        }
        if (referenceCount > MaximumReferences) return false;

        var changes = new Dictionary<int, List<int>>();
        foreach (var (index, triangle) in updates)
        {
            var oldCells = Cells(_triangles[index]);
            var newCells = Cells(triangle);
            if (oldCells == newCells) continue;
            EditCells(oldCells, newCells, index, add: false);
            EditCells(newCells, oldCells, index, add: true);
        }

        if (changes.Any(entry => entry.Value.Count != _offsets[entry.Key + 1] - _offsets[entry.Key]))
        {
            // Copy unchanged runs as they are. Only edited cell lists are regenerated.
            var packed = new int[(int)referenceCount];
            var input = 0;
            var output = 0;
            var nextCell = 0;
            foreach (var (cell, references) in changes.OrderBy(entry => entry.Key))
            {
                CopyUnchangedThrough(cell);
                input = _offsets[cell + 1];
                references.CopyTo(packed, output);
                output += references.Count;
            }
            CopyUnchangedThrough(CellCount);
            _references = packed;

            void CopyUnchangedThrough(int cell)
            {
                var end = _offsets[cell];
                var length = end - input;
                _references.AsSpan(input, length).CopyTo(packed.AsSpan(output));
                var shift = output - input;
                if (shift != 0)
                    for (var index = nextCell; index <= cell; index++) _offsets[index] += shift;
                nextCell = cell + 1;
                input = end;
                output += length;
            }
        }
        else
        {
            foreach (var (cell, references) in changes) references.CopyTo(_references, _offsets[cell]);
        }
        foreach (var (index, triangle) in updates) _triangles[index] = triangle;
        GeometryBounds = bounds;
        changedCells = changes.Count;
        return true;

        void EditCells(CellRange cells, CellRange other, int triangle, bool add)
        {
            for (var z = cells.Begin.Z; z <= cells.End.Z; z++)
                for (var y = cells.Begin.Y; y <= cells.End.Y; y++)
                    for (var x = cells.Begin.X; x <= cells.End.X; x++)
                    {
                        if (other.Contains(x, y, z)) continue;
                        var cell = CellIndex(x, y, z);
                        if (!changes.TryGetValue(cell, out var references))
                        {
                            var current = _references.AsSpan(_offsets[cell], _offsets[cell + 1] - _offsets[cell]);
                            references = new(current.Length);
                            references.AddRange(current);
                            changes.Add(cell, references);
                        }
                        var index = references.BinarySearch(triangle);
                        if (add) references.Insert(~index, triangle);
                        else references.RemoveAt(index);
                    }
        }
    }

    // The word layout is shared with dda-rays.comp. All offsets are in uint words.
    internal uint[] Pack(ReadOnlySpan<DdaRay> rays, out int outputOffset)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(rays.Length, MaximumRays);
        var words = PackGeometry(rays.Length * (RayWords + HitWords), out var rayOffset);
        outputOffset = rayOffset + rays.Length * RayWords;
        words[8] = (uint)rayOffset;
        words[9] = (uint)outputOffset;
        words[10] = (uint)rays.Length;

        for (var index = 0; index < rays.Length; index++)
        {
            var (ray, near) = rays[index];
            if (ray.MaximumDistance <= 0 || !double.IsFinite(near) || near < 0 || near > ray.MaximumDistance)
                throw new ArgumentOutOfRangeException(nameof(rays), "Invalid ray segment.");
            var offset = rayOffset + index * RayWords;
            WriteVector(words, offset, ray.Origin);
            WriteVector(words, offset + 3, ray.Direction);
            // Round inward so FP32 cannot admit a hit outside the inclusive CPU segment.
            var min = (float)near;
            var max = (float)ray.MaximumDistance;
            words[offset + 6] = BitConverter.SingleToUInt32Bits(min < near ? MathF.BitIncrement(min) : min);
            words[offset + 7] = BitConverter.SingleToUInt32Bits(max > ray.MaximumDistance ? MathF.BitDecrement(max) : max);
            words[outputOffset + index * HitWords] = uint.MaxValue;
        }

        return words;
    }

    internal void ValidateMaterialIndices(int count)
    {
        foreach (var triangle in _triangles)
            if (triangle.Material < 0 || triangle.Material >= count)
                throw new ArgumentException("Every triangle needs an albedo in the probe material table.", nameof(count));
    }

    internal uint[] PackGeometry(int tailWords, out int tailOffset)
    {
        var references = HeaderWords + _offsets.Length;
        var triangles = references + _references.Length;
        tailOffset = triangles + _triangles.Length * TriangleWords;
        var words = new uint[checked(tailOffset + tailWords)];
        WriteVector(words, 0, _minimum);
        words[3] = (uint)_size.X;
        words[4] = (uint)_size.Y;
        words[5] = (uint)_size.Z;
        words[6] = (uint)references;
        words[7] = (uint)triangles;
        for (var index = 0; index < _offsets.Length; index++) words[HeaderWords + index] = (uint)_offsets[index];
        for (var index = 0; index < _references.Length; index++) words[references + index] = (uint)_references[index];
        for (var index = 0; index < _triangles.Length; index++)
        {
            var triangle = _triangles[index];
            var offset = triangles + index * TriangleWords;
            WriteVector(words, offset, triangle.A);
            WriteVector(words, offset + 3, triangle.B);
            WriteVector(words, offset + 6, triangle.C);
            words[offset + 9] = unchecked((uint)triangle.Material);
        }

        return words;
    }

    internal static DdaHit?[] ReadHits(ReadOnlySpan<uint> words, int count)
    {
        var results = new DdaHit?[count];
        for (var index = 0; index < count; index++)
        {
            var hit = words.Slice(index * HitWords, HitWords);
            if (hit[0] == uint.MaxValue) throw new InvalidOperationException("DDA invocation did not write its result.");
            if (hit[0] == 0) continue;
            results[index] = new(Float(hit[1]), new(Float(hit[2]), Float(hit[3]), Float(hit[4])),
                unchecked((int)hit[5]), checked((int)(hit[0] - 1)));
        }

        return results;
        static float Float(uint word) => BitConverter.UInt32BitsToSingle(word);
    }

    private readonly record struct CellRange((int X, int Y, int Z) Begin, (int X, int Y, int Z) End)
    {
        internal int Count => (End.X - Begin.X + 1) * (End.Y - Begin.Y + 1) * (End.Z - Begin.Z + 1);
        internal bool Contains(int x, int y, int z) => x >= Begin.X && x <= End.X && y >= Begin.Y && y <= End.Y && z >= Begin.Z && z <= End.Z;
    }

    private CellRange Cells(DdaTriangle triangle)
    {
        var (lower, upper) = Bounds(triangle);
        // A triangle touching a grid plane belongs to both incident cells.
        return new((First(lower.X, _minimum.X), First(lower.Y, _minimum.Y), First(lower.Z, _minimum.Z)),
            (Last(upper.X, _minimum.X, _size.X), Last(upper.Y, _minimum.Y, _size.Y), Last(upper.Z, _minimum.Z, _size.Z)));

        static int First(float value, float origin) => Math.Max(0, (int)(MathF.Ceiling(value) - origin) - 1);
        static int Last(float value, float origin, int extent) => Math.Min(extent - 1, (int)(MathF.Floor(value) - origin));
    }

    private int CellIndex(int x, int y, int z) => (z * _size.Y + y) * _size.X + x;
    private bool Contains(RenderBounds bounds) => Vector3.LessThanOrEqualAll(_minimum, bounds.Minimum) &&
        Vector3.LessThanOrEqualAll(bounds.Maximum, _minimum + new Vector3(_size.X, _size.Y, _size.Z));
    private static int Extent(float upper, float lower) => Math.Max(1, (int)(MathF.Ceiling(upper) - lower));
    private static Vector3 CellOrigin(Vector3 minimum) => new(MathF.Floor(minimum.X), MathF.Floor(minimum.Y), MathF.Floor(minimum.Z));
    private static (int X, int Y, int Z) GridSize(Vector3 maximum, Vector3 origin) =>
        (Extent(maximum.X, origin.X), Extent(maximum.Y, origin.Y), Extent(maximum.Z, origin.Z));

    internal static (Vector3 Lower, Vector3 Upper) Bounds(DdaTriangle triangle) =>
        (Vector3.Min(Vector3.Min(triangle.A, triangle.B), triangle.C), Vector3.Max(Vector3.Max(triangle.A, triangle.B), triangle.C));

    private static void ValidatePoint(Vector3 point)
    {
        if (!(MathF.Abs(point.X) <= CoordinateLimit && MathF.Abs(point.Y) <= CoordinateLimit && MathF.Abs(point.Z) <= CoordinateLimit))
            throw new ArgumentOutOfRangeException("triangles", "DDA triangle position is outside the bounded grid profile.");
    }

    internal static void WriteVector(uint[] words, int offset, Vector3 value)
    {
        words[offset] = BitConverter.SingleToUInt32Bits(value.X);
        words[offset + 1] = BitConverter.SingleToUInt32Bits(value.Y);
        words[offset + 2] = BitConverter.SingleToUInt32Bits(value.Z);
    }
}
