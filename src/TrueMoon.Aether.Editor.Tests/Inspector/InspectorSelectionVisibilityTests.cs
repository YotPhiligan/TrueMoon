using static AetherGuiConsumer.InspectorUiProbe;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Hierarchy;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Editor.UI.Hierarchy;
using TrueMoon.Aether.Scenes;
using TrueMoon.Alloy.Runtime.Semantics;
using TrueMoon.Argentis;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests.Inspector;

public sealed class InspectorSelectionVisibilityTests
{
    private const string InspectorIslandId = "editor.inspector.island";

    [Fact]
    public void Workspace_ClearSelectionIsIdempotentAndSurvivesSameSceneRevisionUntilAnotherSceneIsOpened()
    {
        using var test = new InspectorFixture();
        var workspace = new EditorWorkspace(EditorScene.Demo()); workspace.SetDocument(test.Owner.Document.Read().Content);
        var scene = workspace.Scene; var ids = workspace.EntityIds; var notices = 0;
        workspace.SelectionChanged += () => notices++;
        workspace.ClearSelection(); workspace.ClearSelection();
        Assert.Null(workspace.SelectedId); Assert.Empty(workspace.Properties()); Assert.Same(scene, workspace.Scene);
        Assert.Same(ids, workspace.EntityIds); Assert.Equal(2, workspace.EntityCount); Assert.Equal(1, notices);
        Assert.True(test.Owner.Document.Apply(DocumentData.Edit(7, 25)).Succeeded);
        workspace.SetDocument(test.Owner.Document.Read().Content);
        Assert.Null(workspace.SelectedId); Assert.Empty(workspace.Properties()); Assert.Equal(8, workspace.Scene.Revision);
        var document = test.Owner.Document.Read().Content!.Document;
        var other = new SceneDocument(new(DocumentData.Id(101)), document.Revision, document.Entities, document.Definitions, document.Schemas);
        using var sessions = new DocumentData.Sessions(); using var session = sessions.Create(other);
        workspace.SetDocument(session.Read());
        Assert.Equal(DocumentData.Parent.Value.ToString("D"), workspace.SelectedId); Assert.Equal(2, workspace.EntityCount);
        Assert.NotEmpty(workspace.Properties()); Assert.Equal(other.Id.Value.ToString("D"), workspace.Scene.Id);
    }

    [Fact]
    public void ViewModel_InspectorVisibilityChangesOnlyAcrossEmptyAndSelectedContexts()
    {
        var workspace = new EditorWorkspace(EditorScene.Demo());
        using var model = new EditorViewModel(workspace, new((_, _) => Task.CompletedTask, CancellationToken.None));
        var changes = new List<string?>(); model.PropertyChanged += (_, change) => changes.Add(change.PropertyName);
        Assert.True(model.IsInspectorVisible);
        model.ClearSelection(); model.ClearSelection();
        Assert.Null(model.SelectedId); Assert.False(model.IsInspectorVisible); Assert.Empty(model.Properties);
        Assert.Equal(1, changes.Count(name => name == nameof(EditorViewModel.IsInspectorVisible)));
        model.Select("green-cube"); model.Select("switch");
        Assert.Equal("switch", model.SelectedId); Assert.True(model.IsInspectorVisible);
        Assert.Equal(2, changes.Count(name => name == nameof(EditorViewModel.IsInspectorVisible)));
        Assert.Throws<ArgumentException>(() => model.Select("missing"));
        Assert.True(model.IsInspectorVisible); Assert.Equal("switch", model.SelectedId);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(3f)]
    [InlineData(800f)]
    [InlineData(1280f)]
    public void Layout_ViewportFillsSameBodyWhenInspectorIsShownHiddenAndRestored(float width)
    {
        var inspector = new Panel();
        using var layout = new EditorLayout(new Panel(), new Panel(), new Panel(), inspector, new Panel());
        layout.Measure(new(width, 720), new TextLayout()); layout.Arrange(new(0, 0, width, 720));
        var before = layout.Viewport.Bounds;
        Assert.Equal(new Rect(0, 52, width, 640), before);
        inspector.IsVisible = false;
        layout.Measure(new(width, 720), new TextLayout()); layout.Arrange(new(0, 0, width, 720));
        var after = layout.Viewport.Bounds;
        Assert.Equal(0f, inspector.Bounds.Width); Assert.Equal(width, after.X + after.Width, 3);
        Assert.Equal(before, after);
        inspector.IsVisible = true;
        layout.Measure(new(width, 720), new TextLayout()); layout.Arrange(new(0, 0, width, 720));
        Assert.Equal(before, layout.Viewport.Bounds);
    }

