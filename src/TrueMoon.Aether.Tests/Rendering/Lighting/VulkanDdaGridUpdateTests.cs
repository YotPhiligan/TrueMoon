using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

public sealed class VulkanDdaGridUpdateTests
{
    [Fact]
    public void AdaptiveDomainRegainsSkylineWithoutFollowingSmallOscillations()
    {
        static DdaTriangle[] Field(float edge) =>
        [
            new(new(-10f, 0, -10f), new(-9f, 0, -10f), new(-10f, 0, -9f), 0),
            new(new(edge, 0, edge), new(edge-.2f, 0, edge), new(edge, 0, edge-.2f), 1)
        ];
        var wide = new VulkanDdaGrid(Field(118), true);
        Assert.Equal(130*130, wide.Columns);
        Assert.Equal(0, wide.SkyWords);
        var nearLimit = VulkanDdaGrid.TakeOwnership(Field(116), true, wide, adaptiveDomain: true);
        Assert.False(nearLimit.Compacted);
        Assert.Equal(wide.Columns, nearLimit.Columns);
        var retained = VulkanDdaGrid.TakeOwnership(Field(112), true, wide);
        Assert.Equal(0, retained.SkyWords);
        var smaller = VulkanDdaGrid.TakeOwnership(Field(112), true, wide, adaptiveDomain: true);
        Assert.True(smaller.Compacted);
        Assert.Equal(124*124*5, smaller.SkyWords);
        Assert.Equal(new VulkanDdaGrid(Field(112), true).PackGeometry(0, out _), smaller.PackGeometry(0, out _));
        var motion = VulkanDdaGrid.TakeOwnership(Field(112.5f), true, smaller, adaptiveDomain: true);
        Assert.False(motion.Compacted);
        Assert.Equal(smaller.CellCount, motion.CellCount);
        var tiny = VulkanDdaGrid.TakeOwnership(Field(3), true, motion, adaptiveDomain: true);
        Assert.True(tiny.Compacted);
        var grown = VulkanDdaGrid.TakeOwnership(Field(118), true, tiny, adaptiveDomain: true);
        Assert.False(grown.Compacted);
        Assert.Equal(wide.PackGeometry(0, out _), grown.PackGeometry(0, out _));
    }

    [Fact]
    public void RayBoundsPreserveFullGeometryAndRefreshAfterMotion()
    {
        DdaTriangle a = new(new(.2f, .2f, .2f), new(.2f, .8f, .2f), new(.2f, .2f, .8f), 1);
        var b = a with { A = new(1.2f, .2f, .2f) };
        var source = Enumerable.Repeat(a, 50).ToArray();
        source[1] = b;
        var ends = new int[source.Length];
        ends.AsSpan(1, 36).Fill(37);
        ends.AsSpan(37).Fill(50);
        var grid = VulkanDdaGrid.TakeOwnership(source, false, null, ends);
        var plain = grid.PackGeometry(0, out _);
        var words = grid.PackGeometry(0, out _, pixelRays: true);
        Assert.Equal(2, grid.RayBoxes);
        Assert.Equal(45, grid.BoxedReferences);
        Assert.Equal(0u, words[words[6]]);
        var box = words[words[6] + 1] & 0x7fffffffu;
        Assert.Equal(1u, words[box]);
        Assert.Equal(32u, words[box + 1]);
        Assert.Equal(1.2f, BitConverter.UInt32BitsToSingle(words[box + 5]));
        Assert.Equal(37u, words[words[words[6] + 37] & 0x7fffffffu]);
        Assert.Equal(1u, words[words[6] + 50]);
        Assert.Equal(plain[(int)plain[7]..], words[(int)words[7]..]);
        Assert.Equal(plain, grid.PackGeometry(0, out _));
        Assert.True(grid.TryUpdate([new(1, a)], grid.GeometryBounds!.Value, out var changed));
        Assert.Equal(1, changed);
        words = grid.PackGeometry(0, out _, pixelRays: true);
        var movedBox = words[words[6] + 1] & 0x7fffffffu;
        Assert.Equal(box - 1, movedBox);
        Assert.Equal(.2f, BitConverter.UInt32BitsToSingle(words[movedBox + 5]));
    }

