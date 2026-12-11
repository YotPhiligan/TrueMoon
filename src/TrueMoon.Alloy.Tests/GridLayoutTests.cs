using TrueMoon.Argentis;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Alloy.Runtime;
using Xunit;

namespace TrueMoon.Alloy.Tests;

/// <summary>UIA4.12 stage A: the track, span and placement contract of <see cref="Grid"/>.</summary>
public sealed class GridLayoutTests
{
    private static readonly ITextLayoutService TextLayout = new FixedTextLayout();

    [Fact]
    public void Grid_AutoPixelAndStarTracks_ResolveAgainstTheMeasureConstraint()
    {
        using var grid = new Grid { ColumnSpacing = 6, RowSpacing = 4 };
        grid.SetColumns([GridLength.Auto, GridLength.Pixel(40), GridLength.Star()]);
        grid.SetRows([GridLength.Auto, GridLength.Auto]);
        var label = new SizedElement(30, 20);
        var fixedWidth = new SizedElement(50, 12);
        var tall = new SizedElement(10, 30);
        var secondRow = new SizedElement(25, 15);
        grid.Cell(0, 0, label).Cell(0, 1, fixedWidth).Cell(0, 2, tall).Cell(1, 0, secondRow);

        grid.Measure(new Size(200, 100), TextLayout);
        Assert.Equal(new Size(200, 49), grid.DesiredSize);
        grid.Arrange(new Rect(0, 0, 200, 100));

        Assert.Equal(new Rect(0, 0, 30, 30), label.Bounds);
        Assert.Equal(new Rect(36, 0, 40, 30), fixedWidth.Bounds);
        Assert.Equal(new Rect(82, 0, 118, 30), tall.Bounds);
        Assert.Equal(new Rect(0, 34, 30, 15), secondRow.Bounds);
    }

    [Fact]
    public void Grid_StarTracksShareProportionallyAndMoveExcessToTheUnboundedOnes()
    {
        using var grid = new Grid();
        grid.SetColumns("1*, 2*");
        grid.SetRows("1*");
        grid.Columns[0].Maximum = 60;
        var first = new SizedElement(10, 10);
        var second = new SizedElement(10, 10);
        grid.Cell(0, 0, first).Cell(0, 1, second);

        grid.Measure(new Size(300, 100), TextLayout);
        grid.Arrange(new Rect(0, 0, 300, 100));

        Assert.Equal(new Rect(0, 0, 60, 100), first.Bounds);
        Assert.Equal(new Rect(60, 0, 240, 100), second.Bounds);
    }

    [Fact]
    public void Grid_StarTrackOnAnOpenAxisStaysAtItsMinimum()
    {
        using var grid = new Grid();
        grid.SetColumns([GridLength.Star()]);
        grid.SetRows([GridLength.Star()]);
        var child = new SizedElement(40, 70);
        grid.Cell(0, 0, child);

        grid.Measure(new Size(200, float.PositiveInfinity), TextLayout);
        grid.Arrange(new Rect(0, 0, 200, grid.DesiredSize.Height));
        Assert.Equal(new Size(200, 0), grid.DesiredSize);
        Assert.Equal(new Rect(0, 0, 200, 0), child.Bounds);

        // The scroll axis of a ScrollViewer is open, so a starred row declares the floor it keeps there.
        grid.Rows[0].Minimum = 12;
        grid.Measure(new Size(200, float.PositiveInfinity), TextLayout);
        grid.Arrange(new Rect(0, 0, 200, grid.DesiredSize.Height));
        Assert.Equal(new Size(200, 12), grid.DesiredSize);
        Assert.Equal(new Rect(0, 0, 200, 12), child.Bounds);
    }

    [Fact]
    public void Grid_AxisSmallerThanItsContent_KeepsFixedTracksAndOverflows()
    {
        using var grid = new Grid();
        grid.SetColumns("Auto, 1*");
        grid.Columns[1].Minimum = 20;
        grid.SetRows([GridLength.Auto]);
        var wide = new SizedElement(100, 20);
        var narrow = new SizedElement(10, 20);
        grid.Cell(0, 0, wide).Cell(0, 1, narrow);

        grid.Measure(new Size(60, 100), TextLayout);
        grid.Arrange(new Rect(0, 0, 60, 100));

        Assert.Equal(120, grid.DesiredSize.Width);
        Assert.Equal(new Rect(0, 0, 100, 20), wide.Bounds);
        Assert.Equal(new Rect(100, 0, 20, 20), narrow.Bounds);
    }

