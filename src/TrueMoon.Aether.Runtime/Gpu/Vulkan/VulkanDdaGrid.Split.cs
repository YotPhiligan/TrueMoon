using System.Runtime.CompilerServices;
using TrueMoon.Aether.Rendering;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal sealed partial class VulkanDdaGrid
{
    // One writer, two alternating buffers. Only the current grid feeds PackGeometry.
    private readonly SplitBuffer? _split;
    internal sealed partial class SplitBuffer
    {
        internal DdaTriangle[] Triangles = [];
        internal CellRange[] Cells = [];
        internal CellEdits? Edits;
        internal int[] RangeEnds = [];
        internal object?[] Tokens = [];
        internal bool HasShifts;
        internal int ChangedLists;
        internal int[] Groups = [], Offsets = [], References = [], Counts = [];
        internal RenderBounds[] Bounds = [];

        internal long Bytes => PacketBytes + (long)Triangles.Length * Unsafe.SizeOf<DdaTriangle>() +
            (long)Cells.Length * Unsafe.SizeOf<CellRange>() + (long)Bounds.Length * Unsafe.SizeOf<RenderBounds>() +
            (long)(Groups.Length + Offsets.Length + References.Length + Counts.Length) * sizeof(int);

        internal void Begin(int triangles, int ranges, int cells)
        {
            ValidateTriangleCount(triangles);
            HasShifts = false;
            ChangedLists = 0;
            PacketValid = false;
            PacketUpdates = 0;
            Repairs.Clear();
            if (Triangles.Length < triangles)
            {
                var capacity = Math.Min(MaximumReferences, triangles + triangles / 8);
                Triangles = new DdaTriangle[capacity];
                Cells = new CellRange[capacity];
                Groups = new int[capacity];
            }
            if (Bounds.Length != ranges) Bounds = new RenderBounds[ranges];
            if (Offsets.Length != cells + 1)
            {
                Offsets = new int[cells + 1];
                Counts = new int[cells];
            }
            else Array.Clear(Counts);
        }
    }

    private VulkanDdaGrid(VulkanDdaGrid domain, SplitBuffer buffer, int count, bool groups, RenderBounds bounds)
    {
        _minimum = domain._minimum;
        _size = domain._size;
        _split = buffer;
        _triangles = buffer.Triangles;
        _triangleCount = count;
        _offsets = buffer.Offsets;
        _references = buffer.References;
        _groupEnds = groups ? buffer.Groups : null;
        GeometryBounds = bounds;
    }

    internal void Reuse(SplitBuffer target, int source, int start, int count, int material)
    {
        var destination = target.Triangles.AsSpan(start, count);
        _triangles.AsSpan(source, count).CopyTo(destination);
        // Material indices are assigned in current snapshot order, even for static geometry.
        if (count > 0 && destination[0].Material != material)
            foreach (ref var triangle in destination) triangle = triangle with { Material = material };
        if (_split?.PacketValid == true)
        {
            target.ReserveHeights();
            _split.Heights.AsSpan(source, count).CopyTo(target.Heights.AsSpan(start, count));
        }
        if (_split != null) _split.Cells.AsSpan(source, count).CopyTo(target.Cells.AsSpan(start, count));
        else
            for (int i = start; i < start + count; i++) target.Cells[i] = Cells(target.Triangles[i]);
    }

    internal void Project(SplitBuffer target, int start, int count)
    {
        bool cache = _split?.PacketValid == true;
        if (cache) target.ReserveHeights();
        for (int i = start; i < start + count; i++)
        {
            var t = target.Triangles[i];
            ValidatePoint(t.A);
            ValidatePoint(t.B);
            ValidatePoint(t.C);
            target.Cells[i] = Cells(t);
            if (cache) target.Heights[i] = PacketHeight(t);
        }
    }

    // Merge cached spans and new spans in original triangle order. Cell lists must
    // preserve equal-distance hits and contiguous ray boxes across topology changes.
    internal VulkanDdaGrid? Merge(SplitBuffer target, int count, bool groups, RenderBounds bounds, ref string reason, DdaStageTimings? stages, bool incremental = false)
    {
        if (!Contains(bounds)) { reason = "OutsideDomain"; return null; }
        stages?.Begin();
        if (incremental && _split != null)
            return MergeChanges(target, count, groups, bounds, ref reason, stages);
        target.Edits = null;
        var counts = target.Counts;
        int total = 0;
        foreach (ref readonly var span in target.Cells.AsSpan(0, count))
        {
            total += span.Count;
            if (total > MaximumReferences) { reason = "ReferenceBudget"; return null; }
            var (begin, end) = span;
            for (int z = begin.Z; z <= end.Z; z++)
                for (int y = begin.Y; y <= end.Y; y++)
                    for (int x = begin.X; x <= end.X; x++)
                        counts[CellIndex(x, y, z)]++;
        }
        stages?.Counted();
        if (target.References.Length < total)
            target.References = new int[Math.Min(MaximumReferences, total + total / 8)];
        for (int i = 0; i < counts.Length; i++)
        {
            target.Offsets[i + 1] = target.Offsets[i] + counts[i];
            counts[i] = target.Offsets[i];
        }
        stages?.Indexed();
        var references = target.References;
        for (int i = 0; i < count; i++)
        {
            var (begin, end) = target.Cells[i];
            for (int z = begin.Z; z <= end.Z; z++)
                for (int y = begin.Y; y <= end.Y; y++)
                    for (int x = begin.X; x <= end.X; x++)
                        references[counts[CellIndex(x, y, z)]++] = i;
        }
        stages?.Filled(total);
        return new(this, target, count, groups, bounds);
    }
}
