using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using System.Linq.Expressions;
using TrueMoon.Argentis;
using TrueMoon.Diagnostics;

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
                    ui.Button().Named("Mode").BindText(static data => data.Mode, ModeLabel).OnClick(AdvanceMode),
                    ui.Button().Named("Level")
                        .BindText(static data => data.MinimumLevel, static level => "Уровень: " + (level?.ToString() ?? "все"))
                        .Bind(UiProperties.Enabled, data => data.CanClear).OnClick(AdvanceLevel),
                    ui.Button().Named("Follow")
                        .BindText(static data => data.FollowTail, static follow => follow ? "Автопрокрутка: вкл" : "Автопрокрутка: пауза")
                        .OnClick(() =>
                    {
                        if (DataContext is { } data) data.FollowTail = !data.FollowTail;
                    }),
                    ui.Button().Named("Group")
                        .BindText(static data => data.GroupRepeats, static group => group ? "Повторы: группы" : "Повторы: отдельно")
                        .Bind(UiProperties.Enabled, data => data.CanClear).OnClick(() =>
                    {
                        if (DataContext is { } data) data.GroupRepeats = !data.GroupRepeats;
                    }),
                    ui.Button("Очистить вид").Named("ClearButton").Bind(UiProperties.Enabled, data => data.CanClear)
                        .OnClick(() => DataContext?.Clear()),
                    ui.Button("Обновить детали").Named("RefreshDetails").Bind(UiProperties.Enabled, data => data.CanRefreshDetails)
                        .OnClick(() => DataContext?.RefreshDetails()),
                    ui.Button("Закрыть").Named("Close").OnClick(() =>
                    {
                        if (DataContext is { } data) data.IsOpen = false;
                    })).Named("Actions").Configure(AddFooterSpace),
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
                    ui.TreeView().Named("Events").AccessibleName("Диагностические события")
                        .BindItems(static data => data.Rows,
                            static rows => rows.Select(entry => new TreeItem(entry.Id, null, entry.Label,
                                entry.Warning ? UiSymbol.Warning : UiSymbol.Info)),
                            revealRetainedSelection: false,
                            selectedId: static data => data.SelectedId, select: static (data, id) => data.Select(id),
                            refreshItemsWhen: static data => data.IsOpen)
                        .OnInput(CopyEventDetails)),
                ui.RichTextEditor(new() { IsReadOnly = true, WordWrap = true })
                    .Named("Details")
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
                    ui.Button("Отменить экспорт").Named("CancelExport")
                        .Bind(UiProperties.Enabled, data => data.CanCancelExport)
                        .OnClick(() => DataContext?.CancelExport()),
                    ui.Text().Named("ExportPrivacy").BindText(data => data.ExportPrivacyNotice)),
                Row(ui,
                    ui.Button("Открыть исходник").Named("OpenSource")
                        .Bind(UiProperties.Enabled, data => data.CanOpenSource)
                        .OnClick(() => DataContext?.OpenSource()),
                    ui.TextBox().Named("ExportPath").AccessibleName("Путь нового отчёта JSON").Fill().MinWidth(0)
                        .BindValueTwoWay(data => data.ExportPath)
                        .Bind(UiProperties.Enabled, data => data.CanChangeExportOptions),
                    ui.Button("Экспорт без текста").Named("Export")
                        .BindText(static data => data.ExportIncludesText, static include => include ? "Экспорт с текстом" : "Экспорт без текста")
                        .Bind(UiProperties.Enabled, data => data.CanExport)
                        .OnClick(() => DataContext?.Export()))).Configure(AddFooterSpace),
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

    private void AdvanceMode()
    {
        if (DataContext is { } model)
            model.Mode = model.Mode == EditorDiagnosticMode.Compiler ? EditorDiagnosticMode.Structured : model.Mode + 1;
    }

    private void AdvanceLevel()
    {
        if (DataContext is { } model)
            model.MinimumLevel = model.MinimumLevel switch
            {
                null => DiagnosticLevel.Trace,
                DiagnosticLevel.Critical => null,
                var level => level + 1
            };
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

    private bool CopyEventDetails(UiInput input, IInputContext context, IEditorDiagnosticsViewModel? model)
    {
        if (model == null || !ReferenceEquals(context.FocusedElement, this.Events) ||
            input is not { Kind: InputKind.KeyDown, Control: true, Key: UiKey.C }) return false;
        context.SetClipboardText(model.Details);
        return true;
    }

    private static void AddFooterSpace(Element element) => element.Padding = new Thickness(0, 0, 0, 4);
}
