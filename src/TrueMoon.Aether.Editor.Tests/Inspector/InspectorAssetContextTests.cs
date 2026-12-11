using System.Numerics;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.Tests.Editing;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Tooling.Documents;
using TrueMoon.Aether.Tooling.Preview;
using TrueMoon.Aether.Tooling.Scenes;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Styling;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests.Inspector;

public sealed class InspectorAssetContextTests
{
    [Theory]
    [InlineData("materials", "name", "Before", "Kept draft", "Redo draft")]
    [InlineData("materials", "r", "0.1", "0.2", "0.3")]
    [InlineData("materials", "g", "0.1", "0.2", "0.3")]
    [InlineData("materials", "b", "0.1", "0.2", "0.3")]
    [InlineData("textures", "name", "Before", "Kept draft", "Redo draft")]
    [InlineData("textures", "path", "before.png", "kept.png", "redo.png")]
    [InlineData("meshes", "name", "Before", "Kept draft", "Redo draft")]
    public void ReplacingAssetModelWithIdenticalDraftClearsRetainedFieldHistory(
        string panel, string key, string before, string draft, string redo)
    {
        var id = DocumentData.Id(120);
        using var original = new AssetFixture(panel, id);
        using var replacement = new AssetFixture(panel, id);
        var oldField = original.Field(panel, key);
        var newField = replacement.Field(panel, key);
        oldField.Write(before);
        newField.Write(draft);
        var view = EditorInspectorView.Create(original.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view);
        var input = new SemanticUiInput(ui);
        var fieldId = $"editor.{panel}.{key}";
        var editor = input.Control(fieldId);
        ui.Focus(editor);
        Edit(draft);
        Edit(redo);
        Assert.Equal(redo, oldField.Read());
        Press(UiKey.Z);
        Assert.Equal(draft, oldField.Read());
        Press(UiKey.A);
        var document = (editor as RichTextEditor)?.Document;

        view.DataContext = replacement.Model;
        Assert.Same(editor, input.Control(fieldId));
        Assert.True(input.IsFocused(fieldId));
        if (editor is RichTextEditor rich)
        {
            Assert.Same(document, rich.Document);
            Assert.Equal(draft, rich.SelectedText);
        }
        else Assert.Equal(draft.Length, Assert.IsType<TextBox>(editor).SelectionLength);

        Press(UiKey.Z);
        Assert.Equal(draft, newField.Read());
        Press(UiKey.Y);
        Assert.Equal(draft, newField.Read());
        Assert.Equal(draft, TextOf(editor));
        Assert.Equal(draft, oldField.Read());

        void Edit(string text)
        {
            Press(UiKey.A);
            input.Send(fieldId, new(InputKind.Text, Text: text));
        }

        void Press(UiKey key) => input.Send(fieldId, new(InputKind.KeyDown, Key: key, Control: true));
    }

