using TrueMoon.Argentis.Input;

namespace TrueMoon.Argentis.Menus;

public sealed partial class OverlayHost
{
    private readonly List<TooltipScope> _tooltipScopes = [];
    private TooltipScope? _tooltipScope;
    private Element? _tooltipPopup;
    private DelayedHoverHint _hoverTooltip;
    private string? _shownTooltipText;
    private bool _shownTooltipEnabled;

    /// <summary>Shows pointer hints for elements with <see cref="Element.Tooltip"/> in the supplied scope.</summary>
    /// <param name="scope">Borrowed owner in the same UI tree. The scope may contain disabled hint targets.</param>
    /// <param name="factory">Creates an unparented popup. The overlay owns a successfully adopted popup.</param>
    /// <param name="formatText">Optional text transformation, for example an explanation for a disabled action.</param>
    /// <returns>A registration owned by the caller. Dispose it on the UI owner thread.</returns>
    public IDisposable RegisterTooltips(Element scope, IFactory<Element, string> factory, Func<Element, string>? formatText = null)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(factory);
        var result = new TooltipScope(this, scope, factory, formatText);
        _tooltipScopes.Add(result);
        return result;
    }

    private bool NeedsTooltipFrame => _hoverTooltip.IsPending ||
        _tooltipPopup is not null && !TooltipIsCurrent();

    private void ObserveTooltip(UiInput input)
    {
        if (input.Kind is InputKind.PointerDown or InputKind.KeyDown or InputKind.FocusLost)
        {
            CancelTooltip();
            return;
        }
        if (input.Kind != InputKind.PointerMove || Popup != null && !ReferenceEquals(Popup, _tooltipPopup)) return;

        var (scope, target) = TooltipAt(input.X, input.Y);
        if (ReferenceEquals(target, _hoverTooltip.Target)) return;
        CancelTooltip();
        if (target == null) return;
        _tooltipScope = scope;
        _hoverTooltip.Start(target, input.X, input.Y, target.Theme.TooltipDelay, immediate: true);
        Invalidate();
    }

    private void AdvanceTooltip(TimeSpan elapsed, IInputContext context)
    {
        if (_hoverTooltip.Target is not { } target || _tooltipScope is not { } scope) return;
        var layoutPending = context.HasPendingLayout;
        if (!layoutPending && !TooltipIsCurrent()) { CancelTooltip(); return; }
        if (!_hoverTooltip.Advance(elapsed, layoutPending) || Popup != null) return;
        var text = scope.FormatText?.Invoke(target) ?? target.EffectiveTooltip;
        var popup = scope.Factory.Create(text) ?? throw new InvalidOperationException("Tooltip factory returned null.");
        _tooltipPopup = popup;
        _shownTooltipText = target.EffectiveTooltip;
        _shownTooltipEnabled = target.IsEffectivelyEnabled;
        try { Open(scope.Owner, popup, target.Bounds, context, tooltip: true); }
        catch (Exception original)
        {
            ForgetTooltip();
            if (popup.Parent == null && !popup.IsDisposed)
                try { popup.Dispose(); } catch (Exception cleanup) { throw new AggregateException(original, cleanup); }
            throw;
        }
    }

    private bool TooltipIsCurrent()
    {
        var (scope, target) = TooltipAt(_hoverTooltip.X, _hoverTooltip.Y);
        return ReferenceEquals(scope, _tooltipScope) && _hoverTooltip.IsCurrent(target) &&
            (_tooltipPopup == null || target is not null && target.EffectiveTooltip == _shownTooltipText &&
                target.IsEffectivelyEnabled == _shownTooltipEnabled);
    }

    private (TooltipScope? Scope, Element? Target) TooltipAt(float x, float y)
    {
        var root = Root(this);
        for (var i = _tooltipScopes.Count - 1; i >= 0; i--)
        {
            var scope = _tooltipScopes[i];
            var owner = scope.Owner;
            if (!owner.IsAttached || owner.IsDisposed || !ReferenceEquals(Root(owner), root) || !owner.IsEffectivelyEnabled) continue;
            var ancestor = owner.Parent;
            for (; ancestor != null; ancestor = ancestor.Parent)
                if (!ancestor.IsVisible || !ancestor.ChildClipBounds.Contains(x, y)) break;
            if (ancestor == null && TooltipIn(owner, x, y) is { } target) return (scope, target);
        }
        return default;

        static Element Root(Element element)
        {
            while (element.Parent != null) element = element.Parent;
            return element;
        }
    }

    internal bool HandlesTooltip(Element target)
    {
        if (Popup != null) return true;
        foreach (var scope in _tooltipScopes)
            for (Element? node = target; node != null; node = node.Parent)
                if (ReferenceEquals(node, scope.Owner)) return true;
        return false;
    }

    internal static Element? TooltipIn(Element node, float x, float y)
    {
        if (!node.IsAttached || !node.IsVisible || node.IsInputBlocked || node.IsDisposed || !node.Bounds.Contains(x, y)) return null;
        if (node.ChildClipBounds.Contains(x, y))
            for (var i = node.Children.Count - 1; i >= 0; i--)
            {
                var child = node.Children[i];
                if (child.IsVisible && child.Bounds.Contains(x, y))
                    return TooltipIn(child, x, y) ?? (node.EffectiveTooltip.Length == 0 ? null : node);
            }
        return node.EffectiveTooltip.Length == 0 ? null : node;
    }

    private void CancelTooltip()
    {
        var popup = _tooltipPopup;
        ForgetTooltip();
        if (popup != null && ReferenceEquals(popup, _popup)) Close(false);
    }

    private void ForgetTooltip()
    {
        _tooltipPopup = null;
        _shownTooltipText = null;
        _tooltipScope = null;
        _hoverTooltip.Reset();
    }

    private sealed class TooltipScope(OverlayHost host, Element owner, IFactory<Element, string> factory,
        Func<Element, string>? formatText) : IDisposable
    {
        public Element Owner => owner;
        public IFactory<Element, string> Factory => factory;
        public Func<Element, string>? FormatText => formatText;

        public void Dispose()
        {
            if (host.IsDisposed) return;
            host.VerifyAccess();
            if (!host._tooltipScopes.Remove(this)) return;
            host.Invalidate();
        }
    }
}
