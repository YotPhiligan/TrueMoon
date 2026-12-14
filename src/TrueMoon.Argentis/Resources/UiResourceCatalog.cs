using System.Collections.Frozen;
using TrueMoon.Argentis.Localization;
using TrueMoon.Argentis.Painting;

namespace TrueMoon.Argentis.Resources;

/// <summary>An immutable set of resource definitions that can be shared by multiple UI sessions.</summary>
public sealed class UiResourceCatalog
{
    private readonly FrozenDictionary<UiIconKey, UiIconResource> _icons;
    private readonly FrozenDictionary<UiImageKey, byte[]> _images;
    internal UiLocalizationCatalog Localization { get; }
    internal IUiLanguagePreference? LanguagePreference { get; }

    /// <summary>A catalog containing only the stock resources.</summary>
    public static UiResourceCatalog Stock { get; } = new(new UiResourceBuilder());

    private UiResourceCatalog(UiResourceBuilder builder)
    {
        _icons = builder.Icons.ToFrozenDictionary();
        _images = builder.Images.ToFrozenDictionary();
        Localization = builder.Localization;
        LanguagePreference = builder.LanguagePreference;
    }

    private UiResourceCatalog(UiResourceCatalog catalog, IUiLanguagePreference preference)
    {
        _icons = catalog._icons;
        _images = catalog._images;
        Localization = catalog.Localization;
        LanguagePreference = preference;
    }

    internal UiResourceCatalog WithDefaultLanguagePreference(IUiLanguagePreference? preference) =>
        LanguagePreference == null && preference != null ? new(this, preference) : this;

    /// <summary>Builds a catalog from application definitions and stock resources.</summary>
    public static UiResourceCatalog Create(Action<UiResourceBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new UiResourceBuilder();
        configure(builder);
        return new(builder);
    }

    internal bool TryGetIcon(UiIconKey key, out UiIconResource icon) => _icons.TryGetValue(key, out icon);
    internal bool TryGetImage(UiImageKey key, out byte[]? bytes) => _images.TryGetValue(key, out bytes);
}

internal readonly record struct UiIconResource(UiSymbol? Symbol, VectorIcon? Vector);
