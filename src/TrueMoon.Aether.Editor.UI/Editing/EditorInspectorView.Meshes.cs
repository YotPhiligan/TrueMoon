using System.Linq.Expressions;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;

namespace TrueMoon.Aether.Editor.UI.Editing;

public sealed partial class EditorInspectorView
{
    private const string MeshPrefix = "editor.meshes";
    private readonly AssetPanelContext<IEditorMeshesModel> _meshContext = new();
    private InspectorMesh? _shownMesh;
    private IEditorMeshesModel? CurrentMeshes => ReferenceEquals(DataContext, _presentedContext) &&
        _meshContext.DataContext is { IsAvailable: true } model && ReferenceEquals(DataContext?.Meshes, model) ? model : null;

    private Element BuildMeshes(IUiBuildContext<IEditorInspectorViewModel> ui) => ui.Border(ui.VStack(
        ui.Create<ComponentHeader>().Named("MeshesHeader").WithRole(EditorInspectorViewStyle.InspectorHeader).SemanticId(MeshPrefix)
            .Value("Меши").OnClick(() => { if (CurrentMeshes is { } model) model.IsOpen = !model.IsOpen; }),
        ui.RichTextEditor(TextureReadOnly).Named("MeshesStatus").SemanticId(MeshPrefix + ".status")
            .WithRole(MaterialStatusRole).Configure(ConfigureTextureText),
        ui.Text("Есть несохранённая правка меша").WithRole(EditorInspectorViewRoles.Metadata).SemanticId(MeshPrefix + ".draft")
            .Bind(UiProperties.Visible, _meshContext, model => model.HasDraft),
        ui.VStack(
            ui.HStack(
                MeshCommand(ui, "Новый меш", "new", model => model.CanCreateDraft, model => model.New()).Fill(),
                MeshCommand(ui, "Обновить меши", "reload", model => model.CanReload, model => model.Reload()).Fill())
                .WithRole(EditorInspectorViewRoles.Row),
            ui.Text("Нет авторских мешей").Named("MeshesEmpty").WithRole(EditorInspectorViewRoles.Metadata),
            ui.ScrollViewer(ui.VStack().Named("MeshesItems").WithRole(EditorInspectorViewRoles.Stack)
                .BindItems(_meshContext, static model => model.Items, CreateMeshRow, static item => item.Id,
                    blockInputUntilUpdated: true, rebind: (row, item) => ((AssetActionRow)row)
                        .Present(MeshDisplayName(item), item.Id == _meshContext.DataContext?.Selected?.Id))
                .Bind(UiProperties.Enabled, _meshContext, static model => model.CanSelect)
                .WithFocusRecovery(() => this.MeshesHeader))
                .Named("MeshesList").WithRole(MaterialListRole).Configure(ConfigureMaterialList),
            ui.VStack(
                ui.RichTextEditor(TextureReadOnly).Named("MeshMetadata").SemanticId(MeshPrefix + ".metadata")
                    .WithRole(TextureMetadataRole).Configure(ConfigureTextureText),
                ui.Text("Имя").WithRole(EditorInspectorViewRoles.Metadata),
                ui.RichTextEditor(TextureReadOnly).Named("MeshName").WithRole(MaterialNameRole).SemanticId(MeshPrefix + ".name")
                    .Configure(input => { ConfigureTextureText(input); input.AccessibleName = "Имя меша"; input.ColorRole = EditorColorRole.Text; })
                    .BindTwoWay(RichTextEditor.TextProperty, _meshContext, model => model.Name),
                ui.VStack(
                    ui.Text("Зарегистрированные модели").WithRole(EditorInspectorViewRoles.Metadata),
                    ui.Text("Добавьте модель через «Импортировать модель»").Named("MeshSourcesEmpty").WithRole(EditorInspectorViewRoles.Metadata),
                    ui.ScrollViewer(ui.VStack().Named("MeshSources").WithRole(EditorInspectorViewRoles.Stack)
                        .BindItems(_meshContext, static model => model.Sources, CreateMeshSourceRow, static item => item.Id,
                            blockInputUntilUpdated: true, rebind: (row, item) => ((AssetActionRow)row)
                                .Present(item.Label.ReplaceLineEndings(" "), item.Id == _meshContext.DataContext?.SelectedSource))
                        .Bind(UiProperties.Enabled, _meshContext, static model => model.CanEditGeometry))
                        .Named("MeshSourcesList").WithRole(MaterialListRole).Configure(ConfigureMaterialList),
                    ui.Text("Геометрия модели").WithRole(EditorInspectorViewRoles.Metadata),
                    ui.Text("Выберите модель и затем геометрию").Named("MeshGeometriesEmpty").WithRole(EditorInspectorViewRoles.Metadata),
                    ui.ScrollViewer(ui.VStack().Named("MeshGeometries").WithRole(EditorInspectorViewRoles.Stack)
                        .BindItems(_meshContext, static model => model.Geometries, CreateMeshGeometryRow, static item => item.Id,
                            blockInputUntilUpdated: true, rebind: (row, item) => ((AssetActionRow)row)
                                .Present(item.Label.ReplaceLineEndings(" "), item.Id == _meshContext.DataContext?.SelectedGeometry))
                        .Bind(UiProperties.Enabled, _meshContext, static model => model.CanEditGeometry))
                        .Named("MeshGeometriesList").WithRole(MaterialListRole).Configure(ConfigureMaterialList))
                    .Named("MeshGeometryEditor").WithRole(EditorInspectorViewRoles.Stack),
                MeshCommand(ui, "Создать меш", "create", model => model.CanCreate, model => model.Create()),
                MeshCommand(ui, "Переименовать меш", "rename", model => model.CanRename, model => model.Rename()),
                MeshCommand(ui, "Заменить геометрию", "replace", model => model.CanReplace, model => model.ReplaceGeometry()),
                MeshCommand(ui, "Отменить правку меша", "cancel", model => model.CanCancel, model => model.Cancel()))
                .WithRole(EditorInspectorViewRoles.Stack)
                .WithFocusRecovery(() => this.MeshesHeader, () => _meshContext.DataContext?.Selected?.Id)
                .Bind(UiProperties.Visible, _meshContext, model => model.HasEditor))
            .WithRole(EditorInspectorViewRoles.Stack).Bind(UiProperties.Visible, _meshContext, model => model.IsOpen))
        .WithRole(EditorInspectorViewRoles.Stack)).Named("MeshesPanel").WithRole(EditorInspectorViewRoles.Section).Configure(panel => panel.IsVisible = false);