    [Fact]
    public void CachedRunsSurviveEarlierLodShiftAndInvalidateOnMotionOrRayFlagChange()
    {
        DdaTriangle face = new(new(.2f, .2f, .2f), new(.2f, .8f, .2f), new(.2f, .2f, .8f), 1);
        var moved = face with { A = new(.9f, .2f, .2f) };
        var grid = new VulkanDdaGrid([face, moved]);
        var buffers = new[] { new VulkanDdaGrid.SplitBuffer(), new VulkanDdaGrid.SplitBuffer() };
        for (int step = 0; step < 8; step++)
        {
            int prefix = step % 2 + 1, total = prefix + 50;
            var input = Enumerable.Repeat(face, total).ToArray();
            if (step >= 2) input[^1] = moved;
            bool enabled = step != 5;
            var ends = new int[total];
            if (enabled) ends.AsSpan(prefix).Fill(total);
            var expected = VulkanDdaGrid.TakeOwnership(input, true, grid, ends);
            var target = buffers[step % 2];
            target.Begin(total, 2, grid.CellCount);
            grid.PrepareRayCache(target, 2, true);
            input.CopyTo(target.Triangles, 0);
            grid.Project(target, 0, total);
            target.Groups.AsSpan(0, prefix).Clear();
            int tag = grid.TrackRayGroup(target, 1, enabled ? total : 0, 50, step != 2);
            target.Groups.AsSpan(prefix, 50).Fill(tag);
            string reason = "MotionOnly";
            grid = grid.Merge(target, total, true, expected.GeometryBounds!.Value, ref reason, null)!;
            var stats = new DdaStageTimings { CacheRayBoxes = true };
            Assert.Equal(expected.PackGeometry(0, out _, true), grid.PackGeometry(0, out _, true, stats));
            Assert.Equal(enabled ? 2 : 0, grid.RayBoxes);
            Assert.Equal(step is 1 or 4 or 7 ? 2 : 0, stats.BoxHits);
            Assert.Equal(stats.BoxHits == 2 ? 50 : 0, stats.ReusedBoxReferences);
        }
    }

    [Fact]
    public void FullReferenceBudgetFallsBackToPlainTriangleLists()
    {
        // 16 triangles across 512 * 256 cells occupy all 2^21 references.
        DdaTriangle face = new(new(0, 0, 0), new(512, 0, 0), new(0, 256, 1), 0);
        var grid = VulkanDdaGrid.TakeOwnership(Enumerable.Repeat(face, 16).ToArray(), false, null,
            Enumerable.Repeat(16, 16).ToArray());
        var words = grid.PackGeometry(0, out _, pixelRays: true);
        Assert.Equal(0, grid.RayBoxes);
        Assert.Equal(0, grid.BoxedReferences);
        Assert.Equal(1u << 21, words[7] - words[6]);
        Assert.Equal(0u, words[words[6]]);
        Assert.Equal(15u, words[words[7] - 1]);
    }

    [Theory]
    [InlineData(65536)]
    [InlineData(65537)]
    [InlineData(68288)]
    public void DenseGridKeepsFullIndicesInCellListsAndAfterMotion(int count)
    {
        DdaTriangle first = new(new(.2f, .2f, .2f), new(.2f, .8f, .2f), new(.2f, .2f, .8f), 1);
        DdaTriangle last = new(new(1.2f, .2f, .2f), new(1.2f, .8f, .2f), new(1.2f, .2f, .8f), 7);
        var source = Enumerable.Repeat(first, count).ToArray();
        source[^1] = last;
        var grid = new VulkanDdaGrid(source);
        var words = grid.PackGeometry(0, out var end);
        Assert.Equal(2, grid.CellCount);
        Assert.Equal((uint)(count - 1), words[words[7] - 1]);
        Assert.Equal((uint)(count * 10), (uint)end - words[7]);
        Assert.Equal(7u, words[end - 1]);

        var moved = first with { Material = 8 };
        Assert.True(grid.TryUpdate([new(count - 1, moved)], grid.GeometryBounds!.Value, out var changed));
        Assert.Equal(2, changed);
        Assert.Equal(last, source[^1]);
        Assert.Equal(8, grid.MaterialAt(count - 1));
        Assert.Equal((uint)count, grid.PackGeometry(0, out _)[13]);
    }

