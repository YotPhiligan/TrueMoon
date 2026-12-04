using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Editor appearance expressed as scoped rules, reusable between view instances.</summary>
[ViewRole<Button>("EntityButton")]
[ViewRole<PropertyRow>("PropertyRow")]
[ViewRole<Text>("PropertyName")]
public sealed partial class EditorViewStyle : IViewStyle<EditorView>
{
    internal static readonly ViewStyleRole<Text> InspectorHeading = new("InspectorHeading");
    internal static readonly ViewStyleRole<Text> ErrorText = new("ErrorText");
    internal static readonly ViewStyleRole<Text> InspectorError = new("InspectorError");

    public void Configure(IViewStyleBuilder<EditorView> styles)
    {
        styles.Role(EditorViewRoles.RuntimeToolbar).Padding(new Thickness(10, 8, 10, 8)).Spacing(6);
        styles.Role(EditorViewRoles.LegacyEntityList).Spacing(6);
        styles.Role(EntityButton).Height(34);
        styles.Role(EditorViewRoles.Pane).Padding(10);
        styles.Role(EditorViewRoles.Island).Padding(8);
        styles.Role(EditorViewRoles.IslandSurface).Set(UiProperties.CornerRadius, 8f).BorderWidth(1)
            .Set(UiProperties.Backdrop, theme => theme.PanelBackdrop)
            .Set(UiProperties.Shadow, theme => theme.PanelShadow)
            .Background(theme => theme.PanelBackdrop == null ? theme.Surface : Color.Transparent);
        styles.Role(EditorViewRoles.PaneContent).Spacing(10);
        styles.Role(EditorViewRoles.PaneItems).Spacing(6);
        styles.Role(EditorViewRoles.PaneTitle).FontSize(13).FontWeight(600);
        styles.Role(EditorViewRoles.PropertyRows).Spacing(2);
        styles.Role(PropertyRow).Height(36);
        styles.Role(PropertyName).FontSize(14).Padding(8);
        styles.Role(EditorViewRoles.LegacySceneCaption).FontSize(14).FontWeight(600);
        styles.Role(EditorViewRoles.LegacyInspectorHint).FontSize(12);
        styles.Role(EditorViewRoles.ViewportFrame).Padding(1).BorderWidth(1);
        styles.Role(InspectorHeading).Margin(new Thickness(0, 0, 0, 6));
        styles.Role(ErrorText).Foreground(theme => theme.Error);
        styles.Role(InspectorError).MaxHeight(60);
        styles.Role(EditorViewRoles.StartCommand).Tone(ControlTone.Accent);
        styles.Role(EditorViewRoles.PlayCommand).Tone(ControlTone.Positive);
        styles.Role(EditorViewRoles.StopCommand).Tone(ControlTone.Danger);
    }
}
