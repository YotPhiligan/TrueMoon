using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>A parent-owned panel island with a bounded reveal transition and a soft local shadow.</summary>
public sealed class EditorIsland : ContentControl
{
    private static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(160);
    private readonly UiTransition _reveal;
    private readonly bool _fromRight;
    private bool _contentEnabled = true;
    /// <summary>Requested contextual visibility; closing content stops accepting input immediately.</summary>
    public static readonly UiProperty<bool> IsOpenProperty = new("IsOpen", true, Invalidation.Layout | Invalidation.Tree);
    /// <summary>Creates an island adopting a fresh content tree. The parent owns this element and its content.</summary>
    /// <param name="content">Unowned panel view or surface.</param><param name="fromRight">Slide in from the right rather than left.</param>
    public EditorIsland(Element content, bool fromRight = false)
    {
        ArgumentNullException.ThrowIfNull(content);
        _fromRight = fromRight;
        _contentEnabled = content.IsEnabled;
        _reveal = new UiTransition(this, Invalidation.Layout);
        _reveal.MoveTo(1, TimeSpan.Zero);
        _reveal.ValueChanged += ApplyReveal;
        SetContent(content);
    }
    /// <summary>Whether the panel's entity or tool context is open.</summary>
    public bool IsOpen { get => Get(IsOpenProperty); set => Set(IsOpenProperty, value); }
    /// <summary>Current group opacity and reveal progress.</summary>
    public float Reveal => _reveal.Value;
    /// <summary>Whether the session is still advancing the reveal transition.</summary>
    public bool NeedsFrame => _reveal.IsRunning;
    /// <inheritdoc />
    protected override void OnPropertyChanged(object property)
    {
        base.OnPropertyChanged(property);
        if (!ReferenceEquals(property, IsOpenProperty)) return;
        if (IsOpen)
        {
            IsVisible = true;
            if (Child != null) Child.IsEnabled = _contentEnabled;
        }
        else if (Child != null) { _contentEnabled = Child.IsEnabled; Child.IsEnabled = false; }
        _reveal.MoveTo(IsOpen ? 1 : 0, Duration);
        ApplyReveal(Reveal);
    }
    private void ApplyReveal(float value)
    {
        Opacity = value;
        if (!IsOpen && value == 0) IsVisible = false;
    }
    /// <inheritdoc />
    protected override void ArrangeCore(Rect area)
    {
        var slide = (1 - Reveal) * 8 * (_fromRight ? 1 : -1);
        Child?.Arrange(new(area.X + slide, area.Y, area.Width, area.Height));
    }
}
