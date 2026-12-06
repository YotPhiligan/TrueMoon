using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using System.Linq.Expressions;
using TrueMoon.Argentis;
using static TrueMoon.Aether.Editor.UI.Diagnostics.EditorDiagnosticsViewStyle;

namespace TrueMoon.Aether.Editor.UI.Diagnostics;

/// <summary>Contract for the editor diagnostics view.</summary>
public interface IEditorDiagnosticsView : IView<IEditorDiagnosticsViewModel>;


/// <summary>Parent-owned diagnostic console over the current borrowed App model.</summary>
public sealed class EditorDiagnosticsView : View<IEditorDiagnosticsViewModel>, IEditorDiagnosticsView
{
    /// <summary>Declares the console for first attachment. The model and style are borrowed.</summary>
    /// <param name="model">The diagnostic presentation used by the console.</param>
    /// <param name="style">Appearance applied when the content is prepared.</param>
    public EditorDiagnosticsView(IEditorDiagnosticsViewModel model, IViewStyle<EditorDiagnosticsView> style)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(style);
        SemanticId = "editor.diagnostics";
        Content(model, ui => ui.VStack(
                ui.HStack(
                    ui.Text("ДИАГНОСТИКА").WithRole(DiagnosticLabel),
                    ui.Button().Named("Mode").WithRole(DiagnosticCommand).SemanticId("editor.diagnostics.mode")
                        .BindText(static data => data.Mode, ModeLabel).WithCommand(static data => data.AdvanceModeCommand),
                    ui.Button().Named("Level").WithRole(DiagnosticCommand).SemanticId("editor.diagnostics.level")
                        .BindText(static data => data.MinimumLevel, static level => "Уровень: " + (level?.ToString() ?? "все"))
                        .WithCommand(static data => data.AdvanceLevelCommand),
                    ui.Button().Named("Follow").WithRole(DiagnosticCommand).SemanticId("editor.diagnostics.follow")
                        .BindText(static data => data.FollowTail, static follow => follow ? "Автопрокрутка: вкл" : "Автопрокрутка: пауза")
                        .WithCommand(static data => data.ToggleFollowCommand),
                    ui.Button().Named("Group").WithRole(DiagnosticCommand).SemanticId("editor.diagnostics.group")
                        .BindText(static data => data.GroupRepeats, static group => group ? "Повторы: группы" : "Повторы: отдельно")
                        .WithCommand(static data => data.ToggleGroupingCommand),
                    ui.Button("Очистить вид").WithRole(DiagnosticCommand).SemanticId("editor.diagnostics.clear")
                        .WithCommand(static data => data.ClearCommand),
                    ui.Button("Обновить детали").Named("RefreshDetails").WithRole(DiagnosticCommand).SemanticId("editor.diagnostics.refresh-details")
                        .WithCommand(static data => data.RefreshDetailsCommand),
                    ui.Button("Закрыть").Named("Close").WithRole(DiagnosticCommand).SemanticId("editor.diagnostics.close")
                        .WithCommand(static data => data.CloseCommand))
                    .Named("Actions").WithRole(DiagnosticRow).WithRole(DiagnosticBottomSpacing),
                ui.HStack(
                    ui.Text("Поиск").WithRole(DiagnosticLabel), Filter(ui, "Поиск по событию", data => data.Search).Named("Search"),
                    ui.Text("Source").WithRole(DiagnosticLabel), Filter(ui, "Source", data => data.Source).Named("Source"),
                    ui.Text("Event").WithRole(DiagnosticLabel), Filter(ui, "EventName", data => data.EventName, data => data.CanClear).Named("EventName"))
                    .WithRole(DiagnosticRow).WithRole(DiagnosticBottomSpacing),
                ui.HStack(
                    ui.Text("Session").WithRole(DiagnosticLabel), Filter(ui, "SessionId (точно)", data => data.Session).Named("Session"),
                    ui.Text("Generation").WithRole(DiagnosticLabel), Filter(ui, "Generation (точно)", data => data.Generation).Named("Generation"),
                    ui.Text("Role").WithRole(DiagnosticLabel), Filter(ui, "RuntimeRole (точно)", data => data.RuntimeRole).Named("RuntimeRole"))
                    .WithRole(DiagnosticRow).WithRole(DiagnosticBottomSpacing),
                ui.Text().Named("Summary").BindText(data => data.Summary).WithRole(DiagnosticBottomSpacing),
            ui.HStack(
                ui.ScrollViewer().Named("Scroll").Fill()
                    .WithScrollResetOnChange(static data => data.Mode)
                    .BindComputed(ScrollViewer.FollowProperty, FollowMode,
                        nameof(IEditorDiagnosticsViewModel.Mode), nameof(IEditorDiagnosticsViewModel.FollowTail))
                    .Content(
                    ui.TreeView().Named("Events").SemanticId("editor.diagnostics.events").AccessibleName("Диагностические события")
                        .BindItems(static data => data.Rows,
                            static rows => rows.Select(entry => new TreeItem(entry.Id, null, entry.Label,
                                entry.Warning ? UiSymbol.Warning : UiSymbol.Info)),
                            revealRetainedSelection: false,
                            selectedId: static data => data.SelectedId, select: static (data, id) => data.Select(id),
                            refreshItemsWhen: static data => data.IsOpen)
                        .WithClipboardCopy(static data => data.Details)),
                ui.RichTextEditor(new() { IsReadOnly = true, WordWrap = true })
                    .Named("Details")
                    .SemanticId("editor.diagnostics.details")
                    .AccessibleName("Детали события · выделение и Ctrl+C")
                    .Bind(RichTextEditor.TextProperty, data => data.Details)
                    .Fill())
                .WithRole(DiagnosticColumns).Fill(),
            ui.VStack(
                ui.HStack(
                    ui.CheckBox("Включить текст").Named("IncludeText").WithRole(DiagnosticExportChoice)
                        .BindTwoWay(CheckBox.IsCheckedProperty, data => data.ExportIncludesText)
                        .Bind(UiProperties.Enabled, data => data.CanChangeExportOptions),
                    ui.CheckBox("История запусков").Named("IncludeHistory").WithRole(DiagnosticExportChoice)
                        .BindTwoWay(CheckBox.IsCheckedProperty, data => data.ExportIncludesHistory)
                        .Bind(UiProperties.Enabled, data => data.CanChangeExportOptions),
                    ui.Button("Отменить экспорт").Named("CancelExport").WithRole(DiagnosticCommand).SemanticId("editor.diagnostics.cancel-export")
                        .WithCommand(static data => data.CancelExportCommand),
                    ui.Text().Named("ExportPrivacy").WithRole(DiagnosticLabel).BindText(data => data.ExportPrivacyNotice))
                    .WithRole(DiagnosticRow),
                ui.HStack(
                    ui.Button("Открыть исходник").Named("OpenSource").WithRole(DiagnosticCommand).SemanticId("editor.diagnostics.open-source")
                        .WithCommand(static data => data.OpenSourceCommand),
                    ui.TextBox().Named("ExportPath").AccessibleName("Путь нового отчёта JSON").Fill().MinWidth(0)
                        .BindValueTwoWay(data => data.ExportPath)
                        .Bind(UiProperties.Enabled, data => data.CanChangeExportOptions),
                    ui.Button("Экспорт без текста").Named("Export").WithRole(DiagnosticCommand).SemanticId("editor.diagnostics.export")
                        .BindText(static data => data.ExportIncludesText, static include => include ? "Экспорт с текстом" : "Экспорт без текста")
                        .WithCommand(static data => data.ExportCommand))
                    .WithRole(DiagnosticRow))
                .WithRole(DiagnosticBottomSpacing),
            ui.VStack(
                ui.Text().Named("NavigationStatus").WithRole(DiagnosticLabel).BindText(data => data.NavigationStatus),
                ui.Text().Named("ExportStatus").WithRole(DiagnosticLabel).BindText(data => data.ExportStatus))
                .WithRole(DiagnosticBottomSpacing))
        .Height(360).Element);
        this.BindComputed(UiProperties.Visible, this, static data => data?.IsOpen == true, nameof(IEditorDiagnosticsViewModel.IsOpen));
        ViewCreation.Prepare(this, style);
    }

    private static UiControl<TextBox, IEditorDiagnosticsViewModel> Filter(IUiBuildContext<IEditorDiagnosticsViewModel> ui,
        string name, Expression<Func<IEditorDiagnosticsViewModel, string>> value,
        Expression<Func<IEditorDiagnosticsViewModel, bool>>? available = null) =>
        ui.TextBox().WithRole(DiagnosticFilter).AccessibleName(name)
            .BindValueTwoWay(value)
            .Bind(UiProperties.Enabled, available ?? (data => data.CanFilter));

    private static string ModeLabel(EditorDiagnosticMode mode) => mode switch
    {
        EditorDiagnosticMode.Structured => "Structured",
        EditorDiagnosticMode.StandardOutput => "RAW stdout",
        EditorDiagnosticMode.StandardError => "RAW stderr",
        EditorDiagnosticMode.Compiler => "Compiler",
        _ => "Health"
    };

    private static ScrollFollow FollowMode(IEditorDiagnosticsViewModel? model) => model switch
    {
        { FollowTail: true, Mode: EditorDiagnosticMode.Structured } => ScrollFollow.End,
        { FollowTail: true, Mode: not EditorDiagnosticMode.Health } => ScrollFollow.Start,
        _ => ScrollFollow.None
    };
}
