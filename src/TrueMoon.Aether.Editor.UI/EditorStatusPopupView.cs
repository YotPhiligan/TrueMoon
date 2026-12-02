using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using System.ComponentModel;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Contract for the editor status popup view.</summary>
public interface IEditorStatusPopupView : IView<IEditorStatusBarViewModel>
{
    /// <summary>Focuses an initial control when a caller opens this popup manually.</summary>
    void FocusFirst(IInputContext context);
}


/// <summary>Chooses the popup heading; both popups expose full details when compact segments overflow.</summary>
public sealed record EditorStatusPopupArguments(bool Preview);

/// <summary>Overlay-owned live details and preview actions over borrowed status presentation.</summary>
public sealed class EditorStatusPopupView : View<IEditorStatusBarViewModel>, IEditorStatusPopupView
{
    private readonly List<EditorModelReimportAction> _reimports = [];
    private readonly List<EditorProjectModelRow> _catalog = [];
    private IEditorStatusBarViewModel? _rowsContext;

    /// <summary>Creates a transient view. OverlayHost owns it; the model/style stay App-owned.</summary>
    public EditorStatusPopupView(IEditorStatusBarViewModel model, IViewStyle<EditorStatusPopupView> style, EditorStatusPopupArguments arguments)
    {
        ArgumentNullException.ThrowIfNull(model); ArgumentNullException.ThrowIfNull(style); ArgumentNullException.ThrowIfNull(arguments);
        MaxHeight = 420;
        Content(model, ui => ui.ScrollViewer(ui.VStack(
            ui.Text(arguments.Preview ? "Edit Preview" : "Сведения о редакторе").Named("Title"),
            ui.Button("Модели проекта").Named("ReadModelCatalog")
                .Bind(UiProperties.Visible, x => x.HasModelCatalog)
                .Bind(UiProperties.Enabled, x => x.CanReadModelCatalog).OnClick(() => DataContext?.ReadModelCatalog()),
            Row(ui, x => x.ModelCatalogMessage).Named("ModelCatalogMessage"),
            ui.ScrollViewer(ui.VStack().Named("ModelCatalogRows")
                .BindItems(_catalog, row => new CatalogRow(this, row), row => (row.OpeningId, row.SourceId),
                    static (element, row) => ((CatalogRow)element).Update(row))).Named("ModelCatalogList")
                .Configure(list => list.MaxHeight = 150),
            Row(ui, x => x.Summary), Row(ui, x => x.RuntimeDetails), Row(ui, x => x.OperationDetails),
            Row(ui, x => x.SourceSummary), Row(ui, x => x.SourceDetails),
            Row(ui, x => x.ModelImportDetails).Named("ModelImportDetails").Bind(UiProperties.Visible, x => x.HasModelImports),
            ui.VStack().Named("ReimportActions")
                .BindItems(_reimports, action => new ReimportButton(this, action),
                    action => (action.OpeningId, action.SourceId, action.Name),
                    static (element, action) => ((ReimportButton)element).Update(action)),
            Row(ui, x => x.EntityText), Row(ui, x => x.PreviewSummary), Row(ui, x => x.PreviewDetails),
            ui.HStack(
                ui.Button("Запустить / обновить Preview").Named("StartPreview")
                    .Bind(UiProperties.Enabled, x => x.CanPreview).OnClick(() => DataContext?.ShowPreview()),
                ui.Button("Остановить Preview").Named("StopPreview")
                    .Bind(UiProperties.Enabled, x => x.CanStopPreview).OnClick(() => { if (DataContext is { } data) _ = Observe(data.StopPreviewAsync()); }))
                .WithRole(EditorStatusPopupViewRoles.PreviewActions),
            ui.RichTextEditor(new RichTextEditorOptions { IsReadOnly = true, WordWrap = true }).Named("Error")
                .Bind(RichTextEditor.TextProperty, x => x.ErrorDetails).Bind(UiProperties.Visible, x => x.HasError))
            .WithRole(EditorStatusPopupViewRoles.Body)));
        this.WithPopupFocus(() => this.StartPreview, () => this.StopPreview);
        this.WithViewStyle(style);

        UiControl<Text, IEditorStatusBarViewModel> Row(IUiBuildContext<IEditorStatusBarViewModel> ui,
            System.Linq.Expressions.Expression<Func<IEditorStatusBarViewModel, string>> value) =>
            ui.Text().WithRole(EditorStatusPopupViewStyle.Row).Bind(Text.ValueProperty, value);
    }

