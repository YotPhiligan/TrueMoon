using TrueMoon.Argentis.Input;

namespace TrueMoon.Argentis.Layout;

internal sealed class WidthConditionalContent : ConditionalContent<bool>, IUiTreeParticipant
{
    private bool _visible = true;
    private readonly Func<Element?>? _focusFallback;

    internal WidthConditionalContent(Element container, float minimumWidth, Func<Element> content, Func<Element?>? focusFallback)
        : base(true, visible => visible ? content() : null)
    {
        _focusFallback = focusFallback;
        AttachmentChanged += () =>
        {
            if (IsAttached)
            {
                container.WidthArranged += OnWidthChanged;
                if (container.HasArrangedBounds) OnWidthChanged(container.Bounds.Width);
            }
            else container.WidthArranged -= OnWidthChanged;
        };

        void OnWidthChanged(float width) => _visible = width >= minimumWidth;
    }

    bool IUiFrameParticipant.NeedsFrame => _visible != AppliedState;

    void IUiFrameParticipant.AdvanceFrame(TimeSpan elapsed, IInputContext input)
    {
        if (input.HasPendingLayout) return;
        var restoreFocus = false;
        for (var node = input.FocusedElement; !_visible && node != null; node = node.Parent)
            if (node == this) { restoreFocus = true; break; }

        ApplyState(_visible);
        if (restoreFocus && input.FocusedElement == null && _focusFallback?.Invoke() is { } fallback)
            input.TryFocus(fallback);
    }
}
