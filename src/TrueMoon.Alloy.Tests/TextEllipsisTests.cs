using TrueMoon.Argentis;
using TrueMoon.Argentis.Painting;
using Xunit;
using Xunit.Abstractions;

namespace TrueMoon.Alloy.Tests;

public sealed class TextEllipsisTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("Ёж🙂e\u0301漢字", false)]
    [InlineData("Ёж🙂e\u0301漢字", true)]
    [InlineData("a🙂bcdefghijklmnop", true)]
    public void Fit_PreservesLongestPrefixAcrossWidthsAndSurrogatePairs(string value, bool nonMonotone)
    {
        using var label = new FittingText(value);
        var text = new Metrics(nonMonotone);
        var oracle = new Metrics(nonMonotone);
        for (var width = 99; width >= 0; width--)
        {
            Assert.Equal(FitLinearly(value, oracle, width), label.Fit(text, width));
            Assert.Equal(FitLinearly(value, oracle, 99 - width), label.Fit(text, 99 - width));
        }
    }

    [Fact]
    public void Fit_UsesCurrentValueTypographyAndProvider()
    {
        using var label = new FittingText("abcdefghijk");
        var text = new Metrics(false);
        Assert.Equal("abc…", label.Fit(text, 12));
        label.Value = "ABCDEFGHIJK";
        Assert.Equal("ABC…", label.Fit(text, 12));
        label.FontWeight = 700;
        Assert.Equal("AB…", label.Fit(text, 12));
        Assert.Equal("ABCDEFGHIJK", label.Fit(new Metrics(false, 0), 12));
    }

    [Theory]
    [InlineData(60)]
    [InlineData(90)]
    [InlineData(120)]
    public void Fit_ReusesMeasurementsDuringResize(int length)
    {
        var value = new string('x', length);
        using var label = new FittingText(value);
        var text = new Metrics(false);
        var oracle = new Metrics(false);
        var baseline = new string[100];
        var baselineStart = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < baseline.Length; i++)
            baseline[i] = FitLinearly(value, oracle, 80 + i % 5);
        var baselineBytes = GC.GetAllocatedBytesForCurrentThread() - baselineStart;

        var fitted = new string[baseline.Length];
        var currentStart = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < fitted.Length; i++)
            fitted[i] = label.Fit(text, 80 + i % 5);
        var currentBytes = GC.GetAllocatedBytesForCurrentThread() - currentStart;

        output.WriteLine("{0} characters, 100 fits. Measurements {1} -> {2}. Bytes {3} -> {4}.",
            length, oracle.Calls, text.Calls, baselineBytes, currentBytes);
        Assert.Equal(baseline, fitted);
        Assert.True(text.Calls < oracle.Calls / 10);
        Assert.True(currentBytes < baselineBytes / 10);
    }

    private static string FitLinearly(string value, Metrics text, float width)
    {
        if (width <= 0) return "";
        if (text.Measure(value, 14, "", 400, false).Width <= width) return value;
        if (text.Measure("…", 14, "", 400, false).Width > width) return "";
        for (var length = value.Length - 1; length > 0; length--)
        {
            if (char.IsSurrogatePair(value[length - 1], value[length])) continue;
            var candidate = string.Concat(value.AsSpan(0, length), "…");
            if (text.Measure(candidate, 14, "", 400, false).Width <= width) return candidate;
        }
        return "…";
    }

    private sealed class FittingText(string value) : Text(value)
    {
        public string Fit(ITextLayoutService text, float width) => FitSingleLine(text, width);
    }

    private sealed class Metrics(bool nonMonotone, int perCharacter = 3) : ITextLayoutService
    {
        public int Calls { get; private set; }
        public Size Measure(string text, float fontSize, string fontFamily) => Measure(text, fontSize, fontFamily, 400, false);

        public Size Measure(string text, float fontSize, string fontFamily, int fontWeight, bool fontItalic)
        {
            Calls++;
            var width = text.Length * (perCharacter + (fontWeight >= 700 ? 1 : 0));
            if (nonMonotone && text.EndsWith('…') && text.Length % 3 == 0) width -= 7;
            return new(width, fontSize);
        }
    }
}
