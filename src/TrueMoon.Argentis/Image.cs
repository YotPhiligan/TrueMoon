using TrueMoon.Argentis.Painting;

using TrueMoon.Argentis.Resources;

namespace TrueMoon.Argentis;

/// <summary>Displays a borrowed or session-managed decoded image.</summary>
public sealed class Image : Element
{
    private IImageSource? _source;
    internal bool UsesResource { get; }

    /// <summary>Creates an image whose source is supplied and owned by the caller.</summary>
    public Image() { }

    /// <summary>Creates an image that resolves its primary and optional fallback resources when attached.</summary>
    public Image(UiImageKey key, UiImageKey? fallback = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Name, nameof(key));
        if (fallback is { } alternate) ArgumentException.ThrowIfNullOrWhiteSpace(alternate.Name, nameof(fallback));
        UsesResource = true;
        AttachmentChanged += () =>
        {
            var resources = AttachedResources;
            SetSource(resources?.Resolve(key) ?? (fallback is { } alternateKey ? resources?.Resolve(alternateKey) : null));
        };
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

    private void SetSource(IImageSource? value)
    {
        VerifyAccess();
        _source = value;
        Invalidate(Invalidation.Layout);
    }

    /// <inheritdoc />
    protected override Size MeasureCore(Size available, ITextLayoutService text) => Source?.Size ?? default;
}
