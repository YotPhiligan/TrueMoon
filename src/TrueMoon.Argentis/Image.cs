using TrueMoon.Argentis.Painting;

using System.ComponentModel;
using System.Linq.Expressions;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Resources;

namespace TrueMoon.Argentis;

/// <summary>Displays a borrowed or session-managed decoded image.</summary>
public sealed class Image : Element
{
    private static readonly UiProperty<UiImageKey?> ResourceKeyProperty = new("ImageResourceKey", null, affects: 0);
    private UiImageKey? _fallback;
    private IUiResourceResolver? _resources;
    private IImageSource? _source;
    private float _sourceScale = 1;
    internal bool UsesResource { get; private set; }

    /// <summary>Creates an image whose source is supplied and owned by the caller.</summary>
    public Image() { }

    /// <summary>Creates an image whose attached resource follows the viewport scale and theme.</summary>
    public Image(UiImageKey key, UiImageKey? fallback = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Name, nameof(key));
        ValidateFallback(fallback);
        Set(ResourceKeyProperty, key);
        UseResources(fallback);
    }

    internal void BindKey<TData>(IDataContext<TData> context, Expression<Func<TData, UiImageKey?>> selector, UiImageKey? fallback)
        where TData : class, INotifyPropertyChanged
    {
        if (UsesResource || _source != null) throw new InvalidOperationException("BindImageKey requires an image without a configured source.");
        ValidateFallback(fallback);
        // On attachment, synchronize the key before resolving any catalog entries.
        ElementExtensions.BindContext(this, ResourceKeyProperty, context, selector, twoWay: false, fallback: static () => null);
        UseResources(fallback);
    }

    private static void ValidateFallback(UiImageKey? fallback)
    {
        if (fallback is { } alternate) ArgumentException.ThrowIfNullOrWhiteSpace(alternate.Name, nameof(fallback));
    }

    private void UseResources(UiImageKey? fallback)
    {
        UsesResource = true;
        _fallback = fallback;
        AttachmentChanged += ReconnectResources;
        if (IsAttached) ReconnectResources();
    }

    /// <summary>The decoded image. For a resource-backed control the source is borrowed from the session.</summary>
    public IImageSource? Source
    {
        get => _source;
        set
        {
            if (UsesResource) throw new InvalidOperationException("The session supplies the source for a resource-backed image.");
            SetSource(value);
        }
    }

    internal override void OnThemeIdChanged(TreeChange change)
    {
        if (_resources != null) change.Schedule(RefreshResource);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(object property)
    {
        base.OnPropertyChanged(property);
        if (ReferenceEquals(property, ResourceKeyProperty)) RefreshResource();
    }

    private void ReconnectResources()
    {
        if (_resources != null) _resources.ImageScaleChanged -= RefreshResource;
        _resources = AttachedResources;
        if (_resources != null) _resources.ImageScaleChanged += RefreshResource;
        RefreshResource();
    }

    private void RefreshResource()
    {
        var image = Get(ResourceKeyProperty) is { Name: not null } key ? _resources?.Resolve(key, Theme.Id) : null;
        if (image == null && _fallback is { } alternate) image = _resources?.Resolve(alternate, Theme.Id);
        var source = image?.Source;
        var scale = image?.Scale ?? 1;
        if (!ReferenceEquals(_source, source) || _sourceScale != scale) SetSource(source, scale);
    }

    private void SetSource(IImageSource? value, float scale = 1)
    {
        VerifyAccess();
        _source = value;
        _sourceScale = scale;
        Invalidate(Invalidation.Layout);
    }

    /// <inheritdoc />
    protected override Size MeasureCore(Size available, ITextLayoutService text) =>
        Source?.Size is { } pixels ? new(pixels.Width / _sourceScale, pixels.Height / _sourceScale) : default;
}
