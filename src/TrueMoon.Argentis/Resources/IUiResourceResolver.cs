using TrueMoon.Argentis.Painting;

namespace TrueMoon.Argentis.Resources;

internal interface IUiResourceResolver
{
    UiIconResource Resolve(UiIconKey key);
    UiResolvedImage? Resolve(UiImageKey key, string? themeId);
    event Action? ImageScaleChanged;
}

internal readonly record struct UiResolvedImage(IImageSource Source, float Scale);
