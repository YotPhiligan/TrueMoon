using System.Collections.Frozen;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace TrueMoon.Argentis.Localization;

/// <summary>Immutable JSON message catalogs shared by UI windows.</summary>
public sealed class UiLocalizationCatalog
{
    private readonly FrozenDictionary<string, FrozenDictionary<UiTextKey, Message>> _translations;

    internal static UiLocalizationCatalog Empty { get; } = new(CultureInfo.GetCultureInfo("en"), []);
    internal CultureInfo DefaultCulture { get; }

    private UiLocalizationCatalog(CultureInfo defaultCulture, Dictionary<string, FrozenDictionary<UiTextKey, Message>> translations)
    {
        DefaultCulture = defaultCulture;
        _translations = translations.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Loads message catalogs from JSON objects. Strings are literal messages and objects contain plural forms.</summary>
    /// <remarks>Plural forms for English and Russian are composite format strings. The quantity is argument zero.</remarks>
    public static UiLocalizationCatalog FromJson(string defaultCulture, params (string Culture, string Json)[] catalogs)
    {
        var fallback = GetCulture(defaultCulture);
        ArgumentNullException.ThrowIfNull(catalogs);
        var translations = new Dictionary<string, FrozenDictionary<UiTextKey, Message>>(StringComparer.OrdinalIgnoreCase);
        var kinds = new Dictionary<UiTextKey, bool>();
        foreach (var (cultureName, json) in catalogs)
        {
            var culture = GetCulture(cultureName);
            if (translations.ContainsKey(culture.Name))
                throw new ArgumentException($"Translations for '{culture.Name}' are already registered.", nameof(catalogs));
            translations.Add(culture.Name, ReadCatalog(culture, json, kinds));
        }
        if (!translations.ContainsKey(fallback.Name))
            throw new ArgumentException("The default culture needs a catalog.", nameof(defaultCulture));
        return new(fallback, translations);
    }

    private static FrozenDictionary<UiTextKey, Message> ReadCatalog(CultureInfo culture, string json, Dictionary<UiTextKey, bool> kinds)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new FormatException($"The '{culture.Name}' catalog must be a JSON object.");
        var messages = new Dictionary<UiTextKey, Message>();
        foreach (var entry in document.RootElement.EnumerateObject())
        {
            var key = new UiTextKey(entry.Name);
            var message = entry.Value.ValueKind == JsonValueKind.String
                ? new Message(entry.Value.GetString(), null)
                : new Message(null, ReadPlural(culture, key, entry.Value));
            var plural = message.Forms != null;
            if (kinds.TryGetValue(key, out var previous) && previous != plural)
                throw new FormatException($"Text key '{key.Name}' must have the same kind in all catalogs.");
            kinds[key] = plural;
            if (!messages.TryAdd(key, message))
                throw new FormatException($"Duplicate text key '{key.Name}' in '{culture.Name}'.");
        }
        return messages.ToFrozenDictionary();
    }

    private static FrozenDictionary<string, CompositeFormat> ReadPlural(CultureInfo culture, UiTextKey key, JsonElement value)
    {
        string[] required = culture.TwoLetterISOLanguageName switch
        {
            "en" => ["one", "other"],
            "ru" => ["one", "few", "many", "other"],
            _ => throw new FormatException($"Plural rules for '{culture.Name}' are unavailable.")
        };
        if (value.ValueKind != JsonValueKind.Object)
            throw new FormatException($"Text key '{key.Name}' must contain a string or plural forms.");
        var forms = new Dictionary<string, CompositeFormat>(StringComparer.Ordinal);
        foreach (var form in value.EnumerateObject())
        {
            if (!required.Contains(form.Name) || form.Value.ValueKind != JsonValueKind.String)
                throw new FormatException($"Invalid plural form '{form.Name}' for '{key.Name}' in '{culture.Name}'.");
            var template = CompositeFormat.Parse(form.Value.GetString()!);
            if (template.MinimumArgumentCount > 1 || !forms.TryAdd(form.Name, template))
                throw new FormatException($"Invalid or duplicate plural form '{form.Name}' for '{key.Name}' in '{culture.Name}'.");
        }
        if (!required.All(forms.ContainsKey))
            throw new FormatException($"Missing plural forms for '{key.Name}' in '{culture.Name}'.");
        return forms.ToFrozenDictionary();
    }

    internal static CultureInfo GetCulture(string cultureName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cultureName);
        return CultureInfo.GetCultureInfo(cultureName);
    }

    internal string? Find(UiTextKey key, CultureInfo culture, decimal? count)
    {
        for (var candidate = culture; candidate.Name.Length > 0; candidate = candidate.Parent)
            if (TryFind(key, candidate, out var message)) return message.Format(candidate, culture, count);
        return TryFind(key, DefaultCulture, out var fallback) ? fallback.Format(DefaultCulture, culture, count) : null;
    }

    private bool TryFind(UiTextKey key, CultureInfo candidate, out Message message)
    {
        message = default;
        return _translations.TryGetValue(candidate.Name, out var messages) && messages.TryGetValue(key, out message);
    }

    private readonly record struct Message(string? Text, FrozenDictionary<string, CompositeFormat>? Forms)
    {
        internal string Format(CultureInfo language, CultureInfo formatCulture, decimal? count)
        {
            if (Forms == null) return Text!;
            if (count is not { } quantity) throw new InvalidOperationException("A plural message requires a quantity.");
            return string.Format(formatCulture, Forms[PluralForm(language, quantity)], quantity);
        }
    }

    // Cardinal forms for the two languages supported by this catalog. Decimal scale preserves visible trailing zeros.
    private static string PluralForm(CultureInfo language, decimal quantity)
    {
        if (quantity.Scale != 0) return "other";
        var absolute = Math.Abs(quantity);
        if (language.TwoLetterISOLanguageName == "en") return absolute == 1 ? "one" : "other";
        var last = absolute % 10;
        var lastTwo = absolute % 100;
        if (last == 1 && lastTwo != 11) return "one";
        return last is >= 2 and <= 4 && lastTwo is not (>= 12 and <= 14) ? "few" : "many";
    }
}
