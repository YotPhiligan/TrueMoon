using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

public sealed class VulkanDdaCellListTests
{
    private static DdaTriangle Face(float x, float width = .25f) =>
        new(new(x, .2f, .2f), new(x, .8f, .2f), new(x + width, .2f, .8f), 1);

    [Fact]
    public void ShortWindowsPreserveEveryPossibleRunStartAndTail()
    {
        foreach (int length in new[] { 11, 12, 13, 31, 32, 33, 43, 44, 64, 71 })
        for (int prefix = 0; prefix <= 23; prefix++)
        {
            int end = prefix + length;
            var input = Enumerable.Repeat(Face(.2f), end + 19).ToArray();
            int[] tags = new int[input.Length];
            if (prefix % 2 == 1) tags.AsSpan(0, prefix).Fill(prefix);
            tags.AsSpan(prefix, length).Fill(end);
            tags.AsSpan(end + 1).Fill(tags.Length);
            var grid = VulkanDdaGrid.TakeOwnership(input, false, null, tags);
            var packet = grid.PackGeometry(0, out _, true);
            Assert.Equal(packet, grid.PackGeometry(0, out _, true, skipShortGroups: true));
        }
    }

    [Fact]
    public void MembershipChangesIncludeSwapsButExcludeOverlappingCells()
    {
        DdaTriangle a = Face(.2f), b = Face(1.2f), c = Face(2.2f);
        var run = new Sequence([a, b, c]);
        run.Step([a, b, c]);
        var swap = run.Step([b, a, c]);
        Assert.Equal(2, swap.ChangedLists);
        Assert.Equal(4, swap.MembershipChanges);
        Assert.Equal(1, swap.CopiedReferences);
        var still = run.Step([b, Face(.3f), c]);
        Assert.Equal(0, still.ChangedLists);
        Assert.Equal(3, still.CopiedReferences);
        var extend = run.Step([b, Face(.3f, .7f), c]);
        Assert.Equal(1, extend.ChangedLists);
        Assert.Equal(1, extend.MembershipChanges);
        var shrink = run.Step([b]);
        Assert.Equal(3, shrink.ChangedLists);
        Assert.Equal(3, shrink.MembershipChanges);
    }

    [Fact]
    public void AlternatingSparseAndDenseEditsMatchFullPacketsAcrossLodShifts()
    {
        var a = Face(.2f);
        var b = Face(1.2f);
        var before = Enumerable.Repeat(a, 2200).Append(b).Append(Face(2.2f)).ToArray();
        var run = new Sequence(before);
        run.Step(before);
        var after = Enumerable.Repeat(b, 2201).Append(Face(2.2f)).ToArray();
        var dense = run.Step(after);
        Assert.True(dense.DenseFill);
        Assert.Equal(2, dense.ChangedLists);
        Assert.Equal(1, dense.CopiedReferences);
        Assert.False(run.Step(after).DenseFill);
        var random = new Random(26);
        for (int frame = 0; frame < 40; frame++)
        {
            int n = random.Next(100, 450);
            var input = Enumerable.Range(0, n).Select(i =>
                Face(random.Next(3) + .1f, random.Next(3) * .5f)).ToArray();
            run.Step(input);
        }
    }

    [Fact]
    public void ReindexHandlesEmptyRangesAndOffsetsThatCancelBeforeTheEnd()
    {
        var a = Face(.2f);
        var b = Face(1.2f);
        var c = Face(2.2f);
        var run = new Sequence([a, b, c]);
        run.Step([a, b, c], [1, 1, 2, 3]);
        var moved = run.Step([a, a, b], [1, 2, 3, 3]);
        Assert.True(moved.Remapped);
        Assert.Equal(2, moved.ChangedLists);
        Assert.Equal(2, moved.MembershipChanges);
        Assert.Equal(1, moved.CopiedReferences);
        var restored = run.Step([a, b, c], [1, 1, 2, 3]);
        Assert.True(restored.Remapped);
        Assert.Equal(2, restored.MembershipChanges);
        var random = new Random(2601);
        for (int tick = 0; tick < 60; tick++)
        {
            var ends = new int[24];
            var input = new List<DdaTriangle>();
            for (int group = 0; group < ends.Length; group++)
            {
                int n = random.Next(0, 29);
                for (int j = 0; j < n; j++)
                    input.Add(Face(random.Next(3) + .1f, random.Next(3) * .5f));
                ends[group] = input.Count;
            }
            run.Step(input.ToArray(), ends);
        }
    }

