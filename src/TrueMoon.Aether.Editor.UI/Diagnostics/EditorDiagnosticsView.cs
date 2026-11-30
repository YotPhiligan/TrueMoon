using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using System.ComponentModel;
using System.Linq.Expressions;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Diagnostics;

namespace TrueMoon.Aether.Editor.UI.Diagnostics;

/// <summary>Contract for the editor diagnostics view.</summary>
public interface IEditorDiagnosticsView : IView<IEditorDiagnosticsViewModel>;


/// <summary>Parent-owned diagnostic console over the current borrowed App model.</summary>
public sealed class EditorDiagnosticsView : View<IEditorDiagnosticsViewModel>, IEditorDiagnosticsView, IUiFrameParticipant
{
    public static ViewStyleRole<TextBox> FilterRole { get; } = new("DiagnosticFilter");
    public static ViewStyleRole<HStack> RowRole { get; } = new("DiagnosticRow");
    public static ViewStyleRole<Button> CommandRole { get; } = new("DiagnosticCommand");
    public static ViewStyleRole<Text> LabelRole { get; } = new("DiagnosticLabel");
    public static ViewStyleRole<CheckBox> ExportChoiceRole { get; } = new("DiagnosticExportChoice");


    private bool _synchronizing;
    private EditorDiagnosticMode _appliedMode;
    private UiSession? _scrollSession;

    /// <summary>Gets the Clear View button through its retained part.</summary>
    public Button Clear => this.ClearButton;

