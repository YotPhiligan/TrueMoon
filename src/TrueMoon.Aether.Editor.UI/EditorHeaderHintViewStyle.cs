using TrueMoon.Argentis;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;

namespace TrueMoon.Aether.Editor.UI;

internal sealed class EditorHeaderHintViewStyle : IViewStyle<EditorHeaderHintView>
{
    internal static EditorHeaderHintViewStyle Default { get; } = new();

    public void Configure(IViewStyleBuilder<EditorHeaderHintView> styles) =>
        styles.Root().Padding(7).BorderWidth(1).Set(UiProperties.CornerRadius, 4f)
            .Backdrop(theme => theme.MenuBackdrop)
            .Background(theme => theme.MenuBackdrop == null ? theme.Surface : Color.Transparent)
            .Set(UiProperties.Shadow, theme => theme.MenuShadow);
}
