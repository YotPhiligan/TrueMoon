using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Localization;

namespace TrueMoon.Argentis.Resources;

/// <summary>Registers resource definitions before a catalog is published.</summary>
public sealed class UiResourceBuilder
{
    internal Dictionary<UiIconKey, UiIconResource> Icons { get; } = new()
    {
        [UiResourceKeys.TrueMoon] = new(UiSymbol.TrueMoon, null)
    };
    internal Dictionary<UiImageKey, byte[]> Images { get; } = [];
    internal UiLocalizationCatalog Localization { get; private set; } = UiLocalizationCatalog.Empty;
    internal IUiLanguagePreference? LanguagePreference { get; private set; }

    internal UiResourceBuilder() { }

    /// <summary>Shares the immutable message catalogs with every window using these resources.</summary>
    public UiResourceBuilder UseLocalization(UiLocalizationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        Localization = catalog;
        return this;
    }

    /// <summary>Borrows the application's language preference for sessions created with these resources.</summary>
    public UiResourceBuilder UseLanguagePreference(IUiLanguagePreference preference)
    {
        ArgumentNullException.ThrowIfNull(preference);
        LanguagePreference = preference;
        return this;
    }

    /// <summary>Registers an alias for a stock symbol.</summary>
    public UiResourceBuilder AddIcon(UiIconKey key, UiSymbol symbol)
    {
        if (!Enum.IsDefined(symbol)) throw new ArgumentOutOfRangeException(nameof(symbol));
        return AddIcon(key, new UiIconResource(symbol, null));
    }

    /// <summary>Registers a monochrome contour in a 24-unit view box.</summary>
    public UiResourceBuilder AddIcon(UiIconKey key, VectorIcon icon)
    {
        ArgumentNullException.ThrowIfNull(icon);
        return AddIcon(key, new UiIconResource(null, icon));
    }

    private UiResourceBuilder AddIcon(UiIconKey key, UiIconResource icon)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Name, nameof(key));
        if (!Icons.TryAdd(key, icon)) throw new ArgumentException($"Icon '{key.Name}' is already registered.", nameof(key));
        return this;
    }

    /// <summary>Registers an encoded image. The catalog takes a copy of the encoded bytes.</summary>
    public UiResourceBuilder AddImage(UiImageKey key, ReadOnlySpan<byte> encoded)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Name, nameof(key));
        if (encoded.IsEmpty) throw new ArgumentException("Image data is empty.", nameof(encoded));
        if (Images.ContainsKey(key)) throw new ArgumentException($"Image '{key.Name}' is already registered.", nameof(key));
        Images.Add(key, encoded.ToArray());
        return this;
    }
}
