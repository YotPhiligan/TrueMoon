using System.Numerics;
using TrueMoon.Aether.Rendering;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal readonly record struct DdaTriangle(Vector3 A, Vector3 B, Vector3 C, int Material);
internal readonly record struct DdaTriangleUpdate(int Index, DdaTriangle Triangle);
internal readonly record struct DdaRay(Ray3 Segment, double MinimumDistance);
internal readonly record struct DdaHit(float Distance, Vector3 Normal, int Material, int TriangleIndex);

// Bounded unit-cell grid. The CSR lists contain original triangle indices.
internal sealed partial class VulkanDdaGrid
{
    private const int HeaderWords = 12;
    private const int TriangleWords = 10;
    private const int RayWords = 8;
    private const int HitWords = 6;
    private const int MaximumSkyColumns = 16384;
    private const int MaximumCells = 256 * 1024;
    // sky-bounds.glsl reserves 21 bits of each sky list entry for a triangle index.
    private const int MaximumReferences = 1 << 21;
    // Each triangle touches at least one cell. The CSR budget also bounds the
    // 32-bit geometry payload (12 + cells + 1 + references + 10 words/triangle).
    private const int CoordinateLimit = 1_000_000;
    internal const int MaximumRays = 4096;

    private readonly DdaTriangle[] _triangles;
    private readonly int _triangleCount;
    private readonly int[] _offsets;
    private int[] _references;
    private readonly int[]? _groupEnds;
    internal int RayBoxes { get; private set; }
    internal int BoxedReferences { get; private set; }
    private readonly Vector3 _minimum;
    private readonly (int X, int Y, int Z) _size;
    internal RenderBounds? GeometryBounds { get; private set; }
    internal bool Compacted { get; }
    internal int Columns => _size.X * _size.Z;
    internal int CellCount => _offsets.Length - 1;
    // Borrowed by the synchronous frame upload, never retained by a GPU slot.
    internal ReadOnlySpan<DdaTriangle> Geometry => _triangles.AsSpan(0, _triangleCount);
    internal ReadOnlySpan<object?> Tokens => _split?.Tokens;
    internal ReadOnlySpan<int> Ends => _split?.RangeEnds;
    internal int MaterialAt(int triangleIndex) => _triangles[triangleIndex].Material;

    internal VulkanDdaGrid(ReadOnlySpan<DdaTriangle> triangles, bool reserveMotionCells = false, VulkanDdaGrid? previous = null)
        : this(CopyTriangles(triangles), reserveMotionCells, previous) { }

    internal static void ValidateTriangleCount(long count)
    {
        if (count > MaximumReferences)
            throw new ArgumentOutOfRangeException(nameof(count), count,
                $"DDA needs at least one cell reference per triangle. Reference budget: {MaximumReferences}.");
    }

    private static DdaTriangle[] CopyTriangles(ReadOnlySpan<DdaTriangle> triangles)
    {
        ValidateTriangleCount(triangles.Length);
        return triangles.ToArray();
    }

    // Only the snapshot builder transfers a freshly allocated array. Updates mutate it.
    internal static VulkanDdaGrid TakeOwnership(DdaTriangle[] triangles, bool reserveMotionCells, VulkanDdaGrid? previous, int[]? groupEnds = null, bool adaptiveDomain = false)
    {
        ValidateTriangleCount(triangles.Length);
        return new(triangles, reserveMotionCells, previous, groupEnds, adaptiveDomain);
    }

