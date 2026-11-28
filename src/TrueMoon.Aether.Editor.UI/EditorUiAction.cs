using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;

namespace TrueMoon.Aether.Editor.UI;

internal sealed record EditorUiAction(string Label, UiSymbol Icon, DelegateUiCommand Command, UiKeyGesture Shortcut = default,
    string? Description = null)
{
    internal string AccessibleLabel => Description ?? Label;
    internal string Hint => Shortcut.Key == UiKey.None ? AccessibleLabel : $"{AccessibleLabel} · {Shortcut}";
    internal MenuAction Menu(string id) => new(id, Label, Command, Icon, Shortcut.ToString());
}
