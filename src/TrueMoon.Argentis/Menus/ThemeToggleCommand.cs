using TrueMoon.Argentis.Input;

namespace TrueMoon.Argentis.Menus;

internal sealed class ThemeToggleCommand(Element? owner) : IMenuSessionCommand
{
    internal static ThemeToggleCommand Unbound { get; } = new(null);

    public bool CanExecute => owner?.Themes != null;
    public event Action? CanExecuteChanged
    {
        add { if (owner != null) owner.AttachmentChanged += value; }
        remove { if (owner != null) owner.AttachmentChanged -= value; }
    }

    public void Execute() => owner?.Themes?.ToggleLightDark();

    IUiCommand IMenuSessionCommand.Bind(Element element) => new ThemeToggleCommand(element);

    // The popup is removed before the command executes. Retain the identity of its window across dismissal.
    Action? IMenuSessionCommand.Prepare()
    {
        if (owner?.Themes is not { } themes) return null;
        var root = owner.TreeRoot;
        return () =>
        {
            if (ReferenceEquals(root.Themes, themes)) themes.ToggleLightDark();
        };
    }
}