    private VulkanDdaGrid(DdaTriangle[] triangles, bool reserveMotionCells, VulkanDdaGrid? previous, int[]? groupEnds = null, bool adaptiveDomain = false)
    {
        _triangles = triangles;
        _triangleCount = triangles.Length;
        _groupEnds = groupEnds;
        var minimum = triangles.Length == 0 ? Vector3.Zero : new Vector3(float.PositiveInfinity);
        var maximum = triangles.Length == 0 ? Vector3.One : new Vector3(float.NegativeInfinity);
        foreach (var triangle in triangles)
        {
            ValidatePoint(triangle.A);
            ValidatePoint(triangle.B);
            ValidatePoint(triangle.C);
            var (lower, upper) = Bounds(triangle);
            minimum = Vector3.Min(minimum, lower);
            maximum = Vector3.Max(maximum, upper);
        }

        if (triangles.Length != 0) GeometryBounds = new(minimum, maximum);
        var tightOrigin = CellOrigin(minimum);
        var tightSize = GridSize(maximum, tightOrigin);
        _minimum = tightOrigin;
        _size = tightSize;
        if (reserveMotionCells && GeometryBounds is { } bounds)
        {
            // The incremental and full builders use the same domain decision.
            Compacted = adaptiveDomain && previous != null && previous.ShouldCompact(bounds);
            if (!Compacted && previous != null && previous.Contains(bounds))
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
        if (counts == null)
        {
            var cells = (long)_size.X * _size.Y * _size.Z;
            throw new ArgumentOutOfRangeException(nameof(triangles), triangles.Length,
                cells > MaximumCells ? $"DDA needs {cells} cells. Cell budget: {MaximumCells}."
                    : $"DDA needs at least {referenceCount} cell references. Reference budget: {MaximumReferences}.");
        }

        _offsets = new int[counts.Length + 1];
        for (var cell = 0; cell < counts.Length; cell++) _offsets[cell + 1] = _offsets[cell] + counts[cell];
        _references = new int[referenceCount];
        Array.Copy(_offsets, counts, counts.Length);
        for (var index = 0; index < _triangleCount; index++)
        {
            var (begin, end) = Cells(_triangles[index]);
            for (var z = begin.Z; z <= end.Z; z++)
                for (var y = begin.Y; y <= end.Y; y++)
                    for (var x = begin.X; x <= end.X; x++)
                        _references[counts[CellIndex(x, y, z)]++] = index;
        }
    }

    // Only drop unused space. Keep the same one-cell motion margin as a fresh build.
    // Require a substantial reduction or regain skyline capacity with headroom.
    internal bool ShouldCompact(RenderBounds bounds)
    {
        if (CellCount < 1024 || !Contains(bounds)) return false;
        var size = GridSize(bounds.Maximum, CellOrigin(bounds.Minimum));
        long columns = (long)(size.X + 2) * (size.Z + 2);
        long cells = columns * (size.Y + 2);
        if (cells >= CellCount || columns > Columns) return false;
        return cells * 4 <= CellCount * 3 ||
            (Columns > MaximumSkyColumns && columns * 20 <= MaximumSkyColumns * 19);
    }

    private int[]? CountReferences(out int referenceCount)
    {
        referenceCount = 0;
        var cellCount = (long)_size.X * _size.Y * _size.Z;
        if (cellCount > MaximumCells) return null;
        var counts = new int[(int)cellCount];
        foreach (var triangle in _triangles.AsSpan(0, _triangleCount))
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
        => TryUpdate(updates, bounds, out changedCells, out _);

    internal bool TryUpdate(ReadOnlySpan<DdaTriangleUpdate> updates, RenderBounds bounds, out int changedCells,
        out string reason)
    {
        changedCells = 0;
        if (_split != null) throw new InvalidOperationException("Split storage is immutable until the next split build.");
        reason = "OutsideDomain";
        if (!Contains(bounds)) return false;

        long referenceCount = _references.Length;
        foreach (var (index, triangle) in updates)
        {
            ValidatePoint(triangle.A);
            ValidatePoint(triangle.B);
            ValidatePoint(triangle.C);
            referenceCount += Cells(triangle).Count - Cells(_triangles[index]).Count;
        }
        reason = "ReferenceBudget";
        if (referenceCount > MaximumReferences) return false;
        reason = "MotionOnly";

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
        foreach (var triangle in _triangles.AsSpan(0, _triangleCount))
            if (triangle.Material < 0 || triangle.Material >= count)
                throw new ArgumentException("Every triangle needs an albedo in the probe material table.", nameof(count));
    }

    // Each tagged reference points to [original index, run length, min.xyz, max.xyz].
    // The full CSR remains available for compute, updates and exact tests after a box hit.
    private const int BoxWords = 8;
    private const int MinRun = 12;
    private const int MaxRun = 32;

    private void PackRayBoxes(uint[] words, int references, int box, int limit, DdaStageTimings? stages)
    {
        var cache = _split?.RayCache;
        int hits = 0, reused = 0, candidates = 0;
        for (int cell = 0; cell < CellCount && box + BoxWords <= limit; cell++)
        {
            var end = _offsets[cell + 1];
            for (var start = _offsets[cell]; start + MinRun <= end && box + BoxWords <= limit;)
            {
                var first = _references[start];
                var groupEnd = _groupEnds![first];
                if (groupEnd == 0) { start++; continue; }
                long token = 0;
                if (groupEnd < 0)
                {
                    var group = _split!.RayGroups[~groupEnd];
                    groupEnd = group.End;
                    token = group.Token;
                }
                // CSR order keeps all references of a range consecutive. With the
                // same geometry, cell and local start, the entire run (up to MaxRun)
                // is identical, even if its global triangle number has shifted.
                int remaining = groupEnd - first;
                if (token != 0 && _references[start + MinRun - 1] < groupEnd)
                {
                    candidates++;
                    ref readonly var saved = ref cache!.Find(token, cell, remaining);
                    if (saved.Token == token && saved.Cell == cell && saved.Remaining == remaining)
                    {
                        WriteBox(words, references + start, box, first, saved.Length, saved.Lower, saved.Upper);
                        hits++;
                        reused += saved.Length;
                        start += saved.Length;
                        box += BoxWords;
                        continue;
                    }
                }
                var stop = start + 1;
                while (stop < end && stop - start < MaxRun && _references[stop] < groupEnd) stop++;
                int length = stop - start;
                if (length >= MinRun)
                {
                    var (lower, upper) = RunBounds(first, start, stop);
                    if (token != 0)
                        cache!.Find(token, cell, remaining) = new(token, cell, remaining, length, lower, upper);
                    WriteBox(words, references + start, box, first, length, lower, upper);
                    box += BoxWords;
                }
                start = stop;
            }
        }
        if (stages != null && cache != null)
        {
            stages.BoxHits = hits;
            stages.BoxCandidates = candidates;
            stages.ReusedBoxReferences = reused;
            stages.BoxCacheBytes = _split!.RayBytes;
        }
    }

    private (Vector3 Lower, Vector3 Upper) RunBounds(int first, int start, int stop)
    {
        var (lower, upper) = Bounds(_triangles[first]);
        for (int i = start + 1; i < stop; i++)
        {
            var (lo, hi) = Bounds(_triangles[_references[i]]);
            lower = Vector3.Min(lower, lo);
            upper = Vector3.Max(upper, hi);
        }
        return (lower, upper);
    }

    private void WriteBox(uint[] words, int reference, int box, int first, int length, Vector3 lower, Vector3 upper)
    {
        System.Diagnostics.Debug.Assert((words[reference] & 0x1fffffu) == first);
        words[box] = words[reference];
        words[reference] = 0x80000000u | (uint)box;
        words[box + 1] = (uint)length;
        WriteVector(words, box + 2, lower);
        WriteVector(words, box + 5, upper);
        RayBoxes++;
        BoxedReferences += length;
    }

    // Solar packets walk increasing Z and X within a Y layer. Each triangle
    // occupies a rectangular cell range, including both sides of grid planes.
    // Bits 21/22 say the predecessor cell contains this triangle. Bits 23..30
    // round its top upwards in eighths of a cell. 255 has no finite bound.
    private void PackPacketReferences(Span<uint> output)
    {
        for (int cell = 0; cell < CellCount; cell++)
        {
            int end = _offsets[cell + 1];
            if (_offsets[cell] == end) continue;
            int x = cell % _size.X, z = cell / (_size.X * _size.Y);
            for (int i = _offsets[cell]; i < end; i++)
            {
                int index = _references[i];
                ref readonly var t = ref _triangles[index];
                var begin = (_split != null ? _split.Cells[index] : Cells(t)).Begin;
                uint height = PacketHeight(t);
                output[i] = (uint)index | (x > begin.X ? 1u << 21 : 0u) |
                    (z > begin.Z ? 1u << 22 : 0u) | (height << 23);
            }
        }
    }

    internal uint[] PackGeometry(int tailWords, out int tailOffset, bool pixelRays = false, DdaStageTimings? stages = null, bool skipShortGroups = false, bool packetCull = false, bool resident = false, bool cellAddress = false)
    {
        RayBoxes = BoxedReferences = 0;
        var references = HeaderWords + _offsets.Length;
        int referenceCount = _offsets[^1];
        var boxes = references + referenceCount;
        // Bound extra storage within the existing reference budget. A full grid falls back to exact lists.
        var boxCapacity = pixelRays && _groupEnds != null
            ? Math.Min(referenceCount / MinRun * BoxWords, MaximumReferences - referenceCount) : 0;
        if (cellAddress && !(resident && packetCull)) throw new ArgumentException("Cell addresses require resident packet geometry.");
        // One uniform per frame separates the dense live prefix from the stable arena.
        var triangles = boxes + boxCapacity + (cellAddress ? 1 : 0);
        tailOffset = triangles + _triangleCount * (resident ? 2 : TriangleWords);
        stages?.Begin();
        var words = new uint[checked(tailOffset + tailWords)];
        stages?.Allocated(words.Length);
        WriteVector(words, 0, _minimum);
        words[3] = (uint)_size.X;
        words[4] = (uint)_size.Y;
        words[5] = (uint)_size.Z;
        words[6] = (uint)references;
        words[7] = (uint)triangles;
        for (var index = 0; index < _offsets.Length; index++) words[HeaderWords + index] = (uint)_offsets[index];
        if (packetCull) PackCachedPacket(words.AsSpan(references, referenceCount));
        else for (var index = 0; index < referenceCount; index++) words[references + index] = (uint)_references[index];
        stages?.Listed();
        if (boxCapacity > 0)
        {
            if (skipShortGroups && _split?.RayCache == null)
                PackLongRuns(words, references, boxes, boxes + boxCapacity, stages);
            else
                PackRayBoxes(words, references, boxes, boxes + boxCapacity, stages);
            stages?.Boxed();
        }
        for (var index = 0; index < _triangleCount; index++)
        {
            var triangle = _triangles[index];
            if (resident)
            {
                // Address is assigned by the destination slot. Materials can change even on a hit.
                words[triangles + 2 * index + 1] = unchecked((uint)triangle.Material);
                continue;
            }
            var offset = triangles + index * TriangleWords;
            WriteVector(words, offset, triangle.A);
            WriteVector(words, offset + 3, triangle.B);
            WriteVector(words, offset + 6, triangle.C);
            words[offset + 9] = unchecked((uint)triangle.Material);
        }

        stages?.PackedTriangles();
        return words;
    }

    // A conservative skyline for the five fixed upward environment rays.
    // Zero disables the accelerator on very wide grids.
    internal int SkyWords => Columns <= MaximumSkyColumns ? 5 * Columns : 0;

    internal int WriteSkyline(Span<float> sky, bool reproject = false)
    {
        int width = _size.X, depth = _size.Z;
        sky.Fill(float.NegativeInfinity);
        // A split buffer and its grid share a domain and triangle order. Only
        // the logical prefix is live, since topology can shrink between frames.
        var triangles = _triangles.AsSpan(0, _triangleCount);
        int reused = 0;
        if (_split != null && !reproject)
        {
            var cells = _split.Cells.AsSpan(0, _triangleCount);
            for (int i = 0; i < triangles.Length; i++)
                Accumulate(sky, width, in triangles[i], in cells[i]);
            reused = triangles.Length;
        }
        else
        {
            foreach (ref readonly var t in triangles)
                Accumulate(sky, width, in t, Cells(t));
        }
        // The next column may touch the origin. Every further column
        // requires an additional 0.6/0.8 units of ascent, rounded down.
        for (int z = 0; z < depth; z++)
        {
            Sweep(sky, (z * width + width - 1) * 5, -5, width, 1);
            Sweep(sky, z * width * 5, 5, width, 2);
        }
        for (int x = 0; x < width; x++)
        {
            Sweep(sky, ((depth - 1) * width + x) * 5, -width * 5, depth, 3);
            Sweep(sky, x * 5, width * 5, depth, 4);
        }

        return reused;

        static void Accumulate(Span<float> values, int stride, in DdaTriangle t, in CellRange cells)
        {
            float top = Math.Max(t.A.Y, Math.Max(t.B.Y, t.C.Y));
            for (int z = cells.Begin.Z; z <= cells.End.Z; z++)
            for (int x = cells.Begin.X; x <= cells.End.X; x++)
            {
                ref float h = ref values[(z * stride + x) * 5];
                h = Math.Max(h, top);
            }
        }

        static void Sweep(Span<float> values, int start, int step, int count, int channel)
        {
            float horizon = float.NegativeInfinity;
            for (int i = start; count > 0; i += step, count--)
            {
                float here = values[i];
                values[i + channel] = Math.Max(here, horizon);
                horizon = Math.Max(here, horizon - .749f);
            }
        }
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

    internal readonly record struct CellRange((int X, int Y, int Z) Begin, (int X, int Y, int Z) End)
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
