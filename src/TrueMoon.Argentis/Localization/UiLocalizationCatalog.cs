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

    /// <summary>Loads literal messages, named templates and plural forms from JSON objects.</summary>
    /// <remarks>A named template uses a <c>template</c> property with placeholders such as <c>{document}</c>.
    /// Plural forms for English and Russian use composite format strings with the quantity at argument zero.</remarks>
    public static UiLocalizationCatalog FromJson(string defaultCulture, params (string Culture, string Json)[] catalogs)
    {
        var fallback = GetCulture(defaultCulture);
        ArgumentNullException.ThrowIfNull(catalogs);
        var translations = new Dictionary<string, FrozenDictionary<UiTextKey, Message>>(StringComparer.OrdinalIgnoreCase);
        var signatures = new Dictionary<UiTextKey, Message>();
        foreach (var (cultureName, json) in catalogs)
        {
            var culture = GetCulture(cultureName);
            if (translations.ContainsKey(culture.Name))
                throw new ArgumentException($"Translations for '{culture.Name}' are already registered.", nameof(catalogs));
            translations.Add(culture.Name, ReadCatalog(culture, json, signatures));
        }
        if (!translations.ContainsKey(fallback.Name))
            throw new ArgumentException("The default culture needs a catalog.", nameof(defaultCulture));
        return new(fallback, translations);
    }

    private static FrozenDictionary<UiTextKey, Message> ReadCatalog(CultureInfo culture, string json, Dictionary<UiTextKey, Message> signatures)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new FormatException($"The '{culture.Name}' catalog must be a JSON object.");
        var messages = new Dictionary<UiTextKey, Message>();
        foreach (var entry in document.RootElement.EnumerateObject())
        {
            var key = new UiTextKey(entry.Name);
            var message = ReadMessage(culture, key, entry.Value);
            if (!messages.TryAdd(key, message))
                throw new FormatException($"Duplicate text key '{key.Name}' in '{culture.Name}'.");
            if (signatures.TryGetValue(key, out var previous) && message.SignatureError(previous) is { } problem)
                throw new FormatException($"Text key '{key.Name}' in '{culture.Name}': {problem}");
            signatures.TryAdd(key, message);
        }
        return messages.ToFrozenDictionary();
    }

    /// <summary>Combines named, immutable catalogs and selects a default culture for the result.</summary>
    /// <remarks>A culture and key may have only one source. A key must keep its message kind across cultures.</remarks>
    public static UiLocalizationCatalog Compose(string defaultCulture, params (string Source, UiLocalizationCatalog Catalog)[] catalogs)
    {
        var fallback = GetCulture(defaultCulture);
        ArgumentNullException.ThrowIfNull(catalogs);
        var translations = new Dictionary<string, Dictionary<UiTextKey, (Message Message, string Source)>>(StringComparer.OrdinalIgnoreCase);
        var signatures = new Dictionary<UiTextKey, (Message Message, string Source)>();
        foreach (var (source, catalog) in catalogs)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(source);
            ArgumentNullException.ThrowIfNull(catalog);
            foreach (var (culture, messages) in catalog._translations)
            {
                if (!translations.TryGetValue(culture, out var combined))
                    translations.Add(culture, combined = []);
                foreach (var (key, message) in messages)
                {
                    if (combined.TryGetValue(key, out var existing))
                        throw new ArgumentException($"Text key '{key.Name}' in '{culture}' is defined by both '{existing.Source}' and '{source}'.", nameof(catalogs));
                    if (signatures.TryGetValue(key, out var prior) && message.SignatureError(prior.Message) is { } problem)
                        throw new ArgumentException($"Text key '{key.Name}' in '{culture}' differs between '{prior.Source}' and '{source}': {problem}", nameof(catalogs));
                    signatures.TryAdd(key, (message, source));
                    combined.Add(key, (message, source));
                }
            }
        }
        if (!translations.ContainsKey(fallback.Name))
            throw new ArgumentException("The default culture needs a catalog.", nameof(defaultCulture));

        return new(fallback, translations.ToDictionary(culture => culture.Key,
            culture => culture.Value.ToFrozenDictionary(entry => entry.Key, entry => entry.Value.Message)));
    }

    private static Message ReadMessage(CultureInfo culture, UiTextKey key, JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.String) return new(Text: value.GetString());
        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty("template", out var template))
            return new(Forms: ReadPlural(culture, key, value));
        try
        {
            if (template.ValueKind != JsonValueKind.String || value.EnumerateObject().Count() != 1)
                throw new FormatException("Expected a single string property named 'template'.");
            return new(Named: NamedMessageTemplate.Parse(template.GetString()!));
        }
        catch (FormatException error) { throw TemplateError(key, culture, error); }
    }

    private static FormatException TemplateError(UiTextKey key, CultureInfo culture, FormatException error) =>
        new($"Invalid message template '{key.Name}' in '{culture.Name}': {error.Message}", error);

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

    internal string? Find(UiTextKey key, CultureInfo culture, decimal? count, IReadOnlyDictionary<string, object?>? arguments)
    {
        for (var candidate = culture; candidate.Name.Length > 0; candidate = candidate.Parent)
            if (TryFind(key, candidate, out var message)) return message.Format(key, candidate, culture, count, arguments);
        return TryFind(key, DefaultCulture, out var fallback) ? fallback.Format(key, DefaultCulture, culture, count, arguments) : null;
    }

    private bool TryFind(UiTextKey key, CultureInfo candidate, out Message message)
    {
        message = default;
        return _translations.TryGetValue(candidate.Name, out var messages) && messages.TryGetValue(key, out message);
    }

    private readonly record struct Message(string? Text = null, FrozenDictionary<string, CompositeFormat>? Forms = null,
        NamedMessageTemplate? Named = null)
    {
        internal string? SignatureError(Message previous)
        {
            if ((Forms == null) != (previous.Forms == null) || (Named == null) != (previous.Named == null))
                return "Expected the same message kind in all catalogs.";
            if (Named is { } current && previous.Named is { } old && !current.HasSameArguments(old))
                return $"Expected named arguments [{old.ArgumentList}], found [{current.ArgumentList}].";
            return null;
        }

        internal string Format(UiTextKey key, CultureInfo language, CultureInfo formatCulture, decimal? count,
            IReadOnlyDictionary<string, object?>? arguments)
        {
            if (Named is { } named)
            {
                try { return named.Format(formatCulture, arguments); }
                catch (FormatException error) { throw TemplateError(key, language, error); }
            }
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
