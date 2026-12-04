namespace TrueMoon.Argentis.Layout;

/// <summary>Reveals retained content with a fade and an optional horizontal slide.</summary>
public class RevealPanel : ContentControl
{
    private static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(160);
    private readonly UiTransition _reveal;
    private readonly float _horizontalOffset;

    /// <summary>Requested open state. Closing excludes the content from input immediately.</summary>
    public static readonly UiProperty<bool> IsOpenProperty = new("IsOpen", true, Invalidation.Layout | Invalidation.Tree);

    /// <summary>Adopts content with an optional signed horizontal offset in logical units at the closed end.</summary>
    public RevealPanel(Element content, float horizontalOffset = 0)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (!float.IsFinite(horizontalOffset)) throw new ArgumentOutOfRangeException(nameof(horizontalOffset));
        _horizontalOffset = horizontalOffset;
        _reveal = new UiTransition(this, Invalidation.Layout);
        _reveal.MoveTo(1, TimeSpan.Zero);
        _reveal.ValueChanged += ApplyReveal;
        SetContent(content);
    }

    /// <summary>Whether the content is requested open.</summary>
    public bool IsOpen { get => Get(IsOpenProperty); set => Set(IsOpenProperty, value); }
    /// <summary>Current reveal progress, from hidden at zero to fully open at one.</summary>
    public float Reveal => _reveal.Value;
    /// <summary>Whether the session is advancing the reveal transition.</summary>
    public bool NeedsFrame => _reveal.IsRunning;

    // Keep the visible panel in the hit-test order during the fade while blocking input to its content.
    internal override bool BlocksChildInput => !IsOpen;

    /// <inheritdoc />
    protected override void OnPropertyChanged(object property)
    {
        base.OnPropertyChanged(property);
        if (!ReferenceEquals(property, IsOpenProperty)) return;
        if (IsOpen) IsVisible = true;
        _reveal.MoveTo(IsOpen ? 1 : 0, Duration);
        ApplyReveal(Reveal);
    }

    private void ApplyReveal(float value)
    {
        Opacity = value;
        if (!IsOpen && value == 0) IsVisible = false;
    }

    /// <inheritdoc />
    protected override void ArrangeCore(Rect area) =>
        base.ArrangeCore(area with { X = area.X + (1 - Reveal) * _horizontalOffset });
}
