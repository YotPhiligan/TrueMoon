using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Localization;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Windows;

namespace TrueMoon.Argentis.Menus;

/// <summary>Compact hover/click/keyboard menu bar with reversible disclosure. Borrows an overlay host and commands.</summary>
public sealed class MenuBar : ElementList, IMenu, IUiFrameParticipant, IUiInputObserver
{
    internal static readonly UiProperty<bool> TitleBarActivityProperty = new("TitleBarActivity", false);
    internal bool KeepsTitleBarActive => IsAttached && Get(TitleBarActivityProperty) && (IsExpanded || IsMenuOpen);

    internal override bool SquareDescendantButtons => true;
    private readonly IOverlayHost? _explicitHost;
    private IOverlayHost? _host;
    private MenuGroup[] _groups;
    private readonly Dictionary<string, Button> _headings = new(StringComparer.Ordinal);
    private readonly UiTransition _reveal;
    private readonly MoreTrigger _more;
    private TimeSpan _closeRemaining;
    private int _open = -1;
    private bool _expanded;
    private bool _pinned;
    private bool _openFirstWhenRevealed;
    internal Func<bool>? GroupsAreCurrent { get; set; }
    private bool HasCurrentGroups => GroupsAreCurrent?.Invoke() != false;
    private bool CanUseGroups => _groups.Length != 0 && HasCurrentGroups && _host != null;
    private TimeSpan _animationDuration = TimeSpan.FromMilliseconds(180), _closeDelay = TimeSpan.FromMilliseconds(240);
    /// <summary>Creates an independent bar. Its parent owns it, and the host owns each open popup.</summary>
    /// <param name="overlays">Borrowed host in the same UI tree.</param><param name="groups">Frozen top-level groups.</param>
    public MenuBar(IOverlayHost overlays, IEnumerable<MenuGroup> groups)
        : this(groups, overlays ?? throw new ArgumentNullException(nameof(overlays))) { }
    /// <summary>Creates a menu bar that uses its containing window's overlay host.</summary>
    public MenuBar() : this([]) { }
    /// <summary>Creates a contextual menu bar with the given top-level groups.</summary>
    public MenuBar(IEnumerable<MenuGroup> groups) : this(groups, null) { }

    private MenuBar(IEnumerable<MenuGroup> groups, IOverlayHost? explicitHost)
    {
        _reveal = new(this, Invalidation.Layout);
        _explicitHost = explicitHost;
        _groups = SnapshotGroups(groups);
        WindowRegion = WindowRegionRole.Client;
        _more = new(this) { IsEnabled = _groups.Length != 0 }; Add(_more);
        foreach (var group in _groups)
        {
            var button = new Heading(this, group.Id, group.Label);
            button.Present(group);
            _headings.Add(group.Id, button);
            Add(button);
        }
        AttachmentChanged += Attachment;
    }
    /// <summary>Gets the small disclosure button.</summary>
    public IconButton MoreButton => _more;
    /// <summary>Gets stable heading controls by identity.</summary>
    public IReadOnlyDictionary<string, Button> Headings => _headings;
    /// <summary>Gets frozen groups.</summary>
    public IReadOnlyList<MenuGroup> Groups => Array.AsReadOnly(_groups);

