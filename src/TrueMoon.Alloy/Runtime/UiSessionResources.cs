using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Resources;

namespace TrueMoon.Alloy.Runtime;

internal sealed class UiSessionResources(UiResourceCatalog catalog, IUiResourceDecoder? decoder) : IUiResourceResolver, IDisposable
{
    private readonly Dictionary<UiIconKey, UiIconResource> _icons = [];
    private readonly Dictionary<UiImageKey, IImageSource?> _images = [];
    private readonly List<UiResourceIssue> _issues = [];

    internal IReadOnlyList<UiResourceIssue> CaptureIssues() => _issues.ToArray();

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

    public IImageSource? Resolve(UiImageKey key)
    {
        if (_images.TryGetValue(key, out var cached)) return cached;

        IImageSource? source = null;
        UiResourceFailure? failure = null;
        if (!catalog.TryGetImage(key, out var encoded)) failure = UiResourceFailure.Missing;
        else if (decoder == null) failure = UiResourceFailure.Unsupported;
        else if ((source = decoder.DecodeImage(encoded)) == null) failure = UiResourceFailure.InvalidData;

        if (failure is { } reason) _issues.Add(new(UiResourceKind.Image, key.Name, reason));
        _images.Add(key, source);
        return source;
    }

    public void Dispose()
    {
        var cleanup = _images.Values.OfType<IImageSource>().Select(source => (Action)source.Dispose).ToArray();
        _images.Clear();
        _icons.Clear();
        UiCleanup.Complete(null, cleanup);
    }
}
