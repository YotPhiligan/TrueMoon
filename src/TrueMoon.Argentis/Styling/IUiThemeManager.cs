namespace TrueMoon.Argentis.Styling;

/// <summary>Owner-thread access to the named themes of one UI session.</summary>
public interface IUiThemeManager
{
    /// <summary>The theme currently applied to the root, including changes made by the host.</summary>
    Theme Current { get; }
    /// <summary>Adds or replaces a named theme for future selections in this session.</summary>
    void Register(Theme theme);
    /// <summary>Applies the registered theme with this case-sensitive identifier.</summary>
    void Select(string id);
    /// <summary>Switches between the session's dark and light palettes, retaining current typography.</summary>
    void ToggleLightDark();
}
