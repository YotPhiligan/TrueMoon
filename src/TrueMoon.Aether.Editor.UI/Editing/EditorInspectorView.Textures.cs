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
    private readonly AssetPanelContext<IEditorTexturesModel> _textureContext = new();
    private readonly List<InspectorTexture> _projectTextureRows = [];
    private IReadOnlyList<InspectorTexture>? _shownProjectTextures;
    private InspectorTexture? _shownProjectTexture;
    internal static ViewStyleRole<RichTextEditor> TextureMetadataRole { get; } = new("InspectorTextureMetadata");

    private Element BuildTextures(IUiBuildContext<IEditorInspectorViewModel> ui) => ui.Border(ui.VStack(
        ui.Create<ComponentHeader>().Named("TexturesHeader").WithRole(EditorInspectorViewStyle.InspectorHeader).SemanticId(TexturePrefix)
            .Value("Текстуры").OnClick(() => { if (CurrentTextures is { } model) model.IsOpen = !model.IsOpen; }),
        ui.RichTextEditor(TextureReadOnly).Named("TexturesStatus").SemanticId(TexturePrefix + ".status")
            .WithRole(MaterialStatusRole).Configure(ConfigureTextureText),
        ui.Text("Есть несохранённая правка текстуры").WithRole(EditorInspectorViewRoles.Metadata).SemanticId(TexturePrefix + ".draft")
            .Bind(UiProperties.Visible, _textureContext, model => model.HasDraft),
        ui.VStack(
            ui.HStack(
                TextureCommand(ui, "Новая текстура", "new", model => model.CanCreate, model => model.New()).Fill(),
                TextureCommand(ui, "Обновить текстуры", "reload", model => model.CanReload, model => model.Reload()).Fill())
                .WithRole(EditorInspectorViewRoles.Row),
            ui.Text("Нет авторских текстур").Named("TexturesEmpty").WithRole(EditorInspectorViewRoles.Metadata),
            ui.ScrollViewer(ui.VStack().Named("TexturesItems").WithRole(EditorInspectorViewRoles.Stack)
                .WithFocusRecovery(() => this.TexturesHeader))
                .Named("TexturesList").WithRole(MaterialListRole).Configure(ConfigureMaterialList),
            ui.VStack(
                ui.RichTextEditor(TextureReadOnly).Named("TextureMetadata").SemanticId(TexturePrefix + ".metadata")
                    .WithRole(TextureMetadataRole).Configure(ConfigureTextureText),
                ui.Text("Имя").WithRole(EditorInspectorViewRoles.Metadata),
                TextureInput(ui, "name", "Имя текстуры", model => model.Name).Named("TextureNamePart"),
                ui.Text("Путь к PNG от корня проекта").WithRole(EditorInspectorViewRoles.Metadata),
                TextureInput(ui, "path", "Путь к исходному PNG", model => model.SourcePath).Named("TexturePathPart"),
                TextureCommand(ui, "Импортировать PNG", "import", model => model.CanImport, model => model.Import()),
                TextureCommand(ui, "Переименовать текстуру", "rename", model => model.CanRename, model => model.Rename()),
                TextureCommand(ui, "Заменить источник PNG", "replace", model => model.CanReplace, model => model.ReplaceSource()),
                TextureCommand(ui, "Отменить правку текстуры", "cancel", model => model.CanCancel, model => model.Cancel()))
                .WithRole(EditorInspectorViewRoles.Stack)
                .WithFocusRecovery(() => this.TexturesHeader, () => _textureContext.DataContext?.Selected?.Id)
                .Bind(UiProperties.Visible, _textureContext, model => model.HasEditor))
            .WithRole(EditorInspectorViewRoles.Stack).Bind(UiProperties.Visible, _textureContext, model => model.IsOpen))
        .WithRole(EditorInspectorViewRoles.Stack)).Named("TexturesPanel").WithRole(EditorInspectorViewRoles.Section).Configure(panel => panel.IsVisible = false);

    private UiControl<Button, IEditorInspectorViewModel> TextureCommand(IUiBuildContext<IEditorInspectorViewModel> ui,
        string label, string suffix, Expression<Func<IEditorTexturesModel, bool>> enabled, Action<IEditorTexturesModel> action) =>
        ui.Button(label).WithRole(EditorInspectorViewRoles.Action).SemanticId(TexturePrefix + "." + suffix)
            .Bind(UiProperties.Enabled, _textureContext, enabled)
            .OnClick(() => { if (CurrentTextures is { } model) action(model); });

    private UiControl<RichTextEditor, IEditorInspectorViewModel> TextureInput(IUiBuildContext<IEditorInspectorViewModel> ui,
        string suffix, string label, Expression<Func<IEditorTexturesModel, string>> value) =>
        ui.RichTextEditor(TextureReadOnly).WithRole(MaterialNameRole).SemanticId(TexturePrefix + "." + suffix)
            .Configure(input => { ConfigureTextureText(input); input.AccessibleName = label; input.ColorRole = EditorColorRole.Text; })
            .BindTwoWay(RichTextEditor.TextProperty, _textureContext, value);

    private static void ConfigureTextureText(RichTextEditor input) { input.MinWidth = 0; input.MinHeight = 0; }

    private IEditorTexturesModel? CurrentTextures => ReferenceEquals(DataContext, _presentedContext) &&
        _textureContext.DataContext is { IsAvailable: true } model && ReferenceEquals(DataContext?.Textures, model) ? model : null;

    private void PrepareTextures()
    {
        this.TexturesItems.BindItems(_projectTextureRows, CreateProjectTextureRow,
            static item => item.Id,
            (row, item) => ((TextureActionRow)row).Present(item, item.Id == _shownProjectTexture?.Id));
        this.TexturesPanel.ObservePropertyChanged(_textureContext, (_, change) =>
        {
            if (change.PropertyName is null or "" or nameof(IEditorTexturesModel.IsAvailable) or nameof(IEditorTexturesModel.IsOpen) or
                nameof(IEditorTexturesModel.Selected) or nameof(IEditorTexturesModel.Items) or nameof(IEditorTexturesModel.StatusText) or
                nameof(IEditorTexturesModel.CanSelect) or nameof(IEditorTexturesModel.CanEditName) or nameof(IEditorTexturesModel.CanEditSource))
                SynchronizeTextures();
        }, SynchronizeTextures, UiSynchronization.AfterTreeChange);
    }

    private Element CreateProjectTextureRow(InspectorTexture item) =>
        new TextureActionRow(item, item.Id == _shownProjectTexture?.Id, row =>
        {
            if (CurrentTextures is { CanSelect: true } current && current.Items.Any(candidate => candidate.Id == row.Id))
                current.Select(row.Id);
        });

    private void SynchronizeTextures()
    {
        var model = _textureContext.DataContext;
        this.TexturesPanel.IsVisible = model?.IsAvailable == true;
        this.TexturesHeader.Expanded = model?.IsOpen == true;
        var status = this.TexturesStatus;
        status.Text = model?.StatusText.ReplaceLineEndings("\n") ?? "";
        status.IsVisible = status.Text.Length != 0;
        var items = model?.Items;
        var selected = model?.Selected;
        var rows = this.TexturesItems;
        var selectionChanged = selected?.Id != _shownProjectTexture?.Id;
        var metadataChanged = !Equals(selected, _shownProjectTexture);
        _shownProjectTexture = selected;
        rows.IsEnabled = model?.CanSelect == true;
        if (!ReferenceEquals(_shownProjectTextures, items))
        {
            _shownProjectTextures = items;
            _projectTextureRows.Clear();
            if (items != null) _projectTextureRows.AddRange(items);
            rows.RefreshItems();
        }
        if (selectionChanged)
            for (var i = 0; i < rows.Items.Count; i++)
            {
                var row = (TextureActionRow)rows.Items[i];
                row.Highlight(row.Id == selected?.Id);
            }
        this.TexturesEmpty.IsVisible = _projectTextureRows.Count == 0 && status.Text.Length == 0;
        this.TexturesList.IsVisible = _projectTextureRows.Count != 0;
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

    private sealed class TextureActionRow : View
    {
        private InspectorTexture _item;
        private bool _selected;
        private Button? _button;

        internal Guid Id => _item.Id;

        internal TextureActionRow(InspectorTexture item, bool selected, Action<InspectorTexture> select)
        {
            _item = item;
            _selected = selected;
            Content(ui => ui.Button().SemanticId($"{TexturePrefix}.item.{item.Id:N}").OnClick(() => select(_item)).Configure(button =>
            {
                button.Style = EditorInspectorViewStyle.MaterialRowAction;
                _button = button;
                Present(_item, _selected);
            }));
        }

        internal void Present(InspectorTexture item, bool selected)
        {
            _item = item;
            _selected = selected;
            if (_button == null) return;
            _button.Value = $"{item.Name.ReplaceLineEndings(" ")} · {item.Width} × {item.Height} · {item.Id.ToString("N")[..8]}";
            _button.AccessibleName = _button.Value;
            _button.Tone = selected ? ControlTone.Accent : ControlTone.Neutral;
        }

        internal void Highlight(bool selected)
        {
            if (_selected == selected) return;
            _selected = selected;
            if (_button != null) _button.Tone = selected ? ControlTone.Accent : ControlTone.Neutral;
        }
    }
}
