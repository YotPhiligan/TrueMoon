using System.Globalization;

namespace TrueMoon.Argentis.Localization;

internal sealed class UiLanguage(UiLocalizationCatalog catalog, Action verifyAccess, IUiLanguagePreference? preference) : IUiLanguage
{
    private readonly HashSet<(string Culture, UiTextKey Key)> _missing = [];
    private CultureInfo _current = InitialCulture(catalog, preference);
    internal event Action? Changed;

    public CultureInfo Current
    {
        get { verifyAccess(); return _current; }
    }

    public void Select(string cultureName)
    {
        verifyAccess();
        var next = UiLocalizationCatalog.GetCulture(cultureName);
        // A window can retain its current language after another window changes the application preference.
        preference?.Save(next.Name);
        if (next.Equals(_current)) return;
        _current = next;
        List<Exception>? errors = null;
        if (Changed is { } changed)
            foreach (Action update in changed.GetInvocationList())
                try { update(); }
                catch (Exception error) { (errors ??= []).Add(error); }
        TreeChange.ThrowErrors(errors);
    }

    public IReadOnlyList<(string Culture, UiTextKey Key)> CaptureMissingKeys()
    {
        verifyAccess();
        return _missing.ToArray();
    }

    internal string Resolve(UiTextKey key, decimal? count, string? fallback = null, IReadOnlyDictionary<string, object?>? arguments = null)
    {
        if (catalog.Find(key, _current, count, arguments) is { } text) return text;
        _missing.Add((_current.Name, key));
        return fallback ?? Placeholder(key);
    }

    internal static string Placeholder(UiTextKey key) => $"⟦{key.Name}⟧";

    private static CultureInfo InitialCulture(UiLocalizationCatalog catalog, IUiLanguagePreference? preference)
    {
        var saved = preference?.CultureName;
        if (string.IsNullOrWhiteSpace(saved)) return catalog.DefaultCulture;
        try { return UiLocalizationCatalog.GetCulture(saved); }
        catch (CultureNotFoundException) { return catalog.DefaultCulture; }
    }
}