    /// <summary>Applies a group snapshot, retaining the heading buttons for surviving identities.</summary>
    /// <remarks>A change to the open group closes its popup and restores focus to the disclosure button.</remarks>
    public void SetGroups(IEnumerable<MenuGroup> groups)
    {
        VerifyTreeAccess();
        var next = SnapshotGroups(groups);
        if (_groups.Length == next.Length && _groups.Zip(next).All(pair => SameGroup(pair.First, pair.Second))) return;

        var open = IsMenuOpen ? _groups[_open] : null;
        var nextOpen = open == null ? -1 : Array.FindIndex(next, group => group.Id == open.Id);
        if (open != null && (nextOpen < 0 || !SameGroup(open, next[nextOpen])))
        {
            CloseMenu();
            nextOpen = -1;
        }

        var children = new Element[next.Length + 1];
        children[0] = _more;
        var drafts = new List<Heading>();
        for (var index = 0; index < next.Length; index++)
        {
            var group = next[index];
            if (!_headings.TryGetValue(group.Id, out var heading))
            {
                var draft = new Heading(this, group.Id, group.Label);
                drafts.Add(draft);
                heading = draft;
            }
            children[index + 1] = heading;
        }

        try
        {
            Items.Reconcile(children, () =>
            {
                _groups = next;
                _open = nextOpen;
                _headings.Clear();
                for (var index = 0; index < next.Length; index++)
                    _headings.Add(next[index].Id, (Button)children[index + 1]);
            });
            _more.IsEnabled = _groups.Length != 0;
            if (_groups.Length == 0) Expand(false, true);
            foreach (var group in _groups) ((Heading)_headings[group.Id]).Present(group);
        }
        catch (Exception original)
        {
            var errors = new List<Exception> { original };
            foreach (var draft in drafts)
                if (draft is { Parent: null, IsDisposed: false })
                    try { draft.Dispose(); } catch (Exception cleanup) { errors.Add(cleanup); }
            TreeChange.ThrowErrors(errors);
        }
    }

    private static MenuGroup[] SnapshotGroups(IEnumerable<MenuGroup> groups)
    {
        ArgumentNullException.ThrowIfNull(groups);
        var snapshot = groups.ToArray();
        if (snapshot.Any(group => group == null) ||
            snapshot.Select(group => group.Id).Distinct(StringComparer.Ordinal).Count() != snapshot.Length)
            throw new ArgumentException("Menus must have distinct valid identities.", nameof(groups));
        return snapshot;
    }

    private static bool SameGroup(MenuGroup previous, MenuGroup current)
    {
        if (ReferenceEquals(previous, current)) return true;
        if (previous.Id != current.Id || previous.Label != current.Label || previous.LabelKey != current.LabelKey ||
            previous.Actions.Count != current.Actions.Count)
            return false;
        for (var index = 0; index < previous.Actions.Count; index++)
        {
            var left = previous.Actions[index];
            var right = current.Actions[index];
            if (!ReferenceEquals(left.Command, right.Command) || left != right) return false;
        }
        return true;
    }

