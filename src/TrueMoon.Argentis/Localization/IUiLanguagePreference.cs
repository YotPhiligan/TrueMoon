namespace TrueMoon.Argentis.Localization;

/// <summary>Application-owned preference shared by UI windows, which may have different owner threads.</summary>
public interface IUiLanguagePreference
{
    /// <summary>Returns the last saved culture, or null to start with the catalog's default.</summary>
    string? CultureName { get; }

    /// <summary>Saves the selected culture before returning. A failed save must leave the previous preference available.</summary>
    void Save(string cultureName);
}