    [Theory]
    [InlineData("materials", "name", "Before", "New draft")]
    [InlineData("materials", "r", "0.1", "0.2")]
    [InlineData("materials", "g", "0.1", "0.2")]
    [InlineData("materials", "b", "0.1", "0.2")]
    [InlineData("textures", "name", "Before", "New draft")]
    [InlineData("textures", "path", "before.png", "new.png")]
    [InlineData("meshes", "name", "Before", "New draft")]
    public void ReorderingAssetCatalogKeepsEditorFocusAndLocalHistory(string panel, string key, string before, string draft)
    {
        var selected = DocumentData.Id(120);
        var other = DocumentData.Id(121);
        using var fixture = new AssetFixture(panel, selected, (other, "Z other"));
        var field = fixture.Field(panel, key);
        field.Write(before);
        var view = EditorInspectorView.Create(fixture.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view);
        var input = new SemanticUiInput(ui);
        var fieldId = $"editor.{panel}.{key}";
        var editor = input.Control(fieldId);
        Assert.Equal(new[] { selected, other }, fixture.CatalogIds(panel));
        var rowId = $"editor.{panel}.item.{other:N}";
        var row = input.Control(rowId);
        ui.Focus(editor);
        input.Send(fieldId, new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        input.Send(fieldId, new(InputKind.Text, Text: draft));
        Assert.Equal(draft, field.Read());

        fixture.PublishCatalog(panel, [(selected, "B selected"), (other, "A other")], new("reordered"));
        fixture.Model.Refresh(null);
        Assert.Equal(new[] { other, selected }, fixture.CatalogIds(panel));
        Assert.Equal(selected, fixture.SelectedId(panel));
        Assert.Same(row, input.Control(rowId));
        Assert.Same(editor, input.Control(fieldId));
        Assert.True(input.IsFocused(fieldId));
        Assert.Equal(draft, TextOf(editor));

        input.Send(fieldId, new(InputKind.KeyDown, Key: UiKey.Z, Control: true));
        Assert.Equal(before, field.Read());
        input.Send(fieldId, new(InputKind.KeyDown, Key: UiKey.Y, Control: true));
        Assert.Equal(draft, field.Read());
    }

    [Theory]
    [InlineData("materials", "name", "Original material", "New material", "Edited material")]
    [InlineData("materials", "r", "0.1", "0.2", "0.3")]
    [InlineData("materials", "g", "0.1", "0.2", "0.3")]
    [InlineData("materials", "b", "0.1", "0.2", "0.3")]
    [InlineData("textures", "name", "Original texture", "New texture", "Edited texture")]
    [InlineData("textures", "path", "original.png", "new.png", "edited.png")]
    [InlineData("meshes", "name", "Original mesh", "New mesh", "Edited mesh")]
    public void MatchingAssetAndFieldRetainEditorFocusAndSwitchDraftSubscriptions(
        string panel, string key, string originalDraft, string replacementDraft, string editedDraft)
    {
        var id = DocumentData.Id(120);
        using var original = new AssetFixture(panel, id);
        using var replacement = new AssetFixture(panel, id);
        var oldField = original.Field(panel, key);
        var newField = replacement.Field(panel, key);
        oldField.Write(originalDraft);
        newField.Write(replacementDraft);
        var oldBaseline = DocumentUiFixture.Subscribers(oldField.Source);
        var newBaseline = DocumentUiFixture.Subscribers(newField.Source);
        var view = EditorInspectorView.Create(original.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view);
        ui.Update();
        var semanticId = $"editor.{panel}.{key}";
        var editor = DocumentUiFixture.Tree(view).Single(element => element.SemanticId == semanticId);
        ui.Focus(editor);
        Assert.Equal(originalDraft, TextOf(editor));
        Assert.True(DocumentUiFixture.Subscribers(oldField.Source) > oldBaseline);
        oldField.Write(editedDraft); // Leave an old notification queued while the model is replaced.

        view.DataContext = replacement.Model;
        Assert.Equal(oldBaseline, DocumentUiFixture.Subscribers(oldField.Source));
        Assert.True(DocumentUiFixture.Subscribers(newField.Source) > newBaseline);
        Assert.Equal(replacementDraft, TextOf(editor));
        Assert.False(ui.HandleInput(new(InputKind.Text, Text: "x")).Handled);
        ui.Update();
        Assert.Same(editor, DocumentUiFixture.Tree(view).Single(element => element.SemanticId == semanticId));
        Assert.Same(editor, ui.FocusedElement);
        Assert.Equal(replacementDraft, TextOf(editor));

        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        Assert.True(ui.HandleInput(new(InputKind.Text, Text: editedDraft)).Handled);
        Assert.Equal(editedDraft, newField.Read());
        Assert.Equal(editedDraft, oldField.Read());
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        Assert.True(ui.HandleInput(new(InputKind.Text, Text: replacementDraft)).Handled);
        Assert.Equal(replacementDraft, newField.Read());
        Assert.Equal(editedDraft, oldField.Read());

        ui.Dispose();
        Assert.Equal(newBaseline, DocumentUiFixture.Subscribers(newField.Source));
        Assert.Equal(oldBaseline, DocumentUiFixture.Subscribers(oldField.Source));
    }

    [Theory]
    [InlineData("materials")]
    [InlineData("textures")]
    [InlineData("meshes")]
    public void DifferentAssetMovesFocusToItsPanelHeader(string panel)
    {
        using var original = new AssetFixture(panel, DocumentData.Id(120));
        using var replacement = new AssetFixture(panel, DocumentData.Id(121));
        var view = EditorInspectorView.Create(original.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view);
        ui.Update();
        var editor = DocumentUiFixture.Tree(view).Single(element => element.SemanticId == $"editor.{panel}.name");
        ui.Focus(editor);

        view.DataContext = replacement.Model;
        ui.Update();
        Assert.Equal($"editor.{panel}", ui.FocusedElement?.SemanticId);
    }

    [Theory]
    [InlineData("materials")]
    [InlineData("textures")]
    [InlineData("meshes")]
    public void CatalogRowsKeepFocusAndSelectReplacementModelWhenAssetOrderChanges(string panel)
    {
        var removedId = DocumentData.Id(120);
        var targetId = DocumentData.Id(121);
        var replacementSelection = DocumentData.Id(130);
        using var original = new AssetFixture(panel, removedId, (targetId, "Z target"));
        using var replacement = new AssetFixture(panel, replacementSelection, (targetId, "A target"));
        var view = EditorInspectorView.Create(original.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view);
        ui.Update();
        var semantic = new SemanticUiInput(ui);
        var target = Row(targetId);
        var removed = Row(removedId);
        var retainedRow = target.Parent;
        var list = retainedRow!.Parent!;
        Assert.Contains("Z target", target.Value);
        Assert.True(target.Bounds.Y > removed.Bounds.Y);
        ui.Focus(target);
        var bounds = semantic.Node(RowId(targetId)).VisibleBounds;
        Assert.True(bounds.Width > 0 && bounds.Height > 0);

        view.DataContext = replacement.Model;
        Assert.True(list.IsInputBlocked);
        Assert.Contains("Z target", target.Value);
        var staleClick = new UiInput(InputKind.PointerDown, bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        Assert.True(ui.HandleInput(staleClick).Handled);
        Assert.True(ui.HandleInput(staleClick with { Kind = InputKind.PointerUp }).Handled);
        ActivateFocusedRow();
        Assert.Equal(removedId, original.SelectedId(panel));
        Assert.Equal(replacementSelection, replacement.SelectedId(panel));
        ui.Update();

        Assert.False(list.IsInputBlocked);
        Assert.Same(target, Row(targetId));
        Assert.Same(retainedRow, target.Parent);
        Assert.Same(target, ui.FocusedElement);
        Assert.True(removed.IsDisposed);
        Assert.Contains("A target", target.Value);
        Assert.Equal(target.Value, target.AccessibleName);
        Assert.True(target.Bounds.Y < Row(replacementSelection).Bounds.Y);

        ActivateFocusedRow();
        ui.Update();
        Assert.Equal(removedId, original.SelectedId(panel));
        Assert.Equal(targetId, replacement.SelectedId(panel));
        Assert.Equal(ControlTone.Accent, target.Tone);
        Assert.Equal(ControlTone.Neutral, Row(replacementSelection).Tone);

        string RowId(Guid id) => $"editor.{panel}.item.{id:N}";
        Button Row(Guid id) => Assert.IsType<Button>(semantic.Control(RowId(id)));

        void ActivateFocusedRow()
        {
            ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter));
            ui.HandleInput(new(InputKind.KeyUp, Key: UiKey.Enter));
        }
    }

