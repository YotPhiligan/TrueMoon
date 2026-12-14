using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Localization;

namespace TrueMoon.Argentis.Menus;

/// <summary>Immutable menu action description; contains no controls or native resources.</summary>
/// <param name="Id">Stable action identity.</param><param name="Text">Visible action name.</param><param name="Command">Borrowed shared command.</param>
/// <param name="Icon">Optional geometric symbol.</param><param name="Shortcut">Visible keyboard hint.</param>
public sealed record MenuAction(string Id, string Text, IUiCommand Command, UiSymbol? Icon = null, string Shortcut = "")
{
    /// <summary>Optional translation for the action name. The literal text supplies its fallback.</summary>
    public UiTextKey? TextKey { get; init; }

    /// <summary>Declares a switch between light and dark in the session presenting this menu.</summary>
    /// <remarks>The action needs an attached menu item to supply its session.</remarks>
    public static MenuAction ToggleTheme(string id, string text) => new(id, text, ThemeToggleCommand.Unbound, UiSymbol.Theme);

    /// <summary>Declares a language selection for the window presenting this menu.</summary>
    /// <remarks>The action needs an attached menu item to supply its session.</remarks>
    public static MenuAction SelectLanguage(string id, string text, string cultureName) =>
        new(id, text, new SelectLanguageCommand(null, UiLocalizationCatalog.GetCulture(cultureName).Name));
}
