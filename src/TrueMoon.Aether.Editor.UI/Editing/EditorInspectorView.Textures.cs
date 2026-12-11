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
    private const string TexturePrefix = "editor.textures";
    private static readonly RichTextEditorOptions TextureEditable = new() { AcceptsReturn = false };
    private static readonly RichTextEditorOptions TextureReadOnly = TextureEditable with { IsReadOnly = true };
    private InspectorTexture? _shownProjectTexture;
    internal static ViewStyleRole<RichTextEditor> TextureMetadataRole { get; } = new("InspectorTextureMetadata");

    private Element BuildTextures(IUiBuildContext<IEditorInspectorViewModel> ui)
    {
        var panel = ui.Border().Named("TexturesPanel").WithRole(EditorInspectorViewRoles.Section).IsVisible(false);
        var context = panel.BindContext(static model => model.Textures, blockInputUntilUpdated: true);
        return panel.Content(ui.VStack(
            ui.Create<ComponentHeader>().Named("TexturesHeader").WithRole(EditorInspectorViewStyle.InspectorHeader).SemanticId(TexturePrefix)
                .Value("Текстуры").OnClick(() => { if (CurrentTextures is { } model) model.IsOpen = !model.IsOpen; }),
            ui.RichTextEditor(TextureReadOnly).Named("TexturesStatus").SemanticId(TexturePrefix + ".status")
                .WithRole(MaterialStatusRole).Configure(ConfigureTextureText),
            ui.Text("Есть несохранённая правка текстуры").WithRole(EditorInspectorViewRoles.Metadata).SemanticId(TexturePrefix + ".draft")
                .Bind(UiProperties.Visible, context, model => model.HasDraft),
            ui.VStack(
                ui.HStack(
                    TextureCommand(ui, context, "Новая текстура", "new", model => model.CanCreate, model => model.New()).Fill(),
                    TextureCommand(ui, context, "Обновить текстуры", "reload", model => model.CanReload, model => model.Reload()).Fill())
                    .WithRole(EditorInspectorViewRoles.Row),
                ui.Text("Нет авторских текстур").Named("TexturesEmpty").WithRole(EditorInspectorViewRoles.Metadata),
                ui.ScrollViewer(ui.VStack().Named("TexturesItems").WithRole(EditorInspectorViewRoles.Stack)
                    .BindItems(context, static model => model.Items, item => CreateProjectTextureRow(item, context.DataContext?.Selected?.Id), static item => item.Id,
                        blockInputUntilUpdated: true, rebind: (row, item) => ((AssetActionRow)row)
                            .Present(TextureDisplayName(item), item.Id == context.DataContext?.Selected?.Id))
                    .WithFocusRecovery(() => this.TexturesHeader))
                    .Named("TexturesList").WithRole(MaterialListRole).Configure(ConfigureMaterialList),
                ui.VStack(
                    ui.RichTextEditor(TextureReadOnly).Named("TextureMetadata").SemanticId(TexturePrefix + ".metadata")
                        .WithRole(TextureMetadataRole).Configure(ConfigureTextureText),
                    ui.Text("Имя").WithRole(EditorInspectorViewRoles.Metadata),
                    TextureInput(ui, context, "name", "Имя текстуры", model => model.Name).Named("TextureNamePart"),
                    ui.Text("Путь к PNG от корня проекта").WithRole(EditorInspectorViewRoles.Metadata),
                    TextureInput(ui, context, "path", "Путь к исходному PNG", model => model.SourcePath).Named("TexturePathPart"),
                    TextureCommand(ui, context, "Импортировать PNG", "import", model => model.CanImport, model => model.Import()),
                    TextureCommand(ui, context, "Переименовать текстуру", "rename", model => model.CanRename, model => model.Rename()),
                    TextureCommand(ui, context, "Заменить источник PNG", "replace", model => model.CanReplace, model => model.ReplaceSource()),
                    TextureCommand(ui, context, "Отменить правку текстуры", "cancel", model => model.CanCancel, model => model.Cancel()))
                    .WithRole(EditorInspectorViewRoles.Stack)
                    .WithFocusRecovery(() => this.TexturesHeader, () => context.DataContext?.Selected?.Id)
                    .Bind(UiProperties.Visible, context, model => model.HasEditor))
                .WithRole(EditorInspectorViewRoles.Stack).Bind(UiProperties.Visible, context, model => model.IsOpen))
            .WithRole(EditorInspectorViewRoles.Stack))
            .Configure(owner => ObserveTexturePresentation(owner, context));
    }

    private UiControl<Button, IEditorInspectorViewModel> TextureCommand(IUiBuildContext<IEditorInspectorViewModel> ui,
        IDataContext<IEditorTexturesModel> context, string label, string suffix,
        Expression<Func<IEditorTexturesModel, bool>> enabled, Action<IEditorTexturesModel> action) =>
        ui.Button(label).WithRole(EditorInspectorViewRoles.Action).SemanticId(TexturePrefix + "." + suffix)
            .Bind(UiProperties.Enabled, context, enabled)
            .OnClick(() => { if (CurrentTextures is { } model) action(model); });

    private UiControl<RichTextEditor, IEditorInspectorViewModel> TextureInput(IUiBuildContext<IEditorInspectorViewModel> ui,
        IDataContext<IEditorTexturesModel> context, string suffix, string label, Expression<Func<IEditorTexturesModel, string>> value) =>
        ui.RichTextEditor(TextureReadOnly).WithRole(MaterialNameRole).SemanticId(TexturePrefix + "." + suffix)
            .Configure(input => { ConfigureTextureText(input); input.AccessibleName = label; input.ColorRole = EditorColorRole.Text; })
            .BindTwoWay(RichTextEditor.TextProperty, context, value)
            .Configure(input => input.WithHistoryResetOnChange(context, static model => model.Selected?.Id,
                nameof(IEditorTexturesModel.Selected)));

    private static void ConfigureTextureText(RichTextEditor input) { input.MinWidth = 0; input.MinHeight = 0; }

    private IEditorTexturesModel? CurrentTextures => IsAttached && !this.TexturesPanel.IsInputBlocked &&
        DataContext?.Textures is { IsAvailable: true } model ? model : null;

    private void ObserveTexturePresentation(Border panel, IDataContext<IEditorTexturesModel> context)
    {
        void Present() => SynchronizeTextures(context.DataContext);
        panel.ObservePropertyChanged(context, (_, change) =>
        {
            if (change.PropertyName is null or "" or nameof(IEditorTexturesModel.IsAvailable) or nameof(IEditorTexturesModel.IsOpen) or
                nameof(IEditorTexturesModel.Selected) or nameof(IEditorTexturesModel.Items) or nameof(IEditorTexturesModel.StatusText) or
                nameof(IEditorTexturesModel.CanSelect) or nameof(IEditorTexturesModel.CanEditName) or nameof(IEditorTexturesModel.CanEditSource))
                Present();
        }, Present, UiSynchronization.AfterTreeChange);
    }

    private Element CreateProjectTextureRow(InspectorTexture item, Guid? selectedId) =>
        CreateAssetRow(item.Id, TexturePrefix + ".item", TextureDisplayName(item), selectedId, SelectProjectTexture);

    private static string TextureDisplayName(InspectorTexture item) =>
        $"{item.Name.ReplaceLineEndings(" ")} · {item.Width} × {item.Height} · {item.Id.ToString("N")[..8]}";

    private void SelectProjectTexture(Guid id)
    {
        if (CurrentTextures is { CanSelect: true } current && current.Items.Any(candidate => candidate.Id == id))
            current.Select(id);
    }

    private void SynchronizeTextures(IEditorTexturesModel? model)
    {
        this.TexturesPanel.IsVisible = model?.IsAvailable == true;
        this.TexturesHeader.Expanded = model?.IsOpen == true;
        var status = this.TexturesStatus;
        status.Text = model?.StatusText.ReplaceLineEndings("\n") ?? "";
        status.IsVisible = status.Text.Length != 0;
        var selected = model?.Selected;
        var rows = this.TexturesItems;
        var selectionChanged = selected?.Id != _shownProjectTexture?.Id;
        var metadataChanged = !Equals(selected, _shownProjectTexture);
        _shownProjectTexture = selected;
        rows.IsEnabled = model?.CanSelect == true;
        if (selectionChanged) HighlightAssetRows(rows, selected?.Id);
        var hasItems = model?.Items.Count > 0;
        this.TexturesEmpty.IsVisible = !hasItems && status.Text.Length == 0;
        this.TexturesList.IsVisible = hasItems;
        var metadata = this.TextureMetadata;
        metadata.IsVisible = selected != null;
        if (metadataChanged)
            metadata.Text = selected == null ? "" :
                $"{selected.Width} × {selected.Height} · sRGB\nID: {selected.Id:D}\nИсточник: {selected.SourcePath}\nРевизия: {selected.Revision}";
        this.TextureNamePart.Options = model?.CanEditName == true ? TextureEditable : TextureReadOnly;
        this.TexturePathPart.Options = model?.CanEditSource == true ? TextureEditable : TextureReadOnly;
    }

    private bool TextureTextHasFocus() => IsAttached && this.TexturesPanel.IsVisible &&
        (this.TextureNamePart.IsFocused || this.TexturePathPart.IsFocused);

}
