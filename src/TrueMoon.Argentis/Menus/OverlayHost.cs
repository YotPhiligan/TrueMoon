using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Windows;

namespace TrueMoon.Argentis.Menus;

/// <summary>Owns ordinary content and one transient popup above it. Works within the same retained tree, renderer and input session.</summary>
public sealed partial class OverlayHost : ElementList, IOverlayHost, IUiInputObserver, IUiFrameParticipant
{
    internal static readonly UiProperty<Func<Element?>[]?> PopupFocusProperty = new("PopupFocus", null);
    private Element? _popup, _owner, _returnFocus;
    private IInputContext? _context;
    private ModelessPopup? _modeless;
    private Func<bool>? _contextMenuIsCurrent;
    private Rect _anchor;
    private ITextLayoutService? _layoutText;
    private int _ownerAttachmentVersion;
    private bool _tooltip;
    /// <summary>Space reserved from popup placement, without reducing the main content area.</summary>
    public static readonly UiProperty<Thickness> PopupInsetsProperty = new("PopupInsets", default, Invalidation.Layout,
        value => float.IsFinite(value.Left) && float.IsFinite(value.Top) && float.IsFinite(value.Right) && float.IsFinite(value.Bottom) &&
            value.Left >= 0 && value.Top >= 0 && value.Right >= 0 && value.Bottom >= 0);
    /// <summary>Minimum insets restricting popup placement. An overlaid window title bar also limits the popup area.</summary>
    public Thickness PopupInsets { get => Get(PopupInsetsProperty); set => Set(PopupInsetsProperty, value); }
    /// <summary>Creates a host and adopts fresh content.</summary>
    /// <param name="content">Unowned main content.</param>
    public OverlayHost(Element content) { ArgumentNullException.ThrowIfNull(content); Add(content); AttachmentChanged += Attachment; }
    /// <summary>Gets the main content, or null after removal from the tree.</summary>
    public Element? Content => Children.Count > 0 && !ReferenceEquals(Children[0], _popup) ? Children[0] : null;
    /// <summary>Gets the owned popup, or null.</summary>
    public Element? Popup => _popup is { IsVisible: true } ? _popup : null;
    internal Element? InteractivePopup => !_tooltip ? Popup : null;
    internal Element? OwnedPopup => _popup;
    /// <summary>Gets the borrowed owner of the active popup.</summary>
    public Element? PopupOwner => _owner;

    /// <summary>Finds the attached overlay host for an element in its current window.</summary>
    /// <remarks>Prefers an ancestor host. Window chrome can borrow a host on the window's single-child content path.</remarks>
    public static IOverlayHost? FindFor(Element owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        owner.VerifyAccess();
        return FindAttached(owner);
    }

    internal static OverlayHost? FindAttached(Element owner, bool outermost = false)
    {
        if (!owner.IsAttached) return null;
        OverlayHost? found = null;
        for (var node = owner.Parent; node != null; node = node.Parent)
        {
            if (node is OverlayHost { IsAttached: true } host)
            {
                if (!outermost) return host;
                found = host;
            }
            if (node is WindowFrame frame)
            {
                if (found != null) return found;
                for (var content = frame.Content; ; content = content.Children[0])
                {
                    if (content is OverlayHost { IsAttached: true } windowHost) return windowHost;
                    if (content.Children.Count != 1) return null;
                }
            }
        }
        return found;
    }

    void IOverlayHost.ReleasePopupOwner(Element owner)
    {
        if (!ReferenceEquals(_owner, owner) || _popup == null) return;
        // Attachment callbacks may hide the popup, but tree mutation waits for the host's next pass.
        _owner = _returnFocus = null;
        _context = null;
        _modeless = null;
        _contextMenuIsCurrent = null;
        _popup.IsVisible = false;
    }

    void IOverlayHost.UpdatePopupAnchor(Element owner, Rect anchor)
    {
        if (!ReferenceEquals(owner, _owner) || _anchor == anchor) return;
        _anchor = anchor;
        Invalidate(Invalidation.Layout);
    }

    /// <inheritdoc />
    public bool NeedsFrame => NeedsValidationFrame || NeedsTooltipFrame ||
        _popup != null && !HasCurrentOwner;
    private bool HasCurrentOwner => _owner is { IsDisposed: false, IsAttached: true, IsVisible: true, IsEffectivelyEnabled: true } owner &&
        owner.AttachmentVersion == _ownerAttachmentVersion && !Hidden(owner) && _contextMenuIsCurrent?.Invoke() != false;
    /// <inheritdoc />
    public void AdvanceFrame(TimeSpan elapsed, IInputContext context)
    {
        AdvanceValidationHint(elapsed, context);
        AdvanceTooltip(elapsed, context);
        if (_popup != null && !HasCurrentOwner) CloseUnavailableOwner();
    }

