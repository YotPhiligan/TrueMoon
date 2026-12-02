using System.Globalization;
using System.Runtime.InteropServices;
using TrueMoon.Argentis.Painting;

namespace TrueMoon.Argentis;

/// <summary>Display text with optional wrapping at Unicode text element boundaries.</summary>
public class Text : Element, ITextElement
{
    private const string EllipsisGlyph = "…";
    // Ordinary labels never allocate a cache. The bound keeps unusually long values cheap to retain.
    private const int MaxCachedValueLength = 256;
    private FitCache? _fit;
    private List<string>? _lines;
    private ITextLayoutService? _ellipsisLayout;
    private string? _fittedLine;

    /// <summary>The text content property.</summary>
    public static readonly UiProperty<string> ValueProperty = new("Text", "", Invalidation.Layout, v => v != null);
    /// <summary>Enables explicit line breaks and wrapping to the available width.</summary>
    public static readonly UiProperty<bool> WrapProperty = new("Wrap", false, Invalidation.Layout);
    /// <summary>Shortens the drawn single line with an ellipsis when its content bounds are too narrow.</summary>
    public static readonly UiProperty<bool> EllipsisProperty = new("Ellipsis", false, Invalidation.Layout);
    /// <summary>Centers a single line vertically using the measured ink of a fixed font sample.</summary>
    public static readonly UiProperty<bool> CenterTextVerticallyProperty = new("CenterTextVertically", false, Invalidation.Layout);
    /// <summary>Extra logical spacing in each wrapped line box.</summary>
    public static readonly UiProperty<float> LineSpacingProperty = new("LineSpacing", 0, Invalidation.Layout, v => float.IsFinite(v) && v >= 0);
    /// <summary>Creates a label.</summary>
    public Text(string value = "") => Value = value;
    /// <summary>The displayed string.</summary>
    public string Value { get => Get(ValueProperty); set => Set(ValueProperty, value); }
    /// <summary>Whether this label uses wrapped layout.</summary>
    public bool Wrap { get => Get(WrapProperty); set => Set(WrapProperty, value); }
    /// <summary>Whether to shorten the drawn line while preserving <see cref="Value"/>.</summary>
    public bool Ellipsis { get => Get(EllipsisProperty); set => Set(EllipsisProperty, value); }
    /// <summary>Whether to center the drawn line in its padded bounds with a stable baseline.</summary>
    public bool CenterTextVertically { get => Get(CenterTextVerticallyProperty); set => Set(CenterTextVerticallyProperty, value); }
    /// <summary>Extra logical spacing per wrapped line.</summary>
    public float LineSpacing { get => Get(LineSpacingProperty); set => Set(LineSpacingProperty, value); }
    /// <summary>Lines from the most recent wrapped measure pass, valid until the next measure.</summary>
    public ReadOnlySpan<string> WrappedLines => CollectionsMarshal.AsSpan(_lines);
    /// <summary>The height of each line box in the latest wrapped layout.</summary>
    public float WrappedLineHeight { get; private set; }
    internal string SingleLineText => _fittedLine ?? Value;
    internal float? SingleLineInkCenter { get; private set; }

    /// <inheritdoc />
    protected override Size MeasureCore(Size available, ITextLayoutService text)
    {
        var wrapped = Wrap;
        _ellipsisLayout = !wrapped && Ellipsis ? text : null;
        _fittedLine = null;
        SingleLineInkCenter = null;
        if (wrapped) return MeasureWrapped(available.Width, text);
        _lines = null;
        WrappedLineHeight = 0;
        if (CenterTextVertically)
        {
            // A fixed capital and descender keep the baseline stable across edits and ellipsis.
            var ink = text.MeasureInkBounds("Hg", FontSize, FontFamily, FontWeight, FontItalic);
            SingleLineInkCenter = ink.Y + ink.Height / 2;
        }
        return text.Measure(Value, FontSize, FontFamily, FontWeight, FontItalic);
    }

    /// <inheritdoc />
    protected override void ArrangeCore(Rect area)
    {
        if (_ellipsisLayout is { } text) _fittedLine = FitSingleLine(text, area.Width);
    }

