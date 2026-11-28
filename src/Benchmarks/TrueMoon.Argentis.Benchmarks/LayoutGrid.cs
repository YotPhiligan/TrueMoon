using TrueMoon.Argentis;
using TrueMoon.Argentis.Layout;

namespace TrueMoon.Argentis.Benchmarks;

/// <summary>
/// The same form in two shapes: a <see cref="Grid"/> resolving its own tracks, and the manual layout an
/// application writes today with nested stacks and an explicit width per cell. Sizes are cells, four per row, so
/// both scenes own the identical leaves and the pair prices what the container does per cell. The grid shape is
/// UIA4.12 stage A; the manual shape is the comparator the baseline reads it against.
/// </summary>
internal static class GridScene
{
    public const int CellsPerRow = 4;
    public const float ColumnSpacing = 6, RowSpacing = 2;
    public const float LabelColumn = 180, ValueColumn = 96, UnitColumn = 48;

    /// <summary>The width the manual shape must give its starred column so both scenes arrange the same cells.</summary>
    public static float ManualStarWidth(float available) =>
        available - LabelColumn - ValueColumn - UnitColumn - (CellsPerRow - 1) * ColumnSpacing;

    public static int Rows(int cells) => cells / CellsPerRow;

    public static Grid BuildGrid(int cells)
    {
        var grid = new Grid { ColumnSpacing = ColumnSpacing, RowSpacing = RowSpacing };
        grid.SetColumns([GridLength.Pixel(LabelColumn), GridLength.Star(), GridLength.Pixel(ValueColumn), GridLength.Pixel(UnitColumn)]);
        for (var row = 0; row < Rows(cells); row++) grid.AddRow(GridLength.Auto);
        for (var cell = 0; cell < cells; cell++)
            grid.Cell(cell / CellsPerRow, cell % CellsPerRow, Leaf(cell));
        return grid;
    }

    public static VStack BuildManual(int cells)
    {
        var root = new VStack { Spacing = RowSpacing };
        var star = ManualStarWidth(HeadlessSurface.Width);
        for (var row = 0; row < Rows(cells); row++)
        {
            var line = new HStack { Spacing = ColumnSpacing };
            for (var column = 0; column < CellsPerRow; column++)
            {
                var leaf = Leaf(row * CellsPerRow + column);
                leaf.Width = column switch { 0 => LabelColumn, 1 => star, 2 => ValueColumn, _ => UnitColumn };
                line.Add(leaf);
            }

            root.Add(line);
        }

        return root;
    }

    /// <summary>One label per row and fixed editor leaves, the shape an inspector property block has.</summary>
    private static Element Leaf(int cell) =>
        cell % CellsPerRow == 0 ? new Text("field-" + cell.ToStringInvariant()) : new SizedElement();
}

internal abstract class LayoutGridCase : IUiCase
{
    protected readonly FixedTextLayout Text = new();
    protected Element Root = null!;
    protected float Width = HeadlessSurface.Width;

    protected abstract Element Create();
    protected abstract void Reflow();

    public virtual void Setup()
    {
        Root = Create();
        Root.Measure(Scene.Available, Text);
        Root.Arrange(Scene.Slot);
    }

    public void Run()
    {
        Width = Width == HeadlessSurface.Width ? HeadlessSurface.Width - 100 : HeadlessSurface.Width;
        Reflow();
    }

    public virtual void Cleanup() => Root.Dispose();
}

internal sealed class GridMeasureRepeat(int cells) : LayoutGridCase
{
    protected override Element Create() => GridScene.BuildGrid(cells);
    protected override void Reflow()
    {
        Root.Invalidate(Invalidation.Layout);
        Root.Measure(Scene.Available, Text);
    }
}

internal sealed class ManualMeasureRepeat(int cells) : LayoutGridCase
{
    protected override Element Create() => GridScene.BuildManual(cells);
    protected override void Reflow()
    {
        Root.Invalidate(Invalidation.Layout);
        Root.Measure(Scene.Available, Text);
    }
}

