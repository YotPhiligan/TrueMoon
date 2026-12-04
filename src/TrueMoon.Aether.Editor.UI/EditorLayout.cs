using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Windows;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>A scene surface with anchored islands and optional chrome painted over the full client area.</summary>
public sealed class EditorLayout : ElementList
{
    /// <summary>Standalone toolbar, or contextual document tools in overlay mode, if supplied.</summary>
    public Element? Toolbar { get; }
    /// <summary>Scene surface painted below chrome and islands.</summary>
    public Element Viewport { get; }
    /// <summary>Left entity island.</summary>
    public Element Hierarchy { get; }
    /// <summary>Right contextual inspector island.</summary>
    public Element Inspector { get; }
    /// <summary>Bottom status row.</summary>
    public Element Status { get; }
    /// <summary>Optional bottom console, overlaying the scene above the status row.</summary>
    public Element? Diagnostics { get; }
    /// <summary>Whether the viewport extends behind window chrome and the status row.</summary>
    public bool OverlayChrome { get; }
    /// <summary>Optional minimum top inset in overlay mode. The window's title bar may require more space.</summary>
    public float ChromeInset { get; }
    /// <summary>Adopts distinct fresh regions. Default composition retains standalone toolbar layout.</summary>
    /// <param name="toolbar">Toolbar, or contextual tools (which may be absent in overlay mode).</param><param name="hierarchy">Left island.</param>
    /// <param name="viewport">Scene surface.</param><param name="inspector">Right island.</param><param name="status">Footer.</param>
    /// <param name="overlayChrome">Whether chrome overlays a full-area scene.</param><param name="chromeInset">Optional minimum top inset in overlay mode.</param>
    public EditorLayout(Element? toolbar, Element hierarchy, Element viewport, Element inspector, Element status, bool overlayChrome = false, float chromeInset = 0)
        : this(toolbar, hierarchy, viewport, inspector, status, null, overlayChrome, chromeInset) { }

    /// <summary>Adopts the existing regions and an optional bottom diagnostics overlay.</summary>
    public EditorLayout(Element? toolbar, Element hierarchy, Element viewport, Element inspector, Element status, Element? diagnostics, bool overlayChrome = false, float chromeInset = 0)
    {
        if (!float.IsFinite(chromeInset) || chromeInset < 0) throw new ArgumentOutOfRangeException(nameof(chromeInset));
        if (!overlayChrome) ArgumentNullException.ThrowIfNull(toolbar);
        Element[] children = !overlayChrome ? [toolbar!, viewport, hierarchy, inspector, status] :
            toolbar == null ? [viewport, hierarchy, inspector, status] : [viewport, hierarchy, inspector, status, toolbar];
        if (children.Any(x => x == null)) throw new ArgumentNullException(nameof(toolbar), "All non-optional shell regions are required.");
        if (diagnostics != null) children = [.. children, diagnostics];
        if (children.Distinct().Count() != children.Length || children.Any(x => x.Parent != null || x.IsAttached || x.IsDisposed)) throw new ArgumentException("Shell regions must be distinct, live and unowned.");
        Toolbar = toolbar; Hierarchy = hierarchy; Viewport = viewport; Inspector = inspector; Status = status;
        OverlayChrome = overlayChrome; ChromeInset = chromeInset;
        Diagnostics = diagnostics;
        try { foreach (var child in children) Add(child); } catch { Dispose(); throw; }
    }
    private float ResolveChromeInset(float windowInset, float height) =>
        Math.Min(height, OverlayChrome ? Math.Max(ChromeInset, windowInset) : windowInset);

    // These constraints express the shell's anchored islands and the console's fraction of the client area.
    private Regions ResolveRegions(Size available, float chromeInset)
    {
        var top = OverlayChrome ? chromeInset : Math.Min(available.Height, chromeInset + Math.Max(52, Toolbar!.DesiredSize.Height));
        var footer = Math.Min(28, Math.Max(0, available.Height - top));
        var body = Math.Max(0, available.Height - top - footer);
        var console = ConsoleHeight(body);
        body -= console;
        var inset = Math.Min(8, Math.Min(available.Width, body) / 2);
        var width = Math.Max(0, available.Width - inset * 2);
        var budget = Inspector.IsVisible && Hierarchy.IsVisible ? Math.Max(0, width - 12) : width;
        var left = Hierarchy.IsVisible ? Math.Min(264, Inspector.IsVisible ? budget / 2 : budget) : 0;
        var right = Inspector.IsVisible ? Math.Min(336, budget - left) : 0;
        return new(top, footer, body, console, inset, Math.Max(0, body - inset * 2), left, right);
    }

    private readonly record struct Regions(float Top, float Footer, float Body, float Console, float Inset,
        float PanelHeight, float Left, float Right);

    /// <inheritdoc />
    protected override Size MeasureCore(Size available, ITextLayoutService text)
    {
        var chromeInset = ResolveChromeInset(WindowFrame.GetMeasuredContentTopInset(this), available.Height);
        Toolbar?.Measure(OverlayChrome
            ? new(Math.Min(640, available.Width), Math.Max(0, available.Height - chromeInset - 44))
            : new(available.Width, available.Height - chromeInset), text);
        Status.Measure(available, text);
        var regions = ResolveRegions(available, chromeInset);
        Diagnostics?.Measure(new(available.Width, regions.Console), text);
        Viewport.Measure(OverlayChrome ? available : new(available.Width, regions.Body), text);
        Hierarchy.Measure(new(regions.Left, regions.PanelHeight), text);
        Inspector.Measure(new(regions.Right, regions.PanelHeight), text);
        return new(1100, 680);
    }
    /// <inheritdoc />
    protected override void ArrangeCore(Rect area)
    {
        var safeArea = WindowFrame.GetContentSafeArea(this, area);
        var chromeInset = ResolveChromeInset(safeArea.Y - area.Y, area.Height);
        var regions = ResolveRegions(new(area.Width, area.Height), chromeInset);
        var footerY = area.Y + area.Height - regions.Footer;
        var y = area.Y + regions.Top;
        var panelY = y + regions.Inset;
        Status.Arrange(new(area.X, footerY, area.Width, regions.Footer));
        Diagnostics?.Arrange(new(area.X, footerY - regions.Console, area.Width, regions.Console));
        Viewport.Arrange(OverlayChrome ? area : new(area.X, y, area.Width, regions.Body));
        Hierarchy.Arrange(new(area.X + regions.Inset, panelY, regions.Left, Math.Min(regions.PanelHeight, Hierarchy.DesiredSize.Height)));
        Inspector.Arrange(new(area.X + area.Width - regions.Inset - regions.Right, panelY, regions.Right,
            Math.Min(regions.PanelHeight, Inspector.DesiredSize.Height)));
        if (Toolbar is not { } toolbar) return;
        if (OverlayChrome)
        {
            var toolsWidth = Math.Min(640, Math.Max(0, area.Width - regions.Inset * 2));
            toolbar.Arrange(new(area.X + (area.Width - toolsWidth) / 2, panelY, toolsWidth,
                Math.Min(regions.PanelHeight, toolbar.DesiredSize.Height)));
        }
        else toolbar.Arrange(new(area.X, area.Y + chromeInset, area.Width, regions.Top - chromeInset));
    }
    /// <inheritdoc />
    protected override Color ThemeBackground => Theme.Surface;
    private float ConsoleHeight(float available) => Diagnostics is { IsVisible: true } ? Math.Min(360, available * .6f) : 0;
}