    /// <inheritdoc />
    protected override void OnContentPrepared()
    {
        this.ObservePropertyChanged(this, static (_, _) => { }, () => IsEnabled = DataContext != null);
        this.ObservePropertyChanged(this, ModelChanged, SynchronizeRows, UiSynchronization.AfterTreeChange);
    }

    private void SynchronizeRows()
    {
        SynchronizeReimport();
        SynchronizeCatalog();
        _rowsContext = DataContext;
    }

    private void ModelChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (string.IsNullOrEmpty(args.PropertyName)) { SynchronizeRows(); return; }
        if (args.PropertyName == nameof(IEditorStatusBarViewModel.ModelReimports)) SynchronizeReimport();
        if (args.PropertyName is nameof(IEditorStatusBarViewModel.ProjectModels) or nameof(IEditorStatusBarViewModel.ModelCatalogMessage))
            SynchronizeCatalog();
    }

    private void SynchronizeCatalog()
    {
        _catalog.Clear();
        if (DataContext is { } model) _catalog.AddRange(model.ProjectModels);
        this.ModelCatalogRows.RefreshItems();
        this.ModelCatalogList.IsVisible = _catalog.Count > 0;
        this.ModelCatalogMessage.IsVisible = !string.IsNullOrEmpty(DataContext?.ModelCatalogMessage);
    }

    private void SynchronizeReimport()
    {
        _reimports.Clear();
        if (DataContext is { } model) _reimports.AddRange(model.ModelReimports);
        this.ReimportActions.RefreshItems().IsVisible = _reimports.Count > 0;
    }

    /// <summary>Focuses a safe initial target without executing an action.</summary>
    public void FocusFirst(IInputContext context)
    {
        // Details remain keyboard reachable even when both preview commands are unavailable.
        if (!context.TryFocus(this.StartPreview)) context.TryFocus(this.StopPreview);
    }
    /// <inheritdoc />
    protected override BackdropMaterial? ThemeBackdrop => Theme.MenuBackdrop;
    /// <inheritdoc />
    protected override Color ThemeBackground => Backdrop == null ? Theme.Surface : Color.Transparent;
    private static async Task Observe(Task pending) { try { await pending.ConfigureAwait(false); } catch { /* The coordinator retains the diagnostic. */ } }

    private IEditorStatusBarViewModel? RowsContext => ReferenceEquals(_rowsContext, DataContext) ? DataContext : null;

    private sealed class CatalogRow : HStack
    {
        private readonly CheckBox _check = new CheckBox().WithRole(EditorStatusPopupViewStyle.CatalogChoice);
        private readonly Button _place = new Button("Добавить в сцену").WithRole(EditorStatusPopupViewStyle.CatalogPlace);
        private EditorProjectModelRow _row;

        internal CatalogRow(EditorStatusPopupView view, EditorProjectModelRow row)
        {
            _row = row;
            _check.OnClick(() =>
            {
                _check.IsChecked = _row.Selected;
                view.RowsContext?.SelectModel(_row);
            });
            _place.OnClick(() => view.RowsContext?.PlaceModel(_row));
            this.WithRole(EditorStatusPopupViewStyle.CatalogRow).WithChildren(_place, _check);
            Update(row);
        }

        internal void Update(EditorProjectModelRow row)
        {
            _row = row;
            _check.Value = row.SourcePath.Length == 0 ? row.Name : row.Name + " · " + row.SourcePath;
            _check.AccessibleName = _check.Value;
            _check.IsChecked = row.Selected;
            _check.IsEnabled = row.CanChange;
            _place.AccessibleName = $"Добавить «{row.Name}» в сцену";
            _place.IsEnabled = row.CanChange && row.SelectedGeneration.HasValue;
        }
    }

    private sealed class ReimportButton : Button
    {
        private EditorModelReimportAction _action;

        internal ReimportButton(EditorStatusPopupView view, EditorModelReimportAction action)
            : base($"Переимпортировать «{action.Name}»")
        {
            _action = action;
            this.WithRole(EditorStatusPopupViewStyle.Reimport).OnClick(() => view.RowsContext?.ReimportModel(_action));
            Update(action);
        }

        internal void Update(EditorModelReimportAction action)
        {
            _action = action;
            IsEnabled = action.Enabled;
        }
    }
}
