using System.Numerics;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal sealed partial class VulkanDdaSnapshotLighting
{
    private VulkanDdaGrid.SplitBuffer? _active, _scratch;

    internal static string? Incompatible(in RenderGiRange previous, in RenderGiRange range)
    {
        if (range.Entity != previous.Entity) return "Entity";
        if (range.Mesh != previous.Mesh) return "Mesh";
        if (range.Slot != previous.Slot) return "Slot";
        if (range.Vertices != previous.Vertices) return "Vertices";
        if (range.ColorLinear != previous.ColorLinear) return "Color";
        if (range.UseRayBounds != previous.UseRayBounds) return "RayBounds";
        return null;
    }

    private bool TrySplitGrid(ReadOnlySpan<RenderGiRange> ranges, RenderContentManifest manifest,
        ref string reason, ref int first, out DdaSplitStats? stats, DdaStageTimings? stages = null, bool incremental = false, bool adaptiveDomain = false, bool resident = false)
    {
        _scratch ??= new();
        var next = SplitGrid(_grid!, _scratch, _geometry.AsSpan(), _rangeBounds, ranges, manifest,
            out var albedos, ref reason, ref first, out stats, stages, incremental, adaptiveDomain, resident);
        if (next == null) return false;
        _grid = next;
        _albedos = albedos;
        _rangeBounds = _scratch.Bounds;
        (_active, _scratch) = (_scratch, _active);
        stats = stats! with { BufferBytes = _active.Bytes + (_scratch?.Bytes ?? 0) };
        return true;
    }

    // Range ordinals change when a section enters or leaves the scene. The
    // hash is only a lookup hint. Compare every input to Triangle, including
    // the asset revision and vertex overrides. Material IDs are reassigned.
    private sealed class RangeLookup
    {
        private readonly Dictionary<int, int> _heads;
        private readonly (int Offset, int Next)[] _entries;

        internal RangeLookup(ReadOnlySpan<RenderGiRange> ranges)
        {
            _heads = new(ranges.Length);
            _entries = new (int, int)[ranges.Length];
            int offset = 0;
            for (int i = 0; i < ranges.Length; i++)
            {
                int key = Key(in ranges[i]);
                _entries[i] = (offset, _heads.GetValueOrDefault(key, -1));
                _heads[key] = i;
                offset += (int)(ranges[i].Slot.IndexCount / 3);
            }
        }

        private static int Key(in RenderGiRange range) => HashCode.Combine(range.Mesh, range.Slot, range.World);

        internal int Find(ReadOnlySpan<RenderGiRange> ranges, in RenderGiRange range, out int offset)
        {
            for (int i = _heads.GetValueOrDefault(Key(in range), -1); i >= 0; i = _entries[i].Next)
            {
                ref readonly var candidate = ref ranges[i];
                if (candidate.Mesh != range.Mesh || candidate.Slot != range.Slot ||
                    candidate.World != range.World || candidate.Vertices != range.Vertices) continue;
                offset = _entries[i].Offset;
                return i;
            }
            offset = 0;
            return -1;
        }
    }

    // Only the same scene and grid domain may share projected cell ranges.
    internal static VulkanDdaGrid? SplitGrid(VulkanDdaGrid grid, VulkanDdaGrid.SplitBuffer target,
        ReadOnlySpan<RenderGiRange> old, ReadOnlySpan<RenderBounds> oldBounds,
        ReadOnlySpan<RenderGiRange> ranges, RenderContentManifest manifest, out Vector3[] albedos,
        ref string reason, ref int first, out DdaSplitStats? stats, DdaStageTimings? stages = null, bool incremental = false, bool adaptiveDomain = false, bool resident = false)
    {
        stats = null;
        albedos = [];
        long total = 0;
        foreach (ref readonly var range in ranges) total += range.Slot.IndexCount / 3;
        VulkanDdaGrid.ValidateTriangleCount(total);
        target.Begin((int)total, ranges.Length, grid.CellCount);
        var lookup = old.Length == ranges.Length ? null : new RangeLookup(old);
        // Group cache tokens are ordinal. Discard them on topology transitions.
        bool cacheBoxes = lookup == null && stages?.CacheRayBoxes == true;
        if (!resident) target.Tokens = [];
        else if (target.Tokens.Length != ranges.Length) target.Tokens = new object?[ranges.Length];
        if ((incremental || resident) && target.RangeEnds.Length != ranges.Length)
            target.RangeEnds = new int[ranges.Length];
        grid.PrepareRayCache(target, ranges.Length, cacheBoxes);
        var materials = new Dictionary<Vector3, int>();
        var minimum = new Vector3(float.PositiveInfinity);
        var maximum = new Vector3(float.NegativeInfinity);
        int cursor = 0, prior = 0, reused = 0, stable = 0;
        int transforms = 0, meshes = 0, slots = 0, vertices = 0, colors = 0, entities = 0, flags = 0;
        bool groups = false;
        for (int i = 0; i < ranges.Length; i++)
        {
            ref readonly var range = ref ranges[i];
            int source = lookup == null ? i : lookup.Find(old, in range, out prior);
            ref readonly var previous = ref (source >= 0 ? ref old[source] : ref range);
            int count = (int)(range.Slot.IndexCount / 3);
            if (!materials.TryGetValue(range.ColorLinear, out int material))
                materials.Add(range.ColorLinear, material = materials.Count);
            var mismatch = Incompatible(in previous, in range);
            if (mismatch != null)
            {
                if (first < 0 && lookup == null) { first = i; reason = mismatch; }
                if (range.Entity != previous.Entity) entities++;
                if (range.Mesh != previous.Mesh) meshes++;
                if (range.Slot != previous.Slot) slots++;
                if (range.Vertices != previous.Vertices) vertices++;
                if (range.ColorLinear != previous.ColorLinear) colors++;
                if (range.UseRayBounds != previous.UseRayBounds) flags++;
            }
            bool moved = range.World != previous.World;
            if (moved) transforms++;
            // The cross-section lookup already compared geometry. A different
            // entity may own an identical instance in the incoming section.
            bool unchanged = lookup != null ? source >= 0 : !moved && mismatch is null or "Color" or "RayBounds";
            // Inherit identity only along a verified geometry copy, including a reordered range.
            if (resident)
                target.Tokens[i] = unchanged && count > 0
                    ? (source < grid.Tokens.Length ? grid.Tokens[source] : null) ?? new object()
                    : null;
            if (unchanged)
            {
                grid.Reuse(target, prior, cursor, count, material);
                target.Bounds[i] = oldBounds[source];
                stable++;
                reused += count;
            }
            else
            {
                stages?.Begin();
                var mesh = (MeshDefinition)manifest.Resolve(range.Mesh).Definition;
                var mirrored = range.World.GetDeterminant() < 0;
                var lower = new Vector3(float.PositiveInfinity);
                var upper = new Vector3(float.NegativeInfinity);
                for (int j = 0; j < count; j++)
                {
                    var triangle = Triangle(mesh, range.World, (int)range.Slot.FirstIndex + j * 3, mirrored, material, range.Vertices);
                    target.Triangles[cursor + j] = triangle;
                    Include(triangle, ref lower, ref upper);
                }
                stages?.Transformed();
                grid.Project(target, cursor, count);
                stages?.Projected();
                target.Bounds[i] = new(lower, upper);
            }
            minimum = Vector3.Min(minimum, target.Bounds[i].Minimum);
            maximum = Vector3.Max(maximum, target.Bounds[i].Maximum);
            int group = range.UseRayBounds ? cursor + count : 0;
            if (cacheBoxes)
                group = grid.TrackRayGroup(target, i, group, count, unchanged);
            target.Groups.AsSpan(cursor, count).Fill(group);
            groups |= range.UseRayBounds;
            cursor += count;
            if (lookup == null) prior += (int)(previous.Slot.IndexCount / 3);
            if (incremental || resident)
            {
                target.RangeEnds[i] = cursor;
                target.HasShifts |= prior != cursor;
            }
        }
        var bounds = new RenderBounds(minimum, maximum);
        // Cached spans and CSR offsets use the old origin. Never patch them across a resize.
        if (adaptiveDomain && grid.ShouldCompact(bounds))
        {
            reason = "CompactDomain";
            return null;
        }
        // New ordinals need a new sorted CSR. Keep projected spans, rebuild
        // offsets and group headers, and resume ordinary edits next snapshot.
        var merged = grid.Merge(target, cursor, groups, bounds, ref reason, stages, incremental && lookup == null);
        if (merged == null) return null;
        albedos = materials.OrderBy(entry => entry.Value).Select(entry => entry.Key).ToArray();
        stats = new(stable, reused, cursor - reused, transforms, meshes, slots, vertices, colors, entities, flags, target.Bytes);
        return merged;
    }
}
