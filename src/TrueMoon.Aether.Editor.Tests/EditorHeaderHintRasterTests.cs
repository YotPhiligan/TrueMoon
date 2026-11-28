using System.Globalization;
using SkiaSharp;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests;

public sealed class EditorHeaderHintRasterTests
{
    private static readonly Lazy<SkiaFontCatalog> Fonts = new(() => SkiaFontCatalog.Load("HeaderRaster",
        new Dictionary<string, string> { ["HeaderRaster"] = Path.Combine(AppContext.BaseDirectory, "Assets/Fonts/NotoSans-Regular.ttf") }));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HeaderHint_UsesThemeShadowAndKeepsLegacyPixelsOutsideItsFootprint(bool light)
    {
        var theme = light ? Theme.Light : Theme.Dark;
        using var test = new HeaderFixture(false);
        using var ui = RasterUi(test);
        var popup = ShowHint(test, ui, theme);
        Assert.Same(test.Overlays, popup.Parent);
        Assert.Same(test.Header, test.Overlays.PopupOwner);
        Assert.Equal(theme.MenuBackdrop, popup.Backdrop);
        Assert.Equal(theme.Border, popup.BorderColor);
        Assert.Equal(1, popup.BorderWidth);
        Assert.Equal(4, popup.CornerRadius);
        Assert.Equal(new Thickness(7), popup.Padding);
        var shadow = Assert.IsType<BoxShadow>(popup.Shadow);
        Assert.Equal(theme.MenuShadow, shadow);
        var bounds = popup.Bounds;
        var content = Assert.IsAssignableFrom<Text>(Assert.Single(popup.Children));
        var textBounds = content.Bounds;
        using var styled = ui.SnapshotRasterImage();

        var withoutShadow = theme with { MenuShadow = null };
        ui.SetTheme(withoutShadow);
        Settle(ui);
        Assert.Same(popup, test.Overlays.Popup);
        Assert.Null(popup.Shadow);
        Assert.Equal(bounds, popup.Bounds);
        Assert.Equal(textBounds, content.Bounds);
        using var styledWithoutShadow = ui.SnapshotRasterImage();

        var legacy = new Border
        {
            Padding = new(7), BorderWidth = 1, CornerRadius = 4,
            Backdrop = theme.MenuBackdrop, Background = Color.Transparent
        };
        legacy.SetContent(new LegacyHintText(content.Value));
        test.Overlays.Open(test.Header, legacy, test.Header.RunButton.Bounds, ui, tooltip: true);
        Settle(ui);
        Assert.Equal(bounds, legacy.Bounds);
        Assert.Equal(textBounds, legacy.Child!.Bounds);
        using var reference = ui.SnapshotRasterImage();

        using var before = SKBitmap.FromImage(reference);
        using var noShadow = SKBitmap.FromImage(styledWithoutShadow);
        using var after = SKBitmap.FromImage(styled);
        var referencePixels = before.Pixels;
        Assert.True(referencePixels.AsSpan().SequenceEqual(noShadow.Pixels),
            "Moving surface properties to a style changed the frame even with the shadow disabled.");

        var pixels = after.Pixels;
        var reach = MathF.Ceiling(3 * shadow.BlurSigma) + 2;
        var affected = new Rect(bounds.X + Math.Min(0, shadow.OffsetX) - reach,
            bounds.Y + Math.Min(0, shadow.OffsetY) - reach,
            bounds.Width + Math.Abs(shadow.OffsetX) + 2 * reach,
            bounds.Height + Math.Abs(shadow.OffsetY) + 2 * reach);
        for (var y = 0; y < after.Height; y++)
        for (var x = 0; x < after.Width; x++)
        {
            var index = y * after.Width + x;
            if (pixels[index] != referencePixels[index])
                Assert.True(affected.Contains(x + 0.5f, y + 0.5f), $"Unexpected pixel change at ({x}, {y}).");
        }

        var sampleX = (int)(bounds.X + bounds.Width / 2);
        var sampleY = (int)MathF.Ceiling(bounds.Y + bounds.Height) + 2;
        Assert.True(after.GetPixel(sampleX, sampleY).Red < before.GetPixel(sampleX, sampleY).Red,
            "The shadow must darken the frame just below the tooltip.");

        var results = Environment.GetEnvironmentVariable("TRUEMOON_UIQA_RESULTS");
        if (string.IsNullOrWhiteSpace(results)) return;
        Directory.CreateDirectory(results);
        var name = light ? "light" : "dark";
        Save(styled, Path.Combine(results, $"header-hint-{name}.png"));
        Save(reference, Path.Combine(results, $"header-hint-{name}-legacy.png"));
    }

    [Fact]
    public void HeaderHint_UsesOpaqueThemeSurfaceWhenBackdropIsDisabled()
    {
        using var test = new HeaderFixture(false);
        using var ui = RasterUi(test);
        var theme = Theme.Light with { MenuBackdrop = null };

        var popup = ShowHint(test, ui, theme);

        Assert.Null(popup.Backdrop);
        Assert.Equal(theme.Surface, popup.Background);
        Assert.Equal(theme.MenuShadow, popup.Shadow);
    }

