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
    private Guid? _shownMaterialId;
    private TextBox[] _materialFields = [];

    internal static ViewStyleRole<RichTextEditor> MaterialStatusRole { get; } = new("InspectorMaterialStatus");
    internal static ViewStyleRole<RichTextEditor> MaterialNameRole { get; } = new("InspectorMaterialName");
    internal static ViewStyleRole<ScrollViewer> MaterialListRole { get; } = new("InspectorMaterialList");
    private static readonly RichTextEditorOptions MaterialNameEditable = new() { WordWrap = true };
    private static readonly RichTextEditorOptions MaterialNameReadOnly = new() { WordWrap = true, IsReadOnly = true };


    private Element BuildMaterials(IUiBuildContext<IEditorInspectorViewModel> ui)
    {
        var panel = ui.Border().Named("MaterialsPanel").WithRole(EditorInspectorViewRoles.Section).IsVisible(false);
        var context = panel.BindContext(static model => model.Materials, blockInputUntilUpdated: true);
        return panel.Content(ui.VStack(
            ui.Create<ComponentHeader>().Named("MaterialsHeader")
                .WithRole(EditorInspectorViewStyle.InspectorHeader).SemanticId(MaterialPrefix).Value("Материалы")
                .OnClick(() => { if (CurrentMaterials is { } model) model.IsOpen = !model.IsOpen; }),
            ui.RichTextEditor(new() { IsReadOnly = true, WordWrap = true }).Named("MaterialsStatus")
                .WithRole(MaterialStatusRole).SemanticId(MaterialPrefix + ".status")
                .Configure(status =>
                {
                    status.MinWidth = 0;
                    status.MinHeight = 0;
                    status.Bind(RichTextEditor.TextProperty, context, model => model.StatusText,
                        static text => text.ReplaceLineEndings("\n"));
                }),
            ui.VStack(
                ui.HStack(
                    MaterialCommand(ui, context, "Создать материал", "new", model => model.CanCreate, model =>
                    {
                        model.New();
                        if (model.HasDocument && model.CanEditFields) RequestMaterialFocus(model);
                    }).Fill(),
                    MaterialCommand(ui, context, "Обновить материалы", "reload", model => model.CanReload, model => model.Reload()).Fill())
                    .WithRole(EditorInspectorViewRoles.Row),
                ui.Text("Нет авторских материалов").Named("MaterialsEmpty").WithRole(EditorInspectorViewRoles.Metadata),
                ui.ScrollViewer(ui.VStack().Named("MaterialsItems").WithRole(EditorInspectorViewRoles.Stack)
                    .BindItems(context, static model => model.Items, item => CreateMaterialRow(item, context.DataContext?.SelectedMaterialId), static item => item.Id,
                        blockInputUntilUpdated: true, rebind: (row, item) => ((AssetActionRow)row)
                            .Present(MaterialDisplayName(item), item.Id == context.DataContext?.SelectedMaterialId))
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
                            input.BindTwoWay(RichTextEditor.TextProperty, context, model => model.Name, MaterialNameConverter.Instance);
                            input.WithHistoryResetOnChange(context, static model => model.SelectedMaterialId,
                                nameof(IEditorMaterialsModel.SelectedMaterialId));
                        }),
                    ui.Text("Модель: Unlit · цвет sRGB (0–1)").WithRole(EditorInspectorViewRoles.Metadata),
                    ui.HStack(
                        MaterialNumber(ui, context, "R", "r", model => model.Red).Named("MaterialRed").Fill(),
                        MaterialNumber(ui, context, "G", "g", model => model.Green).Named("MaterialGreen").Fill(),
                        MaterialNumber(ui, context, "B", "b", model => model.Blue).Named("MaterialBlue").Fill()).WithRole(EditorInspectorViewRoles.Row),
                    ui.Text("Текстура").WithRole(EditorInspectorViewRoles.Metadata),
                    ui.Button().Named("MaterialTexture").WithRole(EditorInspectorViewRoles.Action).SemanticId(MaterialPrefix + ".texture")
                        .Bind(UiProperties.Enabled, context, model => model.CanEditFields).OnClick(ToggleMaterialTextures),
                    ui.ScrollViewer(ui.VStack(
                        ui.Button("Без текстуры").WithRole(EditorInspectorViewRoles.Action).SemanticId(MaterialPrefix + ".texture.none")
                            .OnClick(() => SelectMaterialTexture(null)),
                        ui.VStack().Named("MaterialTextureItems").WithRole(EditorInspectorViewRoles.Stack)
                            .BindItems(context, static model => model.Textures, CreateTextureRow, static item => item.Id,
                                blockInputUntilUpdated: true, rebind: static (row, item) => ((AssetActionRow)row).Present(item.Name, false)))
                        .WithRole(EditorInspectorViewRoles.Stack))
                        .Named("MaterialTextureList").WithRole(MaterialListRole)
                        .Configure(list => { ConfigureMaterialList(list); list.IsVisible = false; }),
                    MaterialCommand(ui, context, "Сохранить материал", "save", model => model.CanSave, model => model.Save()),
                    MaterialCommand(ui, context, "Отменить правку материала", "cancel", model => model.CanCancel, model => model.Cancel()),
                    MaterialCommand(ui, context, "Отменить изменение материала", "undo", model => model.CanUndo, model => model.Undo()),
                    MaterialCommand(ui, context, "Повторить изменение материала", "redo", model => model.CanRedo, model => model.Redo()))
                    .Named("MaterialEditor").WithRole(EditorInspectorViewRoles.Stack)
                    .WithFocusRecovery(() => this.MaterialsHeader, () => context.DataContext?.SelectedMaterialId)
                    .Bind(UiProperties.Visible, context, model => model.HasDocument))
                .Named("MaterialsBody").WithRole(EditorInspectorViewRoles.Stack).Bind(UiProperties.Visible, context, model => model.IsOpen))
            .WithRole(EditorInspectorViewRoles.Stack))
            .Configure(owner => ObserveMaterialPresentation(owner, context));
    }

    private static void ConfigureMaterialList(ScrollViewer list) => list.MaxHeight = EditorInspectorViewStyle.MaterialListMaxHeight;

    private UiControl<Button, IEditorInspectorViewModel> MaterialCommand(IUiBuildContext<IEditorInspectorViewModel> ui,
        IDataContext<IEditorMaterialsModel> context, string label, string suffix, Expression<Func<IEditorMaterialsModel, bool>> enabled, Action<IEditorMaterialsModel> action) =>
        ui.Button(label).WithRole(EditorInspectorViewRoles.Action).SemanticId(MaterialPrefix + "." + suffix)
            .Bind(UiProperties.Enabled, context, enabled)
            .OnClick(() => { if (CurrentMaterials is { } model) action(model); });

    private UiControl<NumberBox, IEditorInspectorViewModel> MaterialNumber(IUiBuildContext<IEditorInspectorViewModel> ui,
        IDataContext<IEditorMaterialsModel> context, string prefix, string suffix, Expression<Func<IEditorMaterialsModel, string>> value) =>
        ui.Create<NumberBox, string>(prefix).Configure(box =>
        {
            box.Editor.WithRole(EditorInspectorViewStyle.InspectorInput).BindTwoWay(TextBox.ValueProperty, context, value);
            box.Editor.UndoLimit = 100;
            box.Editor.WithHistoryResetOnChange(context, static model => model.SelectedMaterialId,
                nameof(IEditorMaterialsModel.SelectedMaterialId));
            box.Editor.SemanticId = MaterialPrefix + "." + suffix;
            box.Editor.AccessibleName = $"Материал · цвет sRGB · {prefix}";
            box.Prefix.WithRole(EditorInspectorViewStyle.InspectorVectorLabel);
        });

    private IEditorMaterialsModel? CurrentMaterials => IsAttached && !this.MaterialsPanel.IsInputBlocked &&
        DataContext?.Materials is { IsAvailable: true } model ? model : null;

    private void ObserveMaterialPresentation(Border panel, IDataContext<IEditorMaterialsModel> context)
    {
        panel.ObservePropertyChanged(context, (_, change) =>
        {
            if (change.PropertyName is null or "" or nameof(IEditorMaterialsModel.IsAvailable) or nameof(IEditorMaterialsModel.IsOpen) or
                nameof(IEditorMaterialsModel.StatusText) or nameof(IEditorMaterialsModel.Items) or nameof(IEditorMaterialsModel.Textures) or
                nameof(IEditorMaterialsModel.SelectedMaterialId) or nameof(IEditorMaterialsModel.CanEditFields) or
                nameof(IEditorMaterialsModel.TextureId))
                SynchronizeMaterials(context.DataContext);
        }, () =>
        {
            this.MaterialTextureList.IsVisible = false;
            SynchronizeMaterials(context.DataContext);
        }, UiSynchronization.AfterTreeChange);
    }

    private static string MaterialDisplayName(InspectorRenderAssetChoice item) =>
        $"{item.Name.ReplaceLineEndings(" ")} · {item.Id.ToString("N")[..8]}";

    private Element CreateMaterialRow(InspectorRenderAssetChoice item, Guid? selectedId) =>
        CreateAssetRow(item.Id, MaterialPrefix + ".item", MaterialDisplayName(item), selectedId, OpenMaterial);

    private Element CreateTextureRow(InspectorRenderAssetChoice item) => new AssetActionRow(item.Name,
        $"{MaterialPrefix}.texture.{item.Id:N}", () => SelectMaterialTexture(item.Id));

    private void SynchronizeMaterials(IEditorMaterialsModel? model)
    {
        this.MaterialsPanel.IsVisible = model?.IsAvailable == true;
        this.MaterialsHeader.Expanded = model?.IsOpen == true;
        this.MaterialsStatus.IsVisible = !string.IsNullOrEmpty(model?.StatusText);
        if (_shownMaterialId != model?.SelectedMaterialId)
        {
            _shownMaterialId = model?.SelectedMaterialId;
            HighlightAssetRows(this.MaterialsItems, _shownMaterialId);
        }
        var hasItems = model?.Items.Count > 0;
        this.MaterialsEmpty.IsVisible = !hasItems && string.IsNullOrEmpty(model?.StatusText);
        this.MaterialsList.IsVisible = hasItems;
        var readOnly = model?.CanEditFields != true;
        this.MaterialName.Options = readOnly ? MaterialNameReadOnly : MaterialNameEditable;
        foreach (var field in _materialFields) field.IsReadOnly = readOnly;
        var texture = this.MaterialTexture;
        texture.Value = model?.TextureId is { } id
            ? model.Textures.FirstOrDefault(item => item.Id == id)?.Name ?? $"Недоступная текстура · {id:D}"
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
        if (id.HasValue && !model.Textures.Any(item => item.Id == id)) return;
        model.TextureId = id;
        this.MaterialTextureList.IsVisible = false;
    }

    private void AddMaterialSlotActions(VStack rows, IEditorInspectorViewModel inspector, InspectorRenderAssetSelection selection,
        Guid slotId, Guid selectedMaterial, ScrollViewer host)
    {
        if (inspector.Materials is not { IsAvailable: true } materials) return;
        bool IsCurrent() => ReferenceEquals(DataContext, inspector) && ReferenceEquals(inspector.RenderAssets, selection) &&
            ReferenceEquals(inspector.Materials, materials);
        rows.Add(new AssetActionRow("Редактировать материал", $"editor.inspector.material.edit.{slotId:N}", () =>
        {
            if (!IsCurrent() || this.MaterialsPanel.IsInputBlocked) return;
            CloseRenderChoices(host);
            var wasDirty = materials.HasDraft;
            materials.OpenSlot(selection, slotId);
            if (!wasDirty && materials.SelectedMaterialId == selectedMaterial && materials.HasDocument)
                RequestMaterialFocus(materials);
        }));
        rows.Add(new AssetActionRow("Создать копию и назначить", $"editor.inspector.material.copy.{slotId:N}", () =>
        {
            if (!IsCurrent() || this.MaterialsPanel.IsInputBlocked || !materials.CanCopySlot(selection, slotId)) return;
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

}
