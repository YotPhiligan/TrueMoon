using TrueMoon.Argentis.Painting;

namespace TrueMoon.Argentis.Layout;

/// <summary>Hosts content and an overlay positioned in root coordinates after the content is arranged.</summary>
public sealed class AnchoredOverlay : ElementList
{
    private readonly Element _content;
    private readonly Element _overlay;
    private readonly Func<Rect?> _anchor;

    /// <summary>Adopts distinct detached elements. The overlay does not contribute to the desired size.</summary>
    /// <param name="content">The main content, arranged before the anchor is evaluated.</param>
    /// <param name="overlay">The element painted above the content.</param>
    /// <param name="anchor">Provides a logical root-coordinate slot or null for an absent anchor.</param>
    public AnchoredOverlay(Element content, Element overlay, Func<Rect?> anchor)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        this.WithChildren(content, overlay);
        _content = content;
        _overlay = overlay;
        _anchor = anchor;
    }

    protected override Size MeasureCore(Size available, ITextLayoutService text)
    {
        _content.Measure(available, text);
        if (_overlay.IsVisible) _overlay.Measure(available, text);
        return _content.DesiredSize;
    }

    protected override void ArrangeCore(Rect area)
    {
        _content.Arrange(area);
        _overlay.Arrange((_overlay.IsVisible ? _anchor() : null) ?? default);
    }
}
