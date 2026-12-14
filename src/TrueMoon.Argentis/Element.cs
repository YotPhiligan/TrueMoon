using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Localization;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Resources;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis.Windows;

namespace TrueMoon.Argentis;

/// <summary>A retained UI element with typed properties, layout, and deterministic attachment lifetime.</summary>
public abstract class Element : PropertiesBase, IElement, IDisposable
{
    private object? _localKey, _localValue, _localKey2, _localValue2;
    private Dictionary<object, object?>? _values;
    private List<IDisposable>? _subscriptions;
    private List<IDisposable>? _attachmentSubscriptions;
    private HashSet<object>? _boundProperties;
    private Action? _verifyAccess;
    private Action<Action>? _post;
    private Action<Element>? _detaching;
    private IUiControlFactories? _controlFactories;
    private int _attachmentVersion;
    private int _treeLockDepth;
    private bool _disposing;
    internal bool ChangingTree => _treeLockDepth > 0;
    internal void BeginTreeLock() => _treeLockDepth++;
    internal void EndTreeLock() => _treeLockDepth--;
    internal Element? PresentationRootForAttach { private get; set; }
    // Session-owned, paint-only hint on the root or window client layer.
    internal Element? PointerHintVisual { get; set; }
    internal DeferredFocusRequest? PendingFocus { get; set; }
    internal Element TreeRoot => Parent?.TreeRoot ?? this;
    internal int AttachmentVersion => Volatile.Read(ref _attachmentVersion);
    private Style? _style;
    private Style? _viewStyle;
    private HashSet<object>? _viewStyleRoles;
    private float _minWidth, _minHeight, _maxWidth = float.PositiveInfinity;
    private LayoutAlignment _horizontal = LayoutAlignment.Stretch, _vertical = LayoutAlignment.Stretch;
    private bool _disposed;
    private bool _hovered, _focused, _inputBlocked;
    private Size _measuredFor;
    private ITextLayoutService? _measuredWith;
    private bool _measureValid;
    private Rect _arrangedFor;
    private bool _arrangeValid;
    /// <summary>Parent ownership is managed exclusively by containers.</summary>
    public Element? Parent { get; private set; }
    IElement? IElement.Parent => Parent;
    /// <summary>Child elements in paint order.</summary>
    public virtual IReadOnlyList<Element> Children => Array.Empty<Element>();
    /// <summary>The root-coordinate viewport clipping this element's children for drawing and hit testing.</summary>
    public virtual Rect ChildClipBounds => Bounds;
    /// <summary>The arranged rectangle in root coordinates.</summary>
    public Rect Bounds { get; private set; }
    /// <summary>The requested size, including margins.</summary>
    public Size DesiredSize { get; private set; }
    /// <summary>The current host theme.</summary>
    public Theme Theme { get; private set; } = Theme.Dark;
    /// <summary>Borrowed theme commands for the attached session. Null outside a managed attachment.</summary>
    public IUiThemeManager? Themes { get; private set; }
    internal UiTransitionClock? TransitionClock { get; private set; }
    internal IUiResourceResolver? AttachedResources { get; private set; }
    internal UiLanguage? AttachedLanguage { get; private set; }
    /// <summary>Whether a UI session currently owns this element.</summary>
    public bool IsAttached => _verifyAccess != null;
    /// <summary>Whether resources and subscriptions have been released.</summary>
    public bool IsDisposed => _disposed;
    /// <summary>Whether this element accepts keyboard focus.</summary>
    public virtual bool Focusable => false;
    /// <summary>Custom title-bar role. Focusable controls stay client input unless explicitly Maximize; Client subtrees always exclude native roles.</summary>
    public WindowRegionRole WindowRegion { get => Get(UiProperties.WindowRegion); set => Set(UiProperties.WindowRegion, value); }
    /// <summary>Whether the pointer is over this element.</summary>
    public bool IsHovered { get => _hovered; set { if (_hovered != value) { VerifyAccess(); _hovered = value; Invalidate(Invalidation.Render); } } }
    /// <summary>Whether this element has keyboard focus.</summary>
    public bool IsFocused { get => _focused; set { if (_focused != value) { VerifyAccess(); _focused = value; Invalidate(Invalidation.Render); FocusChanged?.Invoke(this); } } }
    /// <summary>Raised on the UI owner after keyboard focus changes. Detaching a focused element also raises it.</summary>
    public event Action<Element>? FocusChanged;
    /// <summary>The effective enabled state, including ancestors.</summary>
    public bool IsEffectivelyEnabled => IsEnabled && (Parent?.IsEffectivelyEnabled ?? true);
    /// <summary>Temporarily excludes this subtree from input routing and focus navigation, independently of styled enablement.</summary>
    public bool IsInputBlocked
    {
        get => IsExplicitlyInputBlocked || HasPendingBindingInputBlock;
        set
        {
            VerifyAccess();
            if (_inputBlocked == value) return;
            _inputBlocked = value;
            Invalidate(Invalidation.Render);
        }
    }
    internal bool IsExplicitlyInputBlocked => _inputBlocked || Parent?.BlocksChildInput == true;
    internal bool HasPendingBindingInputBlock => HasPendingItemsInputBlock || PendingContextInput?.Invoke() == true;
    internal Func<bool>? PendingContextInput { get; set; }
    internal virtual bool HasPendingItemsInputBlock => false;
    internal virtual bool BlocksChildInput => false;
    /// <summary>Explicit width; NaN selects automatic sizing.</summary>
    public float Width { get => Get(UiProperties.Width); set => Set(UiProperties.Width, value); }
    /// <summary>Explicit height; NaN selects automatic sizing.</summary>
    public float Height { get => Get(UiProperties.Height); set => Set(UiProperties.Height, value); }
    /// <summary>Minimum width.</summary>
    public float MinWidth { get => _minWidth; set { VerifySize(value); if (value > MaxWidth) throw new ArgumentOutOfRangeException(nameof(value)); _minWidth = value; Invalidate(Invalidation.Layout); } }
    /// <summary>Minimum height.</summary>
    public float MinHeight
    {
        get => _minHeight;
        set
        {
            VerifySize(value);
            if (HasLocalValue(UiProperties.MaxHeight) && value > MaxHeight)
                throw new ArgumentOutOfRangeException(nameof(value));
            _minHeight = value;
            Invalidate(Invalidation.Layout);
        }
    }
    /// <summary>Maximum width.</summary>
    public float MaxWidth { get => _maxWidth; set { VerifySize(value, true); if (value < MinWidth) throw new ArgumentOutOfRangeException(nameof(value)); _maxWidth = value; Invalidate(Invalidation.Layout); } }
    /// <summary>Maximum height. A tighter style limit leaves the minimum height in effect.</summary>
    public float MaxHeight
    {
        get => Math.Max(MinHeight, Get(UiProperties.MaxHeight));
        set
        {
            VerifySize(value, true);
            if (value < MinHeight) throw new ArgumentOutOfRangeException(nameof(value));
            Set(UiProperties.MaxHeight, value);
        }
    }
    /// <summary>External spacing.</summary>
    public Thickness Margin { get => Get(UiProperties.Margin); set => Set(UiProperties.Margin, value); }
    /// <summary>Internal spacing.</summary>
    public Thickness Padding { get => Get(UiProperties.Padding); set => Set(UiProperties.Padding, value); }
    /// <summary>The control's theme padding when no local or style value is present.</summary>
    protected virtual Thickness ThemePadding => default;
    /// <summary>Background when no local/style value is supplied.</summary>
    protected virtual Color ThemeBackground => Color.Transparent;
    /// <summary>Optional gradient replacing the default background fill on a window surface.</summary>
    protected virtual WindowGradient? ThemeBackgroundGradient => null;
    /// <summary>Optional background material when no local or styled value is supplied.</summary>
    protected virtual BackdropMaterial? ThemeBackdrop => null;
    /// <summary>Whether to apply the theme's glass treatment to the default background.</summary>
    protected virtual bool UsesThemedControlBackdrop => false;
    /// <summary>Opacity of the themed glass tint. Semantic action fills keep strong contrast with their labels by default.</summary>
    protected virtual byte ThemedControlTintAlpha => IsEffectivelyEnabled && Tone != ControlTone.Neutral
        ? Math.Max(Theme.ControlTintAlpha, (byte)250) : Theme.ControlTintAlpha;
    private BackdropMaterial? _themedControlBackdrop;
    /// <summary>Outer shadow when no local or styled value is supplied.</summary>
    protected virtual BoxShadow? ThemeShadow => null;
    /// <summary>Foreground when no local/style value is supplied.</summary>
    protected virtual Color ThemeForeground => Theme.Foreground;
    /// <summary>Corner radius when no local or styled value is supplied.</summary>
    protected virtual float ThemeCornerRadius => SupportsValidationIcon ? Theme.EditorCornerRadius : Theme.CornerRadius;
    /// <summary>Whether this subtree holds only the rows a scroll viewport shows, so an offset change must re-measure it.</summary>
    internal virtual bool RealizesScrollWindow => false;
    internal virtual bool SquareDescendantButtons => Parent?.SquareDescendantButtons ?? false;
    /// <summary>Semantic editor role inherited by composite parts unless explicitly overridden.</summary>
    protected virtual EditorColorRole ThemeColorRole => Parent?.ColorRole ?? EditorColorRole.Neutral;
    /// <summary>Inside outline width when no local/style value is supplied.</summary>
    protected virtual float ThemeBorderWidth => 0;
    /// <summary>Outline color when no local, element style or view style value is supplied.</summary>
    protected virtual Color ThemeBorderColor => !IsEffectivelyEnabled ? Theme.Border :
        HasError ? Theme.Error : IsFocused ? Theme.Focus : IsModified ? Theme.Modified : IsHovered ? Theme.BorderHover :
        ColorRole == EditorColorRole.Neutral ? Theme.Border : Theme.Mix(Theme.Border, Theme.EditorColor(ColorRole), .4f);
    /// <summary>Pending edit state; does not change layout or commit data.</summary>
    public bool IsModified { get => Get(UiProperties.IsModified); set => Set(UiProperties.IsModified, value); }
    /// <summary>Semantic editor accent independent of validation and focus.</summary>
    public EditorColorRole ColorRole { get => Get(UiProperties.ColorRole); set => Set(UiProperties.ColorRole, value); }
    /// <summary>Semantic action tone.</summary>
    public ControlTone Tone { get => Get(UiProperties.Tone); set => Set(UiProperties.Tone, value); }
    /// <summary>Visual error state; text editors use a right-edge icon, other controls a structural marker.</summary>
    public bool HasError { get => Get(UiProperties.HasError); set => Set(UiProperties.HasError, value); }
    /// <summary>Validator explanation for the error icon's tooltip; does not mutate the value.</summary>
    public string ErrorMessage { get => Get(UiProperties.ErrorMessage); set => Set(UiProperties.ErrorMessage, value); }
    /// <summary>Whether this control reserves a right-edge validation icon.</summary>
    protected virtual bool SupportsValidationIcon => false;
    /// <summary>Whether direct editor children borrow this control's validation state when they have no override.</summary>
    protected virtual bool SharesValidationWithEditors => false;
    /// <summary>Root-coordinate validation badge bounds. The square spans the field height and is clipped for narrower fields.</summary>
    public Rect ValidationIconBounds
    {
        get
        {
            if (!SupportsValidationIcon || !HasError) return default;
            var width = Math.Max(0, Math.Min(Bounds.Width, Bounds.Height));
            if (width == 0 || Bounds.Height <= 0) return default;
            return new(Bounds.X + Bounds.Width - width, Bounds.Y, width, Bounds.Height);
        }
    }
    /// <summary>Text viewport excluding padding and the validation icon; caret and selection share this geometry.</summary>
    protected Rect EditorContentBounds
    {
        get
        {
            var area = Bounds.Deflate(Padding); var icon = ValidationIconBounds;
            return icon.Width <= 0 ? area : area with { Width = Math.Max(0, Math.Min(area.Width, icon.X - 4 - area.X)) };
        }
    }
    /// <summary>Semantic name for icon-only controls and future accessibility adapters.</summary>
    public string AccessibleName { get => Get(UiProperties.AccessibleName); set => Set(UiProperties.AccessibleName, value); }
    /// <summary>Pointer hint shown by the session after the theme's hover delay.</summary>
    public string Tooltip { get => Get(UiProperties.Tooltip); set => Set(UiProperties.Tooltip, value); }
    /// <summary>Optional explanation for a disabled control. Null uses its ordinary tooltip.</summary>
    public string? DisabledTooltip { get => Get(UiProperties.DisabledTooltip); set => Set(UiProperties.DisabledTooltip, value); }
    /// <inheritdoc cref="UiProperties.TooltipContext"/>
    public object? TooltipContext { get => Get(UiProperties.TooltipContext); set => Set(UiProperties.TooltipContext, value); }
    internal string EffectiveTooltip => DisabledTooltip is { } disabled && !IsEffectivelyEnabled ? disabled : Tooltip;
    /// <inheritdoc cref="Tooltip"/>
    [Obsolete("Use Tooltip instead.")]
    public string TooltipText { get => Tooltip; set => Tooltip = value; }
    /// <summary>Explicit stable target identity for semantic snapshots in the owning UI session.</summary>
    public string? SemanticId { get => Get(UiProperties.SemanticId); set => Set(UiProperties.SemanticId, value); }
    /// <summary>Effective corner radius.</summary>
    public float CornerRadius { get => Get(UiProperties.CornerRadius); set => Set(UiProperties.CornerRadius, value); }
    /// <summary>Effective inside outline width.</summary>
    public float BorderWidth { get => Get(UiProperties.BorderWidth); set => Set(UiProperties.BorderWidth, value); }
    /// <summary>Effective normal outline color.</summary>
    public Color BorderColor { get => Get(UiProperties.BorderColor); set => Set(UiProperties.BorderColor, value); }
    /// <summary>Horizontal placement within the parent slot.</summary>
    public LayoutAlignment HorizontalAlignment { get => _horizontal; set { VerifyAccess(); _horizontal = value; Invalidate(Invalidation.Layout); } }
    /// <summary>Vertical placement within the parent slot.</summary>
    public LayoutAlignment VerticalAlignment { get => _vertical; set { VerifyAccess(); _vertical = value; Invalidate(Invalidation.Layout); } }
    /// <summary>Local styling overrides theme defaults.</summary>
    public Style? Style { get => _style; set { VerifyAccess(); _style = value; Invalidate(Invalidation.Layout | Invalidation.Tree); } }
    /// <summary>Whether the element participates in layout.</summary>
    public bool IsVisible { get => Get(UiProperties.Visible); set => Set(UiProperties.Visible, value); }
    /// <summary>Whether the element accepts input.</summary>
    public bool IsEnabled { get => Get(UiProperties.Enabled); set => Set(UiProperties.Enabled, value); }
    /// <summary>The text color.</summary>
    public Color Foreground { get => Get(UiProperties.Foreground); set => Set(UiProperties.Foreground, value); }
    /// <summary>The background fill.</summary>
    public Color Background { get => Get(UiProperties.Background); set => Set(UiProperties.Background, value); }
    /// <summary>Opacity applied once to this element and all its children; does not change input admission.</summary>
    public float Opacity { get => Get(UiProperties.Opacity); set => Set(UiProperties.Opacity, value); }
    /// <summary>Optional backdrop material, painted before the ordinary background fill.</summary>
    public BackdropMaterial? Backdrop { get => Get(UiProperties.Backdrop); set => Set(UiProperties.Backdrop, value); }
    /// <summary>Optional outer shadow; it changes painting only, within the ancestor clip.</summary>
    public BoxShadow? Shadow { get => Get(UiProperties.Shadow); set => Set(UiProperties.Shadow, value); }
    /// <summary>Font size.</summary>
    public float FontSize { get => Get(UiProperties.FontSize); set => Set(UiProperties.FontSize, value); }
    /// <summary>Font family.</summary>
    public string FontFamily { get => Get(UiProperties.FontFamily); set => Set(UiProperties.FontFamily, value); }
    /// <summary>Font weight100..900;400 is regular and600 semibold.</summary>
    public int FontWeight { get => Get(UiProperties.FontWeight); set => Set(UiProperties.FontWeight, value); }
    /// <summary>Whether to select an italic face.</summary>
    public bool FontItalic { get => Get(UiProperties.FontItalic); set => Set(UiProperties.FontItalic, value); }
    /// <summary>Raised for a local typed property change.</summary>
    public event Action<Element, object>? PropertyChanged;
    /// <summary>Raised when this element or a descendant needs work.</summary>
    public event Action<Invalidation>? Invalidated;
    /// <summary>Raised after the entire subtree attachment changes. Queue follow-up tree mutations through the host.</summary>
    public event Action? AttachmentChanged;