    private UiControl<Button, IEditorInspectorViewModel> MeshCommand(IUiBuildContext<IEditorInspectorViewModel> ui,
        string label, string suffix, Expression<Func<IEditorMeshesModel, bool>> enabled, Action<IEditorMeshesModel> action) =>
        ui.Button(label).WithRole(EditorInspectorViewRoles.Action).SemanticId(MeshPrefix + "." + suffix)
            .Bind(UiProperties.Enabled, _meshContext, enabled).OnClick(() => { if (CurrentMeshes is { } model) action(model); });

    private void PrepareMeshes()
    {
        this.MeshesPanel.ObservePropertyChanged(_meshContext, (_, change) =>
        {
            if (change.PropertyName is null or "" or nameof(IEditorMeshesModel.IsAvailable) or nameof(IEditorMeshesModel.IsOpen) or
                nameof(IEditorMeshesModel.Items) or nameof(IEditorMeshesModel.Sources) or nameof(IEditorMeshesModel.Geometries) or
                nameof(IEditorMeshesModel.Selected) or nameof(IEditorMeshesModel.SelectedSource) or nameof(IEditorMeshesModel.SelectedGeometry) or
                nameof(IEditorMeshesModel.StatusText) or nameof(IEditorMeshesModel.CanSelect) or nameof(IEditorMeshesModel.CanEditName) or
                nameof(IEditorMeshesModel.CanEditGeometry))
                SynchronizeMeshes();
        }, SynchronizeMeshes, UiSynchronization.AfterTreeChange);
    }

