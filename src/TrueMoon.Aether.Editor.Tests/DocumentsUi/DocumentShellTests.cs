using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Editors;
using System.Collections.Concurrent;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Scenes;
using TrueMoon.Aether.Tooling.Editing;
using TrueMoon.Argentis;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests.DocumentsUi;

public sealed class DocumentShellTests
{
    [Fact]
    public void AuthoringWorkspace_PresentsHierarchyResolvedPropertiesAndReturnsToOriginalEmptyWorkspace()
    {
        using var owner = new DocumentUiFixture(); owner.Run(DocumentCommand.Open, "room.aetherscene");
        var initial = new SceneSnapshot("Сцена не открыта", 0, []); var workspace = new EditorWorkspace(initial);
        var scenes = 0; var selections = 0; workspace.SceneChanged += () => scenes++; workspace.SelectionChanged += () => selections++;
        var state = owner.Document.Read().Content!; workspace.SetDocument(state);
        Assert.Equal(2, workspace.EntityCount);
        Assert.Equal(new[] { DocumentData.Parent.Value.ToString("D"), DocumentData.Child.Value.ToString("D") }, workspace.EntityIds);
        Assert.Equal(DocumentData.Parent.Value.ToString("D"), workspace.SelectedId);
        Assert.Equal(state.Document.Id.Value.ToString("D"), workspace.Scene.Id); Assert.Equal(7, workspace.Scene.Revision);
        Assert.Empty(workspace.Scene.CopyEntities()); Assert.Equal((1, 1), (scenes, selections));
        workspace.Select(DocumentData.Child.Value.ToString("D")); var values = workspace.Properties();
        Assert.Equal(DocumentData.Child.Value.ToString("D"), values.Single(x => x.Key == "ID").Value);
        Assert.Equal(DocumentData.Parent.Value.ToString("D"), values.Single(x => x.Key == "Родитель").Value);
        Assert.Equal(DocumentData.Restored.Value.ToString("D"), values.Single(x => x.Key == "Определение").Value);
        Assert.Contains(values, x => x.Key == "x" && x.Value == "4");
        Assert.Contains(values, x => x.Key == "integer" && x.Value == long.MaxValue.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Contains(values, x => x.Key == "nullable" && x.Value == "null");
        Assert.Contains(values, x => x.Key == "flag" && x.Value == "false");
        var text = values.First(x => x.Key == "text").Value;
        Assert.StartsWith("\"room \\\"A\\\"\\n\\t\\\\ / Мир ", text); Assert.EndsWith("\"", text);
        Assert.DoesNotContain("\n", text); Assert.DoesNotContain("\t", text);
        workspace.SetDocument(state); Assert.Equal((1, 2), (scenes, selections)); Assert.Equal(DocumentData.Child.Value.ToString("D"), workspace.SelectedId);
        Assert.Throws<ArgumentException>(() => workspace.Select(Guid.NewGuid().ToString("D"))); Assert.Equal(DocumentData.Child.Value.ToString("D"), workspace.SelectedId);
        workspace.SetDocument(null); Assert.Same(initial, workspace.Scene); Assert.Empty(workspace.EntityIds); Assert.Equal(0, workspace.EntityCount);
        Assert.Null(workspace.SelectedId); Assert.Empty(workspace.Properties()); Assert.Equal((2, 3), (scenes, selections));
    }

    [Fact]
    public void AuthoringWorkspace_DoesNotTruncateLargerScenesIntoLegacyRuntimeProjection()
    {
        var source = DocumentData.Scene(); var entities = Enumerable.Range(1, 130).Select(i => new EntityInstance(new(DocumentData.Id(1000 + i)), DocumentData.Base)).ToArray();
        var scene = new SceneDocument(source.Id, 12, entities, source.Definitions, source.Schemas);
        using var session = DocumentData.Factory().Create(scene); var workspace = new EditorWorkspace(new("empty", 0, []));
        workspace.SetDocument(session.Read()); Assert.Equal(130, workspace.EntityCount); Assert.Equal(130, workspace.EntityIds.Count);
        Assert.Equal(entities.Select(x => x.Id.Value.ToString("D")), workspace.EntityIds); Assert.Empty(workspace.Scene.CopyEntities());
        workspace.Select(entities[^1].Id.Value.ToString("D")); Assert.Equal(entities[^1].Id.Value.ToString("D"), workspace.SelectedId);
        Assert.Contains(workspace.Properties(), pair => pair.Key == "ID" && pair.Value == entities[^1].Id.Value.ToString("D"));
    }

    [Fact]
    public void ShellRefresh_UpdatesOnlyAuthoringPartsKeepsHeaderAndSelectionAndBlocksLegacyCommands()
    {
        using var owner = new DocumentUiFixture(); using var documents = new EditorDocumentViewModel(owner.Commands);
        var workspace = new EditorWorkspace(new("empty", 0, [])); var gameCalls = new ConcurrentQueue<EditorCommand>();
        var gameCommands = new EditorCommands((command, _) => { gameCalls.Enqueue(command); return Task.CompletedTask; }, CancellationToken.None);
        using var model = new EditorViewModel(workspace, gameCommands, documents);
        var view = new EditorView(model, new EditorViewStyle(), new()
        {
            Documents = new(new Factory<EditorDocumentView>(() => new(documents, new EditorDocumentViewStyle())))
        });
        using var ui = DocumentUiFixture.Ui(view);
        ui.SetTheme(ui.Themes.Current with { ReduceMotion = true });
        ui.Update();
        var nested = view.FindDocuments()!; var path = nested.PathInput; var canvas = view.Canvas;
        model.Execute(EditorCommand.Build); DocumentUiFixture.Wait(gameCommands.Pending); Assert.Equal(new[] { EditorCommand.Build }, gameCalls.ToArray());
        owner.Run(DocumentCommand.Open, "room.aetherscene");
        model.Execute(EditorCommand.Build); DocumentUiFixture.Wait(gameCommands.Pending); Assert.Single(gameCalls);
        model.Refresh(new(SessionState.Stopped), EditorWorkspaceTests.Status(GameEditorOperation.Idle, false)); ui.Update();
        var input = new SemanticUiInput(ui);
        var childId = DocumentData.Child.Value.ToString("D");
        var childTarget = UiSemanticId.Create("editor.scene.entity", childId);
        Assert.Equal(2, input.TargetIds("editor.scene.entity").Length);
        Assert.Equal(2, model.EntityCount); Assert.False(model.CanBuild);
        Assert.Contains("2 объектов", model.StatusText);
        Assert.Equal(model.StatusText, input.Node("editor.status.summary").AccessibleName);
        Assert.Equal(owner.Document.Read().Content!.Document.Id.Value.ToString("D"), input.Node("editor.scene.caption").AccessibleName);
        Assert.Same(path, view.FindDocuments()!.PathInput); Assert.Same(canvas, view.Canvas); Assert.True(canvas.Bounds.Height > 0);
        input.MoveTo(childTarget);
        input.Click(childTarget);
        Assert.Equal(childId, model.SelectedId);
        var entityButton = Assert.IsType<Button>(input.Control(childTarget));
        Assert.Equal(ControlTone.Accent, entityButton.Tone);
        var xTarget = UiSemanticId.Create("editor.properties.value", "0.x");
        var field = Assert.IsType<TextBox>(input.Control(xTarget));
        Assert.Equal("4", field.Value);
        owner.Run(DocumentCommand.Save); model.Refresh(new(SessionState.Stopped), EditorWorkspaceTests.Status(GameEditorOperation.Idle, false)); ui.Update();
        Assert.Same(entityButton, input.Control(childTarget)); Assert.Same(field, input.Control(xTarget)); Assert.Same(nested, view.FindDocuments());
        Assert.True(owner.Document.Apply(DocumentData.Edit(7, 81)).Succeeded);
        model.Refresh(new(SessionState.Stopped), EditorWorkspaceTests.Status(GameEditorOperation.Idle, false)); ui.Update();
        Assert.Equal(childId, model.SelectedId); Assert.Same(entityButton, input.Control(childTarget));
        Assert.Contains(model.Properties, x => x.Key == "x" && x.Value == "81");
        Assert.Same(field, input.Control(xTarget)); Assert.Equal("81", field.Value); Assert.False(path.IsDisposed);
        var notifications = 0; model.PropertyChanged += (_, _) => notifications++; model.Dispose(); workspace.SetDocument(null); Assert.Equal(0, notifications);
        Assert.False(owner.Commands.Read().Closed); Assert.False(documents.Document!.IsClosed);
    }

    [Fact]
    public void NullDocumentFactoryProduct_FailsOnAttachWithoutDisposingBorrowedDocumentModel()
    {
        using var owner = new DocumentUiFixture(); using var documents = new EditorDocumentViewModel(owner.Commands);
        using var model = new EditorViewModel(new(new("empty", 0, [])), new((_, _) => Task.CompletedTask, CancellationToken.None), documents);
        using var view = new EditorView(model, new EditorViewStyle(), new()
        {
            Documents = new(new Factory<EditorDocumentView>(() => null!))
        });
        var error = Assert.Throws<InvalidOperationException>(() => { using var ui = DocumentUiFixture.Ui(view); });
        Assert.Equal("A view factory must return a View element implementing the requested contract.", error.Message);
        documents.Refresh(); Assert.True(documents.CanNew); Assert.False(owner.Commands.Read().Closed); Assert.Equal(0, owner.RuntimeStops);
    }
}
