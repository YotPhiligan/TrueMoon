using TrueMoon.Aether.Rendering;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal sealed partial class VulkanDdaGrid
{
    // Bounded scratch, shared by successive snapshots of the same domain.
    // The CPU and GPU always read a normal, fully compacted CSR.
    internal readonly record struct CellEdit(int Before, int Insert, int Next);

    internal sealed class CellEdits(int cells)
    {
        internal const int Limit = 4096;
        internal readonly int[] Heads = new int[cells];
        internal readonly CellEdit[] Nodes = new CellEdit[Limit + 1];
        internal int[] Shifts = [];
        internal int Bytes => (Heads.Length + Nodes.Length * 3 + Shifts.Length) * sizeof(int);
    }

    private VulkanDdaGrid? MergeChanges(SplitBuffer target, int count, bool groups, RenderBounds bounds,
        ref string reason, DdaStageTimings? stages)
    {
        var edits = target.Edits = _split!.Edits ?? new CellEdits(CellCount);
        var heads = edits.Heads;
        var nodes = edits.Nodes;
        Array.Clear(heads);
        var delta = target.Counts;
        int changes = 0, total = _offsets[^1];
        bool packet = _split.PacketValid;
        var prior = _split.Cells;
        var current = target.Cells;

        // Pair triangles by ordinal inside each range. A LOD change shifts
        // subsequent IDs without necessarily changing their cell membership.
        // Compare actual spans even for paired triangles from different meshes.
        bool remap = target.HasShifts && target.RangeEnds.Length == _split.RangeEnds.Length;
        if (remap && edits.Shifts.Length < _triangleCount)
            edits.Shifts = new int[Math.Min(MaximumReferences, _triangleCount + _triangleCount / 8)];
        int[]? shifts = remap ? edits.Shifts : null;
        int oldEnd = _triangleCount, newEnd = count;
        // Prepend events in reverse so additions at an old range boundary
        // precede edits to the next range, including for zero-length ranges.
        for (int range = remap ? target.RangeEnds.Length - 1 : 0; range >= 0; range--)
        {
            int oldStart = range == 0 ? 0 : _split.RangeEnds[range - 1];
            int newStart = range == 0 ? 0 : target.RangeEnds[range - 1];
            int common = Math.Min(oldEnd - oldStart, newEnd - newStart);
            if (shifts != null) shifts.AsSpan(oldStart, common).Fill(newStart - oldStart);
            for (int i = oldEnd - 1; i >= oldStart + common; i--) Record(prior[i], i, -1, null);
            for (int j = newEnd - 1; j >= newStart + common; j--)
            {
                if (total > 2 * MaximumReferences) { reason = "ReferenceBudget"; return null; }
                Record(current[j], oldEnd, j, null);
            }
            for (int local = common - 1; local >= 0; local--)
            {
                int i = oldStart + local, j = newStart + local;
                ref readonly var a = ref prior[i];
                ref readonly var b = ref current[j];
                if (packet && (_split.Heights[i] != target.Heights[j] ||
                    a.Begin.X != b.Begin.X || a.Begin.Z != b.Begin.Z))
                    target.Repairs.Add((i, j));
                if (a.Begin == b.Begin && a.End == b.End) continue;
                // At most the entire previous CSR can still be removed.
                if (total > 2 * MaximumReferences) { reason = "ReferenceBudget"; return null; }
                Record(a, i, -1, b);
                Record(b, i, j, a);
            }
            oldEnd = oldStart;
            newEnd = newStart;
        }
        if (total > MaximumReferences) { reason = "ReferenceBudget"; return null; }
        stages?.Counted();
        if (target.References.Length < total)
            target.References = new int[Math.Min(MaximumReferences, total + total / 8)];
        if (packet) target.ReservePacket();
        var destination = target.References;
        var offsets = target.Offsets;
        int shift = 0, cleanStart = 0, changed = 0, copied = 0;
        // A zero length delta alone does not imply equality (e.g. swapping two IDs).
        // Copy consecutive unmodified lists in one block, even after an offset shift.
        for (int cell = 0; cell < heads.Length; cell++)
        {
            if (heads[cell] != 0)
            {
                CopyThrough(_offsets[cell]);
                cleanStart = _offsets[cell + 1];
                shift += delta[cell];
                changed++;
            }
            offsets[cell + 1] = _offsets[cell + 1] + shift;
        }
        CopyThrough(_offsets[^1]);
        stages?.Indexed();
        if (changes <= CellEdits.Limit)
        {
            if (changes != 0)
                for (int cell = 0; cell < heads.Length; cell++)
                    if (heads[cell] != 0)
                        PatchCell(cell, heads[cell], nodes, target, offsets[cell], shifts);
        }
        else
        {
            // Dense motion can exhaust the edit log. Counts and dirty flags are
            // still exact. Scatter only into the affected lists, in index order.
            for (int cell = 0; cell < heads.Length; cell++)
                if (heads[cell] != 0) delta[cell] = offsets[cell];
            for (int i = 0; i < count; i++)
            {
                var (begin, end) = current[i];
                for (int z = begin.Z; z <= end.Z; z++)
                    for (int y = begin.Y; y <= end.Y; y++)
                    {
                        int cell = CellIndex(begin.X, y, z);
                        for (int x = begin.X; x <= end.X; x++, cell++)
                            if (heads[cell] != 0)
                            {
                                int at = delta[cell]++;
                                destination[at] = i;
                                if (packet) SetPacketEntry(target, cell, i, at);
                            }
                    }
            }
        }
        if (packet) RepairPacket(target, changes > CellEdits.Limit, heads);
        target.ChangedLists = changed;
        if (stages != null)
        {
            stages.Filled(total);
            stages.ChangedLists = changed;
            stages.CopiedReferences = copied;
            stages.MembershipChanges = changes;
            stages.DenseFill = changes > CellEdits.Limit;
            stages.Remapped = remap;
            stages.CellScratchBytes = edits.Bytes + (target.RangeEnds.Length + _split.RangeEnds.Length) * sizeof(int);
        }
        return new(this, target, count, groups, bounds);

        void CopyThrough(int end)
        {
            int length = end - cleanStart;
            if (length == 0) return;
            CopyList(cleanStart, length, target, cleanStart + shift, shifts);
            copied += length;
        }

        void Record(in CellRange span, int before, int insert, CellRange? overlap)
        {
            int step = insert < 0 ? -1 : 1;
            var (begin, end) = span;
            for (int z = begin.Z; z <= end.Z; z++)
                for (int y = begin.Y; y <= end.Y; y++)
                {
                    int cell = CellIndex(begin.X, y, z);
                    for (int x = begin.X; x <= end.X; x++, cell++)
                    {
                        if (overlap.HasValue && overlap.GetValueOrDefault().Contains(x, y, z)) continue;
                        delta[cell] += step;
                        total += step;
                        if (++changes <= CellEdits.Limit) nodes[changes] = new(before, insert, heads[cell]);
                        heads[cell] = changes;
                    }
                }
        }
    }

    private void CopyList(int start, int length, SplitBuffer buffer, int output, int[]? shifts)
    {
        var source = _references.AsSpan(start, length);
        var target = buffer.References.AsSpan(output, length);
        if (shifts == null)
        {
            source.CopyTo(target);
            if (_split!.PacketValid) _split.Packet.AsSpan(start, length).CopyTo(buffer.Packet.AsSpan(output));
        }
        else
            for (int i = 0; i < source.Length; i++)
            {
                int id = source[i];
                target[i] = id + shifts[id];
                if (_split!.PacketValid)
                    buffer.Packet[output + i] = (_split.Packet[start + i] & ~0x1fffffu) | (uint)target[i];
            }
    }

    private void PatchCell(int cell, int head, CellEdit[] edits, SplitBuffer buffer, int output, int[]? shifts)
    {
        int input = _offsets[cell], end = _offsets[cell + 1];
        while (head != 0)
        {
            var (before, insert, next) = edits[head];
            int start = input;
            while (input < end && _references[input] < before) input++;
            if (input > start)
            {
                CopyList(start, input - start, buffer, output, shifts);
                output += input - start;
            }
            if (insert < 0) input++;
            else
            {
                if (_split!.PacketValid) SetPacketEntry(buffer, cell, insert, output);
                buffer.References[output++] = insert;
            }
            head = next;
        }
        CopyList(input, end - input, buffer, output, shifts);
    }
}