    [Fact]
    public void Grid_SpanAcrossAutomaticTracks_GrowsThemAndRespectsTheirMaximum()
    {
        using var grid = new Grid { ColumnSpacing = 10 };
        grid.SetColumns([GridLength.Auto, GridLength.Auto]);
        grid.SetRows([GridLength.Auto]);
        grid.Columns[1].Maximum = 40;
        var wide = new SizedElement(100, 10);
        var single = new SizedElement(30, 5);
        grid.Cell(0, 0, 1, 2, wide).Cell(0, 1, single);

        grid.Measure(new Size(200, 100), TextLayout);
        grid.Arrange(new Rect(0, 0, 200, 100));

        Assert.Equal(100, grid.DesiredSize.Width);
        Assert.Equal(new Rect(0, 0, 100, 10), wide.Bounds);
        Assert.Equal(new Rect(60, 0, 40, 10), single.Bounds);
    }

    [Fact]
    public void Grid_SpanOverFixedTracks_KeepsThemAndOverflowsTheGrid()
    {
        using var grid = new Grid { ColumnSpacing = 8 };
        grid.SetColumns([GridLength.Pixel(40), GridLength.Pixel(40)]);
        grid.SetRows([GridLength.Auto, GridLength.Auto]);
        var wide = new SizedElement(120, 10);
        var bottom = new SizedElement(10, 5);
        grid.Cell(0, 0, 1, 2, wide).Cell(1, 0, bottom);

        grid.Measure(new Size(200, 100), TextLayout);
        grid.Arrange(new Rect(0, 0, 200, 100));

        Assert.Equal(88, grid.DesiredSize.Width);
        Assert.Equal(new Rect(0, 0, 88, 10), wide.Bounds);
        Assert.Equal(new Rect(0, 10, 40, 5), bottom.Bounds);
    }

    [Fact]
    public void Grid_AutomaticTrackClampsToItsMaximum()
    {
        using var grid = new Grid();
        grid.SetColumns([GridLength.Auto]);
        grid.SetRows([GridLength.Auto]);
        grid.Columns[0].Maximum = 20;
        var child = new SizedElement(90, 30);
        grid.Cell(0, 0, child);

        grid.Measure(new Size(200, 100), TextLayout);
        grid.Arrange(new Rect(0, 0, 200, 100));

        Assert.Equal(20, grid.DesiredSize.Width);
        Assert.Equal(new Rect(0, 0, 20, 30), child.Bounds);
    }

    [Fact]
    public void Grid_HiddenCellLeavesItsTrackSizeAndGetsNoSlot()
    {
        using var grid = new Grid();
        grid.SetColumns([GridLength.Auto]);
        grid.SetRows([GridLength.Auto]);
        var visible = new SizedElement(30, 20);
        var hidden = new SizedElement(500, 500) { IsVisible = false };
        grid.Cell(0, 0, visible).Cell(0, 0, hidden);

        grid.Measure(new Size(200, 100), TextLayout);
        grid.Arrange(new Rect(0, 0, 200, 100));

        Assert.Equal(new Size(30, 20), grid.DesiredSize);
        Assert.Equal(new Rect(0, 0, 30, 20), visible.Bounds);
        Assert.Equal(default, hidden.Bounds);
    }

    [Fact]
    public void Grid_OverlappingCellsShareTheirSlotAndPaintInChildOrder()
    {
        using var grid = new Grid();
        grid.SetColumns([GridLength.Auto]);
        grid.SetRows([GridLength.Auto]);
        var under = new SizedElement(30, 20);
        var over = new SizedElement(10, 10);
        grid.Cell(0, 0, under).Cell(0, 0, over);

        grid.Measure(new Size(200, 100), TextLayout);
        grid.Arrange(new Rect(0, 0, 200, 100));

        Assert.Equal(new Rect(0, 0, 30, 20), under.Bounds);
        Assert.Equal(new Rect(0, 0, 30, 20), over.Bounds);
        Assert.Equal([under, over], grid.Items.ToArray());
    }

