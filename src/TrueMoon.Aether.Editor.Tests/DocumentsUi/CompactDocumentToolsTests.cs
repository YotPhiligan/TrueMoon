using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Argentis;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests.DocumentsUi;

public sealed class CompactDocumentToolsTests
{
    private const string ToolsId = "editor.document.tools";
    private const string DecisionId = "editor.document.decision";
    private const string SceneId = "test.scene";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OpenPrompt_EscapeOrOutsideClickDismissesAndRestoresFocus(bool outsideClick)
    {
        using var owner = new DocumentUiFixture();
        using var model = new EditorDocumentViewModel(owner.Commands);
        var tools = new EditorDocumentView(model, new EditorDocumentViewStyle(), compactHeader: true);
        var sceneClicks = 0;
        var scene = new Button("Scene").SemanticId(SceneId).OnClick(() => sceneClicks++);
        using var layout = Layout(tools, scene);
        using var ui = DocumentUiFixture.Ui(layout);
        var input = new SemanticUiInput(ui);
        ui.Update();
        ui.Focus(scene);
        model.Request(DocumentCommand.Open);
        input.Drain();
        Assert.True(tools.PathInput.IsFocused);

        if (outsideClick)
        {
            var x = scene.Bounds.X + 4;
            var y = scene.Bounds.Y + 4;
            Assert.False(tools.Bounds.Contains(x, y));
            input.Send(SceneId, new(InputKind.PointerDown, x, y), interceptedBy: ToolsId);
            input.Send(SceneId, new(InputKind.PointerUp, x, y), handled: false);
        }
        else input.Send("editor.document.path", new(InputKind.KeyDown, Key: UiKey.Escape), interceptedBy: ToolsId);

        Assert.Null(model.PathRequest);
        Assert.False(tools.IsVisible);
        Assert.True(input.IsFocused(SceneId));
        Assert.Equal(0, sceneClicks);
        Assert.Empty(owner.Store.Reads);
        Assert.Empty(owner.Store.Writes);
    }

    [Fact]
    public void IdleTools_HaveNoDocumentBandAndOpeningOrClosingPromptKeepsSceneAndRetainedControls()
    {
        using var owner = new DocumentUiFixture(); using var model = new EditorDocumentViewModel(owner.Commands);
        var tools = new EditorDocumentView(model, new EditorDocumentViewStyle(), compactHeader: true);
        var scene = new TextBox { Value = "scene input" }; using var layout = Layout(tools, scene); using var ui = DocumentUiFixture.Ui(layout); ui.Update();
        Assert.True(tools.CompactHeader); Assert.False(tools.IsVisible); Assert.Equal(default, tools.Bounds);
        Assert.Equal(new Rect(0, 0, 1280, 800), scene.Bounds); Assert.False(tools.PathInput.IsDisposed);
        var tree = DocumentUiFixture.Tree(tools).ToArray(); var body = scene.Bounds;
        ui.Focus(scene); model.Request(DocumentCommand.Open); ui.Update();
        Assert.True(tools.IsVisible); Assert.True(tools.PathInput.IsFocused); Assert.True(tools.Actions.IsVisible);
        Assert.Equal(body, scene.Bounds); Assert.Equal(8, tools.Bounds.Y); Assert.InRange(tools.Bounds.Height, 1, 300);
        Assert.DoesNotContain(DocumentUiFixture.Tree(tools), element =>
            element.SemanticId?.StartsWith("editor.document.command.", StringComparison.Ordinal) == true);
        DocumentUiFixture.Click(ui, tools.CancelPath); ui.Update();
        Assert.False(tools.IsVisible); Assert.True(scene.IsFocused); Assert.Equal(body, scene.Bounds);
        Assert.Equal(tree, DocumentUiFixture.Tree(tools).ToArray()); Assert.Empty(owner.Store.Reads);
    }

