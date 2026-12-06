using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using System.Linq.Expressions;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI.Diagnostics;

/// <summary>Contract for the editor diagnostics view.</summary>
public interface IEditorDiagnosticsView : IView<IEditorDiagnosticsViewModel>;


/// <summary>Parent-owned diagnostic console over the current borrowed App model.</summary>
public sealed class EditorDiagnosticsView : View<IEditorDiagnosticsViewModel>, IEditorDiagnosticsView
{
    public static ViewStyleRole<TextBox> FilterRole { get; } = new("DiagnosticFilter");
    public static ViewStyleRole<HStack> RowRole { get; } = new("DiagnosticRow");
    public static ViewStyleRole<Button> CommandRole { get; } = new("DiagnosticCommand");
    public static ViewStyleRole<Text> LabelRole { get; } = new("DiagnosticLabel");
    public static ViewStyleRole<CheckBox> ExportChoiceRole { get; } = new("DiagnosticExportChoice");


    /// <summary>Gets the Clear View button through its retained part.</summary>
    public Button Clear => this.ClearButton;

    /// <summary>Declares the console for first attachment. The model and style are borrowed.</summary>
    /// <param name="model">The diagnostic presentation used by the console.</param>
    /// <param name="style">Appearance applied when the content is prepared.</param>
    public EditorDiagnosticsView(IEditorDiagnosticsViewModel model, IViewStyle<EditorDiagnosticsView> style)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(style);
        SemanticId = "editor.diagnostics";
        Content(model, ui => ui.VStack(
                Row(ui,
                    ui.Text("ДИАГНОСТИКА"),
                    ui.Button().Named("Mode").SemanticId("editor.diagnostics.mode")
                        .BindText(static data => data.Mode, ModeLabel).WithCommand(static data => data.AdvanceModeCommand),
                    ui.Button().Named("Level").SemanticId("editor.diagnostics.level")
                        .BindText(static data => data.MinimumLevel, static level => "Уровень: " + (level?.ToString() ?? "все"))
                        .WithCommand(static data => data.AdvanceLevelCommand),
                    ui.Button().Named("Follow").SemanticId("editor.diagnostics.follow")
                        .BindText(static data => data.FollowTail, static follow => follow ? "Автопрокрутка: вкл" : "Автопрокрутка: пауза")
                        .WithCommand(static data => data.ToggleFollowCommand),
                    ui.Button().Named("Group").SemanticId("editor.diagnostics.group")
                        .BindText(static data => data.GroupRepeats, static group => group ? "Повторы: группы" : "Повторы: отдельно")
                        .WithCommand(static data => data.ToggleGroupingCommand),
                    ui.Button("Очистить вид").Named("ClearButton").SemanticId("editor.diagnostics.clear")
                        .WithCommand(static data => data.ClearCommand),
                    ui.Button("Обновить детали").Named("RefreshDetails").SemanticId("editor.diagnostics.refresh-details")
                        .WithCommand(static data => data.RefreshDetailsCommand),
                    ui.Button("Закрыть").Named("Close").SemanticId("editor.diagnostics.close")
                        .WithCommand(static data => data.CloseCommand)).Named("Actions").Configure(AddFooterSpace),
                Row(ui,
                    ui.Text("Поиск"), Filter(ui, "Поиск по событию", data => data.Search).Named("Search"),
                    ui.Text("Source"), Filter(ui, "Source", data => data.Source).Named("Source"),
                    ui.Text("Event"), Filter(ui, "EventName", data => data.EventName, data => data.CanClear).Named("EventName")).Configure(AddFooterSpace),
                Row(ui,
                    ui.Text("Session"), Filter(ui, "SessionId (точно)", data => data.Session).Named("Session"),
                    ui.Text("Generation"), Filter(ui, "Generation (точно)", data => data.Generation).Named("Generation"),
                    ui.Text("Role"), Filter(ui, "RuntimeRole (точно)", data => data.RuntimeRole).Named("RuntimeRole")).Configure(AddFooterSpace),
                ui.Text().Named("Summary").BindText(data => data.Summary).Configure(AddFooterSpace),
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
                .Spacing(8f).Fill(),
            ui.VStack(
                Row(ui,
                    ui.CheckBox("Включить текст").Named("IncludeText")
                        .BindTwoWay(CheckBox.IsCheckedProperty, data => data.ExportIncludesText)
                        .Bind(UiProperties.Enabled, data => data.CanChangeExportOptions),
                    ui.CheckBox("История запусков").Named("IncludeHistory")
                        .BindTwoWay(CheckBox.IsCheckedProperty, data => data.ExportIncludesHistory)
                        .Bind(UiProperties.Enabled, data => data.CanChangeExportOptions),
                    ui.Button("Отменить экспорт").Named("CancelExport").SemanticId("editor.diagnostics.cancel-export")
                        .WithCommand(static data => data.CancelExportCommand),
                    ui.Text().Named("ExportPrivacy").BindText(data => data.ExportPrivacyNotice)),
                Row(ui,
                    ui.Button("Открыть исходник").Named("OpenSource").SemanticId("editor.diagnostics.open-source")
                        .WithCommand(static data => data.OpenSourceCommand),
                    ui.TextBox().Named("ExportPath").AccessibleName("Путь нового отчёта JSON").Fill().MinWidth(0)
                        .BindValueTwoWay(data => data.ExportPath)
                        .Bind(UiProperties.Enabled, data => data.CanChangeExportOptions),
                    ui.Button("Экспорт без текста").Named("Export").SemanticId("editor.diagnostics.export")
                        .BindText(static data => data.ExportIncludesText, static include => include ? "Экспорт с текстом" : "Экспорт без текста")
                        .WithCommand(static data => data.ExportCommand))).Configure(AddFooterSpace),
            ui.VStack(
                ui.Text().Named("NavigationStatus").WithRole(LabelRole).BindText(data => data.NavigationStatus),
                ui.Text().Named("ExportStatus").WithRole(LabelRole).BindText(data => data.ExportStatus)).Configure(AddFooterSpace))
        .Height(360).Element);
        this.BindComputed(UiProperties.Visible, this, static data => data?.IsOpen == true, nameof(IEditorDiagnosticsViewModel.IsOpen));
        ViewCreation.Prepare(this, style);
    }

    private static UiControl<TextBox, IEditorDiagnosticsViewModel> Filter(IUiBuildContext<IEditorDiagnosticsViewModel> ui,
        string name, Expression<Func<IEditorDiagnosticsViewModel, string>> value,
        Expression<Func<IEditorDiagnosticsViewModel, bool>>? available = null) =>
        ui.TextBox().WithRole(FilterRole).AccessibleName(name)
            .BindValueTwoWay(value)
            .Bind(UiProperties.Enabled, available ?? (data => data.CanFilter));

    private static UiControl<HStack, IEditorDiagnosticsViewModel> Row(IUiBuildContext<IEditorDiagnosticsViewModel> ui, params Element[] elements)
    {
        foreach (var element in elements)
        {
            if (element is CheckBox choice) choice.WithRole(ExportChoiceRole);
            else if (element is Button button) button.WithRole(CommandRole);
            else if (element is Text text) text.WithRole(LabelRole);
        }
        return ui.HStack(elements).WithRole(RowRole);
    }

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

    private static void AddFooterSpace(Element element) => element.Padding = new Thickness(0, 0, 0, 4);
}
