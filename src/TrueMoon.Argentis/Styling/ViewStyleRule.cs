using TrueMoon.Argentis.Painting;

namespace TrueMoon.Argentis.Styling;

/// <summary>A declaration of typed property values in a view style layer.</summary>
public sealed class ViewStyleRule
{
    private readonly Element? _part;
    private readonly object? _role;
    private readonly List<Func<Theme, Style, Style>> _values = [];
    private bool _frozen;

    internal ViewStyleRule(Element? part, object? role)
    {
        _part = part;
        _role = role;
    }

    internal bool Matches(Element element) =>
        ReferenceEquals(_part, element) || _role != null && element.HasViewStyleRole(_role);

    internal void Freeze() => _frozen = true;

    internal Style Resolve(Theme theme)
    {
        var result = new Style();
        foreach (var value in _values) result = value(theme, result);
        return result;
    }

    /// <summary>Declares a fixed value. Later matching rules override earlier ones.</summary>
    public ViewStyleRule Set<T>(UiProperty<T> property, T value)
    {
        ArgumentNullException.ThrowIfNull(property);
        property.Validate(value);
        return Add((_, style) => style.With(property, value));
    }

    /// <summary>Declares a theme-dependent value, recomputed before theme changes commit.</summary>
    public ViewStyleRule Set<T>(UiProperty<T> property, Func<Theme, T> value)
    {
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(value);
        return Add((theme, style) => style.With(property, value(theme)));
    }

    private ViewStyleRule Add(Func<Theme, Style, Style> value)
    {
        if (_frozen) throw new InvalidOperationException("A view style declaration is already complete.");
        _values.Add(value);
        return this;
    }

    /// <summary>Declares uniform internal spacing.</summary>
    public ViewStyleRule Padding(float value) => Padding(new Thickness(value));

    /// <summary>Declares internal spacing.</summary>
    public ViewStyleRule Padding(Thickness value) => Set(UiProperties.Padding, value);

    /// <summary>Declares external spacing in logical pixels.</summary>
    public ViewStyleRule Margin(Thickness value) => Set(UiProperties.Margin, value);

    /// <summary>Declares text size.</summary>
    public ViewStyleRule FontSize(float value) => Set(UiProperties.FontSize, value);

    /// <summary>Declares the font family.</summary>
    public ViewStyleRule FontFamily(string value) => Set(UiProperties.FontFamily, value);

    /// <summary>Declares a font family derived from the current theme.</summary>
    public ViewStyleRule FontFamily(Func<Theme, string> value) => Set(UiProperties.FontFamily, value);

    /// <summary>Declares font weight100..900;600 selects semibold.</summary>
    /// <param name="value">Requested weight.</param><returns>This declaration.</returns>
    public ViewStyleRule FontWeight(int value) => Set(UiProperties.FontWeight, value);

    /// <summary>Declares a font weight derived from the current theme.</summary>
    /// <param name="value">Theme-dependent requested weight.</param><returns>This declaration.</returns>
    public ViewStyleRule FontWeight(Func<Theme, int> value) => Set(UiProperties.FontWeight, value);

    /// <summary>Declares whether text uses an italic face.</summary>
    /// <param name="value">Whether to select italic.</param><returns>This declaration.</returns>
    public ViewStyleRule FontItalic(bool value) => Set(UiProperties.FontItalic, value);

    /// <summary>Declares a background color.</summary>
    public ViewStyleRule Background(Color value) => Set(UiProperties.Background, value);

    /// <summary>Declares a background derived from the current theme.</summary>
    public ViewStyleRule Background(Func<Theme, Color> value) => Set(UiProperties.Background, value);
    /// <summary>Declares an optional background material.</summary>
    public ViewStyleRule Backdrop(BackdropMaterial? value) => Set(UiProperties.Backdrop, value);

    /// <summary>Declares a material derived from the current theme.</summary>
    public ViewStyleRule Backdrop(Func<Theme, BackdropMaterial?> value) => Set(UiProperties.Backdrop, value);

    /// <summary>Declares a foreground color.</summary>
    public ViewStyleRule Foreground(Color value) => Set(UiProperties.Foreground, value);

    /// <summary>Declares a foreground derived from the current theme.</summary>
    public ViewStyleRule Foreground(Func<Theme, Color> value) => Set(UiProperties.Foreground, value);

    /// <summary>Declares an inside outline width.</summary>
    public ViewStyleRule BorderWidth(float value) => Set(UiProperties.BorderWidth, value);

    /// <summary>Declares spacing between stack children.</summary>
    public ViewStyleRule Spacing(float value) => Set(UiProperties.Spacing, value);

    /// <summary>Declares a fixed height, or NaN for automatic sizing.</summary>
    public ViewStyleRule Height(float value) => Set(UiProperties.Height, value);

    /// <summary>Limits the element's height while respecting its minimum height.</summary>
    public ViewStyleRule MaxHeight(float value) => Set(UiProperties.MaxHeight, value);

    /// <summary>Declares a semantic action tone.</summary>
    public ViewStyleRule Tone(ControlTone value) => Set(UiProperties.Tone, value);
}
