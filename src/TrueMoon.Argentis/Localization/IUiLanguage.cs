using System.Globalization;

namespace TrueMoon.Argentis.Localization;

/// <summary>Owner-thread access to the language selected for one UI window.</summary>
public interface IUiLanguage
{
    /// <summary>The culture used by this window for translation lookup and formatting.</summary>
    CultureInfo Current { get; }

    /// <summary>Selects a culture and updates this window's attached localized properties.</summary>
    void Select(string cultureName);

    /// <summary>Captures keys absent from the complete fallback chain, once per culture and key.</summary>
    IReadOnlyList<(string Culture, UiTextKey Key)> CaptureMissingKeys();
}