    [Fact]
    public void WrappedHint_MatchesLegacyLinesBoundsAndPixelsWithLongUnicodeText()
    {
        using var test = new HeaderFixture(false);
        using var ui = RasterUi(test);
        Settle(ui);
        var value = string.Concat(Enumerable.Repeat("Ёж e\u0301 🙂 auto layout ", 9)) + "\r\n\nLast line";
        var anchor = test.Header.RunButton.Bounds;
        var current = ViewCreation.Prepare(new EditorHeaderHintView(value), EditorHeaderHintViewStyle.Default);
        test.Overlays.Open(test.Header, current, anchor, ui, tooltip: true);
        Settle(ui);
        var content = Assert.IsType<Text>(current.Child);
        var measured = content.DesiredSize;
        var bounds = current.Bounds;
        var lines = content.WrappedLines.ToArray();
        using var currentImage = ui.SnapshotRasterImage();

        var legacy = new Border
        {
            Padding = current.Padding, BorderWidth = current.BorderWidth, BorderColor = current.BorderColor,
            CornerRadius = current.CornerRadius, Backdrop = current.Backdrop, Background = current.Background, Shadow = current.Shadow
        };
        var oldText = new LegacyHintText(value);
        legacy.SetContent(oldText);
        test.Overlays.Open(test.Header, legacy, anchor, ui, tooltip: true);
        Settle(ui);
        Assert.True(lines.Length > 4);
        Assert.Equal(oldText.Lines, lines);
        Assert.Equal(measured, oldText.DesiredSize);
        Assert.Equal(bounds, legacy.Bounds);
        using var legacyImage = ui.SnapshotRasterImage();
        using var actual = SKBitmap.FromImage(currentImage);
        using var expected = SKBitmap.FromImage(legacyImage);
        Assert.True(actual.Pixels.AsSpan().SequenceEqual(expected.Pixels));
    }

    private static Element ShowHint(HeaderFixture test, UiSession ui, Theme theme)
    {
        test.Overlays.Content!.Background = theme.Surface;
        ui.SetTheme(theme);
        Settle(ui);
        var anchor = test.Header.RunButton.Bounds;
        ui.HandleInput(new(InputKind.PointerMove, anchor.X + 4, anchor.Y + 4));
        test.Clock.Advance(500);
        Settle(ui);
        return Assert.IsAssignableFrom<Element>(test.Overlays.Popup);
    }

    private static UiSession RasterUi(HeaderFixture test)
    {
        var viewport = new UiViewport(800, 220);
        var surface = new SkiaRasterRenderBackend(Fonts.Value).CreateSurface(new RasterUiTarget(), viewport);
        try
        {
            return new(test.Frame, surface, viewport, null, new(), test.Clock, configurePresenters: presenters =>
            {
                EditorPresenters.Register(presenters);
                presenters.Register<LegacyHintText>(static (label, context) =>
                {
                    var y = label.Bounds.Y;
                    foreach (var line in label.Lines)
                    {
                        context.Text(line, label.Bounds.X, y, label.Foreground, label.FontSize, label.FontFamily, label.FontWeight, label.FontItalic);
                        y += label.LineHeight;
                    }
                });
            });
        }
        catch { surface.Dispose(); throw; }
    }

    private static void Settle(UiSession ui)
    {
        for (var pass = 0; pass < 8 && ui.NeedsUpdate; pass++) ui.Update();
        Assert.False(ui.NeedsUpdate);
    }

    private static void Save(SKImage image, string path)
    {
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        using var file = File.Create(path);
        png.SaveTo(file);
    }

    private sealed class LegacyHintText(string value) : Text(value)
    {
        public List<string> Lines { get; } = [];
        public float LineHeight { get; private set; }

        protected override Size MeasureCore(Size available, ITextLayoutService text)
        {
            var width = Math.Min(560, available.Width);
            var widest = 0f;
            LineHeight = Math.Max(FontSize, text.Measure("Mg", FontSize, FontFamily, FontWeight, FontItalic).Height) + 2;
            Lines.Clear();
            foreach (var paragraph in Value.Replace("\r", "").Split('\n'))
            {
                var line = "";
                var elements = StringInfo.GetTextElementEnumerator(paragraph);
                while (elements.MoveNext())
                {
                    var next = elements.GetTextElement();
                    if (line.Length != 0 && Width(line + next) > width)
                    {
                        Lines.Add(line);
                        widest = Math.Max(widest, Width(line));
                        line = next;
                    }
                    else line += next;
                }
                Lines.Add(line);
                widest = Math.Max(widest, Width(line));
            }
            return new(Math.Min(width, widest), Lines.Count * LineHeight);

            float Width(string line) => text.Measure(line, FontSize, FontFamily, FontWeight, FontItalic).Width;
        }
    }
}
