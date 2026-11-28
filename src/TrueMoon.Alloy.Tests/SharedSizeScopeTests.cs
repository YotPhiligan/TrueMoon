using TrueMoon.Argentis;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using Xunit;

namespace TrueMoon.Alloy.Tests;

public sealed class SharedSizeScopeTests
{
    private static readonly Size Available = new(200, 150);
    private static readonly ITextLayoutService TextLayout = new FixedTextLayout();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Groups_ShareTheLargestExtentAndShrinkAfterContentChanges(bool rows)
    {
        var first = MakeGrid(25, rows, out var firstChild);
        var second = MakeGrid(60, rows, out var secondChild);
        using var scope = Scope(first, second);
        Layout(scope);
        Assert.Equal(60, Extent(firstChild, rows));
        Assert.Equal(60, Extent(secondChild, rows));

        secondChild.ChangeExtent(10);
        Layout(scope);
        Assert.Equal(25, Extent(firstChild, rows));
        Assert.Equal(25, Extent(secondChild, rows));

        static float Extent(Element node, bool rows) => rows ? node.Bounds.Height : node.Bounds.Width;
    }

    [Fact]
    public void NestedScopes_KeepIdenticalNamesIndependent()
    {
        var first = MakeGrid(20, false, out var outerLabel);
        var second = MakeGrid(85, false, out var innerLabel);
        var third = MakeGrid(40, false, out var peerLabel);
        using var scope = Scope(first, Scope(second), third);

        Layout(scope);

        Assert.Equal(40, outerLabel.Bounds.Width);
        Assert.Equal(85, innerLabel.Bounds.Width);
        Assert.Equal(40, peerLabel.Bounds.Width);
    }

    [Fact]
    public void Groups_RequireScopeAndOneAxis()
    {
        using var orphan = MakeGrid(30, false, out _);
        Assert.Contains("SharedSizeScope", Assert.Throws<InvalidOperationException>(() => orphan.Measure(Available, TextLayout)).Message);
        using var mixed = Scope(MakeGrid(25, true, out _), MakeGrid(30, false, out _));
        Assert.Contains("both rows and columns", Assert.Throws<InvalidOperationException>(() => Layout(mixed)).Message);
    }

    [Fact]
    public void Groups_ReportIncompatibleBoundsAndRecoverAfterMembershipChanges()
    {
        var small = MakeGrid(30, false, out var first);
        small.Columns[0].Maximum = 35;
        var large = MakeGrid(60, false, out var second);
        using var scope = Scope(small, large);
        Assert.Contains("track maximum", Assert.Throws<InvalidOperationException>(() => Layout(scope)).Message);

        large.Columns[0].SharedSizeGroup = null;
        Layout(scope);
        Assert.Equal(30, first.Bounds.Width);
        Assert.Equal(60, second.Bounds.Width);
    }

    private static Grid MakeGrid(float extent, bool rows, out SizedCell child)
    {
        var grid = new Grid();
        var row = grid.AddRow(GridLength.Auto);
        var column = grid.AddColumn(GridLength.Auto);
        (rows ? row : column).SharedSizeGroup = "Label";
        child = new SizedCell(extent);
        return grid.Cell(0, 0, child);
    }

    private static SharedSizeScope Scope(params Element[] items)
    {
        var stack = new VStack();
        foreach (var item in items) stack.Add(item);
        var scope = new SharedSizeScope();
        scope.SetContent(stack);
        return scope;
    }

    private static void Layout(SharedSizeScope scope)
    {
        scope.Measure(Available, TextLayout);
        scope.Arrange(new(0, 0, Available.Width, Available.Height));
    }

    private sealed class SizedCell(float extent) : Element
    {
        private float _extent = extent;
        internal void ChangeExtent(float value)
        {
            _extent = value;
            Invalidate(Invalidation.Layout);
        }
        protected override Size MeasureCore(Size available, ITextLayoutService text) => new(_extent, _extent);
    }

    private sealed class FixedTextLayout : ITextLayoutService
    {
        public Size Measure(string text, float fontSize, string fontFamily) => new(text.Length * fontSize / 2, fontSize);
    }
}
