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
    private readonly MeshRows<InspectorMesh> _meshItems = new("item");
    private readonly MeshRows<InspectorMeshChoice> _meshSources = new("source");
    private readonly MeshRows<InspectorMeshChoice> _meshGeometries = new("geometry");
    private IEditorMeshesModel? _shownMeshModel;
    private InspectorMesh? _shownMesh;
    private long _shownMeshGeneration, _meshRowGeneration;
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
                    ui.ScrollViewer(ui.VStack().Named("MeshSources").WithRole(EditorInspectorViewRoles.Stack))
                        .Named("MeshSourcesList").WithRole(MaterialListRole).Configure(ConfigureMaterialList),
                    ui.Text("Геометрия модели").WithRole(EditorInspectorViewRoles.Metadata),
                    ui.Text("Выберите модель и затем геометрию").Named("MeshGeometriesEmpty").WithRole(EditorInspectorViewRoles.Metadata),
                    ui.ScrollViewer(ui.VStack().Named("MeshGeometries").WithRole(EditorInspectorViewRoles.Stack))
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
        _meshItems.Bind(this.MeshesItems, row => row.Id,
            row => $"{row.Name} · {row.Id.ToString("N")[..8]}", row =>
            {
                if (CurrentMeshes is { CanSelect: true } model && model.Items.Any(item => item.Id == row.Id))
                    model.Select(row.Id);
            });
        _meshSources.Bind(this.MeshSources, row => row.Id, row => row.Label,
            row => { if (CurrentMeshes is { CanEditGeometry: true } model) model.SelectSource(row); }, () => _meshRowGeneration);
        _meshGeometries.Bind(this.MeshGeometries, row => row.Id, row => row.Label,
            row => { if (CurrentMeshes is { CanEditGeometry: true } model) model.SelectGeometry(row); }, () => _meshRowGeneration);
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

    private void SynchronizeMeshes()
    {
        var model = _meshContext.DataContext;
        var replaced = _shownMeshGeneration != _presentationGeneration || !ReferenceEquals(_shownMeshModel, model);
        if (replaced) _meshRowGeneration++;
        _shownMeshGeneration = _presentationGeneration;
        _shownMeshModel = model;
        this.MeshesPanel.IsVisible = model?.IsAvailable == true;
        this.MeshesHeader.Expanded = model?.IsOpen == true;
        var status = this.MeshesStatus;
        status.Text = model?.StatusText.ReplaceLineEndings("\n") ?? "";
        status.IsVisible = status.Text.Length != 0;
        this.MeshName.Options = model?.CanEditName == true ? TextureEditable : TextureReadOnly;
        _meshItems.Update(model?.Items, model?.Selected?.Id, model?.CanSelect == true);
        _meshSources.Update(model?.Sources, model?.SelectedSource, model?.CanEditGeometry == true, replaced);
        _meshGeometries.Update(model?.Geometries, model?.SelectedGeometry, model?.CanEditGeometry == true, replaced);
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

    private sealed class MeshRows<T>(string kind) where T : class
    {
        private VStack? _container;
        private readonly List<T> _rows = [];
        private IReadOnlyList<T>? _shown;
        private Guid? _selected;

        internal void Bind(VStack container, Func<T, Guid> id, Func<T, string> text, Action<T> activate, Func<long>? generation = null)
        {
            _container = container;
            container.BindItems(_rows, Create, item => (id(item), generation?.Invoke()),
                (row, item) => ((MeshActionRow<T>)row).Present(item, text(item), id(item) == _selected));

            Element Create(T item)
            {
                var created = generation?.Invoke();
                return new MeshActionRow<T>(item, id(item), $"{MeshPrefix}.{kind}.{id(item):N}", text(item), id(item) == _selected,
                    row => { if (created == generation?.Invoke()) activate(row); });
            }
        }

        internal void Update(IReadOnlyList<T>? items, Guid? selection, bool enabled, bool replaced = false)
        {
            if (_container is not { } container) return;
            container.IsEnabled = enabled;
            var changedSelection = _selected != selection;
            _selected = selection;
            if (!ReferenceEquals(_shown, items))
            {
                _shown = items;
                _rows.Clear();
                if (items != null) _rows.AddRange(items);
                replaced = true;
            }
            if (replaced) container.RefreshItems();
            if (changedSelection)
                foreach (var child in container.Items)
                    if (child is MeshActionRow<T> row) row.Highlight(row.Id == selection);
        }
    }

    private sealed class MeshActionRow<T> : View
    {
        private T _item;
        private string _label;
        private bool _selected;
        private Button? _button;
        internal Guid Id { get; }

        internal MeshActionRow(T item, Guid id, string semanticId, string label, bool selected, Action<T> activate)
        {
            _item = item;
            Id = id;
            _label = label;
            _selected = selected;
            Content(ui => ui.Button().SemanticId(semanticId).OnClick(() => activate(_item)).Configure(button =>
            {
                button.Style = EditorInspectorViewStyle.MaterialRowAction;
                _button = button;
                Present(_item, _label, _selected);
            }));
        }

        internal void Present(T item, string label, bool selected)
        {
            _item = item;
            _label = label.ReplaceLineEndings(" ");
            if (_button != null) _button.Value = _button.AccessibleName = _label;
            Highlight(selected);
        }

        internal void Highlight(bool selected)
        {
            _selected = selected;
            if (_button != null) _button.Tone = selected ? ControlTone.Accent : ControlTone.Neutral;
        }
    }
}