    [Fact]
    public void Grid_MarginAndAlignmentStayWithTheChild()
    {
        using var grid = new Grid();
        grid.SetColumns([GridLength.Auto]);
        grid.SetRows([GridLength.Auto]);
        var child = new SizedElement(30, 10) { Margin = new Thickness(5), HorizontalAlignment = LayoutAlignment.Start };
        grid.Cell(0, 0, child);

        grid.Measure(new Size(200, 100), TextLayout);
        grid.Arrange(new Rect(0, 0, 200, 100));

        Assert.Equal(40, grid.DesiredSize.Width);
        Assert.Equal(new Rect(5, 5, 30, 10), child.Bounds);
    }

    [Fact]
    public void Grid_StarTracksFollowASlotLargerThanTheMeasureConstraint()
    {
        using var grid = new Grid();
        grid.SetColumns("1*");
        grid.SetRows("1*");
        var child = new SizedElement(10, 10);
        grid.Cell(0, 0, child);

        grid.Measure(new Size(100, 100), TextLayout);
        grid.Arrange(new Rect(0, 0, 300, 200));

        Assert.Equal(new Rect(0, 0, 300, 200), child.Bounds);
    }

    [Fact]
    public void Grid_AttachedPlacementMovesAnAdoptedChildWithoutCell()
    {
        using var grid = new Grid();
        grid.SetRows("Auto, Auto");
        grid.SetColumns("Auto, Auto");
        var anchor = new SizedElement(40, 20);
        var child = new SizedElement(20, 10);
        grid.Cell(0, 0, anchor);
        grid.Items.Add(child);
        child.Set(Grid.RowProperty, 1);
        child.Set(Grid.ColumnProperty, 1);

        grid.Measure(new Size(200, 100), TextLayout);
        grid.Arrange(new Rect(0, 0, 200, 100));
        Assert.Equal(new Rect(40, 20, 20, 10), child.Bounds);

        child.Set(Grid.RowProperty, 0);
        grid.Measure(new Size(200, 100), TextLayout);
        grid.Arrange(new Rect(0, 0, 200, 100));
        Assert.Equal(new Rect(40, 0, 20, 20), child.Bounds);
    }

    [Fact]
    public void Grid_LayoutPassesAPlacementChangeFromTheChildToTheSession()
    {
        var grid = new Grid();
        grid.SetRows("Auto, Auto");
        grid.SetColumns("Auto");
        var anchor = new SizedElement(20, 30);
        var child = new SizedElement(20, 10);
        grid.Cell(0, 0, anchor);
        grid.Cell(1, 0, child);
        using var session = Create(grid);
        session.Update();
        Assert.Equal(new Rect(0, 30, 20, 10), child.Bounds);

        child.Set(Grid.RowProperty, 0);
        Assert.True(session.Update());
        Assert.Equal(new Rect(0, 0, 20, 30), child.Bounds);
    }

    [Fact]
    public void Grid_CellRejectsPlacementOutsideItsTracks_BeforeAdoptingTheChild()
    {
        using var grid = new Grid();
        grid.SetRows([GridLength.Auto]);
        grid.SetColumns([GridLength.Auto, GridLength.Auto]);
        var child = new SizedElement(10, 10);

        Assert.Throws<ArgumentOutOfRangeException>(() => grid.Cell(1, 0, child));
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.Cell(0, 0, 1, 3, child));
        Assert.Empty(grid.Items);
        Assert.Null(child.Parent);

