namespace TrueMoon.Argentis.Localization;

/// <summary>Message keys and translations supplied by Argentis.</summary>
public static class UiTextResources
{
    /// <summary>Accessible name and keyboard hint for the menu disclosure button.</summary>
    public static UiTextKey MenuDisclosure { get; } = new("argentis.menu.disclosure");

    /// <summary>The built-in English and Russian translations.</summary>
    public static UiLocalizationCatalog Framework { get; } = UiLocalizationCatalog.FromJson("en",
        ("en", """{ "argentis.menu.disclosure": "Menu · F10" }"""),
        ("ru", """{ "argentis.menu.disclosure": "Меню · F10" }"""));
}