internal sealed class SharedGroupResolve(int cells, bool grouped) : LayoutGridCase
{
    protected override Element Create()
    {
        var rows = new VStack();
        for (var index = 0; index < GridScene.Rows(cells); index++)
        {
            var row = new Grid();
            row.AddRow(GridLength.Auto);
            var labels = row.AddColumn(GridLength.Auto, minimum: grouped ? 0 : 48);
            if (grouped) labels.SharedSizeGroup = "Label";
            row.AddColumn(GridLength.Star());
            row.AddColumn(GridLength.Pixel(96));
            row.AddColumn(GridLength.Pixel(48));
            row.Cell(0, 0, new SizedElement { Width = index % 2 == 0 ? 48 : 32 });
            for (var column = 1; column < GridScene.CellsPerRow; column++)
                row.Cell(0, column, new SizedElement());
            rows.Add(row);
        }

        var scope = new SharedSizeScope();
        scope.SetContent(rows);
        return scope;
    }

    protected override void Reflow()
    {
        Root.Invalidate(Invalidation.Layout);
        Root.Measure(Scene.Available with { Width = Width }, Text);
    }
}

internal sealed class GridArrangeAfterLeafEdit(int cells) : LayoutGridCase
{
    private bool _alternate;
    private Text _leaf = null!;

    protected override Element Create() => GridScene.BuildGrid(cells);
    public override void Setup()
    {
        base.Setup();
        _leaf = (Text)((Grid)Root).Items[0];
    }

    protected override void Reflow()
    {
        _leaf.Value = _alternate ? "edit-a" : "edit-b";
        _alternate = !_alternate;
        Root.Measure(Scene.Available, Text);
        Root.Arrange(Scene.Slot);
    }
}

internal sealed class ManualArrangeAfterLeafEdit(int cells) : LayoutGridCase
{
    private bool _alternate;
    private Text _leaf = null!;

    protected override Element Create() => GridScene.BuildManual(cells);
    public override void Setup()
    {
        base.Setup();
        _leaf = (Text)((HStack)((VStack)Root).Items[0]).Items[0];
    }

    protected override void Reflow()
    {
        _leaf.Value = _alternate ? "edit-a" : "edit-b";
        _alternate = !_alternate;
        Root.Measure(Scene.Available, Text);
        Root.Arrange(Scene.Slot);
    }
}

/// <summary>A width change that every starred column has to follow; the manual shape rewrites one width per row.</summary>
internal sealed class GridStarRemeasure(int cells) : LayoutGridCase
{
    protected override Element Create() => GridScene.BuildGrid(cells);
    protected override void Reflow()
    {
        var available = new Size(Width, HeadlessSurface.Height);
        Root.Invalidate(Invalidation.Layout);
        Root.Measure(available, Text);
        Root.Arrange(new Rect(0, 0, Width, HeadlessSurface.Height));
    }
}

internal sealed class ManualStarRemeasure(int cells) : LayoutGridCase
{
    protected override Element Create() => GridScene.BuildManual(cells);
    protected override void Reflow()
    {
        var star = GridScene.ManualStarWidth(Width);
        var available = new Size(Width, HeadlessSurface.Height);
        foreach (var line in ((VStack)Root).Items)
        {
            var starred = ((HStack)line).Items[1];
            if (starred.Width != star) starred.Width = star;
            line.Measure(available, Text);
        }

        Root.Measure(available, Text);
        Root.Arrange(new Rect(0, 0, Width, HeadlessSurface.Height));
    }
}

/// <summary>Build and release only: the placement the container writes per cell, without any layout pass.</summary>
internal sealed class GridBuildScene(int cells) : IUiCase
{
    private bool _sink;
    public void Setup() { }
    public void Run()
    {
        var grid = GridScene.BuildGrid(cells);
        _sink = grid.Items.Count == cells;
        grid.Dispose();
    }
    public void Cleanup() { }
}

internal sealed class ManualBuildScene(int cells) : IUiCase
{
    private bool _sink;
    public void Setup() { }
    public void Run()
    {
        var root = GridScene.BuildManual(cells);
        _sink = root.Items.Count == GridScene.Rows(cells);
        root.Dispose();
    }
    public void Cleanup() { }
}
