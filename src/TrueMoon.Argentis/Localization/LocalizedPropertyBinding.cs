namespace TrueMoon.Argentis.Localization;

internal sealed class LocalizedPropertyBinding : IDisposable
{
    internal static readonly UiProperty<Count?> Quantity = new("LocalizedQuantity", null);
    internal readonly record struct Count(decimal Value, int Scale);

    private readonly Element _element;
    private readonly UiProperty<string> _property;
    private UiTextKey? _key;
    private string? _fallback;
    private readonly bool _plural;
    private UiLanguage? _language;

    private LocalizedPropertyBinding(Element element, UiProperty<string> property, UiTextKey? key, bool plural, string? fallback)
    {
        (_element, _property, _key, _plural, _fallback) = (element, property, key, plural, fallback);
        _element.AttachmentChanged += Reconnect;
        if (plural) _element.PropertyChanged += QuantityChanged;
        try { Reconnect(); }
        catch { Dispose(); throw; }
    }

    internal static void Bind(Element element, UiProperty<string> property, UiTextKey key, bool plural = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Name, nameof(key));
        element.OwnBinding(property, () => new LocalizedPropertyBinding(element, property, key, plural, null));
    }

    internal static LocalizedPropertyBinding BindLabel(Element element, UiProperty<string> property, UiTextKey? key, string fallback)
    {
        LocalizedPropertyBinding binding = null!;
        element.OwnBinding(property, () => binding = new(element, property, key, false, fallback));
        return binding;
    }

    internal void PresentLabel(UiTextKey? key, string fallback)
    {
        (_key, _fallback) = (key, fallback);
        if (_element.IsAttached) Update();
        else _element.Set(_property, fallback);
    }

    private void Reconnect()
    {
        Disconnect();
        if (!_element.IsAttached) return;
        _language = _element.AttachedLanguage;
        if (_language != null) _language.Changed += Update;
        Update();
    }

    private void QuantityChanged(Element _, object property)
    {
        if (ReferenceEquals(property, Quantity)) Update();
    }

    private void Update()
    {
        if (!_element.IsAttached || !ReferenceEquals(_element.AttachedLanguage, _language)) return;
        var quantity = _plural ? _element.Get(Quantity)?.Value : null;
        var value = _fallback ?? "";
        if (_key is { } key && (!_plural || quantity.HasValue))
            value = _language?.Resolve(key, quantity, _fallback) ?? _fallback ?? UiLanguage.Placeholder(key);
        _element.Set(_property, value);
    }

    private void Disconnect()
    {
        if (_language != null) _language.Changed -= Update;
        _language = null;
    }

    public void Dispose()
    {
        Disconnect();
        _element.AttachmentChanged -= Reconnect;
        if (_plural) _element.PropertyChanged -= QuantityChanged;
    }
}
