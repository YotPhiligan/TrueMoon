using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Editor appearance expressed as scoped rules, reusable between view instances.</summary>
public sealed class EditorViewStyle : IViewStyle<EditorView>
{
    internal static readonly ViewStyleRole<Text> InspectorHeading = new("InspectorHeading");
    internal static readonly ViewStyleRole<Text> ErrorText = new("ErrorText");
    internal static readonly ViewStyleRole<Text> InspectorError = new("InspectorError");

    public void Configure(IViewStyleBuilder<EditorView> styles)
    {
        styles.Role(EditorViewRoles.RuntimeToolbar).Padding(new Thickness(10, 8, 10, 8)).Spacing(6);
        styles.Role(EditorView.EntityListRole).Spacing(6);
        styles.Role(EditorView.EntityButtonRole).Height(34);
        styles.Role(EditorView.PaneRole).Padding(10);
        styles.Role(EditorView.IslandRole).Padding(8);
        styles.Role(EditorView.IslandSurfaceRole).Set(UiProperties.CornerRadius, 8f).BorderWidth(1)
            .Set(UiProperties.Backdrop, theme => theme.PanelBackdrop)
            .Set(UiProperties.Shadow, theme => theme.PanelShadow)
            .Background(theme => theme.PanelBackdrop == null ? theme.Surface : Color.Transparent);
        styles.Role(EditorView.PaneContentRole).Spacing(10);
        styles.Role(EditorView.PaneItemsRole).Spacing(6);
        styles.Role(EditorView.PaneTitleRole).FontSize(13).FontWeight(600);
        styles.Role(EditorView.PropertyRowsRole).Spacing(2);
        styles.Role(EditorView.PropertyRowRole).Height(36);
        styles.Role(EditorView.PropertyNameRole).FontSize(14).Padding(8);
        styles.Role(EditorView.SceneCaptionRole).FontSize(14).FontWeight(600);
        styles.Role(EditorViewRoles.LegacyInspectorHint).FontSize(12);
        styles.Role(EditorView.ViewportFrameRole).Padding(1).BorderWidth(1);
        styles.Role(InspectorHeading).Margin(new Thickness(0, 0, 0, 6));
        styles.Role(ErrorText).Foreground(theme => theme.Error);
        styles.Role(InspectorError).MaxHeight(60);
        styles.Role(EditorViewRoles.StartCommand).Tone(ControlTone.Accent);
        styles.Role(EditorViewRoles.PlayCommand).Tone(ControlTone.Positive);
        styles.Role(EditorViewRoles.StopCommand).Tone(ControlTone.Danger);
    }
}