    internal bool HasArrangedBounds => _arrangeValid;
    internal event Action<float>? WidthArranged;

    /// <summary>Gets a local, element-styled, view-styled, themed, or default value in that order.</summary>
    public T Get<T>(UiProperty<T> property)
    {
        if (ReferenceEquals(_localKey, property)) return (T)_localValue!;
        if (ReferenceEquals(_localKey2, property)) return (T)_localValue2!;
        if (_values != null && _values.TryGetValue(property, out var value)) return (T)value!;
        if (_style != null && _style.TryGet(property, out T styled)) return styled;
        if (_viewStyle != null && _viewStyle.TryGet(property, out T viewStyled)) return viewStyled;
        if (SupportsValidationIcon && Parent?.SharesValidationWithEditors == true &&
            (ReferenceEquals(property, UiProperties.HasError) || ReferenceEquals(property, UiProperties.ErrorMessage)))
            return Parent.Get(property);
        if (ReferenceEquals(property, UiProperties.TooltipContext) && Parent != null) return Parent.Get(property);
        if (ReferenceEquals(property, UiProperties.Background)) return (T)(object)ThemeBackground;
        if (ReferenceEquals(property, UiProperties.Backdrop)) return (T)(object?)ThemeBackdrop!;
        if (ReferenceEquals(property, UiProperties.Shadow)) return (T)(object?)ThemeShadow!;
        if (ReferenceEquals(property, UiProperties.Foreground)) return (T)(object)ThemeForeground;
        if (ReferenceEquals(property, UiProperties.CornerRadius)) return (T)(object)ThemeCornerRadius;
        if (ReferenceEquals(property, UiProperties.BorderWidth)) return (T)(object)ThemeBorderWidth;
        if (ReferenceEquals(property, UiProperties.BorderColor)) return (T)(object)ThemeBorderColor;
        if (ReferenceEquals(property, UiProperties.FontSize)) return (T)(object)Theme.FontSize;
        if (ReferenceEquals(property, UiProperties.FontFamily)) return (T)(object)Theme.FontFamily;
        if (ReferenceEquals(property, UiProperties.FontWeight)) return (T)(object)Theme.FontWeight;
        if (ReferenceEquals(property, UiProperties.FontItalic)) return (T)(object)Theme.FontItalic;
        if (ReferenceEquals(property, UiProperties.Padding)) return (T)(object)ThemePadding;
        if (ReferenceEquals(property, UiProperties.Spacing)) return (T)(object)Theme.StackSpacing;
        if (ReferenceEquals(property, UiProperties.ColorRole)) return (T)(object)ThemeColorRole;
        return property.DefaultValue;
    }
    /// <summary>Sets a typed local value and invalidates its dependent work.</summary>
    public void Set<T>(UiProperty<T> property, T value)
    {
        VerifyAccess();
        property.Validate(value);
        var previous = Get(property);
        StoreLocal(property, value);
        if (EqualityComparer<T>.Default.Equals(previous, value)) return;
        NotifyPropertyChanged(property, property.Affects);
    }
    /// <summary>Removes a local override so style and theme values become visible.</summary>
    public void Clear<T>(UiProperty<T> property)
    {
        VerifyAccess();
        if (ReferenceEquals(_localKey, property)) { _localKey = _localKey2; _localValue = _localValue2; _localKey2 = null; _localValue2 = null; }
        else if (ReferenceEquals(_localKey2, property)) { _localKey2 = null; _localValue2 = null; }
        else if (_values == null || !_values.Remove(property)) return;
        NotifyPropertyChanged(property, property.Affects);
    }
    /// <summary>
    /// Keeps the two most recent local values inline; the dictionary appears only at the third property. Clearing slot
    /// one compresses slot two into it, so the inline part never leaves a hole behind.
    /// </summary>
    private void StoreLocal(object property, object? value)
    {
        if (ReferenceEquals(_localKey, property)) { _localValue = value; return; }
        if (ReferenceEquals(_localKey2, property)) { _localValue2 = value; return; }
        if (_localKey == null) { _localKey = property; _localValue = value; return; }
        if (_localKey2 == null) { _localKey2 = property; _localValue2 = value; return; }
        if (_values == null)
        {
            _values = new Dictionary<object, object?> { [_localKey!] = _localValue, [_localKey2!] = _localValue2 };
            _localKey = property;
            _localValue = value;
            _localKey2 = null;
            _localValue2 = null;
            return;
        }
        _values[property] = value;
    }
    private bool HasLocalValue(object property) =>
        ReferenceEquals(_localKey, property) || ReferenceEquals(_localKey2, property) || _values?.ContainsKey(property) == true;

