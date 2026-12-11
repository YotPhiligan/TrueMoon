using TrueMoon.Argentis.Painting;

namespace TrueMoon.Argentis.Resources;

internal interface IUiResourceResolver
{
    UiIconResource Resolve(UiIconKey key);
    IImageSource? Resolve(UiImageKey key);
}