    [Fact]
    public void Shell_ClearSelectionFadesIslandOverInvariantViewportAndRestoresSameChromeWithoutCommittingDraftOrRetainingFocus()
    {
        using var test = new InspectorFixture();
        var workspace = new EditorWorkspace(EditorScene.Demo()); workspace.SetDocument(test.Owner.Document.Read().Content); workspace.Select(InspectorFixture.Child);
        using var model = new EditorViewModel(workspace, new((_, _) => Task.CompletedTask, CancellationToken.None), transform: test.Model);
        var view = new EditorView(model, new EditorViewStyle(), new()
        {
            Inspector = new(new Factory<EditorInspectorView>(() => new(test.Model, new EditorInspectorViewStyle())))
        });
        var clock = new HeaderClock();
        using var ui = InspectorFixture.Ui(view, clock);
        var semantic = new SemanticUiInput(ui);
        Assert.True(view.FindInspectorIsland().IsOpen); Assert.Equal(1f, view.FindInspectorIsland().Reveal);
        Assert.False(view.FindInspectorIsland().NeedsFrame);
        Drain();
        var inspector = view.FindInspector()!; var form = inspector.FormPart; var scroll = inspector.ScrollPart; var apply = inspector.ApplyPart;
        var input = Field(inspector, (DocumentData.Custom, "text")).Input;
        ui.Focus(input); test.Property(DocumentData.Custom, "text").Value = "uncommitted draft"; Drain();
        var document = test.Owner.Document.Read().Content;
        var viewport = ViewportBounds();
        Assert.True(semantic.Node(InspectorIslandId).IsVisible); Assert.True(model.IsInspectorVisible); Assert.True(test.Model.HasDraft);
        model.ClearSelection(); Drain();
        Assert.False(model.IsInspectorVisible); Assert.False(view.FindInspectorIsland().IsOpen);
        Assert.True(semantic.Node(InspectorIslandId).IsVisible); Assert.True(view.FindInspectorIsland().Child!.IsInputBlocked);
        Assert.Equal(viewport, ViewportBounds());
        clock.Advance(160); Drain();
        Assert.Equal(UiSemanticTargetStatus.Hidden, semantic.Target(InspectorIslandId));
        Assert.Equal(0f, semantic.Node(InspectorIslandId).Bounds.Width);
        Assert.Equal(viewport, ViewportBounds());
        Assert.True(input.IsDisposed); Assert.False(input.IsFocused); Assert.False(test.Model.HasDraft);
        Assert.Same(document, test.Owner.Document.Read().Content); Assert.False(test.Owner.Document.Read().IsDirty);
        ui.SetTheme(Theme.Light); Drain(); model.Select(InspectorFixture.Child); Drain();
        Assert.True(view.FindInspectorIsland().IsOpen); Assert.True(view.FindInspectorIsland().NeedsFrame);
        clock.Advance(160); Drain();
        Assert.True(semantic.Node(InspectorIslandId).IsVisible);
        Assert.Equal(viewport, ViewportBounds());
        Assert.Same(inspector, view.FindInspector()); Assert.Same(form, inspector.FormPart); Assert.Same(scroll, inspector.ScrollPart); Assert.Same(apply, inspector.ApplyPart);
        Assert.False(inspector.IsDisposed); Assert.False(apply.IsDisposed);
        Assert.Equal(DocumentData.Text, Assert.IsType<RichTextEditor>(Field(inspector, (DocumentData.Custom, "text")).Input).Text);
        Assert.False(Field(inspector, (DocumentData.Custom, "text")).Input.IsFocused);
        Assert.Equal(26f, apply.Width); Assert.Equal(0, test.Owner.Document.Read().Content!.UndoCount);

        (Rect Frame, Rect Canvas) ViewportBounds()
        {
            var snapshot = ui.CaptureSemantics();
            return (SemanticUiInput.Node(snapshot, "editor.viewport.frame").Bounds,
                SemanticUiInput.Node(snapshot, "editor.viewport.canvas").Bounds);
        }

        void Drain() { ui.Update(); ui.Update(); }
    }