    private Size MeasureWrapped(float width, ITextLayoutService text)
    {
        var font = new FitFont(FontSize, FontFamily, FontWeight, FontItalic);
        WrappedLineHeight = Math.Max(font.Size, text.Measure("Mg", font.Size, font.Family, font.Weight, font.Italic).Height) + LineSpacing;
        var lines = _lines ??= [];
        lines.Clear();
        var widest = 0f;
        // CRLF and LF have the same layout, including empty paragraphs.
        var value = Value.Replace("\r", "");
        foreach (var paragraphRange in value.AsSpan().Split('\n'))
        {
            var paragraph = value.AsSpan(paragraphRange);
            var lineStart = 0;
            var measuredWidth = 0f;
            for (var offset = 0; offset < paragraph.Length;)
            {
                var next = offset + StringInfo.GetNextTextElementLength(paragraph[offset..]);
                var candidateWidth = font.Width(text, paragraph[lineStart..next]);
                if (offset > lineStart && candidateWidth > width)
                {
                    lines.Add(paragraph[lineStart..offset].ToString());
                    widest = Math.Max(widest, measuredWidth);
                    lineStart = offset;
                    candidateWidth = font.Width(text, paragraph[lineStart..next]);
                }
                measuredWidth = candidateWidth;
                offset = next;
            }
            lines.Add(paragraph[lineStart..].ToString());
            widest = Math.Max(widest, measuredWidth);
        }
        return new(Math.Min(width, widest), lines.Count * WrappedLineHeight);
    }

    /// <summary>Fits the current value to a single line using the element's current font.</summary>
    /// <param name="text">Measurement service, or <see langword="null"/> if layout has not been measured.</param>
    /// <param name="width">Logical width available for the text alone.</param>
    /// <returns>The original text, the longest fitting prefix followed by an ellipsis, or an empty string if the ellipsis does not fit.</returns>
    protected string FitSingleLine(ITextLayoutService? text, float width)
    {
        var value = Value;
        if (text is null || value.Length == 0) return value;
        if (width <= 0) return "";

        var font = new FitFont(FontSize, FontFamily, FontWeight, FontItalic);
        var cache = _fit;
        if (cache is null || !ReferenceEquals(cache.Text, text) || cache.Value != value || cache.Font != font)
        {
            _fit = cache = null;
            var natural = font.Width(text, value);
            if (natural <= width) return value;
            if (value.Length <= MaxCachedValueLength)
                _fit = cache = new(text, value, font, natural);
        }
        if (cache?.Natural <= width) return value;

        if ((cache?.EllipsisWidth ?? font.Width(text, EllipsisGlyph)) > width) return "";

        for (var length = value.Length - 1; length > 0; length--)
        {
            if (char.IsSurrogatePair(value[length - 1], value[length])) continue;
            string? candidate = null;
            var measured = cache?.Widths[length] ?? float.NaN;
            if (float.IsNaN(measured))
            {
                candidate = string.Concat(value.AsSpan(0, length), EllipsisGlyph);
                measured = font.Width(text, candidate);
                if (cache is not null) cache.Widths[length] = measured;
            }
            if (!(measured <= width)) continue;
            if (cache is null) return candidate!;
            if (cache.LastLength == length) return cache.LastValue;
            cache.LastValue = candidate ?? string.Concat(value.AsSpan(0, length), EllipsisGlyph);
            cache.LastLength = length;
            return cache.LastValue;
        }
        return EllipsisGlyph;
    }

    private readonly record struct FitFont(float Size, string Family, int Weight, bool Italic)
    {
        public float Width(ITextLayoutService text, string value) => text.Measure(value, Size, Family, Weight, Italic).Width;
        public float Width(ITextLayoutService text, ReadOnlySpan<char> value) => text.Measure(value, Size, Family, Weight, Italic).Width;
    }

    private sealed class FitCache
    {
        public FitCache(ITextLayoutService text, string value, FitFont font, float natural)
        {
            Text = text;
            Value = value;
            Font = font;
            Natural = natural;
            EllipsisWidth = font.Width(text, EllipsisGlyph);
            Widths = new float[value.Length];
            Array.Fill(Widths, float.NaN);
        }

        public ITextLayoutService Text { get; }
        public string Value { get; }
        public FitFont Font { get; }
        public float Natural { get; }
        public float EllipsisWidth { get; }
        public float[] Widths { get; }
        public int LastLength { get; set; }
        public string LastValue { get; set; } = "";
    }
}
