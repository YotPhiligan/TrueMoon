using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Contract for the editor status popup view.</summary>
public interface IEditorStatusPopupView : IView<IEditorStatusBarViewModel>;


/// <summary>Chooses the popup heading; both popups expose full details when compact segments overflow.</summary>
public sealed record EditorStatusPopupArguments(bool Preview);

/// <summary>Overlay-owned live details and preview actions over borrowed status presentation.</summary>
public sealed class EditorStatusPopupView : View<IEditorStatusBarViewModel>, IEditorStatusPopupView
{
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
            Row(ui, x => x.ModelCatalogMessage).Named("ModelCatalogMessage")
                .Bind(UiProperties.Visible, static data => data.ModelCatalogMessage,
                    static message => !string.IsNullOrEmpty(message), fallback: false),
            ui.ScrollViewer(ui.VStack().Named("ModelCatalogRows")
                .BindItems(static data => data.ProjectModels, row => new CatalogRow(this, row),
                    static row => (row.OpeningId, row.SourceId),
                    static (element, row) => ((CatalogRow)element).Update(row))).Named("ModelCatalogList")
                .Bind(UiProperties.Visible, static data => data.ProjectModels, static rows => rows.Count > 0, fallback: false)
                .Configure(list => list.MaxHeight = 150),
            Row(ui, x => x.Summary), Row(ui, x => x.RuntimeDetails), Row(ui, x => x.OperationDetails),
            Row(ui, x => x.SourceSummary), Row(ui, x => x.SourceDetails),
            Row(ui, x => x.ModelImportDetails).Named("ModelImportDetails").Bind(UiProperties.Visible, x => x.HasModelImports),
            ui.VStack().Named("ReimportActions")
                .BindItems(static data => data.ModelReimports, action => new ReimportButton(this, action),
                    static action => (action.OpeningId, action.SourceId, action.Name),
                    static (element, action) => ((ReimportButton)element).Update(action))
                .Bind(UiProperties.Visible, static data => data.ModelReimports, static actions => actions.Count > 0, fallback: false),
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
    protected override void OnContentPrepared() =>
        this.ObservePropertyChanged(this, static (_, _) => { }, () => IsEnabled = DataContext != null);

    /// <inheritdoc />
    protected override BackdropMaterial? ThemeBackdrop => Theme.MenuBackdrop;
    /// <inheritdoc />
    protected override Color ThemeBackground => Backdrop == null ? Theme.Surface : Color.Transparent;
    private static async Task Observe(Task pending) { try { await pending.ConfigureAwait(false); } catch { /* The coordinator retains the diagnostic. */ } }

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
                WithCurrentRow(static (model, current) => model.SelectModel(current));
            });
            _place.OnClick(() => WithCurrentRow(static (model, current) => model.PlaceModel(current)));
            this.WithRole(EditorStatusPopupViewStyle.CatalogRow).WithChildren(_place, _check);
            Update(row);

            void WithCurrentRow(Action<IEditorStatusBarViewModel, EditorProjectModelRow> execute)
            {
                // Input can arrive before BindItems has presented the current snapshot.
                if (view.DataContext is { } model && model.ProjectModels.FirstOrDefault(candidate => candidate == _row) is { } current)
                    execute(model, current);
            }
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
            this.WithRole(EditorStatusPopupViewStyle.Reimport).OnClick(() =>
            {
                if (view.DataContext is { } model && model.ModelReimports.FirstOrDefault(candidate => candidate == _action) is { } current)
                    model.ReimportModel(current);
            });
            Update(action);
        }

        internal void Update(EditorModelReimportAction action)
        {
            _action = action;
            IsEnabled = action.Enabled;
        }
    }
}
