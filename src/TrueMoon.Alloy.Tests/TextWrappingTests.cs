using TrueMoon.Argentis;
using TrueMoon.Argentis.Painting;
using Xunit;

namespace TrueMoon.Alloy.Tests;

public sealed class TextWrappingTests
{
    [Fact]
    public void Wrap_PreservesEmptyParagraphsAndWholeGraphemes()
    {
        ITextLayoutService metrics = new FixedTextLayout();
        using var label = new Text("A\r\n\ne\u0301🙂\n") { Wrap = true, FontSize = 10, LineSpacing = 2 };
        label.Measure(new(6, 200), metrics);
        Assert.Equal(new[] { "A", "", "e\u0301", "🙂", "" }, label.WrappedLines.ToArray());
        Assert.Equal(12, label.WrappedLineHeight);
        Assert.Equal(new Size(6, 60), label.DesiredSize);
        Assert.Equal(metrics.Measure("e\u0301", 10, label.FontFamily, 400, false),
            metrics.Measure("e\u0301".AsSpan(), 10, label.FontFamily, 400, false));

        label.Measure(new(50, 200), metrics);
        Assert.Equal(new[] { "A", "", "e\u0301🙂", "" }, label.WrappedLines.ToArray());
        Assert.Equal(new Size(20, 48), label.DesiredSize);

        label.Wrap = false;
        label.Measure(new(50, 200), metrics);
        Assert.True(label.WrappedLines.IsEmpty);
        Assert.Equal(10, label.DesiredSize.Height);
    }
}