        child.Dispose();
    }

    [Fact]
    public void Grid_CellRequiresTrackDefinitions()
    {
        using var grid = new Grid();
        using var child = new SizedElement(10, 10);
        var error = Assert.Throws<InvalidOperationException>(() => grid.Cell(0, 0, child));
        Assert.Contains("Declare the rows and columns", error.Message, StringComparison.Ordinal);
        Assert.Empty(grid.Items);
    }

    [Fact]
    public void Grid_TrackSetThatWouldOrphanACellIsRejected()
    {
        using var grid = new Grid();
        grid.SetRows("Auto, Auto");
        grid.SetColumns("Auto");
        var child = new SizedElement(10, 10);
        grid.Cell(1, 0, child);

        Assert.Throws<InvalidOperationException>(() => grid.SetRows("Auto"));
        Assert.Equal(2, grid.Rows.Count);

        grid.SetRows([GridLength.Auto, GridLength.Auto]);
        Assert.Equal(2, grid.Rows.Count);
    }

    [Fact]
    public void Grid_PlacementOutsideTheTracksFailsLayoutWithBothCounts()
    {
        using var grid = new Grid();
        grid.SetRows([GridLength.Auto]);
        grid.SetColumns([GridLength.Auto]);
        var child = new SizedElement(10, 10);
        grid.Cell(0, 0, child);
        child.Set(Grid.RowProperty, 4);

        var error = Assert.Throws<InvalidOperationException>(() => grid.Measure(new Size(100, 100), TextLayout));
        Assert.Contains("row 4, column 0", error.Message, StringComparison.Ordinal);
        Assert.Contains("1 row(s) and 1 column(s)", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Grid_SpecificationDescribesEveryTrackInOrder()
    {
        using var grid = new Grid();
        grid.SetColumns("Auto, 1*, 96");

        Assert.Equal(3, grid.Columns.Count);
        Assert.Equal(GridLengthKind.Auto, grid.Columns[0].Length.Kind);
        Assert.Equal(GridLengthKind.Star, grid.Columns[1].Length.Kind);
        Assert.Equal(GridLengthKind.Pixel, grid.Columns[2].Length.Kind);
        Assert.Equal(1, grid.Columns[1].Length.Value);
        Assert.Equal(96, grid.Columns[2].Length.Value);
    }

    [Fact]
    public void Grid_SpecificationAcceptsAStarWithoutAShareAndLowerCaseAuto()
    {
        using var grid = new Grid();
        grid.SetColumns("*, 2*, auto");

        Assert.Equal(GridLengthKind.Star, grid.Columns[0].Length.Kind);
        Assert.Equal(1, grid.Columns[0].Length.Value);
        Assert.Equal(2, grid.Columns[1].Length.Value);
        Assert.Equal(GridLengthKind.Auto, grid.Columns[2].Length.Kind);
    }

    [Fact]
    public void Grid_InvalidSpecificationNamesTheTrackAndItsPosition()
    {
        using var grid = new Grid();
        var error = Assert.Throws<FormatException>(() => grid.SetRows("Auto, 2x"));

        Assert.Contains("rows specification \"Auto, 2x\"", error.Message, StringComparison.Ordinal);
        Assert.Contains("position 2", error.Message, StringComparison.Ordinal);
        Assert.Contains("is '2x'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GridLength_FactoriesRejectExtentsThatNoTrackCanUse()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GridLength.Pixel(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => GridLength.Pixel(float.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() => GridLength.Star(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => GridLength.Star(float.NaN));
        Assert.Throws<FormatException>(() => GridLength.Parse("wide"));
        Assert.Equal("2*", GridLength.Star(2).ToString(), StringComparer.Ordinal);
        Assert.Equal(GridLengthKind.Auto, GridLength.Auto.Kind);
        Assert.Equal(0, GridLength.Auto.Value);
        Assert.Equal(GridLengthKind.Pixel, GridLength.Pixel(12).Kind);
        Assert.Equal(GridLengthKind.Star, GridLength.Star().Kind);
        Assert.Equal(1, GridLength.Star().Value);
    }

    [Fact]
    public void GridTrack_BoundsRefuseAnImpossibleRange()
    {
        var track = new GridTrack(GridLength.Auto) { Minimum = 20 };
        Assert.Throws<ArgumentOutOfRangeException>(() => track.Maximum = 10);
        track.Maximum = 50;
        Assert.Throws<ArgumentOutOfRangeException>(() => track.Minimum = 60);
        Assert.Throws<ArgumentOutOfRangeException>(() => track.Minimum = float.NaN);
        Assert.Throws<ArgumentOutOfRangeException>(() => track.Maximum = float.PositiveInfinity);
        Assert.Equal(20, track.Minimum);
        Assert.Equal(50, track.Maximum);
    }

    private static IUiSession Create(Element root) => IUiSessionFactory.Attach(root, new GridSurface(), new UiViewport(100, 100));

    private sealed class GridSurface : IUiRenderSurface
    {
        public ITextLayoutService TextLayout => GridLayoutTests.TextLayout;
        public void VerifyAvailable() { }
        public void Resize(UiViewport viewport) { }
        public void Render(Element root, UiViewport viewport, UiPresenters? presenters = null) { }
        public void Dispose() { }
    }
}
