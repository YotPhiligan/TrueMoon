using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI.Diagnostics;

/// <summary>Scoped console appearance; models and commands remain independent of the theme.</summary>
[ViewRole<TextBox>("DiagnosticFilter")]
[ViewRole<HStack>("DiagnosticRow")]
[ViewRole<Button>("DiagnosticCommand")]
[ViewRole<Text>("DiagnosticLabel")]
[ViewRole<CheckBox>("DiagnosticExportChoice")]
[ViewRole<Element>("DiagnosticBottomSpacing")]
[ViewRole<HStack>("DiagnosticColumns")]
public sealed partial class EditorDiagnosticsViewStyle : IViewStyle<EditorDiagnosticsView>
{
    public void Configure(IViewStyleBuilder<EditorDiagnosticsView> styles)
    {
        styles.Root().Padding(8).BorderWidth(1).Background(theme => theme.Surface).FontSize(12);
        styles.Role(DiagnosticRow).Spacing(6);
        styles.Role(DiagnosticFilter).Set(UiProperties.Width, 190f).Height(26).Padding(new Thickness(4, 2, 4, 2)).FontSize(12);
        styles.Role(DiagnosticCommand).Height(26).Padding(new Thickness(6, 2, 6, 2)).FontSize(12);
        styles.Role(DiagnosticExportChoice).Height(26).Padding(new Thickness(32, 2, 6, 2)).FontSize(12);
        styles.Role(DiagnosticLabel).FontSize(12);
        styles.Role(DiagnosticBottomSpacing).Padding(new Thickness(0, 0, 0, 4));
        styles.Role(DiagnosticColumns).Spacing(8);
        styles.Part(view => view.Actions).Height(28);
        styles.Part(view => view.Summary).FontSize(11);
        styles.Part(view => view.Details).FontSize(12).BorderWidth(1);
        styles.Part(view => view.Events).FontSize(12);
        styles.Part(view => view.ExportPath).Height(26).Padding(new Thickness(4, 2, 4, 2)).FontSize(12);
        styles.Part(view => view.ExportStatus).FontSize(11);
        styles.Part(view => view.ExportPrivacy).FontSize(11);
    }
}
