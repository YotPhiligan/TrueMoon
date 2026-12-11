using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Resources;

namespace TrueMoon.Argentis;

/// <summary>Displays a symbol or a catalog icon in a passive element.</summary>
public sealed class Icon : Element
{
    internal VectorIcon? ResourceVector { get; private set; }

    /// <summary>Symbol drawn by the icon.</summary>
    public static readonly UiProperty<UiSymbol> SymbolProperty = new("Symbol", UiSymbol.Info, validate: Enum.IsDefined);

    /// <summary>Preferred side length of the symbol in logical pixels.</summary>
    public static readonly UiProperty<float> IconSizeProperty = new("IconSize", 16f, Invalidation.Layout,
        static size => float.IsFinite(size) && size > 0);

    /// <summary>Creates a passive icon for the given symbol.</summary>
    public Icon(UiSymbol symbol) => Symbol = symbol;

    /// <summary>Creates an icon that resolves its resource when attached.</summary>
    public Icon(UiIconKey key, UiSymbol fallback = UiSymbol.Warning) : this(fallback)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Name, nameof(key));
        AttachmentChanged += () =>
        {
            UiIconResource resource = default;
            if (AttachedResources is { } resolver) resource = resolver.Resolve(key);
            else if (IsAttached) UiResourceCatalog.Stock.TryGetIcon(key, out resource);
            ResourceVector = resource.Vector;
            Symbol = resource.Symbol ?? fallback;
        };
    }

    /// <summary>Current built-in symbol.</summary>
    public UiSymbol Symbol { get => Get(SymbolProperty); set => Set(SymbolProperty, value); }

    /// <summary>Preferred glyph size. The presenter fits it inside the padded bounds.</summary>
    public float IconSize { get => Get(IconSizeProperty); set => Set(IconSizeProperty, value); }

    /// <inheritdoc />
    protected override Size MeasureCore(Size available, ITextLayoutService text) => new(IconSize, IconSize);
}