    internal Element? GetManagedPopup(Element owner) => _modeless != null && HasCurrentOwner &&
        ReferenceEquals(owner, _owner) ? Popup : null;

    internal bool HasPopupWithin(Element container) => !_tooltip && Popup != null && IsWithin(_owner, container);

    internal void InvalidateContextMenu(TreeView owner)
    {
        if (ReferenceEquals(_owner, owner) && _contextMenuIsCurrent?.Invoke() == false) Invalidate();
    }

    internal bool OpenContextMenu(TreeView owner, IEnumerable<MenuAction> actions, Rect anchor, IInputContext input, Func<bool> isCurrent)
    {
        var items = actions.Take(MenuPopup.MaximumActions + 1).Select(action => action?.Command is { } command && command is not IMenuSessionCommand
            ? action with { Command = new ContextCommand(command, isCurrent) } : action!).ToArray();
        if (items.Length == 0 || !isCurrent()) return false;
        MenuPopup? popup = null;
        popup = new MenuPopup(items, () => { if (ReferenceEquals(_popup, popup)) Close(); }, isCurrent);
        try
        {
            OpenCore(owner, popup, anchor, input, owner, tooltip: false, modeless: null, contextMenuIsCurrent: isCurrent);
            popup.FocusFirst(input);
            return true;
        }
        catch (Exception original)
        {
            CleanFailedOpening(popup, owner, original);
            throw;
        }
    }

    private sealed class ContextCommand(IUiCommand command, Func<bool> isCurrent) : IUiCommand
    {
        public bool CanExecute => isCurrent() && command.CanExecute;
        public event Action? CanExecuteChanged
        {
            add => command.CanExecuteChanged += value;
            remove => command.CanExecuteChanged -= value;
        }
        public void Execute() { if (CanExecute) command.Execute(); }
    }

    internal void TogglePopup(Button trigger, Func<Element?> create, Action<Element> prepare, IInputContext input,
        Func<Element?>? returnFallback)
    {
        if (ReferenceEquals(trigger, _owner)) { Close(); return; }
        if (create() is not { } popup) return;
        try
        {
            var statusBar = AncestorStatusBar(trigger);
            var policy = new ModelessPopup(statusBar, returnFallback);
            OpenCore(trigger, popup, policy.Anchor(trigger), input, trigger, tooltip: false, policy, prepare);
            if (ReferenceEquals(popup, _popup) && popup.Get(PopupFocusProperty) is { } targets)
                foreach (var target in targets)
                    if (target() is { } candidate && IsWithin(candidate, popup) && input.TryFocus(candidate)) break;
        }
        catch (Exception original)
        {
            CleanFailedOpening(popup, trigger, original);
            throw;
        }
    }

    private void CleanFailedOpening(Element popup, Element owner, Exception original)
    {
        try
        {
            if (ReferenceEquals(_popup, popup) && (_owner == null || ReferenceEquals(_owner, owner))) Close(false);
            else if (popup.Parent == null && !popup.IsAttached && !popup.IsDisposed) popup.Dispose();
        }
        catch (Exception cleanup) { throw new AggregateException(original, cleanup); }
    }

    private void CloseUnavailableOwner() =>
        Close(restoreFocus: _modeless != null && _owner is { IsAttached: true } owner &&
            owner.AttachmentVersion == _ownerAttachmentVersion);

    private static StatusBar? AncestorStatusBar(Element element)
    {
        for (var node = element.Parent; node != null; node = node.Parent)
            if (node is StatusBar bar) return bar;
        return null;
    }

    private static bool IsWithin(Element? element, Element ancestor)
    {
        for (; element != null; element = element.Parent)
            if (ReferenceEquals(element, ancestor)) return true;
        return false;
    }

    private sealed record ModelessPopup(StatusBar? StatusBar, Func<Element?>? Fallback)
    {
        internal Rect Anchor(Element trigger) => StatusBar is { } bar
            ? trigger.Bounds with { Y = bar.Bounds.Y, Height = bar.Bounds.Height }
            : trigger.Bounds;