    private Element CreateMeshRow(InspectorMesh item) =>
        CreateAssetRow(item.Id, MeshPrefix + ".item", MeshDisplayName(item), _meshContext.DataContext?.Selected?.Id, SelectMesh);

    private Element CreateMeshSourceRow(InspectorMeshChoice item) =>
        CreateAssetRow(item.Id, MeshPrefix + ".source", item.Label.ReplaceLineEndings(" "),
            _meshContext.DataContext?.SelectedSource, SelectMeshSource);

    private Element CreateMeshGeometryRow(InspectorMeshChoice item) =>
        CreateAssetRow(item.Id, MeshPrefix + ".geometry", item.Label.ReplaceLineEndings(" "),
            _meshContext.DataContext?.SelectedGeometry, SelectMeshGeometry);

    private static string MeshDisplayName(InspectorMesh item) => $"{item.Name.ReplaceLineEndings(" ")} · {item.Id.ToString("N")[..8]}";

    private void SelectMesh(Guid id)
    {
        if (CurrentMeshes is { CanSelect: true } model && model.Items.Any(item => item.Id == id))
            model.Select(id);
    }

    private void SelectMeshSource(Guid id)
    {
        if (CurrentMeshes is { CanEditGeometry: true } model &&
            model.Sources.FirstOrDefault(item => item.Id == id) is { } source)
            model.SelectSource(source);
    }

    private void SelectMeshGeometry(Guid id)
    {
        if (CurrentMeshes is { CanEditGeometry: true } model &&
            model.Geometries.FirstOrDefault(item => item.Id == id) is { } geometry)
            model.SelectGeometry(geometry);
    }

    private void SynchronizeMeshes()
    {
        var model = _meshContext.DataContext;
        this.MeshesPanel.IsVisible = model?.IsAvailable == true;
        this.MeshesHeader.Expanded = model?.IsOpen == true;
        var status = this.MeshesStatus;
        status.Text = model?.StatusText.ReplaceLineEndings("\n") ?? "";
        status.IsVisible = status.Text.Length != 0;
        this.MeshName.Options = model?.CanEditName == true ? TextureEditable : TextureReadOnly;
        HighlightAssetRows(this.MeshesItems, model?.Selected?.Id);
        HighlightAssetRows(this.MeshSources, model?.SelectedSource);
        HighlightAssetRows(this.MeshGeometries, model?.SelectedGeometry);
        this.MeshGeometryEditor.IsVisible = model?.IsGeometryAvailable == true;
        this.MeshesEmpty.IsVisible = model?.Items.Count == 0 && !status.IsVisible;
        this.MeshSourcesEmpty.IsVisible = model?.Sources.Count == 0 && !status.IsVisible;
        this.MeshGeometriesEmpty.IsVisible = model?.Geometries.Count == 0 && !status.IsVisible;
        this.MeshesList.IsVisible = model?.Items.Count > 0;
        this.MeshSourcesList.IsVisible = model?.Sources.Count > 0;
        this.MeshGeometriesList.IsVisible = model?.Geometries.Count > 0;
        var row = model?.Selected;
        var metadata = this.MeshMetadata;
        metadata.IsVisible = row != null;
        if (!ReferenceEquals(row, _shownMesh))
        {
            _shownMesh = row;
            metadata.Text = row == null ? "" : FormattableString.Invariant(
                $"ID: {row.Id:D}\nИсточник: {row.SourcePath}\nГеометрия: {row.SourceLocator}\nMin: {row.Bounds.Minimum.X:R}, {row.Bounds.Minimum.Y:R}, {row.Bounds.Minimum.Z:R}\nMax: {row.Bounds.Maximum.X:R}, {row.Bounds.Maximum.Y:R}, {row.Bounds.Maximum.Z:R}\nUV0: {(row.HasUv0 ? "да" : "нет")}\n") +
                string.Join("\n", row.Slots.Select(slot => $"{slot.Name} · {slot.Id.ToString("N")[..8]}"));
        }
    }

    private bool MeshTextHasFocus() => IsAttached && this.MeshesPanel.IsVisible && this.MeshName.IsFocused;
}