    [Theory]
    [InlineData("textures", "name", "Old draft", "Replacement draft", "Pending old draft", "Current draft")]
    [InlineData("materials", "name", "Old draft", "Replacement draft", "Pending old draft", "Current draft")]
    [InlineData("materials", "r", "0.1", "0.2", "0.3", "0.4")]
    [InlineData("meshes", "name", "Old draft", "Replacement draft", "Pending old draft", "Current draft")]
    public void ReplacingAssetPanelWithinSameInspectorKeepsEditorAndUnsubscribesOnDetach(
        string panel, string field, string originalDraft, string replacementDraft, string pendingDraft, string currentDraft)
    {
        var id = DocumentData.Id(120);
        using var original = new AssetFixture(panel, id);
        using var replacement = new AssetFixture(panel, id);
        using var fixture = new InspectorFixture();
        using var model = new ReplaceableAssetPanelModel(fixture, panel) { Source = original.Model };
        var oldField = original.Field(panel, field);
        var newField = replacement.Field(panel, field);
        oldField.Write(originalDraft);
        newField.Write(replacementDraft);
        var oldBaseline = DocumentUiFixture.Subscribers(oldField.Source);
        var newBaseline = DocumentUiFixture.Subscribers(newField.Source);
        var inspectorBaseline = DocumentUiFixture.Subscribers(model);
        using var view = EditorInspectorView.Create(model, new EditorInspectorViewStyle());
        var host = new Panel().WithChildren(view);
        using var ui = InspectorFixture.Ui(host);
        ui.Update();

        var input = new SemanticUiInput(ui);
        var editorId = $"editor.{panel}.{field}";
        var rowId = $"editor.{panel}.item.{id:N}";
        var row = input.Control(rowId);
        var editor = input.Control(editorId);
        Assert.True(DocumentUiFixture.Subscribers(model) > inspectorBaseline);
        ui.Focus(editor);
        oldField.Write(pendingDraft);
        model.Source = replacement.Model;
        Assert.False(ui.HandleInput(new(InputKind.Text, Text: "stale")).Handled);
        Assert.Equal(pendingDraft, oldField.Read());
        Assert.Equal(replacementDraft, newField.Read());

        ui.Update();
        Assert.Same(row, input.Control(rowId));
        Assert.Same(editor, input.Control(editorId));
        Assert.Same(editor, ui.FocusedElement);
        Assert.Equal(replacementDraft, TextOf(editor));
        Assert.Equal(oldBaseline, DocumentUiFixture.Subscribers(oldField.Source));
        Assert.True(DocumentUiFixture.Subscribers(newField.Source) > newBaseline);
        input.Send(editorId, new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        input.Send(editorId, new(InputKind.Text, Text: currentDraft));
        Assert.Equal(currentDraft, newField.Read());
        Assert.Equal(pendingDraft, oldField.Read());

        model.Source = null;
        ui.Update();
        Assert.Equal(newBaseline, DocumentUiFixture.Subscribers(newField.Source));
        Assert.DoesNotContain(DocumentUiFixture.Tree(view), element => element.SemanticId == rowId);
        model.Source = replacement.Model;
        ui.Update();
        Assert.Same(editor, input.Control(editorId));
        Assert.Equal(currentDraft, TextOf(editor));

        model.Source = original.Model;
        Assert.True(host.Items.Remove(view));
        Assert.Equal(inspectorBaseline, DocumentUiFixture.Subscribers(model));
        Assert.Equal(newBaseline, DocumentUiFixture.Subscribers(newField.Source));
        Assert.Equal(oldBaseline, DocumentUiFixture.Subscribers(oldField.Source));
        ui.Update();
        Assert.Equal(oldBaseline, DocumentUiFixture.Subscribers(oldField.Source));
        host.Add(view);
        ui.Update();
        Assert.Same(editor, input.Control(editorId));
        Assert.Equal(pendingDraft, TextOf(editor));
    }

    private static string TextOf(Element editor) => editor is RichTextEditor text ? text.Text : Assert.IsType<TextBox>(editor).Value;

    private sealed class ReplaceableAssetPanelModel(InspectorFixture fixture, string panel)
        : EditorInspectorViewModel(fixture.Owner.Commands, fixture.Preview), IEditorInspectorViewModel
    {
        private readonly string _propertyName = panel switch
        {
            "materials" => nameof(IEditorInspectorViewModel.Materials),
            "textures" => nameof(IEditorInspectorViewModel.Textures),
            "meshes" => nameof(IEditorInspectorViewModel.Meshes),
            _ => throw new ArgumentOutOfRangeException(nameof(panel))
        };
        private EditorInspectorViewModel? _source;
        internal EditorInspectorViewModel? Source
        {
            get => _source;
            set => SetProperty(ref _source, value, _propertyName);
        }

        IEditorMaterialsModel? IEditorInspectorViewModel.Materials =>
            _propertyName == nameof(IEditorInspectorViewModel.Materials) ? Source?.Materials : Materials;
        IEditorTexturesModel? IEditorInspectorViewModel.Textures =>
            _propertyName == nameof(IEditorInspectorViewModel.Textures) ? Source?.Textures : Textures;
        IEditorMeshesModel? IEditorInspectorViewModel.Meshes =>
            _propertyName == nameof(IEditorInspectorViewModel.Meshes) ? Source?.Meshes : Meshes;
    }

    private sealed class AssetFixture : IDisposable
    {
        private readonly DocumentUiFixture _owner = new(materialCatalog: true,
            createTextureCatalog: project => new(project, AetherEditorConfigurationExtensions.DecodeProjectTexture),
            createMeshCatalog: project => new(project));
        private readonly EditorPreview _preview = new((scene, _) => Task.FromResult(EditingFixture.Receipt(scene)), () => Task.CompletedTask);
        internal EditorInspectorViewModel Model { get; }

        internal AssetFixture(string panel, Guid id, (Guid Id, string Name)? additional = null)
        {
            PublishCatalog("materials", CatalogRows("materials", 122, "Material"), null);
            PublishCatalog("textures", CatalogRows("textures", 123, "Texture"), null);
            PublishCatalog("meshes", CatalogRows("meshes", 124, "Mesh"), null);
            Model = new(_owner.Commands, _preview);
            Model.Refresh(null);
            switch (panel)
            {
                case "materials": Model.Materials.IsOpen = true; Model.Materials.Open(id); break;
                case "textures": Model.Textures.IsOpen = true; Model.Textures.Select(id); break;
                case "meshes": Model.Meshes.IsOpen = true; Model.Meshes.Select(id); break;
            }

            (Guid Id, string Name)[] CatalogRows(string kind, int fallback, string name)
            {
                if (panel != kind) return [(DocumentData.Id(fallback), name)];
                return additional is { } other ? [(id, "B selected"), other] : [(id, name)];
            }
        }

        internal void PublishCatalog(string panel, (Guid Id, string Name)[] rows, SceneFileStamp? stamp)
        {
            var project = _owner.Files.Project.Description.Id;
            var hash = RenderContentHash.Parse(new string('a', 64));
            switch (panel)
            {
                case "materials":
                    _owner.Document.PublishMaterialCatalog(new(project, rows.Select(asset =>
                        new ProjectMaterial(asset.Id, asset.Name, Vector3.One, null)).ToArray(), stamp));
                    break;
                case "textures":
                    _owner.Document.PublishTextureCatalog(new(project, rows.Select(asset =>
                        new ProjectTexture(asset.Id, asset.Name, "texture.png", hash, 2, 2)).ToArray(), stamp));
                    break;
                case "meshes":
                    _owner.Document.PublishMeshCatalog(new(project, rows.Select((asset, index) =>
                        CreateMesh(asset.Id, asset.Name, 200 + 10 * index)).ToArray(), stamp));
                    break;
                default: throw new InvalidOperationException("Unknown panel in the asset test fixture.");
            }

            ProjectMesh CreateMesh(Guid meshId, string name, int seed)
            {
                var source = new ProjectMeshSource(DocumentData.Id(seed), "model.gltf", DocumentData.Id(seed + 1), "mesh", 1,
                    hash.ToString(), hash.ToString(), hash);
                var material = new ProjectMeshDefaultMaterial(DocumentData.Id(seed + 2),
                    new OpaqueUnlitMaterialDefinition(Vector3.One).Revision, Vector3.One, null);
                var slot = new ProjectMeshSlot(DocumentData.Id(seed + 3), "Main", material.Id);
                var mesh = new ProjectMesh(meshId, name, DocumentData.Id(seed + 4), hash, hash, hash, false,
                    new(Vector3.Zero, Vector3.One), [slot], [material], [], source);
                var binding = new MaterialBindingSetDefinition(mesh.MeshKey(project), [new(slot.Id, material.Key(project))]);
                return mesh with { DefaultBindingRevision = binding.Revision };
            }
        }

        internal Guid? SelectedId(string panel) => panel switch
        {
            "materials" => Model.Materials.SelectedMaterialId,
            "textures" => Model.Textures.Selected?.Id,
            "meshes" => Model.Meshes.Selected?.Id,
            _ => throw new InvalidOperationException("Unknown panel in the asset test fixture.")
        };

        internal IEnumerable<Guid> CatalogIds(string panel) => panel switch
        {
            "materials" => Model.Materials.Items.Select(item => item.Id),
            "textures" => Model.Textures.Items.Select(item => item.Id),
            "meshes" => Model.Meshes.Items.Select(item => item.Id),
            _ => throw new InvalidOperationException("Unknown panel in the asset test fixture.")
        };

        internal (Bindable Source, Func<string> Read, Action<string> Write) Field(string panel, string key) => (panel, key) switch
        {
            ("materials", "name") => ((Bindable)Model.Materials, () => Model.Materials.Name, value => Model.Materials.Name = value),
            ("materials", "r") => ((Bindable)Model.Materials, () => Model.Materials.Red, value => Model.Materials.Red = value),
            ("materials", "g") => ((Bindable)Model.Materials, () => Model.Materials.Green, value => Model.Materials.Green = value),
            ("materials", "b") => ((Bindable)Model.Materials, () => Model.Materials.Blue, value => Model.Materials.Blue = value),
            ("textures", "name") => ((Bindable)Model.Textures, () => Model.Textures.Name, value => Model.Textures.Name = value),
            ("textures", "path") => ((Bindable)Model.Textures, () => Model.Textures.SourcePath, value => Model.Textures.SourcePath = value),
            ("meshes", "name") => ((Bindable)Model.Meshes, () => Model.Meshes.Name, value => Model.Meshes.Name = value),
            _ => throw new InvalidOperationException("Unknown field in the asset test fixture.")
        };

        public void Dispose() { Model.Dispose(); _preview.Dispose(); _owner.Dispose(); }
    }
}