    /// <summary>Restores control invariants after a typed property commits and before observers run.</summary>
    /// <param name="property">The changed typed property identifier.</param>
    protected virtual void OnPropertyChanged(object property) { }

    private void NotifyPropertyChanged(object property, Invalidation reason)
    {
        List<Exception>? errors = null;
        try { OnPropertyChanged(property); }
        catch (Exception error) { (errors ??= []).Add(error); }
        try { Invalidate(reason); }
        catch (Exception error) { (errors ??= []).Add(error); }
        var handlers = PropertyChanged;
        if (handlers != null)
            foreach (Action<Element, object> handler in handlers.GetInvocationList())
            {
                try { handler(this, property); }
                catch (Exception error) { (errors ??= []).Add(error); }
            }
        TreeChange.ThrowErrors(errors);
    }
    /// <summary>Requests rendering or layout at the owning session.</summary>
    public void Invalidate(Invalidation reason = Invalidation.Render)
    {
        if ((reason & (Invalidation.Layout | Invalidation.Tree)) != 0) { _measureValid = false; _arrangeValid = false; }
        List<Exception>? errors = null;
        var handlers = Invalidated;
        if (handlers != null)
            foreach (Action<Invalidation> handler in handlers.GetInvocationList())
            {
                try { handler(reason); }
                catch (Exception error) { (errors ??= []).Add(error); }
            }
        try { Parent?.Invalidate(reason); }
        catch (Exception error) { (errors ??= []).Add(error); }
        TreeChange.ThrowErrors(errors);
    }
    /// <summary>Checks that mutations are performed on the session's owner thread.</summary>
    public void VerifyAccess() { ObjectDisposedException.ThrowIf(_disposed, this); _verifyAccess?.Invoke(); }
    /// <summary>Schedules a mutation on the host thread. Queued work is skipped after this attachment ends.</summary>
    /// <param name="action">The mutation; runs immediately when unattached and is ignored after disposal.</param>
    public void Dispatch(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (_disposed) return;
        var version = Volatile.Read(ref _attachmentVersion);
        var post = _post;
        if (post == null) action();
        else post(() => { if (!_disposed && IsAttached && version == Volatile.Read(ref _attachmentVersion)) action(); });
    }
    /// <summary>Captures the current UI queue on its owner thread. Posts may come from any thread.
    /// Queued actions are skipped after this attachment ends.</summary>
    public Action<Action> CaptureAttachmentDispatcher()
    {
        VerifyAccess();
        var post = _post ?? throw new InvalidOperationException("An attachment dispatcher requires an attached element.");
        var version = Volatile.Read(ref _attachmentVersion);
        return action => post(() => { if (!_disposed && IsAttached && version == Volatile.Read(ref _attachmentVersion)) action(); });
    }
    /// <summary>Tracks a resource until disposal. Removal and reparenting retain it.</summary>
    /// <param name="subscription">The resource whose ownership transfers to this element.</param>
    public void Own(IDisposable subscription)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(subscription);
        if (_disposing) throw new InvalidOperationException("Cannot own resources during disposal.");
        (_subscriptions ??= []).Add(subscription);
    }
    /// <summary>Tracks a resource until the current attachment ends. Reattachment requires a new subscription.</summary>
    /// <param name="subscription">The resource whose ownership transfers only when this call succeeds.</param>
    public void OwnAttachment(IDisposable subscription)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(subscription);
        if (!IsAttached || _disposing) throw new InvalidOperationException("An attachment subscription requires an attached, live element.");
        (_attachmentSubscriptions ??= []).Add(subscription);
    }

    internal void OwnBinding(object property, Func<IDisposable> create)
    {
        VerifyAccess();
        if (_disposing) throw new InvalidOperationException("Cannot create bindings during disposal.");
        if (!(_boundProperties ??= []).Add(property)) throw new InvalidOperationException("The UI property already has a binding.");
        IDisposable? binding = null;
        try { binding = create(); Own(binding); }
        catch
        {
            _boundProperties!.Remove(property);
            binding?.Dispose();
            throw;
        }
    }

    /// <summary>Checks owner-thread access and rejects structural changes during tree notifications or disposal.</summary>
    public void VerifyTreeAccess()
    {
        VerifyAccess();
        for (Element? node = this; node != null; node = node.Parent)
            if (node.ChangingTree || node._disposing) throw new InvalidOperationException("UI tree changes cannot be reentrant.");
    }

    internal virtual View? OwnedScope => null;
    internal IUiControlFactories? AttachedControlFactories => _controlFactories;
    internal ViewDependencyOwnership? DependencyOwnership { get; set; }
    internal string? PartName { get; private set; }

    internal void SetPartName(string name)
    {
        VerifyTreeAccess();
        if (Parent != null || IsAttached)
            throw new InvalidOperationException("Name a part before adding it to a parent or attaching it.");
        OwnedScope?.ValidateRootName(name);
        PartName = name;
    }

    internal void ValidateChild(Element child)
    {
        VerifyTreeAccess();
        ArgumentNullException.ThrowIfNull(child);
        ObjectDisposedException.ThrowIf(child.IsDisposed, child);
        if (child.Parent != null || child.IsAttached) throw new InvalidOperationException("An element can have only one owner.");
        if (child.DependencyOwnership is { } ownership && !ReferenceEquals(ownership.DraftOwner, this))
            throw new InvalidOperationException("A view-owned draft must be transferred by its owner after construction.");
        for (Element? node = this; node != null; node = node.Parent)
            if (ReferenceEquals(node, child)) throw new InvalidOperationException("An element cannot contain itself or an ancestor.");
        child.ValidateUnattachedSubtree();
        if (IsAttached) child.PrepareAttachmentSubtree(_controlFactories, this);
        // Validate theme-derived rules before a container commits ownership changes.
        if (child.OwnedScope == null) FindScope()?.ValidateTheme(Theme);
        child.ValidateScopeThemes(Theme);
    }

    private void ValidateScopeThemes(Theme theme)
    {
        OwnedScope?.ValidateTheme(theme);
        var children = Children;
        for (var i = 0; i < children.Count; i++) children[i].ValidateScopeThemes(theme);
    }

    internal void ValidateChildChange(Element[] added, int addedCount, Element[]? removed, int removedCount)
    {
        for (var index = 0; index < addedCount; index++) ValidateChild(added[index]);
        if (FindScope() is not { } scope) return;
        // Binding buffers are reused and oversized, so the part table only receives the live prefix.
        scope.ValidatePartChanges(Slice(added, addedCount), Slice(removed, removedCount));
    }
    /// <summary>Validates a single structural replacement. A removed element keeps its owner until the change commits.</summary>
    internal void ValidateChildChange(Element? added, Element? removed)
    {
        if (added != null) ValidateChild(added);
        if (FindScope() is not { } scope) return;
        scope.ValidatePartChanges(added == null ? [] : new[] { added }, removed == null ? [] : new[] { removed });
    }
    private static Element[] Slice(Element[]? buffer, int count) =>
        buffer == null || count == 0 ? [] : count == buffer.Length ? buffer : buffer[..count];
    private void ValidateUnattachedSubtree()
    {
        VerifyTreeAccess();
        if (IsAttached) throw new InvalidOperationException("The subtree already belongs to a UI session.");
        var children = Children;
        for (var index = 0; index < children.Count; index++) children[index].ValidateUnattachedSubtree();
    }
    internal void Adopt(Element child, TreeChange change)
    {
        child.Parent = this;
        child.DependencyOwnership?.Release(child);
        FindScope()?.CommitPartChange(child, added: true);
        child.ApplyThemeCore(Theme, change);
        if (_verifyAccess != null) child.AttachCore(_verifyAccess, _post!, _detaching, _controlFactories, Themes,
            TransitionClock, AttachedResources, AttachedLanguage, change);
        change.ScheduleInvalidation(this, Invalidation.Tree | Invalidation.Layout);
    }
    internal void Orphan(Element child, TreeChange change)
    {
        child.Parent = null;
        FindScope()?.CommitPartChange(child, added: false);
        child.RefreshViewStyles();
        child.DetachCore(change);
        change.ScheduleInvalidation(this, Invalidation.Tree | Invalidation.Layout);
    }
    /// <summary>Attaches this subtree to a host; normally called by UiSession.</summary>
    /// <param name="verifyAccess">Checks access to the host's owner thread.</param>
    /// <param name="post">Queues work on the host's owner thread.</param>
    public void Attach(Action verifyAccess, Action<Action> post) => Attach(verifyAccess, post, null);
    /// <summary>Attaches this subtree and notifies the host before detach notifications run.</summary>
    /// <param name="verifyAccess">Checks access to the host's owner thread.</param>
    /// <param name="post">Queues work on the host's owner thread.</param>
    /// <param name="detaching">Clears host references after attachment ends and before user detach notifications.</param>
    /// <param name="controlFactories">Borrowed factory registry for declared view content and later insertions.</param>
    public void Attach(Action verifyAccess, Action<Action> post, Action<Element>? detaching, IUiControlFactories? controlFactories = null)
        => Attach(verifyAccess, post, detaching, controlFactories, null, null);

    internal void Attach(Action verifyAccess, Action<Action> post, Action<Element>? detaching,
        IUiControlFactories? controlFactories, IUiThemeManager? themes, UiTransitionClock? transitions,
        IUiResourceResolver? resources = null, UiLanguage? language = null)
    {
        ArgumentNullException.ThrowIfNull(verifyAccess);
        ArgumentNullException.ThrowIfNull(post);
        verifyAccess();
        ValidateUnattachedSubtree();
        if (Parent != null) throw new InvalidOperationException("Only an unowned root can be attached directly.");
        if (DependencyOwnership != null)
            throw new InvalidOperationException("A view-owned draft must be transferred by its owner after construction.");
        PrepareAttachmentSubtree(controlFactories);
        if (PresentationRootForAttach is { } presentationRoot)
            Window.ValidatePresentationTree(this, presentationRoot);
        using var change = TreeChange.Acquire(this);
        AttachCore(verifyAccess, post, detaching, controlFactories, themes, transitions, resources, language, change);
        change.Complete();
    }

    private protected virtual void PrepareForAttach(IUiControlFactories? factories, Element? attachedParent) { }

    private void PrepareAttachmentSubtree(IUiControlFactories? factories, Element? attachedParent = null)
    {
        PrepareForAttach(factories, attachedParent);
        var children = Children;
        for (var index = 0; index < children.Count; index++) children[index].PrepareAttachmentSubtree(factories, attachedParent);
    }

    // Scratch subtree of the current attach/detach walk. The two walks of one operation share it as the half-open
    // range [start, end), so a nested operation that collects its own subtree cannot disturb the range in progress.
    [ThreadStatic] private static List<Element>? _subtreeScratch;
    /// <summary>Appends the subtree to the thread scratch in parent-before-child order and returns the new end.</summary>
    private static int CollectSubtree(Element root, bool onlyAttached)
    {
        var scratch = _subtreeScratch ??= [];
        if (!onlyAttached || root.IsAttached) scratch.Add(root);
        var children = root.Children;
        for (var index = 0; index < children.Count; index++) CollectSubtree(children[index], onlyAttached);
        return scratch.Count;
    }
    private static void ReleaseSubtreeRange(int start) => _subtreeScratch!.RemoveRange(start, _subtreeScratch.Count - start);
    private void AttachCore(Action verifyAccess, Action<Action> post, Action<Element>? detaching,
        IUiControlFactories? controlFactories, IUiThemeManager? themes, UiTransitionClock? transitions,
        IUiResourceResolver? resources, UiLanguage? language, TreeChange change)
    {
        var start = _subtreeScratch?.Count ?? 0;
        var end = CollectSubtree(this, onlyAttached: false);
        try
        {
            var scratch = _subtreeScratch!;
            for (var index = start; index < end; index++)
            {
                var node = scratch[index];
                node._verifyAccess = verifyAccess;
                node._post = post;
                node._detaching = detaching;
                node._controlFactories = controlFactories;
                node.Themes = themes;
                node.TransitionClock = transitions;
                node.AttachedResources = resources;
                node.AttachedLanguage = language;
                Interlocked.Increment(ref node._attachmentVersion);
            }
            for (var index = end - 1; index >= start; index--) change.Notify(scratch[index].AttachmentChanged);
        }
        finally
        {
            ReleaseSubtreeRange(start);
        }
    }
    /// <summary>Disconnects an unowned root without disposing it. Owned children must be removed by their container.</summary>
    public void Detach()
    {
        VerifyTreeAccess();
        if (Parent != null) throw new InvalidOperationException("Remove an owned child before detaching it.");
        if (!IsAttached) return;
        using var change = TreeChange.Acquire(this);
        DetachCore(change);
        change.Complete();
    }
    private void DetachCore(TreeChange change)
    {
        var start = _subtreeScratch?.Count ?? 0;
        var end = CollectSubtree(this, onlyAttached: true);
        try
        {
            var scratch = _subtreeScratch!;
            for (var index = start; index < end; index++)
            {
                var node = scratch[index];
                var detaching = node._detaching;
                change.Schedule(() => detaching?.Invoke(node));
                node._verifyAccess = null;
                node._post = null;
                node._detaching = null;
                node._controlFactories = null;
                node.Themes = null;
                node.TransitionClock?.Complete(node, change);
                node.TransitionClock = null;
                node.AttachedResources = null;
                node.AttachedLanguage = null;
                Interlocked.Increment(ref node._attachmentVersion);
                var focused = node._focused;
                node._hovered = node._focused = false;
                if (focused) change.Schedule(() => node.FocusChanged?.Invoke(node));
            }
            // Deepest first: an observer never sees a parent reported detached while its children are still attached.
            for (var index = end - 1; index >= start; index--)
            {
                var node = scratch[index];
                change.Schedule(node.OnInputCancelled);
                if (node._attachmentSubscriptions != null)
                {
                    var subscriptions = node._attachmentSubscriptions.ToArray();
                    node._attachmentSubscriptions.Clear();
                    foreach (var subscription in subscriptions) change.Schedule(subscription.Dispose);
                }
                change.Notify(node.AttachmentChanged);
            }
        }
        finally
        {
            ReleaseSubtreeRange(start);
        }
    }
    /// <summary>Applies the session's theme to this subtree.</summary>
    public void ApplyTheme(Theme theme)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(theme);
        using var change = TreeChange.Acquire(this);
        ApplyThemeCore(theme, change);
        change.Complete();
    }
    [ThreadStatic] private static List<(Element Node, Style? Style)>? s_styleResolution;
    /// <summary>Resolves styles for the whole subtree before committing any of them: a theme value factory that throws
    /// leaves the previous theme and the previous resolved values standing. Invalidation is queued deepest first.</summary>
    private void ApplyThemeCore(Theme theme, TreeChange change)
    {
        var pending = s_styleResolution ??= [];
        pending.Clear();
        ResolveThemeStyles(theme, Parent?.FindScope(), pending);
        for (var index = 0; index < pending.Count; index++)
        {
            var (node, style) = pending[index];
            var oldId = node.Theme.Id;
            node.Theme = theme;
            node._viewStyle = style;
            if (node.IsAttached && oldId != theme.Id) node.OnThemeIdChanged(change);
            if (theme.ReduceMotion) node.TransitionClock?.Complete(node, change);
        }

        for (var index = pending.Count - 1; index >= 0; index--) change.ScheduleInvalidation(pending[index].Node, Invalidation.Layout);
        // Release the borrowed buffer: it must not outlive the change and keep disposed nodes alive.
        pending.Clear();
    }
    internal virtual void OnThemeIdChanged(TreeChange change) { }

    private void ResolveThemeStyles(Theme theme, View? inherited, List<(Element Node, Style? Style)> pending)
    {
        var scope = OwnedScope ?? inherited;
        pending.Add((this, scope?.ResolveStyle(this, theme)));
        var children = Children;
        for (var index = 0; index < children.Count; index++) children[index].ResolveThemeStyles(theme, scope, pending);
    }
    internal View? FindScope()
    {
        for (Element? node = this; node != null; node = node.Parent)
            if (node.OwnedScope is { } scope) return scope;
        return null;
    }
    internal void SetViewStyleValue(Style? style)
    {
        _viewStyle = style;
        // The layout slot can stay the same even when the new view style changes size or spacing.
        _measureValid = false;
        _arrangeValid = false;
    }
    internal bool HasViewStyleRole(object role) => _viewStyleRoles?.Contains(role) == true;
    internal void AddViewStyleRole(object role)
    {
        VerifyAccess();
        if (!(_viewStyleRoles ??= []).Add(role)) return;
        _viewStyle = FindScope()?.ResolveStyle(this, Theme);
        Invalidate(Invalidation.Layout | Invalidation.Render);
    }
    private void RefreshViewStyles() => RefreshViewStylesCore(null);
    private void RefreshViewStylesCore(View? inherited)
    {
        var scope = OwnedScope ?? inherited;
        _viewStyle = scope?.ResolveStyle(this, Theme);
        var children = Children;
        for (var index = 0; index < children.Count; index++) children[index].RefreshViewStylesCore(scope);
    }
    /// <summary>Measures the subtree within a logical size constraint.</summary>
    public void Measure(Size available, ITextLayoutService text)
    {
        if (!IsVisible) { DesiredSize = default; _measureValid = false; return; }
        // A cached result stands for the same constraint and text service. Invalidation clears the flag on the
        // changed element and its ancestors only, so sibling subtrees keep their measured size and are skipped here.
        if (_measureValid && ReferenceEquals(text, _measuredWith) && available == _measuredFor) return;
        var margin = Margin;
        var maxHeight = MaxHeight;
        var inner = new Size(Math.Max(0, Math.Min(available.Width - margin.Horizontal, float.IsNaN(Width) ? MaxWidth : Width) - Padding.Horizontal),
            Math.Max(0, Math.Min(available.Height - margin.Vertical, float.IsNaN(Height) ? maxHeight : Height) - Padding.Vertical));
        var desired = MeasureCore(inner, text);
        DesiredSize = new Size(Math.Clamp(float.IsNaN(Width) ? desired.Width + Padding.Horizontal : Width, MinWidth, MaxWidth) + margin.Horizontal,
            Math.Clamp(float.IsNaN(Height) ? desired.Height + Padding.Vertical : Height, MinHeight, maxHeight) + margin.Vertical);
        _measuredFor = available; _measuredWith = text; _measureValid = true;
        // A recomputed size can change the slot this element receives, so its arrangement is recomputed as well.
        _arrangeValid = false;
    }
    /// <summary>Arranges this subtree in a logical parent slot.</summary>
    public void Arrange(Rect slot)
    {
        if (!IsVisible) { Bounds = default; _arrangeValid = false; return; }
        if (_arrangeValid && slot == _arrangedFor) return;
        var margin = Margin;
        var area = slot.Deflate(margin);
        var width = Math.Clamp(float.IsNaN(Width) ? (HorizontalAlignment == LayoutAlignment.Stretch ? area.Width : DesiredSize.Width - margin.Horizontal) : Width, MinWidth, MaxWidth);
        var height = Math.Clamp(float.IsNaN(Height) ? (VerticalAlignment == LayoutAlignment.Stretch ? area.Height : DesiredSize.Height - margin.Vertical) : Height, MinHeight, MaxHeight);
        width = Math.Min(width, area.Width); height = Math.Min(height, area.Height);
        Bounds = new Rect(area.X + Align(area.Width - width, HorizontalAlignment), area.Y + Align(area.Height - height, VerticalAlignment), width, height);
        ArrangeCore(Bounds.Deflate(Padding));
        _arrangedFor = slot; _arrangeValid = true;
        WidthArranged?.Invoke(width);
    }
    private static float Align(float extra, LayoutAlignment alignment) => alignment switch { LayoutAlignment.Center => extra / 2, LayoutAlignment.End => extra, _ => 0 };
    // A bounded layout pass can remeasure its descendants without scheduling another UI frame.
    internal void ResetLayoutBelow(Element boundary)
    {
        for (Element? node = this; node != null && !ReferenceEquals(node, boundary); node = node.Parent)
        {
            node._measureValid = false;
            node._arrangeValid = false;
        }
    }

    // An external layout input can change without altering a subtree's assigned slot.
    internal void ResetLayoutSubtree(bool measure)
    {
        if (measure) _measureValid = false;
        _arrangeValid = false;
        var children = Children;
        for (var index = 0; index < children.Count; index++) children[index].ResetLayoutSubtree(measure);
    }

    /// <summary>Measures custom content excluding margins and padding.</summary>
    protected virtual Size MeasureCore(Size available, ITextLayoutService text) => default;
    /// <summary>Arranges custom content inside the padded bounds.</summary>
    protected virtual void ArrangeCore(Rect contentBounds) { }

    internal bool HasEditorOutline => SupportsValidationIcon;
    internal bool HasSharedValidation => SharesValidationWithEditors;
    internal WindowGradient? EffectiveBackgroundGradient =>
        OverridesAppearance(UiProperties.Background) ? null : ThemeBackgroundGradient;
    internal bool HasThemedGlass => UsesThemedControlBackdrop &&
        !OverridesAppearance(UiProperties.Backdrop) && !OverridesAppearance(UiProperties.Background);
    internal Color GlassTint(Color color) => color with { A = ThemedControlTintAlpha };

    internal BackdropMaterial ControlBackdrop(Color tint, Color color)
    {
        var cached = _themedControlBackdrop;
        if (cached == null || cached.Tint != tint || cached.BlurSigma != Theme.ControlBlurSigma)
            _themedControlBackdrop = cached = new(Theme.ControlBlurSigma, tint, color);
        return cached;
    }

    private bool OverridesAppearance<T>(UiProperty<T> property) =>
        HasLocalValue(property) || _style?.TryGet(property, out _) == true || _viewStyle?.TryGet(property, out _) == true;
    /// <summary>Handles a routed input event, returning true when consumed.</summary>
    public virtual bool HandleInput(UiInput input, IInputContext context) => false;

    internal virtual bool ReservesFocusShortcutAfterInput(UiKeyGesture gesture) => false;
    /// <summary>Resets transient interaction state after focus or capture is lost.</summary>
    public virtual void OnInputCancelled() { }
    private void VerifySize(float value, bool infinite = false)
    {
        VerifyAccess();
        if (value < 0 || float.IsNaN(value) || (!infinite && !float.IsFinite(value))) throw new ArgumentOutOfRangeException(nameof(value));
    }
    /// <summary>Disposes an unowned subtree and its resources exactly once, continuing cleanup after callback errors.</summary>
    /// <remarks>Remove an owned child before disposing it. Containers dispose their remaining children automatically.</remarks>
    public virtual void Dispose()
    {
        if (_disposed || _disposing) return;
        VerifyAccess();
        if (Parent != null && !Parent._disposing) throw new InvalidOperationException("Remove an owned child before disposing it.");
        // Parent disposal already holds the tree lock, while retaining virtual child disposal.
        using var change = Parent?._disposing == true ? TreeChange.Acquire() : TreeChange.Acquire(this);
        _disposing = true;
        try
        {
            DetachCore(change);
            change.Flush();
            if (_subscriptions != null)
            {
                var subscriptions = _subscriptions.ToArray();
                _subscriptions.Clear();
                foreach (var subscription in subscriptions) change.Run(subscription.Dispose);
            }
            var children = Children;
            for (var index = 0; index < children.Count; index++) change.RunDispose(children[index]);
        }
        finally
        {
            Invalidated = null; PropertyChanged = null; AttachmentChanged = null; FocusChanged = null;
            _disposed = true;
            DependencyOwnership?.Release(this);
            _disposing = false;
        }
        change.Complete();
    }
}