    private int IndexOfGroup(string id) => Array.FindIndex(_groups, group => group.Id == id);
    private bool IsGroupOpen(string id) => IsMenuOpen && _groups[_open].Id == id;
    /// <summary>Gets the interpolation fraction.</summary>
    public float RevealProgress => _reveal.Value;
    /// <summary>Gets/sets reveal duration; zero disables motion.</summary>
    public TimeSpan AnimationDuration
    {
        get => _animationDuration;
        set { VerifyAccess(); if (value < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(value)); _animationDuration = value; _reveal.MoveTo(_expanded ? 1 : 0, value); Invalidate(Invalidation.Layout); }
    }
    /// <summary>Gets/sets pointer-leave grace period.</summary>
    public TimeSpan CloseDelay { get => _closeDelay; set { VerifyAccess(); if (value < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(value)); _closeDelay = value; } }
    /// <inheritdoc />
    public bool IsExpanded => _expanded;
    /// <inheritdoc />
    public bool IsMenuOpen => _open >= 0 && ReferenceEquals(_host?.PopupOwner, this);
    /// <inheritdoc />
    public bool NeedsFrame => _reveal.IsRunning || _closeRemaining > TimeSpan.Zero || _openFirstWhenRevealed;
    /// <inheritdoc />
    public int InputPriority => 10;
    private void Expand(bool expanded, bool immediate = false)
    {
        _expanded = expanded; _closeRemaining = TimeSpan.Zero;
        if (!expanded) _openFirstWhenRevealed = false;
        _reveal.MoveTo(expanded ? 1 : 0, immediate ? TimeSpan.Zero : AnimationDuration); Invalidate(Invalidation.Layout);
    }
    /// <summary>Opens a known group, also used by keyboard adapters. Headings are revealed immediately for stable anchors.</summary>
    /// <param name="id">Group identity.</param><param name="context">Borrowed input services.</param>
    public void OpenGroup(string id, IInputContext context)
    {
        VerifyAccess(); ArgumentNullException.ThrowIfNull(context);
        if (!HasCurrentGroups) return;
        var index = IndexOfGroup(id);
        if (index < 0) throw new ArgumentException("Unknown menu.", nameof(id));
        var host = ConnectHost();
        if (host == null) return;
        _openFirstWhenRevealed = false;
        Expand(true, true);
        var heading = _headings[id];
        var popup = new Popup(this, host, _groups[index].Actions);
        try
        {
            host.Open(this, popup, heading.Bounds, context, _more);
            _open = index;
            Expand(true, true);
        }
        catch { if (popup.Parent == null && !popup.IsDisposed) popup.Dispose(); throw; }
        popup.FocusFirst(context);
    }
    /// <inheritdoc />
    public void CloseMenu() { VerifyAccess(); _pinned = false; if (ReferenceEquals(_host?.PopupOwner, this)) _host!.Close(); _open = -1; Expand(false); }
    internal void CloseForWindowInput(IInputContext context)
    {
        var returnFocus = !IsMenuOpen && ContainsFocus(context.FocusedElement);
        CloseMenu();
        if (returnFocus) context.TryFocus(_more);
    }

    private void PopupClosed()
    {
        if (ReferenceEquals(_host?.PopupOwner, this)) return;
        _open = -1;
        _pinned = false;
        Expand(false);
    }

    private IOverlayHost? ConnectHost()
    {
        var host = _explicitHost ?? OverlayHost.FindFor(this);
        if (host is { IsAttached: false }) host = null;
        if (ReferenceEquals(host, _host)) return host;
        DisconnectHost();
        _host = host;
        if (host != null)
        {
            host.Closed += PopupClosed;
            host.AttachmentChanged += HostAttachmentChanged;
        }
        return host;
    }

    private void HostAttachmentChanged()
    {
        if (_host is not { IsAttached: false }) return;
        DisconnectHost();
        _pinned = false;
        Expand(false, immediate: true);
    }

