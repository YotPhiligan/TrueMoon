using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Localization;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Windows;

namespace TrueMoon.Argentis.Menus;

/// <summary>A popup action row borrowing its shared command and disconnecting it on disposal.</summary>
public sealed class MenuItem : Button
{
    private readonly MenuAction _action;
    private readonly Action _dismiss;
    private readonly Func<bool>? _canActivate;
    /// <summary>Creates a row.</summary>
    /// <param name="action">Borrowed command declaration.</param><param name="dismiss">Closes its owning popup before execution.</param>
    public MenuItem(MenuAction action, Action dismiss) : this(action, dismiss, null) { }

    internal MenuItem(MenuAction action, Action dismiss, Func<bool>? canActivate)
        : base(action?.Text ?? throw new ArgumentNullException(nameof(action)))
    {
        ArgumentNullException.ThrowIfNull(action.Command); ArgumentNullException.ThrowIfNull(dismiss);
        _action = action; _dismiss = dismiss; _canActivate = canActivate; AccessibleName = action.Text; WindowRegion = WindowRegionRole.Client;
        Command = action.Command is IMenuSessionCommand sessionCommand ? sessionCommand.Bind(this) : action.Command;
        IsEnabled = Command.CanExecute;
        if (action.TextKey is { } key)
        {
            LocalizedPropertyBinding.BindLabel(this, ValueProperty, key, action.Text);
            LocalizedPropertyBinding.BindLabel(this, UiProperties.AccessibleName, key, action.Text);
        }
        Command.CanExecuteChanged += Availability;
    }
    /// <summary>Gets stable action identity.</summary>
    public string ActionId => _action.Id;
    /// <summary>Gets the borrowed shared command.</summary>
    public IUiCommand Command { get; }
    private void Availability()
    {
        if (Command is IMenuSessionCommand) IsEnabled = Command.CanExecute;
        else Dispatch(() => IsEnabled = Command.CanExecute);
    }
    /// <inheritdoc />
    protected override float ThemeBorderWidth => 0;
    /// <inheritdoc />
    protected override Color ThemeBackground => IsEffectivelyEnabled
        ? IsPressed ? Theme.ControlPressed : IsHovered ? Theme.ControlHover : Color.Transparent
        : Color.Transparent;
    /// <inheritdoc />
    protected override Thickness ThemePadding => new(30, 7, 12, 7);
    /// <inheritdoc />
    protected override Size MeasureCore(Size available, ITextLayoutService text)
    {
        var label = text.Measure(Value, FontSize, FontFamily, FontWeight, FontItalic); var shortcut = text.Measure(_action.Shortcut, FontSize, FontFamily, FontWeight, FontItalic);
        ShortcutWidth = shortcut.Width;
        return new(Math.Max(180, label.Width + (_action.Shortcut.Length == 0 ? 0 : shortcut.Width + 32)), Math.Max(18, label.Height));
    }
    internal UiSymbol? ActionIcon => _action.Icon;
    internal string Shortcut => _action.Shortcut;
    internal float ShortcutWidth { get; private set; }
    /// <inheritdoc />
    protected override void Activate(IInputContext context)
    {
        if (_canActivate?.Invoke() == false || !Command.CanExecute) return;
        Action? execute = Command is IMenuSessionCommand sessionCommand ? sessionCommand.Prepare() : Command.Execute;
        _dismiss();
        if (_canActivate?.Invoke() != false) execute?.Invoke();
    }
    /// <inheritdoc />
    public override void Dispose() { try { base.Dispose(); } finally { if (IsDisposed) Command.CanExecuteChanged -= Availability; } }
}