    [Fact]
    public void OpenPrompt_ConfirmsEditedUnicodePathOnceAndThemeChangePreservesSelectionAndFocus()
    {
        using var owner = new DocumentUiFixture(); using var model = new EditorDocumentViewModel(owner.Commands);
        var tools = new EditorDocumentView(model, new EditorDocumentViewStyle(), compactHeader: true);
        var scene = new TextBox { Value = "scene" }; using var layout = Layout(tools, scene); using var ui = DocumentUiFixture.Ui(layout); ui.Update();
        ui.Focus(scene); model.Request(DocumentCommand.Open); ui.Update();
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        ui.HandleInput(new(InputKind.Text, Text: "Сцена с пробелом.aetherscene"));
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true)); var selection = tools.PathInput.SelectionLength;
        var path = tools.PathInput; var viewport = scene.Bounds; var tree = DocumentUiFixture.Tree(tools).ToArray();
        ui.SetTheme(Theme.Light); tools.WithViewStyle(new EditorDocumentViewStyle()); ui.Update();
        Assert.True(path.IsFocused); Assert.Equal(selection, path.SelectionLength);
        Assert.Equal(tree, DocumentUiFixture.Tree(tools).ToArray()); Assert.Same(path, tools.PathInput);
        Assert.Equal("Сцена с пробелом.aetherscene", model.PathDraft); Assert.Equal(Theme.Light.PanelBackdrop, tools.Backdrop);
        Assert.Same(Theme.Light.PanelShadow, tools.Shadow);
        DocumentUiFixture.Click(ui, tools.ConfirmPath); owner.Complete(); model.Refresh(); ui.Update();
        Assert.EndsWith("Сцена с пробелом.aetherscene", Assert.Single(owner.Store.Reads));
        Assert.False(tools.IsVisible); Assert.True(scene.IsFocused); Assert.Equal(viewport, scene.Bounds);
        Assert.Equal("Сцена с пробелом.aetherscene", path.Value); Assert.False(path.IsDisposed);
    }

    [Fact]
    public void OpenPrompt_RechecksAvailabilityAndRetriesFocusAfterAdmissionReturns()
    {
        using var owner = new DocumentUiFixture(); using var model = new EditorDocumentViewModel(owner.Commands);
        var tools = new EditorDocumentView(model, new EditorDocumentViewStyle(), compactHeader: true);
        var scene = new TextBox { Value = "scene" };
        using var layout = Layout(tools, scene); using var ui = DocumentUiFixture.Ui(layout); ui.Update(); ui.Focus(scene);
        model.Request(DocumentCommand.Open); ui.Update(); Assert.True(tools.ConfirmPath.IsEnabled);
        owner.RuntimeIdle = false; model.Refresh(); ui.Update();
        Assert.False(tools.ConfirmPath.IsEnabled); Assert.False(tools.PathInput.IsEnabled);
        Assert.Same(scene, ui.FocusedElement);
        DocumentUiFixture.Click(ui, tools.ConfirmPath); Assert.Empty(owner.Store.Reads); Assert.Equal(DocumentCommand.Open, model.PathRequest);
        owner.RuntimeIdle = true; model.Refresh(); ui.Update();
        Assert.True(tools.ConfirmPath.IsEnabled); Assert.Same(tools.PathInput, ui.FocusedElement);
        DocumentUiFixture.Click(ui, tools.ConfirmPath); owner.Complete(); model.Refresh(); ui.Update();
        Assert.Single(owner.Store.Reads); Assert.False(tools.IsVisible);
    }

    [Fact]
    public void UnsavedDecision_StaysVisibleWithSafeCancelFocusAndCannotBeDismissedAsAnOrdinaryPrompt()
    {
        using var owner = new DocumentUiFixture(); owner.Run(DocumentCommand.New);
        using var model = new EditorDocumentViewModel(owner.Commands);
        var tools = new EditorDocumentView(model, new EditorDocumentViewStyle(), compactHeader: true);
        var sceneClicks = 0;
        var scene = new Button("Scene").SemanticId(SceneId).OnClick(() => sceneClicks++);
        using var layout = Layout(tools, scene); using var ui = DocumentUiFixture.Ui(layout); ui.Update();
        var input = new SemanticUiInput(ui);
        ui.Focus(scene); model.Request(DocumentCommand.Close); owner.Decision(); model.Refresh(); ui.Update();
        var original = model.Document!.Content;
        Assert.True(tools.IsVisible); Assert.True(tools.Decision.IsVisible); Assert.True(tools.CancelChoice.IsFocused);
        Assert.False(tools.Actions.IsVisible); Assert.False(tools.DismissTools.IsVisible); Assert.True(model.NeedsSavePath);
        var x = scene.Bounds.X + 4; var y = scene.Bounds.Y + 4;
        Assert.False(tools.Bounds.Contains(x, y));
        input.Send(SceneId, new(InputKind.PointerDown, x, y), interceptedBy: ToolsId);
        input.Send(SceneId, new(InputKind.PointerUp, x, y), handled: false);
        Assert.True(model.AwaitingDecision); Assert.True(tools.CancelChoice.IsFocused);
        Assert.Equal(0, sceneClicks);
        model.CancelPath(); ui.Update(); Assert.True(tools.IsVisible); Assert.True(model.AwaitingDecision); Assert.Same(original, model.Document!.Content);
        Tab(tools.SavePathInput);
        Tab(tools.SaveChoice);
        Tab(tools.DiscardChoice);
        Tab(tools.CancelChoice);
        Tab(tools.DiscardChoice, backward: true);
        input.Send(DecisionId, new(InputKind.KeyDown, Key: UiKey.Escape), interceptedBy: DecisionId);
        owner.Complete(); model.Refresh(); ui.Update();
        Assert.False(tools.IsVisible); Assert.True(scene.IsFocused); Assert.Same(original, model.Document!.Content);
        Assert.True(model.Document.IsDirty); Assert.Empty(owner.Store.Writes);

        void Tab(Element expected, bool backward = false)
        {
            Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Tab, Shift: backward)).Handled);
            Assert.Same(expected, ui.FocusedElement);
        }
    }

    [Fact]
    public void CompactShortcuts_RequestSaveDestinationAndEscapeCancelsWithoutWriting()
    {
        using var owner = new DocumentUiFixture(); owner.Run(DocumentCommand.New);
        using var model = new EditorDocumentViewModel(owner.Commands);
        var tools = new EditorDocumentView(model, new EditorDocumentViewStyle(), compactHeader: true);
        using var ui = DocumentUiFixture.Ui(tools); ui.Update();
        model.Request(DocumentCommand.Open); ui.Update();
        Assert.True(tools.PathInput.IsFocused);
        Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.S, Control: true)).Handled); ui.Update();
        Assert.Equal(DocumentCommand.Save, model.PathRequest); Assert.True(tools.IsVisible); Assert.Empty(owner.Store.Writes);
        Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape)).Handled); ui.Update();
        Assert.False(tools.IsVisible); Assert.Null(model.PathRequest); Assert.True(model.Document!.IsDirty); Assert.Empty(owner.Store.Writes);
        Assert.False(ui.HandleInput(new(InputKind.KeyUp, Key: UiKey.Escape)).Handled);
    }

    [Fact]
    public void EditorRoot_ForwardsSaveAndEscapeWhileItsRetainedDocumentToolsAreHidden()
    {
        using var owner = new DocumentUiFixture(); owner.Run(DocumentCommand.New);
        using var documents = new EditorDocumentViewModel(owner.Commands);
        using var model = new EditorViewModel(new(new("empty", 0, [])), new((_, _) => Task.CompletedTask, CancellationToken.None), documents);
        var view = new EditorView(model, new EditorViewStyle(), new()
        {
            CompactHeader = true,
            Documents = new(new Factory<EditorDocumentView>(() => new(documents, new EditorDocumentViewStyle(), compactHeader: true)))
        });
        using var ui = DocumentUiFixture.Ui(view); ui.Update();
        var tools = view.FindDocuments()!; var viewport = view.Canvas.Bounds;
        Assert.False(tools.IsVisible);
        Assert.DoesNotContain(ui.CaptureSemantics().Nodes, node => node.Id == "editor.toolbar");
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.S, Control: true)); ui.Update();
        Assert.Equal(DocumentCommand.Save, documents.PathRequest); Assert.True(tools.IsVisible); Assert.Empty(owner.Store.Writes);
        Assert.Equal(tools.Bounds, tools.Parent!.ChildClipBounds);
        Assert.True(tools.PathInput.IsFocused);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape)); ui.Update();
        Assert.Null(documents.PathRequest); Assert.False(tools.IsVisible); Assert.Equal(viewport, view.Canvas.Bounds);
        Assert.True(documents.Document!.IsDirty); Assert.Empty(owner.Store.Writes);
    }

    [Fact]
    public void DisposingHiddenCompactTools_DetachesBindingsAndKeepsBorrowedModelAndDocumentUsable()
    {
        using var owner = new DocumentUiFixture(); using var model = new EditorDocumentViewModel(owner.Commands);
        var tools = new EditorDocumentView(model, new EditorDocumentViewStyle(), compactHeader: true);
        var ui = DocumentUiFixture.Ui(tools); ui.Update(); Assert.False(tools.IsVisible);
        var path = tools.PathInput; var draft = path.Value;
        var confirm = tools.ConfirmPath; var cancel = tools.CancelPath; var dismiss = tools.DismissTools;
        ui.Dispose();
        Assert.True(tools.IsDisposed); Assert.True(path.IsDisposed); Assert.True(confirm.IsDisposed); Assert.True(cancel.IsDisposed);
        Assert.True(dismiss.IsDisposed);
        model.PathDraft = "borrowed.aetherscene"; model.Request(DocumentCommand.Open); model.ConfirmPath(); owner.Complete(); model.Refresh();
        Assert.Equal(draft, path.Value); Assert.NotNull(model.Document!.Content); Assert.Equal(0, owner.Store.Disposals); Assert.Equal(0, owner.RuntimeStops);
    }

    private static EditorLayout Layout(EditorDocumentView tools, Element scene) =>
        new(tools, new Panel { IsVisible = false }, scene, new Panel { IsVisible = false }, new Panel(), overlayChrome: true);
}