    private void DisconnectHost()
    {
        if (_host is not { } host) return;
        _host = null;
        _open = -1;
        host.Closed -= PopupClosed;
        host.AttachmentChanged -= HostAttachmentChanged;
        host.ReleasePopupOwner(this);
    }
    private bool ContainsFocus(Element? focused)
    {
        for (; focused != null; focused = focused.Parent)
            if (ReferenceEquals(this, focused)) return true;
        return false;
    }
    /// <inheritdoc />
    public bool PreviewInput(UiInput input, IInputContext context)
    {
        if (_host is not { IsAttached: true }) ConnectHost();
        if (!CanUseGroups) return false;
        if (input.Kind == InputKind.FocusLost) { if (IsMenuOpen) _host!.Close(false); _pinned = false; _open = -1; Expand(false, true); return false; }
        if (input.Kind == InputKind.KeyDown && input.Key == UiKey.F10 && !input.Shift) { _pinned = true; _openFirstWhenRevealed = false; Expand(true, true); context.Focus(_headings[_groups[0].Id]); return true; }
        if (input.Kind == InputKind.KeyDown && input.Key == UiKey.Escape && (_expanded || IsMenuOpen)) { CloseMenu(); context.Focus(_more); return true; }
        if (input.Kind == InputKind.KeyDown && input.Key is UiKey.Left or UiKey.Right && IsMenuOpen)
        { OpenGroup(_groups[(_open + (input.Key == UiKey.Right ? 1 : _groups.Length - 1)) % _groups.Length].Id, context); return true; }
        if (input.Kind == InputKind.KeyDown && input.Key == UiKey.Tab && (IsMenuOpen || _openFirstWhenRevealed)) { _host!.Close(false); _pinned = false; Expand(false); context.Focus(_more); return false; }
        if (input.Kind is InputKind.PointerMove or InputKind.PointerDown)
        {
            var inside = Bounds.Contains(input.X, input.Y) || IsMenuOpen && _host?.Popup is { } popup && popup.Bounds.Contains(input.X, input.Y);
            if (inside) { _closeRemaining = TimeSpan.Zero; if (!_expanded) Expand(true); }
            else if (input.Kind == InputKind.PointerDown && _expanded && !IsMenuOpen) { _pinned = false; Expand(false); }
            else if (_expanded && !IsMenuOpen && !_pinned && _closeRemaining == TimeSpan.Zero && !ContainsFocus(context.FocusedElement))
            { if (CloseDelay == TimeSpan.Zero) Expand(false); else _closeRemaining = CloseDelay; }
        }
        return false;
    }
    /// <inheritdoc />
    public void AdvanceFrame(TimeSpan elapsed, IInputContext context)
    {
        if (_closeRemaining > TimeSpan.Zero && (_closeRemaining -= elapsed) <= TimeSpan.Zero)
        {
            var overdue = -_closeRemaining;
            Expand(false);
            _reveal.AdvanceBy(overdue);
        }
        else _reveal.AdvanceFrame(elapsed);
        OpenFirstIfReady(context);
    }
    private void OpenFirstIfReady(IInputContext context)
    {
        if (_openFirstWhenRevealed && CanUseGroups && !_reveal.IsRunning && _headings[_groups[0].Id].Bounds.Width > 0)
            OpenGroup(_groups[0].Id, context);
    }
    private void Attachment()
    {
        if (IsAttached) { ConnectHost(); return; }
        DisconnectHost();
        _open = -1; _pinned = false; _openFirstWhenRevealed = false; _expanded = false; _closeRemaining = TimeSpan.Zero; _reveal.MoveTo(0, TimeSpan.Zero);
    }
    /// <inheritdoc />
    protected override Size MeasureCore(Size available, ITextLayoutService text)
    { foreach (var child in Children) child.Measure(available, text); return new(32 + _reveal.Value * Children.Skip(1).Sum(c => c.DesiredSize.Width), 32); }
    /// <inheritdoc />
    protected override void ArrangeCore(Rect area)
    {
        var x = area.X; _more.Arrange(new(x, area.Y + (area.Height - 32) / 2, 32, Math.Min(32, area.Height))); x += 32;
        foreach (var heading in Children.Skip(1)) { heading.Arrange(new(x, area.Y, heading.DesiredSize.Width, area.Height)); x += heading.DesiredSize.Width; }
        if (IsMenuOpen) _host!.UpdatePopupAnchor(this, _headings[_groups[_open].Id].Bounds);
    }
    /// <inheritdoc />
    public override void Dispose()
    {
        try { base.Dispose(); }
        finally { if (IsDisposed) { GroupsAreCurrent = null; DisconnectHost(); AttachmentChanged -= Attachment; } }
    }
    internal sealed class MoreTrigger(MenuBar bar) : IconButton(UiSymbol.More, "Меню · F10")
    {
        protected override float ThemeBorderWidth => 0;
        protected override Color ThemeBackground => IsPressed ? Theme.ControlPressed : IsHovered ? Theme.ControlHover : Color.Transparent;
        internal float RevealProgress => bar.RevealProgress;
        protected override void Activate(IInputContext context)
        {
            if (!bar.CanUseGroups) return;
            if (bar._pinned || bar.IsMenuOpen) { bar.CloseMenu(); context.Focus(this); }
            else
            {
                bar._pinned = true; bar.Expand(true); bar._openFirstWhenRevealed = true;
                context.Focus(this); bar.OpenFirstIfReady(context);
            }
        }
    }
    private sealed class Heading(MenuBar bar, string id, string label) : Button(label)
    {
        private LocalizedPropertyBinding? _label;

