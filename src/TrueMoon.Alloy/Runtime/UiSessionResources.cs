using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Resources;

namespace TrueMoon.Alloy.Runtime;

internal sealed class UiSessionResources(UiResourceCatalog catalog, IUiResourceDecoder? decoder, float scale) : IUiResourceResolver, IDisposable
{
    private readonly Dictionary<UiIconKey, UiIconResource> _icons = [];
    private readonly Dictionary<UiImageVariant, IImageSource?> _images = [];
    private readonly HashSet<UiImageKey> _reportedImages = [];
    private readonly List<UiResourceIssue> _issues = [];
    private float _scale = scale;

    public event Action? ImageScaleChanged;

    internal IReadOnlyList<UiResourceIssue> CaptureIssues() => _issues.ToArray();

    internal void SetScale(float scale)
    {
        if (_scale == scale) return;
        _scale = scale;
        if (ImageScaleChanged is { } changed) UiCleanup.Complete(null, Array.ConvertAll(changed.GetInvocationList(), handler => (Action)handler));
    }

    public UiIconResource Resolve(UiIconKey key)
    {
        if (_icons.TryGetValue(key, out var cached)) return cached;

        UiResourceFailure? failure = null;
        if (!catalog.TryGetIcon(key, out var icon)) failure = UiResourceFailure.Missing;
        else if (icon.Vector is { } vector)
        {
            if (decoder == null) failure = UiResourceFailure.Unsupported;
            else if (!decoder.PrepareIcon(vector)) failure = UiResourceFailure.InvalidData;
        }

        if (failure is { } reason)
        {
            _issues.Add(new(UiResourceKind.Icon, key.Name, reason));
            icon = default;
        }
        _icons.Add(key, icon);
        return icon;
    }

    public UiResolvedImage? Resolve(UiImageKey key, string? themeId)
    {
        var variants = catalog.GetImageVariants(key);
        if (themeId != null && FindImage(key, variants, themeId) is { } themed) return themed;
        if (FindImage(key, variants, null) is { } neutral) return neutral;
        ReportImageIssue(key, UiResourceFailure.Missing);
        return null;
    }

    private UiResolvedImage? FindImage(UiImageKey key, ReadOnlySpan<UiImageVariant> variants, string? themeId)
    {
        var firstAdequate = 0;
        while (firstAdequate < variants.Length && variants[firstAdequate].Scale < _scale) firstAdequate++;
        for (var index = firstAdequate; index < variants.Length; index++)
        {
            var variant = variants[index];
            if (variant.ThemeId == themeId && Decode(key, variant) is { } source) return new(source, variant.Scale);
        }
        for (var index = firstAdequate - 1; index >= 0; index--)
        {
            var variant = variants[index];
            if (variant.ThemeId == themeId && Decode(key, variant) is { } source) return new(source, variant.Scale);
        }
        return null;
    }

    private IImageSource? Decode(UiImageKey key, UiImageVariant variant)
    {
        if (_images.TryGetValue(variant, out var cached)) return cached;

        var source = decoder?.DecodeImage(variant.Encoded);
        if (source == null) ReportImageIssue(key, decoder == null ? UiResourceFailure.Unsupported : UiResourceFailure.InvalidData);
        _images.Add(variant, source);
        return source;
    }

    private void ReportImageIssue(UiImageKey key, UiResourceFailure failure)
    {
        if (_reportedImages.Add(key)) _issues.Add(new(UiResourceKind.Image, key.Name, failure));
    }

    public void Dispose()
    {
        ImageScaleChanged = null;
        var cleanup = _images.Values.OfType<IImageSource>().Select(source => (Action)source.Dispose).ToArray();
        _images.Clear();
        _icons.Clear();
        UiCleanup.Complete(null, cleanup);
    }
}