        internal Element? ReturnFallback() => Fallback?.Invoke() ?? StatusBar?.DetailsFocusTarget;
    }
    /// <summary>Raised after a popup is removed, before its owner may open another.</summary>
    public event Action? Closed;
    /// <summary>Adopts a fresh popup, replacing and disposing the previous one.</summary>
    /// <param name="owner">Live trigger/control; may be a sibling outside this host.</param><param name="popup">Unowned transient tree.</param>
    /// <param name="anchor">Root-coordinate anchor, normally the menu heading.</param><param name="context">Borrowed focus services until Close/detach.</param>
    /// <param name="returnFocus">Live focus target on dismissal.</param><param name="tooltip">Non-focusable hint; outside input passes through.</param>
    public void Open(Element owner, Element popup, Rect anchor, IInputContext context, Element? returnFocus = null, bool tooltip = false) =>
        OpenCore(owner, popup, anchor, context, returnFocus, tooltip, null);

    private void OpenCore(Element owner, Element popup, Rect anchor, IInputContext context, Element? returnFocus, bool tooltip,
        ModelessPopup? modeless, Action<Element>? prepare = null, Func<bool>? contextMenuIsCurrent = null)
    {
        VerifyAccess(); ArgumentNullException.ThrowIfNull(owner); ArgumentNullException.ThrowIfNull(popup); ArgumentNullException.ThrowIfNull(context);
        if (owner.IsDisposed || !owner.IsAttached) throw new ArgumentException("Popup owner must be attached.", nameof(owner));
        static Element RootOf(Element element) { while (element.Parent != null) element = element.Parent; return element; }
        if (!IsAttached || !ReferenceEquals(RootOf(owner), RootOf(this))) throw new ArgumentException("Popup owner must belong to the same UI tree.", nameof(owner));
        if (!float.IsFinite(anchor.X) || !float.IsFinite(anchor.Y) || !float.IsFinite(anchor.Width) || !float.IsFinite(anchor.Height) || anchor.Width < 0 || anchor.Height < 0)
            throw new ArgumentOutOfRangeException(nameof(anchor));
        ValidateChildChange(popup, _popup);
        prepare?.Invoke(popup);
        if (!ReferenceEquals(popup, _validationPopup)) CancelValidationHint();
        if (!ReferenceEquals(popup, _tooltipPopup)) CancelTooltip();
        Close(false);
        _owner = owner; _anchor = anchor; _context = context; _returnFocus = returnFocus; _tooltip = tooltip;
        _modeless = modeless;
        _contextMenuIsCurrent = contextMenuIsCurrent;
        _ownerAttachmentVersion = owner.AttachmentVersion;
        _popup = popup;
        try { Add(popup); }
        catch
        {
            if (!ReferenceEquals(popup.Parent, this)) _popup = null;
            _owner = null; _context = null; _returnFocus = null; _modeless = null;
            _contextMenuIsCurrent = null;
            throw;
        }
    }
    /// <summary>Removes and disposes the active popup, returning focus only to a still-live target.</summary>
    /// <param name="restoreFocus">Whether to restore focus.</param>
    public void Close(bool restoreFocus = true)
    {
        VerifyAccess(); var popup = _popup; if (popup == null) return;
        if (ReferenceEquals(popup, _validationPopup)) ForgetValidationHint();
        if (ReferenceEquals(popup, _tooltipPopup)) ForgetTooltip();
        var context = _context; var target = _returnFocus; var modeless = _modeless;
        var focus = modeless != null && restoreFocus ? context?.FocusedElement : null;
        _popup = _owner = _returnFocus = null; _context = null;
        _modeless = null;
        _contextMenuIsCurrent = null;
        List<Exception> errors = [];
        try { Items.Remove(popup); } catch (Exception error) { errors.Add(error); }
        if (popup.Parent == null) try { popup.Dispose(); } catch (Exception error) { errors.Add(error); }
        if (restoreFocus && modeless != null && context != null && _popup == null &&
            (focus == null || IsWithin(focus, popup)) && context.FocusedElement == null)
        {
            try
            {
                if ((target == null || !context.TryFocus(target)) && modeless.ReturnFallback() is { } fallback)
                    context.TryFocus(fallback);
            }
            catch (Exception error) { errors.Add(error); }
        }
        else if (restoreFocus && modeless == null &&
            target is { IsDisposed: false, IsAttached: true, IsVisible: true, IsEffectivelyEnabled: true, Focusable: true })
            try { context?.Focus(target); } catch (ArgumentException) { /* A hidden ancestor/ended attachment cannot receive focus. */ }
        try { Closed?.Invoke(); } catch (Exception error) { errors.Add(error); }
        TreeChange.ThrowErrors(errors);
    }
    private void Attachment()
    {
        if (IsAttached) { if (_popup != null && _owner == null) Dispatch(() => Close(false)); return; }
        // A detached retained tree remains caller-owned. Structural changes cannot run in
        // attachment notifications; hide immediately, release host/focus references and
        // let the session dispose it after the tree change. Reattachment also closes it if it moved.
        _owner = _returnFocus = null; _context = null;
        _modeless = null;
        _contextMenuIsCurrent = null;
        ForgetValidationHint();
        ForgetTooltip();
        if (_popup is { IsDisposed: false }) _popup.IsVisible = false;
    }
    /// <inheritdoc />
    public bool PreviewInput(UiInput input, IInputContext context)
    {
        ObserveValidationHint(input);
        ObserveTooltip(input);
        if (_popup == null || !_popup.IsVisible) return false;
        if (!HasCurrentOwner) { CloseUnavailableOwner(); return false; }
        if (input.Kind == InputKind.FocusLost) { Close(false); return false; }
        if (input.Kind == InputKind.KeyDown && input.Key == UiKey.Escape) { var consume = !_tooltip; Close(); return consume; }
        if (_modeless != null && input.Kind == InputKind.KeyDown && input.Key == UiKey.Tab) { Close(); return false; }
        if (input.Kind == InputKind.PointerDown && !_popup.Bounds.Contains(input.X, input.Y) && !_owner!.Bounds.Contains(input.X, input.Y))
        {
            var withinBar = _modeless?.StatusBar?.Bounds.Contains(input.X, input.Y) == true;
            var consume = !_tooltip && !withinBar;
            Close(!withinBar);
            return consume;
        }
        return false;
    }
    private static bool Hidden(Element owner) { for (Element? node = owner; node != null; node = node.Parent) if (!node.IsVisible) return true; return false; }
    /// <inheritdoc />
    protected override Size MeasureCore(Size available, ITextLayoutService text)
    {
        _layoutText = text;
        var content = Content;
        content?.Measure(available, text);
        var insets = PopupInsets;
        var top = Math.Max(insets.Top, WindowFrame.GetMeasuredContentTopInset(this));
        _popup?.Measure(new(Math.Max(0, available.Width - insets.Horizontal), Math.Max(0, available.Height - top - insets.Bottom)), text);
        return content?.DesiredSize ?? default;
    }
    /// <inheritdoc />
    protected override void ArrangeCore(Rect area)
    {
        Content?.Arrange(area);
        if (_popup == null) return;
        var insets = PopupInsets;
        var safeArea = WindowFrame.GetContentSafeArea(this, area);
        var left = Math.Min(area.Width, insets.Left);
        var top = Math.Min(area.Height, Math.Max(insets.Top, safeArea.Y - area.Y));
        area = new(area.X + left, area.Y + top, Math.Max(0, area.Width - left - insets.Right), Math.Max(0, area.Height - top - insets.Bottom));
        if (_layoutText is { } text) _popup.Measure(new(area.Width, area.Height), text);
        var anchor = _modeless != null && _owner != null ? _modeless.Anchor(_owner) : _anchor;
        _popup.Arrange(PlacePopup(area, anchor, _popup.DesiredSize));
    }

    internal static Rect PlacePopup(Rect area, Rect anchor, Size desired)
    {
        var width = Math.Min(area.Width, desired.Width); var height = Math.Min(area.Height, desired.Height);
        var x = Math.Clamp(anchor.X, area.X, Math.Max(area.X, area.X + area.Width - width));
        var below = anchor.Y + anchor.Height;
        var y = below + height <= area.Y + area.Height ? below : anchor.Y - height;
        y = Math.Clamp(y, area.Y, Math.Max(area.Y, area.Y + area.Height - height));
        return new(x, y, width, height);
    }
    /// <inheritdoc />
    public override void Dispose()
    {
        try { base.Dispose(); }
        finally
        {
            if (IsDisposed)
            {
                ForgetValidationHint();
                ForgetTooltip();
                _tooltipScopes.Clear();
                _popup = _owner = _returnFocus = null;
                _layoutText = null;
                _context = null;
                _modeless = null;
                _contextMenuIsCurrent = null;
                Closed = null;
                AttachmentChanged -= Attachment;
            }
        }
    }
}