        internal void Present(MenuGroup group)
        {
            if (_label != null) _label.PresentLabel(group.LabelKey, group.Label);
            else if (group.LabelKey is { } key) _label = LocalizedPropertyBinding.BindLabel(this, ValueProperty, key, group.Label);
            else Value = group.Label;
        }

        public override bool Focusable => bar.IsExpanded;
        protected override float ThemeBorderWidth => 0;
        protected override Thickness ThemePadding => new(9, 6, 9, 6);
        public override bool HandleInput(UiInput input, IInputContext context)
        {
            if (!bar.CanUseGroups) return false;
            if (input.Kind == InputKind.PointerMove && bar.IsMenuOpen && !bar.IsGroupOpen(id)) { bar.OpenGroup(id, context); return true; }
            if (input.Kind == InputKind.KeyDown && input.Key is UiKey.Down or UiKey.Up) { bar.OpenGroup(id, context); return true; }
            if (input.Kind == InputKind.KeyDown && input.Key is UiKey.Right or UiKey.Left)
            { context.Focus(bar.Children[1 + (bar.IndexOfGroup(id) + (input.Key == UiKey.Right ? 1 : bar._groups.Length - 1)) % bar._groups.Length]); return true; }
            return base.HandleInput(input, context);
        }
        protected override void Activate(IInputContext context)
        {
            if (!bar.CanUseGroups) return;
            if (bar.IsGroupOpen(id)) bar.CloseMenu(); else bar.OpenGroup(id, context);
        }
    }
    private sealed class Popup : ElementList
    {
        public Popup(MenuBar bar, IOverlayHost host, IReadOnlyList<MenuAction> actions)
        {
            WindowRegion = WindowRegionRole.Client;
            Func<bool> canActivate = () => bar.CanUseGroups;
            foreach (var action in actions) Add(new MenuItem(action, () => host.Close(), canActivate));
        }
        protected override BackdropMaterial? ThemeBackdrop => Theme.MenuBackdrop;
        protected override Color ThemeBackground => Backdrop == null ? Theme.Surface : Color.Transparent;
        protected override float ThemeBorderWidth => 1;
        protected override Thickness ThemePadding => new(3);
        protected override Size MeasureCore(Size available, ITextLayoutService text)
        { foreach (var row in Children) row.Measure(available, text); return new(Children.Max(c => c.DesiredSize.Width), Children.Sum(c => c.DesiredSize.Height)); }
        protected override void ArrangeCore(Rect area)
        { var y = area.Y; foreach (var row in Children) { var h = Math.Min(row.DesiredSize.Height, Math.Max(0, area.Y + area.Height - y)); row.Arrange(new(area.X, y, area.Width, h)); y += h; } }
        public void FocusFirst(IInputContext context) { var row = Children.FirstOrDefault(c => c.IsEffectivelyEnabled); if (row != null) context.Focus(row); }
        public override bool HandleInput(UiInput input, IInputContext context)
        {
            if (input.Kind != InputKind.KeyDown || input.Key is not (UiKey.Up or UiKey.Down or UiKey.Home or UiKey.End)) return false;
            var rows = Children.Where(c => c.IsEffectivelyEnabled).ToArray(); if (rows.Length == 0) return true;
            var index = Array.FindIndex(rows, r => r.IsFocused);
            context.Focus(rows[input.Key switch { UiKey.Home => 0, UiKey.End => rows.Length - 1, UiKey.Down => (index + 1) % rows.Length, _ => (Math.Max(0, index) + rows.Length - 1) % rows.Length }]); return true;
        }
    }
}