    /// <summary>Declares the console for first attachment. The model and style are borrowed.</summary>
    /// <param name="model">The diagnostic presentation used by the console.</param>
    /// <param name="style">Appearance applied when the content is prepared.</param>
    public EditorDiagnosticsView(IEditorDiagnosticsViewModel model, IViewStyle<EditorDiagnosticsView> style)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(style);
        Content(model, ui => ui.VStack(
                Row(ui,
                    ui.Text("ДИАГНОСТИКА"),
                    ui.Button().Named("Mode").OnClick(AdvanceMode),
                    ui.Button().Named("Level").Bind(UiProperties.Enabled, data => data.CanClear).OnClick(AdvanceLevel),
                    ui.Button().Named("Follow").OnClick(() =>
                    {
                        if (DataContext is { } data) data.FollowTail = !data.FollowTail;
                    }),
                    ui.Button().Named("Group").Bind(UiProperties.Enabled, data => data.CanClear).OnClick(() =>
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
                ui.ScrollViewer().Named("Scroll").Fill().Content(
                    ui.TreeView().Named("Events").AccessibleName("Диагностические события").OnSelectionChanged(Selected)),
                ui.RichTextEditor(new() { IsReadOnly = true, WordWrap = true })
                    .Named("Details")
                    .AccessibleName("Детали события · выделение и Ctrl+C")
                    .Bind(RichTextEditor.TextProperty, data => data.Details)
                    .Fill())
                .SetValue(UiProperties.Spacing, 8f).Fill(),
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
                        .Bind(UiProperties.Enabled, data => data.CanExport)
                        .OnClick(() => DataContext?.Export()))).Configure(AddFooterSpace),
            ui.VStack(
                ui.Text().Named("NavigationStatus").WithRole(LabelRole).BindText(data => data.NavigationStatus),
                ui.Text().Named("ExportStatus").WithRole(LabelRole).BindText(data => data.ExportStatus)).Configure(AddFooterSpace))
        .Height(360).Element);
        ViewCreation.Prepare(this, style);
    }

    protected override void OnContentPrepared()
    {
        this.Bind(UiProperties.Visible, this, data => data.IsOpen)
            .ObservePropertyChanged(this, Changed, SynchronizeFromModel);
        AttachmentChanged += DetachScrollSession;
        SynchronizeFromModel();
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

    private void Selected(string? id)
    {
        if (!_synchronizing) DataContext?.Select(id);
    }

    private void Changed(object? sender, PropertyChangedEventArgs change)
    {
        if (string.IsNullOrEmpty(change.PropertyName))
        {
            SynchronizeFromModel();
            return;
        }

        if (DataContext is not { } model) return;
        if ((change.PropertyName is nameof(IEditorDiagnosticsViewModel.Rows) or nameof(IEditorDiagnosticsViewModel.IsOpen)) && model.IsOpen)
            Synchronize(model);
        if (change.PropertyName is nameof(IEditorDiagnosticsViewModel.FollowTail) or nameof(IEditorDiagnosticsViewModel.GroupRepeats) or nameof(IEditorDiagnosticsViewModel.MinimumLevel) or nameof(IEditorDiagnosticsViewModel.Mode) or nameof(IEditorDiagnosticsViewModel.ExportIncludesText))
            RefreshActions(model, change.PropertyName == nameof(IEditorDiagnosticsViewModel.Mode));
        if (change.PropertyName == nameof(IEditorDiagnosticsViewModel.SelectedId)) SelectVisible(model);
    }

    private void SynchronizeFromModel()
    {
        if (DataContext is not { } model)
        {
            this.Scroll.CancelScrollToEnd();
            IsVisible = false;
            this.Events.SetItems([]);
            return;
        }

        RefreshActions(model, _appliedMode != model.Mode);
        Synchronize(model);
    }

    private void RefreshActions(IEditorDiagnosticsViewModel model, bool resetScroll)
    {
        this.Follow.Value = model.FollowTail ? "Автопрокрутка: вкл" : "Автопрокрутка: пауза";
        this.Group.Value = model.GroupRepeats ? "Повторы: группы" : "Повторы: отдельно";
        this.Level.Value = "Уровень: " + (model.MinimumLevel?.ToString() ?? "все");
        this.Export.Value = model.ExportIncludesText ? "Экспорт с текстом" : "Экспорт без текста";
        _appliedMode = model.Mode;
        this.Mode.Value = _appliedMode switch
        {
            EditorDiagnosticMode.Structured => "Structured",
            EditorDiagnosticMode.StandardOutput => "RAW stdout",
            EditorDiagnosticMode.StandardError => "RAW stderr",
            EditorDiagnosticMode.Compiler => "Compiler",
            _ => "Health"
        };

        if (resetScroll) this.Scroll.Offset = 0;
        FollowRows(model);
    }

    private void DetachScrollSession()
    {
        if (_scrollSession is { } session) session.ViewportChanged -= OnViewportChanged;
        _scrollSession = null;
    }

    private void OnViewportChanged(UiViewport _)
    {
        if (DataContext is { IsOpen: true } model) FollowRows(model);
    }

    private void Synchronize(IEditorDiagnosticsViewModel model)
    {
        _synchronizing = true;
        try
        {
            this.Events.SetItems(model.Rows.Select(entry => new TreeItem(entry.Id, null, entry.Label, entry.Warning ? UiSymbol.Warning : UiSymbol.Info)));
            SelectVisible(model);
            FollowRows(model);
        }
        finally { _synchronizing = false; }
    }

    private void FollowRows(IEditorDiagnosticsViewModel model)
    {
        var scroll = this.Scroll;
        if (!model.FollowTail || model.Mode == EditorDiagnosticMode.Health)
            scroll.CancelScrollToEnd();
        else if (model.Mode == EditorDiagnosticMode.Structured)
            scroll.ScrollToEnd();
        else
            scroll.Offset = 0;
    }

    private void SelectVisible(IEditorDiagnosticsViewModel model)
    {
        var previous = _synchronizing;
        _synchronizing = true;
        try
        {
            var events = this.Events;
            var target = model.SelectedId is { } id && events.Items.Any(item => item.Id == id) ? id : null;
            if (events.SelectedId != target) events.Select(target);
        }
        finally { _synchronizing = previous; }
    }

    public bool NeedsFrame => _scrollSession == null && IsVisible;

    public void AdvanceFrame(TimeSpan elapsed, IInputContext context)
    {
        if (context is not UiSession session || ReferenceEquals(_scrollSession, session)) return;
        DetachScrollSession();
        _scrollSession = session;
        session.ViewportChanged += OnViewportChanged;
    }

    public override bool HandleInput(UiInput input, IInputContext context)
    {
        if (input.Kind == InputKind.KeyDown && input.Control && input.Key == UiKey.C && this.Events.IsFocused && DataContext is { } model)
        {
            context.SetClipboardText(model.Details);
            return true;
        }
        return false;
    }

    private static void AddFooterSpace(Element element) => element.Padding = new Thickness(0, 0, 0, 4);
}
