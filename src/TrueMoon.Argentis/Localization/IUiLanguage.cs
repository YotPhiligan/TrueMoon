using System.Globalization;

namespace TrueMoon.Argentis.Localization;

/// <summary>Owner-thread access to the language selected for one UI window.</summary>
public interface IUiLanguage
{
    /// <summary>The culture used by this window for translation lookup and formatting.</summary>
    CultureInfo Current { get; }

    /// <summary>Selects a culture and updates this window's attached localized properties.</summary>
    /// <remarks>If configured, this saves the application's preference before updating this window.
    /// A failed save leaves the window's culture unchanged.</remarks>
    void Select(string cultureName);

    /// <summary>Captures keys absent from the complete fallback chain, once per culture and key.</summary>
    IReadOnlyList<(string Culture, UiTextKey Key)> CaptureMissingKeys();
}
