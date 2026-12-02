using TrueMoon.Argentis.Painting;

namespace TrueMoon.Argentis;

/// <summary>Displays a built-in symbol in a passive element.</summary>
public sealed class Icon : Element
{
    /// <summary>Symbol drawn by the icon.</summary>
    public static readonly UiProperty<UiSymbol> SymbolProperty = new("Symbol", UiSymbol.Info, validate: Enum.IsDefined);

    /// <summary>Preferred side length of the symbol in logical pixels.</summary>
    public static readonly UiProperty<float> IconSizeProperty = new("IconSize", 16f, Invalidation.Layout,
        static size => float.IsFinite(size) && size > 0);

    /// <summary>Creates a passive icon for the given symbol.</summary>
    public Icon(UiSymbol symbol) => Symbol = symbol;

    /// <summary>Current built-in symbol.</summary>
    public UiSymbol Symbol { get => Get(SymbolProperty); set => Set(SymbolProperty, value); }

    /// <summary>Preferred glyph size. The presenter fits it inside the padded bounds.</summary>
    public float IconSize { get => Get(IconSizeProperty); set => Set(IconSizeProperty, value); }

    /// <inheritdoc />
    protected override Size MeasureCore(Size available, ITextLayoutService text) => new(IconSize, IconSize);
}
