using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;

namespace TrueMoon.Argentis.Windows;

/// <summary>Owns a title bar and content, optionally painting the title bar over the full client area.</summary>
public sealed class WindowFrame : Element, IUiFrameParticipant
{
    private readonly UiTransition _inactive;
    private bool _active = true;
    /// <summary>Uses the host's system accent for the normal outline and dims it on focus loss.</summary>
    public static readonly UiProperty<bool> UseSystemAccentBorderProperty = new("UseSystemAccentBorder", false, Invalidation.Render);
    /// <summary>Cached platform accent; null returns the normal theme border.</summary>
    public static readonly UiProperty<Color?> SystemAccentColorProperty = new("SystemAccentColor", null, Invalidation.Render);
    /// <summary>Whether the border follows the system accent and active/inactive state.</summary>
    public bool UseSystemAccentBorder { get => Get(UseSystemAccentBorderProperty); set => Set(UseSystemAccentBorderProperty, value); }
    /// <summary>Host-provided accent, or null when unavailable. Explicit BorderColor styles retain priority.</summary>
    public Color? SystemAccentColor { get => Get(SystemAccentColorProperty); set => Set(SystemAccentColorProperty, value); }
    /// <inheritdoc />
    public bool NeedsFrame => IsAttached && UseSystemAccentBorder && _inactive.IsRunning;
    /// <inheritdoc />
    public void AdvanceFrame(TimeSpan elapsed, IInputContext context) => _inactive.AdvanceFrame(elapsed);
    private readonly IReadOnlyList<Element> _children;
    private readonly IReadOnlyList<Element> _overlayChildren;
    private readonly WindowResizeGrip? _grip;
    private float _measuredContentTopInset, _arrangedContentTopInset;
    /// <summary>Whether content extends beneath the title bar. Default framing reserves its height.</summary>
    public static readonly UiProperty<bool> TitleBarOverContentProperty = new("TitleBarOverContent", false, Invalidation.Layout | Invalidation.Tree);
    /// <summary>Owned title bar, independent of painting order.</summary>
    public Element TitleBar { get; }
    /// <summary>Owned main content, independent of painting order.</summary>
    public Element Content { get; }
    /// <summary>Extends content underneath the title bar, preserving title-bar input priority.</summary>
    public bool TitleBarOverContent { get => Get(TitleBarOverContentProperty); set => Set(TitleBarOverContentProperty, value); }
    /// <summary>Default title bar, or null for caller-supplied title bars.</summary>
    public WindowTitleBar? DefaultTitleBar => TitleBar as WindowTitleBar;
    /// <summary>Visible sizing widget, or null for caller-supplied frames.</summary>
    public WindowResizeGrip? ResizeGrip => _grip;

    /// <summary>Gets the estimated top reservation for measuring full-window content beneath an overlaid title bar.</summary>
    /// <remarks>Use the arranged safe area for placement, especially for content inset within the window.</remarks>
    public static float GetMeasuredContentTopInset(Element element) =>
        FindContentFrame(element)?._measuredContentTopInset ?? 0;

    /// <summary>Clips a content rectangle to the space beneath its window's arranged overlay title bar.</summary>
    /// <remarks>The rectangle uses the same logical coordinates as element bounds.</remarks>
    public static Rect GetContentSafeArea(Element element, Rect area)
    {
        if (FindContentFrame(element) is not { TitleBarOverContent: true, TitleBar: { IsVisible: true } title }) return area;
        var inset = Math.Clamp(title.Bounds.Y + title.Bounds.Height - area.Y, 0, area.Height);
        return new Rect(area.X, area.Y + inset, area.Width, area.Height - inset);
    }