    [Fact]
    public void Shell_EmptyLaunchStartsWithFullViewportAndClosedInspectorWithoutInventedEntityContext()
    {
        using var test = new InspectorFixture(); test.Owner.Run(DocumentCommand.Close); test.Model.Refresh(null);
        var workspace = new EditorWorkspace(new("empty", 0, []), false);
        using var model = new EditorViewModel(workspace, new((_, _) => Task.CompletedTask, CancellationToken.None), transform: test.Model);
        var view = new EditorView(model, new EditorViewStyle(), new()
        {
            Inspector = new(new Factory<EditorInspectorView>(() => new(test.Model, new EditorInspectorViewStyle())))
        });
        using var ui = InspectorFixture.Ui(view);
        var semantic = new SemanticUiInput(ui);
        Assert.False(view.FindInspectorIsland().IsOpen); Assert.Equal(0f, view.FindInspectorIsland().Reveal);
        Assert.False(view.FindInspectorIsland().NeedsFrame);
        ui.Update(); ui.Update();
        Assert.Null(model.SelectedId); Assert.False(model.IsInspectorVisible);
        Assert.Equal(UiSemanticTargetStatus.Hidden, semantic.Target(InspectorIslandId));
        Assert.False(view.FindInspectorIsland().IsOpen); Assert.Equal(0f, view.FindInspectorIsland().Reveal);
        Assert.False(view.FindInspectorIsland().NeedsFrame);
        Assert.Equal(0f, semantic.Node(InspectorIslandId).Bounds.Width); Assert.Empty(RenderedComponents(view.FindInspector()!));
        var viewport = semantic.Node("editor.viewport.frame").Bounds;
        Assert.Equal(view.Bounds.X + view.Bounds.Width, viewport.X + viewport.Width, 3);
        Assert.False(test.Model.HasSelection); Assert.False(test.Model.CanChangeComponents); Assert.Equal(0, model.EntityCount);
    }

    [Fact]
    public void HierarchyEscape_ClearsSharedSelectionAndHidesInspectorWithoutChangingDocument()
    {
        using var test = new InspectorFixture();
        var workspace = new EditorWorkspace(EditorScene.Demo()); workspace.SetDocument(test.Owner.Document.Read().Content); workspace.Select(InspectorFixture.Child);
        using var hierarchy = new EditorHierarchyViewModel(workspace, test.Owner.Commands, test.Model);
        using var model = new EditorViewModel(workspace, new((_, _) => Task.CompletedTask, CancellationToken.None), transform: test.Model, hierarchy: hierarchy);
        var view = new EditorView(model, new EditorViewStyle(), new()
        {
            Hierarchy = EditorPanelSource<IEditorHierarchyView>.Registered,
            Inspector = new(new Factory<EditorInspectorView>(() => new(test.Model, new EditorInspectorViewStyle())))
        });
        using var app = InspectorFixture.HierarchyApp(() => new EditorHierarchyView(hierarchy, new EditorHierarchyViewStyle()));
        var clock = new HeaderClock();
        using var ui = InspectorFixture.HostedUi(app, view, clock: clock); ui.Update(); ui.Update();
        var tree = Assert.IsType<EditorHierarchyView>(view.FindHierarchy()).Tree; var before = test.Owner.Document.Read().Content;
        ui.Focus(tree); ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape)); ui.Update(); ui.Update();
        Assert.Null(workspace.SelectedId); Assert.Null(tree.SelectedId); Assert.False(model.IsInspectorVisible);
        Assert.False(view.FindInspectorIsland().IsOpen); Assert.True(view.FindInspectorIsland().Child!.IsInputBlocked);
        clock.Advance(160); ui.Update(); ui.Update();
        Assert.Equal(UiSemanticTargetStatus.Hidden, new SemanticUiInput(ui).Target(InspectorIslandId));
        Assert.Empty(test.Model.Components);
        Assert.Same(before, test.Owner.Document.Read().Content); Assert.False(test.Owner.Document.Read().IsDirty);
    }

    private sealed class TextLayout : ITextLayoutService
    { public Size Measure(string text, float fontSize, string fontFamily) => new(text.Length * fontSize / 2, fontSize); }
}