    [Fact]
    public void EarlierLodReindexesThousandsOfReferencesWithoutRebuildingTheTail()
    {
        var a = Face(.2f);
        var b = Face(1.2f);
        var tail = Enumerable.Repeat(b, 8192).ToArray();
        DdaTriangle[] original = [a, .. tail];
        DdaTriangle[] expanded = [a, a, .. tail];
        var run = new Sequence(original);
        run.Step(original, [1, original.Length]);
        var grow = run.Step(expanded, [2, expanded.Length]);
        Assert.True(grow.Remapped);
        Assert.False(grow.DenseFill);
        Assert.Equal(1, grow.ChangedLists);
        Assert.Equal(1, grow.MembershipChanges);
        Assert.Equal(tail.Length, grow.CopiedReferences);
        var shrink = run.Step(original, [1, original.Length]);
        Assert.True(shrink.Remapped);
        Assert.Equal(1, shrink.MembershipChanges);
        Assert.Equal(tail.Length, shrink.CopiedReferences);
    }

    [Fact]
    public void DenseScatterWithReindexLeavesCleanCellIntact()
    {
        var a = Face(.2f);
        var b = Face(1.2f);
        var c = Face(2.2f);
        DdaTriangle[] original = [.. Enumerable.Repeat(a, 2200), c];
        var run = new Sequence(original);
        run.Step(original, [2200, 2201]);
        var grow = run.Step([.. Enumerable.Repeat(b, 2201), c], [2201, 2202]);
        Assert.True(grow.Remapped);
        Assert.True(grow.DenseFill);
        Assert.Equal(2, grow.ChangedLists);
        Assert.Equal(4401, grow.MembershipChanges);
        Assert.Equal(1, grow.CopiedReferences);
    }

    [Fact]
    public void PacketCacheRepairsHeightWithoutMembershipChangesAndKeepsBoxesUnmodified()
    {
        var input = Enumerable.Repeat(Face(.2f), 48).ToArray();
        var run = new Sequence(input);
        run.Step(input);
        Assert.Equal(48, run.Updates);
        run.Step(input);
        Assert.Equal(0, run.Updates);
        input[0] = input[0] with { B = new(.2f, .95f, .2f) };
        Assert.Equal(0, run.Step(input).ChangedLists);
        Assert.Equal(1, run.Updates);
        input[0] = input[0] with { B = new(.2f, .97f, .2f) };
        run.Step(input);
        Assert.Equal(0, run.Updates);
    }

    [Fact]
    public void PacketCacheRepairsRetainedPredecessorFlagsAcrossBothAxes()
    {
        var a = new DdaTriangle(new(.2f,.1f,.2f), new(1.7f,.1f,1.7f), new(1.6f,.2f,1.6f), 1);
        var b = a with { A = new(1.2f,.1f,1.2f) };
        var run = new Sequence([a]);
        run.Step([a]);
        Assert.Equal(4, run.Updates);
        run.Step([b]);
        Assert.Equal(1, run.Updates);
        run.Step([a]);
        Assert.Equal(4, run.Updates);
    }

    private sealed class Sequence(DdaTriangle[] initial)
    {
        private VulkanDdaGrid _grid = new(initial, true);
        private readonly VulkanDdaGrid.SplitBuffer[] _buffers = [new(), new()];
        private int _step;
        internal int Updates { get; private set; }

        private int[] _ends = [];

        internal DdaStageTimings Step(DdaTriangle[] input, int[]? ends = null)
        {
            var target = _buffers[_step++ % 2];
            target.Begin(input.Length, 0, _grid.CellCount);
            target.RangeEnds = ends ?? [];
            target.HasShifts = !_ends.SequenceEqual(target.RangeEnds);
            _ends = target.RangeEnds;
            input.CopyTo(target.Triangles, 0);
            _grid.Project(target, 0, input.Length);
            for (int i = 0; i < input.Length; i++)
                target.Groups[i] = Math.Min((i / 47 + 1) * 47, input.Length);
            var expected = VulkanDdaGrid.TakeOwnership(input, true, _grid, target.Groups[..input.Length]);
            var stats = new DdaStageTimings();
            string reason = "MotionOnly";
            _grid = _grid.Merge(target, input.Length, true, expected.GeometryBounds!.Value, ref reason, stats, incremental: true)!;
            Assert.Equal(expected.PackGeometry(0, out _, true), _grid.PackGeometry(0, out _, true, stats, skipShortGroups: true));
            Assert.Equal(expected.PackGeometry(0, out _), _grid.PackGeometry(0, out _));
            var packet = expected.PackGeometry(0, out _, true, packetCull: true);
            Assert.Equal(packet, _grid.PackGeometry(0, out _, true, skipShortGroups: true, packetCull: true));
            Assert.Equal(packet, _grid.PackGeometry(0, out _, true, packetCull: true));
            Updates = target.PacketUpdates;
            return stats;
        }
    }
}