    [Fact]
    public void DenseGridStillEnforcesCellAndReferenceBudgets()
    {
        DdaTriangle large = new(new(0, 0, 0), new(512, 0, 0), new(0, 512, 1), 0);
        var overCells = large with { B = new(513, 0, 0) };
        Assert.Contains("Cell budget", Assert.Throws<ArgumentOutOfRangeException>(
            () => new VulkanDdaGrid([overCells])).Message);
        Assert.Contains("Reference budget", Assert.Throws<ArgumentOutOfRangeException>(
            () => new VulkanDdaGrid(Enumerable.Repeat(large, 9).ToArray())).Message);
        Assert.Throws<ArgumentOutOfRangeException>(() => VulkanDdaGrid.ValidateTriangleCount(2_097_153));
    }

    [Fact]
    public void SplitSkylineMatchesReprojectionAtGridPlanesAndIgnoresSpareCapacity()
    {
        DdaTriangle ground = new(new(-3, 0, -2), new(3, 0, -2), new(3, 0, 3), 0);
        DdaTriangle roof = new(new(-1, 4, -1), new(1, 3, 0), new(-1, 2, 1), 1);
        var grid = new VulkanDdaGrid([ground, roof]);
        var buffer = new VulkanDdaGrid.SplitBuffer();
        buffer.Begin(3, 1, grid.CellCount);
        buffer.Triangles[0] = ground;
        buffer.Triangles[1] = roof;
        buffer.Triangles[2] = roof with { A = new(0, 5, 0) };
        grid.Project(buffer, 0, 3);
        string reason = "MotionOnly";
        var split = grid.Merge(buffer, 2, false, grid.GeometryBounds!.Value, ref reason, null);
        Assert.NotNull(split);
        var cached = new float[grid.SkyWords];
        var baseline = new float[grid.SkyWords];
        Assert.Equal(2, split!.WriteSkyline(cached));
        Assert.Equal(0, split.WriteSkyline(baseline, reproject: true));
        Assert.Equal(4f, cached.Max());
        Assert.Equal(baseline.Select(BitConverter.SingleToInt32Bits), cached.Select(BitConverter.SingleToInt32Bits));
    }

    [Fact]
    public void SkyLimitsIncludeAdjacentColumnsAndRecomputeAfterMotion()
    {
        DdaTriangle ground = new(new(-2, 0, -2), new(3, 0, -2), new(3, 0, 3), 0);
        DdaTriangle roof = new(new(.2f, 4, .2f), new(.8f, 4, .2f), new(.2f, 4, .8f), 1);
        var grid = new VulkanDdaGrid([ground, roof]);
        var sky = new float[grid.SkyWords];
        grid.WriteSkyline(sky);
        Assert.Equal(125, sky.Length);
        Assert.Equal(4f, sky[12 * 5]);
        Assert.Equal(4f, sky[11 * 5 + 1]);
        Assert.Equal(4f, sky[13 * 5 + 2]);
        Assert.Equal(4f, sky[7 * 5 + 3]);
        Assert.Equal(4f, sky[17 * 5 + 4]);
        Assert.InRange(sky[10 * 5 + 1], 3.25f, 3.26f);
        Assert.Equal(0f, sky[10 * 5 + 2]);
        Assert.True(grid.TryUpdate([new(1, ground)], new(new(-2, 0, -2), new(3, 0, 3)), out _));
        grid.WriteSkyline(sky);
        Assert.All(sky, h => Assert.Equal(0f, h));
    }