    private static WindowFrame? FindContentFrame(Element element)
    {
        for (var child = element; child.Parent is { } parent; child = parent)
            if (parent is WindowFrame frame) return ReferenceEquals(child, frame.Content) ? frame : null;
        return null;
    }
    /// <summary>Creates the reusable default borderless composition. Window actions are connected by the host.</summary>
    /// <param name="title">Caption.</param><param name="content">Fresh unowned content.</param>
    public static WindowFrame CreateDefault(string title, Element content) => new(new WindowTitleBar(title), content, new WindowResizeGrip());
    /// <inheritdoc />
    public override IReadOnlyList<Element> Children => TitleBarOverContent ? _overlayChildren : _children;
    /// <summary>Creates a frame and adopts two unowned elements.</summary>
    /// <param name="titleBar">Title bar, normally containing a Caption region and client buttons.</param>
    /// <param name="content">Main window content.</param>
    public WindowFrame(Element titleBar, Element content) : this(titleBar, content, null) { }
    private WindowFrame(Element titleBar, Element content, WindowResizeGrip? grip)
    {
        _inactive = new(this);
        ArgumentNullException.ThrowIfNull(titleBar); ArgumentNullException.ThrowIfNull(content);
        if (titleBar == content || titleBar.Parent != null || content.Parent != null
            || titleBar.IsAttached || content.IsAttached || titleBar.IsDisposed || content.IsDisposed)
            throw new ArgumentException("Frame children must be distinct, live, unowned elements.");
        ValidateChild(titleBar); ValidateChild(content);
        _grip = grip;
        TitleBar = titleBar; Content = content;
        _children = Array.AsReadOnly(grip == null ? new[] { titleBar, content } : [titleBar, content, grip]);
        _overlayChildren = Array.AsReadOnly(grip == null ? new[] { content, titleBar } : [content, titleBar, grip]);
        try
        {
            using var change = TreeChange.Acquire([this, titleBar, content, grip], grip == null ? 3 : 4);
            Adopt(titleBar, change); Adopt(content, change); if (grip != null) Adopt(grip, change); change.Complete();
            AttachmentChanged += FrameAttachment;
        }
        catch (Exception error)
        {
            try { Dispose(); }
            catch (Exception cleanup) { throw new AggregateException(error, cleanup); }
            throw;
        }
    }
    /// <inheritdoc />
    protected override Thickness ThemePadding => _grip == null ? default : new(BorderWidth);
    /// <inheritdoc />
    protected override float ThemeBorderWidth => _grip == null ? 0 : Theme.BorderWidth;
    /// <inheritdoc />
    protected override Color ThemeBorderColor
    {
        get
        {
            if (!UseSystemAccentBorder) return base.ThemeBorderColor;
            var color = HasError ? Theme.Error : SystemAccentColor ?? Theme.Border;
            var factor = 1 - 0.4f * _inactive.Value;
            return new((byte)MathF.Round(color.R * factor), (byte)MathF.Round(color.G * factor), (byte)MathF.Round(color.B * factor), color.A);
        }
    }
    /// <inheritdoc />
    protected override Color ThemeBackground => _grip == null ? Color.Transparent : Theme.Surface;
    /// <inheritdoc />
    protected override WindowGradient? ThemeBackgroundGradient => _grip == null ? null : Theme.WindowGradient;
    /// <inheritdoc />
    protected override void OnPropertyChanged(object property)
    {
        base.OnPropertyChanged(property);
        if (ReferenceEquals(property, TitleBarOverContentProperty) && DefaultTitleBar is { } title)
            title.OverlayContent = TitleBarOverContent;
        if (ReferenceEquals(property, UseSystemAccentBorderProperty)) UpdateBorderActivation();
    }
    private void UpdateBorderActivation() => _inactive.MoveTo(_active ? 0 : 1,
        UseSystemAccentBorder && IsAttached ? TimeSpan.FromMilliseconds(160) : TimeSpan.Zero);
    private void FrameAttachment() { if (!IsAttached) _inactive.MoveTo(_active ? 0 : 1, TimeSpan.Zero); }
    /// <summary>Updates active/inactive framing, maximize/restore and sizing availability.</summary>
    /// <param name="state">Observed native presentation/capabilities.</param>
    public void ApplyWindowState(WindowFrameState state)
    {
        VerifyAccess(); ArgumentNullException.ThrowIfNull(state);
        if (_active != state.Active) { _active = state.Active; UpdateBorderActivation(); Invalidate(); }
        DefaultTitleBar?.ApplyState(state);
        if (_grip != null) _grip.IsVisible = state.CanResize && !state.Maximized;
    }
    /// <inheritdoc />
    protected override Size MeasureCore(Size available, ITextLayoutService text)
    {
        var title = TitleBar; var content = Content;
        title.Measure(available, text);
        var topInset = TitleBarOverContent ? Math.Min(available.Height, title.DesiredSize.Height) : 0;
        if (_measuredContentTopInset != topInset)
        {
            _measuredContentTopInset = topInset;
            content.ResetLayoutSubtree(measure: true);
        }
        _grip?.Measure(available, text);
        content.Measure(new Size(available.Width, Math.Max(0, available.Height - (TitleBarOverContent ? 0 : title.DesiredSize.Height))), text);
        return new(Math.Max(title.DesiredSize.Width, content.DesiredSize.Width), TitleBarOverContent ? Math.Max(title.DesiredSize.Height, content.DesiredSize.Height) : title.DesiredSize.Height + content.DesiredSize.Height);
    }
    /// <inheritdoc />
    protected override void ArrangeCore(Rect area)
    {
        var height = Math.Min(area.Height, TitleBar.DesiredSize.Height);
        TitleBar.Arrange(new Rect(area.X, area.Y, area.Width, height));
        var topInset = GetContentSafeArea(Content, area).Y - area.Y;
        if (_arrangedContentTopInset != topInset)
        {
            _arrangedContentTopInset = topInset;
            Content.ResetLayoutSubtree(measure: false);
        }
        var inset = TitleBarOverContent ? 0 : height;
        var contentHeight = Math.Max(0, area.Height - inset);
        Content.Arrange(new Rect(area.X, area.Y + inset, area.Width, contentHeight));
        var gripWidth = Math.Min(area.Width, _grip?.DesiredSize.Width ?? 0);
        var gripHeight = Math.Min(contentHeight, _grip?.DesiredSize.Height ?? 0);
        _grip?.Arrange(new Rect(area.X + area.Width - gripWidth, area.Y + area.Height - gripHeight, gripWidth, gripHeight));
    }
    /// <inheritdoc />
    public override void Dispose()
    {
        if (IsDisposed) return;
        VerifyAccess(); AttachmentChanged -= FrameAttachment; base.Dispose();
    }
}
