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
    private const string MaterialPrefix = "editor.materials";
    private readonly AssetPanelContext<IEditorMaterialsModel> _materialContext = new();
    private readonly List<InspectorRenderAssetChoice> _materialRows = [];
    private readonly List<InspectorRenderAssetChoice> _textureRows = [];
    private IReadOnlyList<InspectorRenderAssetChoice>? _shownMaterialRows, _shownTextureRows;
    private Guid? _shownMaterialId;
    private TextBox[] _materialFields = [];

    internal static ViewStyleRole<RichTextEditor> MaterialStatusRole { get; } = new("InspectorMaterialStatus");
    internal static ViewStyleRole<RichTextEditor> MaterialNameRole { get; } = new("InspectorMaterialName");
    internal static ViewStyleRole<ScrollViewer> MaterialListRole { get; } = new("InspectorMaterialList");
    private static readonly RichTextEditorOptions MaterialNameEditable = new() { WordWrap = true };
    private static readonly RichTextEditorOptions MaterialNameReadOnly = new() { WordWrap = true, IsReadOnly = true };


    private Element BuildMaterials(IUiBuildContext<IEditorInspectorViewModel> ui) => ui.Border(ui.VStack(
        ui.Create<ComponentHeader>().Named("MaterialsHeader")
            .WithRole(EditorInspectorViewStyle.InspectorHeader).SemanticId(MaterialPrefix).Value("Материалы")
            .OnClick(() => { if (CurrentMaterials is { } model) model.IsOpen = !model.IsOpen; }),
        ui.RichTextEditor(new() { IsReadOnly = true, WordWrap = true }).Named("MaterialsStatus")
            .WithRole(MaterialStatusRole).SemanticId(MaterialPrefix + ".status")
            .Configure(status =>
            {
                status.MinWidth = 0;
                status.MinHeight = 0;
                status.Bind(RichTextEditor.TextProperty, _materialContext, model => model.StatusText,
                    static text => text.ReplaceLineEndings("\n"));
            }),
        ui.VStack(
            ui.HStack(
                MaterialCommand(ui, "Создать материал", "new", model => model.CanCreate, model =>
                {
                    model.New();
                    if (model.HasDocument && model.CanEditFields) RequestMaterialFocus(model);
                }).Fill(),
                MaterialCommand(ui, "Обновить материалы", "reload", model => model.CanReload, model => model.Reload()).Fill())
                .WithRole(EditorInspectorViewRoles.Row),
            ui.Text("Нет авторских материалов").Named("MaterialsEmpty").WithRole(EditorInspectorViewRoles.Metadata),
            ui.ScrollViewer(ui.VStack().Named("MaterialsItems").WithRole(EditorInspectorViewRoles.Stack)
                .WithFocusRecovery(() => this.MaterialsHeader))
                .Named("MaterialsList").WithRole(MaterialListRole).Configure(ConfigureMaterialList),
            ui.VStack(
                ui.Text("Имя").WithRole(EditorInspectorViewRoles.Metadata),
                ui.RichTextEditor(MaterialNameReadOnly).Named("MaterialName").WithRole(MaterialNameRole).SemanticId(MaterialPrefix + ".name")
                    .Configure(input =>
                    {
                        input.AccessibleName = "Имя материала";
                        input.ColorRole = EditorColorRole.Text;
                        input.MinWidth = 0;
                        input.MinHeight = 0;
                        input.BindTwoWay(RichTextEditor.TextProperty, _materialContext, model => model.Name, MaterialNameConverter.Instance);
                    }),
                ui.Text("Модель: Unlit · цвет sRGB (0–1)").WithRole(EditorInspectorViewRoles.Metadata),
                ui.HStack(
                    MaterialNumber(ui, "R", "r", model => model.Red).Named("MaterialRed").Fill(),
                    MaterialNumber(ui, "G", "g", model => model.Green).Named("MaterialGreen").Fill(),
                    MaterialNumber(ui, "B", "b", model => model.Blue).Named("MaterialBlue").Fill()).WithRole(EditorInspectorViewRoles.Row),
                ui.Text("Текстура").WithRole(EditorInspectorViewRoles.Metadata),
                ui.Button().Named("MaterialTexture").WithRole(EditorInspectorViewRoles.Action).SemanticId(MaterialPrefix + ".texture")
                    .Bind(UiProperties.Enabled, _materialContext, model => model.CanEditFields).OnClick(ToggleMaterialTextures),
                ui.ScrollViewer(ui.VStack(
                    ui.Button("Без текстуры").WithRole(EditorInspectorViewRoles.Action).SemanticId(MaterialPrefix + ".texture.none")
                        .OnClick(() => SelectMaterialTexture(null)),
                    ui.VStack().Named("MaterialTextureItems").WithRole(EditorInspectorViewRoles.Stack)).WithRole(EditorInspectorViewRoles.Stack))
                    .Named("MaterialTextureList").WithRole(MaterialListRole)
                    .Configure(list => { ConfigureMaterialList(list); list.IsVisible = false; }),
                MaterialCommand(ui, "Сохранить материал", "save", model => model.CanSave, model => model.Save()),
                MaterialCommand(ui, "Отменить правку материала", "cancel", model => model.CanCancel, model => model.Cancel()),
                MaterialCommand(ui, "Отменить изменение материала", "undo", model => model.CanUndo, model => model.Undo()),
                MaterialCommand(ui, "Повторить изменение материала", "redo", model => model.CanRedo, model => model.Redo()))
                .Named("MaterialEditor").WithRole(EditorInspectorViewRoles.Stack)
                .WithFocusRecovery(() => this.MaterialsHeader, () => _materialContext.DataContext?.SelectedMaterialId)
                .Bind(UiProperties.Visible, _materialContext, model => model.HasDocument))
            .Named("MaterialsBody").WithRole(EditorInspectorViewRoles.Stack).Bind(UiProperties.Visible, _materialContext, model => model.IsOpen))
        .WithRole(EditorInspectorViewRoles.Stack)).Named("MaterialsPanel").WithRole(EditorInspectorViewRoles.Section).Configure(panel => panel.IsVisible = false);

    private static void ConfigureMaterialList(ScrollViewer list) => list.MaxHeight = EditorInspectorViewStyle.MaterialListMaxHeight;

    private UiControl<Button, IEditorInspectorViewModel> MaterialCommand(IUiBuildContext<IEditorInspectorViewModel> ui,
        string label, string suffix, Expression<Func<IEditorMaterialsModel, bool>> enabled, Action<IEditorMaterialsModel> action) =>
        ui.Button(label).WithRole(EditorInspectorViewRoles.Action).SemanticId(MaterialPrefix + "." + suffix)
            .Bind(UiProperties.Enabled, _materialContext, enabled)
            .OnClick(() => { if (CurrentMaterials is { } model) action(model); });

    private UiControl<NumberBox, IEditorInspectorViewModel> MaterialNumber(IUiBuildContext<IEditorInspectorViewModel> ui,
        string prefix, string suffix, Expression<Func<IEditorMaterialsModel, string>> value) =>
        ui.Create<NumberBox, string>(prefix).Configure(box =>
        {
            box.Editor.WithRole(EditorInspectorViewStyle.InspectorInput).BindTwoWay(TextBox.ValueProperty, _materialContext, value);
            box.Editor.UndoLimit = 100;
            box.Editor.SemanticId = MaterialPrefix + "." + suffix;
            box.Editor.AccessibleName = $"Материал · цвет sRGB · {prefix}";
            box.Prefix.WithRole(EditorInspectorViewStyle.InspectorVectorLabel);
        });

    private IEditorMaterialsModel? CurrentMaterials =>
        ReferenceEquals(DataContext, _presentedContext) && _materialContext.DataContext is { IsAvailable: true } model &&
        ReferenceEquals(DataContext?.Materials, model) ? model : null;

    private void PrepareMaterials()
    {
        _materialFields = [this.MaterialRed.Editor, this.MaterialGreen.Editor, this.MaterialBlue.Editor];
        this.MaterialsItems.BindItems(_materialRows, CreateMaterialRow, static item => item.Id,
            (row, item) => ((MaterialActionRow)row).Present(MaterialDisplayName(item), item.Id == _shownMaterialId));
        this.MaterialTextureItems.BindItems(_textureRows, CreateTextureRow, static item => item.Id,
            static (row, item) => ((MaterialActionRow)row).Present(item.Name, false));
        this.MaterialsPanel.ObservePropertyChanged(_materialContext, (_, change) =>
        {
            if (change.PropertyName is null or "" or nameof(IEditorMaterialsModel.IsAvailable) or nameof(IEditorMaterialsModel.IsOpen) or
                nameof(IEditorMaterialsModel.StatusText) or nameof(IEditorMaterialsModel.Items) or nameof(IEditorMaterialsModel.Textures) or
                nameof(IEditorMaterialsModel.SelectedMaterialId) or nameof(IEditorMaterialsModel.CanEditFields) or
                nameof(IEditorMaterialsModel.TextureId))
                SynchronizeMaterials();
        }, SynchronizeMaterials, UiSynchronization.AfterTreeChange);
    }

    private static string MaterialDisplayName(InspectorRenderAssetChoice item) =>
        $"{item.Name.ReplaceLineEndings(" ")} · {item.Id.ToString("N")[..8]}";

    private Element CreateMaterialRow(InspectorRenderAssetChoice item)
    {
        var id = item.Id;
        return new MaterialActionRow(MaterialDisplayName(item), $"{MaterialPrefix}.item.{id:N}",
            () => OpenMaterial(id), selected: id == _shownMaterialId) { AssetId = id };
    }

    private Element CreateTextureRow(InspectorRenderAssetChoice item) => new MaterialActionRow(item.Name,
        $"{MaterialPrefix}.texture.{item.Id:N}", () => SelectMaterialTexture(item.Id));

    private void SynchronizeMaterials()
    {
        var model = _materialContext.DataContext;
        this.MaterialsPanel.IsVisible = model?.IsAvailable == true;
        this.MaterialsHeader.Expanded = model?.IsOpen == true;
        this.MaterialsStatus.IsVisible = !string.IsNullOrEmpty(model?.StatusText);
        var items = model?.Items;
        if (!ReferenceEquals(_shownMaterialRows, items))
        {
            _shownMaterialRows = items;
            _materialRows.Clear();
            if (items != null) _materialRows.AddRange(items);
            this.MaterialsItems.RefreshItems();
        }
        if (_shownMaterialId != model?.SelectedMaterialId)
        {
            _shownMaterialId = model?.SelectedMaterialId;
            foreach (var field in _materialFields) field.ClearHistory();
            foreach (var row in this.MaterialsItems.Items.OfType<MaterialActionRow>())
                row.Highlight(row.AssetId == _shownMaterialId);
        }
        this.MaterialsEmpty.IsVisible = _materialRows.Count == 0 && string.IsNullOrEmpty(model?.StatusText);
        this.MaterialsList.IsVisible = _materialRows.Count != 0;

        var textures = model?.Textures;
        if (!ReferenceEquals(_shownTextureRows, textures))
        {
            _shownTextureRows = textures;
            _textureRows.Clear();
            if (textures != null) _textureRows.AddRange(textures);
            this.MaterialTextureItems.RefreshItems();
        }
        var readOnly = model?.CanEditFields != true;
        this.MaterialName.Options = readOnly ? MaterialNameReadOnly : MaterialNameEditable;
        foreach (var field in _materialFields) field.IsReadOnly = readOnly;
        var texture = this.MaterialTexture;
        texture.Value = model?.TextureId is { } id
            ? _textureRows.Find(item => item.Id == id)?.Name ?? $"Недоступная текстура · {id:D}"
            : "Без текстуры";
        texture.AccessibleName = "Текстура · " + texture.Value;
        if (readOnly || model?.IsOpen != true) this.MaterialTextureList.IsVisible = false;
    }

    private void OpenMaterial(Guid id)
    {
        if (CurrentMaterials is not { } model || !model.Items.Any(item => item.Id == id)) return;
        var wasDirty = model.HasDraft;
        model.Open(id);
        if (!wasDirty && model.SelectedMaterialId == id && model.HasDocument) RequestMaterialFocus(model);
    }

    private void ToggleMaterialTextures()
    {
        if (CurrentMaterials is not { CanEditFields: true }) return;
        var list = this.MaterialTextureList;
        list.IsVisible = !list.IsVisible;
    }

    private void SelectMaterialTexture(Guid? id)
    {
        if (CurrentMaterials is not { CanEditFields: true } model) return;
        model.TextureId = id;
        this.MaterialTextureList.IsVisible = false;
    }

    private void AddMaterialSlotActions(VStack rows, IEditorInspectorViewModel inspector, InspectorRenderAssetSelection selection,
        Guid slotId, Guid selectedMaterial, ScrollViewer host)
    {
        if (inspector.Materials is not { IsAvailable: true } materials) return;
        bool IsCurrent() => ReferenceEquals(DataContext, inspector) && ReferenceEquals(inspector.RenderAssets, selection) &&
            ReferenceEquals(CurrentMaterials, materials);
        rows.Add(new MaterialActionRow("Редактировать материал", $"editor.inspector.material.edit.{slotId:N}", () =>
        {
            if (!IsCurrent()) return;
            CloseRenderChoices(host);
            var wasDirty = materials.HasDraft;
            materials.OpenSlot(selection, slotId);
            if (!wasDirty && materials.SelectedMaterialId == selectedMaterial && materials.HasDocument)
                RequestMaterialFocus(materials);
        }));
        rows.Add(new MaterialActionRow("Создать копию и назначить", $"editor.inspector.material.copy.{slotId:N}", () =>
        {
            if (!IsCurrent() || !materials.CanCopySlot(selection, slotId)) return;
            CloseRenderChoices(host);
            materials.CopyForSlot(selection, slotId);
        }, button =>
        {
            void Present() => button.IsEnabled = IsCurrent() && materials.CanCopySlot(selection, slotId);
            Present();
            button.ObserveState(Present, materials, inspector);
        }));
    }

    private void RequestMaterialFocus(IEditorMaterialsModel model)
    {
        var id = model.SelectedMaterialId;
        var readOnly = model.IsReadOnly;
        bool Current() => ReferenceEquals(CurrentMaterials, model) && model.IsOpen && model.HasDocument &&
            model.SelectedMaterialId == id && model.IsReadOnly == readOnly;

        if (readOnly) RequestFocusAfterLayout(this.MaterialsHeader, Current);
        else RequestFocusAfterLayout(this.MaterialName, Current, static editor => editor.SelectAll());
    }

    private bool MaterialTextHasFocus()
    {
        if (this.MaterialsPanel.IsVisible && this.MaterialName.IsFocused) return true;
        foreach (var field in _materialFields)
            if (field.IsFocused) return true;
        return false;
    }


    // RichText uses LF internally; reading a catalog name must not rewrite its original line endings.
    private sealed class MaterialNameConverter : ITwoWayValueConverter<string, string>
    {
        internal static readonly MaterialNameConverter Instance = new();
        public string Convert(string value) => value.ReplaceLineEndings("\n");
        public bool TryConvertBack(string value, out string sourceValue, out string? error)
        {
            sourceValue = value;
            error = null;
            return true;
        }
    }

    // A keyed row gets its button from the active UiSession registry when it is attached.
    private sealed class MaterialActionRow : View
    {
        private string _label;
        private bool _selected;
        private Button? _button;
        internal Guid? AssetId { get; init; }

        internal MaterialActionRow(string label, string id, Action action, Action<Button>? configure = null, bool selected = false)
        {
            _label = label;
            _selected = selected;
            Content(ui => ui.Button().SemanticId(id).OnClick(action).Configure(button =>
            {
                button.Style = EditorInspectorViewStyle.MaterialRowAction;
                _button = button;
                Present(_label, _selected);
                configure?.Invoke(button);
            }));
        }

        internal void Present(string label, bool selected)
        {
            _label = label;
            if (_button != null) _button.Value = _button.AccessibleName = label;
            Highlight(selected);
        }

        internal void Highlight(bool selected)
        {
            _selected = selected;
            if (_button != null) _button.Tone = selected ? ControlTone.Accent : ControlTone.Neutral;
        }
    }

}
