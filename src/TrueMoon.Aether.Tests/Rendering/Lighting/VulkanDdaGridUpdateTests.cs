using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

public sealed class VulkanDdaGridUpdateTests
{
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
