using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Localization;
using TrueMoon.Argentis.Painting;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Presentation and command for an editor action shown on a button or in a menu.</summary>
/// <param name="Label">Short action label.</param>
/// <param name="Icon">Symbol displayed for the action.</param>
/// <param name="Command">Command and availability shared by the action's presentations.</param>
/// <param name="Shortcut">Gesture shown in the action's hint.</param>
/// <param name="Description">Full accessible label, when it differs from the short label.</param>
public sealed record EditorUiAction(string Label, UiSymbol Icon, IUiCommand Command, UiKeyGesture Shortcut = default,
    string? Description = null)
{
    /// <summary>Optional translation for the action label.</summary>
    public UiTextKey? LabelKey { get; init; }
    /// <summary>Optional translation for the full pointer hint, including any shortcut.</summary>
    public UiTextKey? HintKey { get; init; }
    /// <summary>Optional translation for the full hint shown while the action is unavailable.</summary>
    public UiTextKey? DisabledHintKey { get; init; }

    internal string AccessibleLabel => Description ?? Label;
    internal UiTextKey? AccessibleLabelKey => Description == null ? LabelKey : null;
    internal string Hint => Shortcut.Key == UiKey.None ? AccessibleLabel : $"{AccessibleLabel} · {Shortcut}";
    internal MenuAction Menu(string id) => new(id, Label, Command, Icon, Shortcut.ToString()) { TextKey = LabelKey };
}