    [Fact]
    public void MovingTrianglesMatchRebuiltCellsAndTriangleOrderAcrossGridPlanes()
    {
        var bounds = new RenderBounds(new(-4, 0, -2), new(6, 3, 5));
        DdaTriangle[] original = [new(bounds.Minimum, new(6, 0, -2), new(-4, 0, 5), 1),
            Panel(-1.5f, 0, 5), Panel(-1.5f, .5f, 6), Panel(1.5f, 1, 2),
            new(bounds.Maximum, new(2, 1, 5), new(6, 1, 2), 3)];
        var grid = new VulkanDdaGrid(original);
        var moved = (DdaTriangle[])original.Clone();
        foreach (var x in new[] { -1.25f, -1, -.75f, 4, .25f, -1.5f })
        {
            moved[1] = Panel(x, 0, 5);
            moved[2] = Panel(x, .5f, 6);
            Assert.True(grid.TryUpdate([new(1, moved[1]), new(2, moved[2])], bounds, out var changedCells));
            if (x == -1.25f) Assert.Equal(0, changedCells);
            else Assert.InRange(changedCells, 1, grid.CellCount - 1);
            Assert.Equal(new VulkanDdaGrid(moved).PackGeometry(0, out _), grid.PackGeometry(0, out _));
        }
    }

    [Fact]
    public void ReservedBorderAllowsMovementPastTheOriginalGeometryBounds()
    {
        var closed = Panel(-1.5f, 0, 3);
        var open = Panel(-4.25f, 0, 3);
        var floor = new DdaTriangle(new(-4, 0, -2), new(6, 0, -2), new(-4, 0, 5), 1);
        var grid = new VulkanDdaGrid([closed, floor], reserveMotionCells: true);
        var rebuilt = new VulkanDdaGrid([open, floor], reserveMotionCells: true, previous: grid);
        var bounds = rebuilt.GeometryBounds!.Value;

        Assert.True(grid.TryUpdate([new(0, open)], bounds, out var changedCells));

        Assert.Equal(-4.25f, grid.GeometryBounds!.Value.Minimum.X);
        Assert.InRange(changedCells, 1, grid.CellCount - 1);
        Assert.Equal(rebuilt.PackGeometry(0, out _), grid.PackGeometry(0, out _));
    }

    [Fact]
    public void ExchangingTrianglesBetweenCellsKeepsTheirOriginalIndices()
    {
        var left = Panel(-1.5f, 0, 3);
        var right = Panel(1.5f, 0, 5);
        var floor = new DdaTriangle(new(-4, 0, -2), new(6, 0, -2), new(-4, 0, 5), 1);
        var grid = new VulkanDdaGrid([left, floor, right]);
        DdaTriangle[] reordered = [right with { Material = left.Material }, floor, left with { Material = right.Material }];

        Assert.True(grid.TryUpdate([new(0, reordered[0]), new(2, reordered[2])], grid.GeometryBounds!.Value, out var changedCells));

        Assert.Equal(12, changedCells);
        Assert.Equal(new VulkanDdaGrid(reordered).PackGeometry(0, out _), grid.PackGeometry(0, out _));
    }

    [Fact]
    public void MovingBeyondTheGridRequiresARebuildAndKeepsTheOriginalData()
    {
        var start = Panel(.25f, 0, 5);
        var grid = new VulkanDdaGrid([start]);
        var before = grid.PackGeometry(0, out _);
        var moved = Panel(1.25f, 0, 5);
        var (minimum, maximum) = VulkanDdaGrid.Bounds(moved);
        Assert.False(grid.TryUpdate([new(0, moved)], new(minimum, maximum), out var changedCells));
        Assert.Equal(0, changedCells);
        Assert.Equal(before, grid.PackGeometry(0, out _));
    }

    private static DdaTriangle Panel(float x, float y, int material) =>
        new(new(x, y, .25f), new(x, y + 1.5f, .25f), new(x, y, 2.5f), material);
}
