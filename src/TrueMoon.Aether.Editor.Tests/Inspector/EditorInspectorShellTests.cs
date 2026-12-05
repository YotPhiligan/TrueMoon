using static AetherGuiConsumer.InspectorUiProbe;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.Tooling.Hierarchy;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Editor.UI.Hierarchy;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Tooling.Editing;
using TrueMoon.Argentis;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests.Inspector;

public sealed class EditorInspectorShellTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void DraftShortcutsRunOnceInsideInspectorAndLeaveOutsideInputUnhandled(bool controlOnEscape, bool shift)
    {
        using var fixture = new InspectorFixture();
        using var inspector = new CountingInspectorModel(fixture);
        inspector.Refresh(InspectorFixture.Child);
        var workspace = new EditorWorkspace(EditorScene.Demo());
        workspace.SetDocument(fixture.Owner.Document.Read().Content);
        workspace.Select(InspectorFixture.Child);
        using var model = new EditorViewModel(workspace, new((_, _) => Task.CompletedTask, CancellationToken.None), transform: inspector);
        var shell = new EditorView(model, new EditorViewStyle(), new()
        {
            Inspector = new(new Factory<EditorInspectorView>(() => new(inspector, new EditorInspectorViewStyle())))
        });
        var outside = new TextBox();
        using var ui = InspectorFixture.Ui(new Panel().WithChildren(outside, shell));
        ui.Update();
        var field = inspector.Fields.Single(field => field.Key == "x");
        var editor = Field(shell.FindInspector()!, (DocumentData.Transform, "x")).Input;
        var apply = new UiInput(InputKind.KeyDown, Key: UiKey.Enter, Control: true, Shift: shift);
        var cancel = new UiInput(InputKind.KeyDown, Key: UiKey.Escape, Control: controlOnEscape, Shift: shift);

        field.Value = "17";
        ui.Focus(outside);
        Assert.False(Press(apply));
        Assert.False(Press(cancel));
        Assert.Equal((0, 0), (inspector.ApplyCalls, inspector.CancelCalls));
        Assert.Equal("17", field.Value);
        Assert.Same(outside, ui.FocusedElement);

        ui.Focus(editor);
        Assert.True(Press(apply));
        Assert.Equal((1, 0), (inspector.ApplyCalls, inspector.CancelCalls));
        field.Value = "29";
        Assert.True(Press(cancel));
        Assert.Equal((1, 1), (inspector.ApplyCalls, inspector.CancelCalls));
        Assert.Equal("17", field.Value);
        Assert.False(inspector.HasDraft);
        Assert.Equal(1, fixture.Owner.Document.Read().Content!.UndoCount);
        Assert.Same(editor, ui.FocusedElement);

        bool Press(UiInput key)
        {
            var handled = ui.HandleInput(key).Handled;
            ui.HandleInput(key with { Kind = InputKind.KeyUp });
            ui.Update();
            return handled;
        }
    }

    private sealed class CountingInspectorModel(InspectorFixture fixture)
        : EditorInspectorViewModel(fixture.Owner.Commands, fixture.Preview), IEditorInspectorViewModel
    {
        public int ApplyCalls { get; private set; }
        public int CancelCalls { get; private set; }
        void IEditorInspectorViewModel.Apply() { ApplyCalls++; Apply(); }
        void IEditorInspectorViewModel.Cancel() { CancelCalls++; Cancel(); }
    }

    [Fact]
    public void Shell_SelectionGenericDraftAndHierarchyMovesShareHistoryAndUseOnlyOneInspector()
    {
        using var test = new InspectorFixture(); var workspace = new EditorWorkspace(EditorScene.Demo());
        workspace.SetDocument(test.Owner.Document.Read().Content); workspace.Select(InspectorFixture.Child);
        using var documents = new EditorDocumentViewModel(test.Owner.Commands);
        using var hierarchy = new EditorHierarchyViewModel(workspace, test.Owner.Commands, test.Model);
        using var model = new EditorViewModel(workspace, new((_, _) => Task.CompletedTask, CancellationToken.None), documents, test.Model, hierarchy);
        var legacyCalls = 0; var inspectorCalls = 0;
        var view = new EditorView(model, new EditorViewStyle(), new()
        {
            Documents = new(new Factory<EditorDocumentView>(() => new(documents, new EditorDocumentViewStyle()))),
            Hierarchy = EditorPanelSource<IEditorHierarchyView>.Registered,
            Inspector = new(new Factory<EditorInspectorView>(() => { inspectorCalls++; return new(test.Model, new EditorInspectorViewStyle()); })),
            Transform = new(new Factory<EditorTransformView>(() => { legacyCalls++; return new(test.Model, new EditorTransformViewStyle()); }))
        });
        using var app = InspectorFixture.HierarchyApp(() => new EditorHierarchyView(hierarchy, new EditorHierarchyViewStyle()));
        using var ui = InspectorFixture.HostedUi(app, view); Refresh();
        Assert.Equal(1, inspectorCalls); Assert.Equal(0, legacyCalls); Assert.Null(view.FindTransform());
        Assert.NotNull(view.FindInspector());
        Assert.Null(view.FindPropertiesPanel());
        Assert.DoesNotContain(ui.CaptureSemantics().Nodes, node => node.Id == "editor.inspector.hint");
        Assert.Empty(DocumentUiFixture.Tree(view).OfType<PropertyRow>());
        var inspector = view.FindInspector()!; var explorer = Assert.IsType<EditorHierarchyView>(view.FindHierarchy()); var tree = explorer.Tree;
        tree.Select(InspectorFixture.Parent); ui.Update(); Assert.Equal(2, RenderedComponents(inspector).Length);
        Assert.Equal(InspectorFixture.Parent, model.SelectedId);
        tree.Select(InspectorFixture.Child); ui.Update(); Assert.Equal(5, RenderedComponents(inspector).Length);
        test.Property(DocumentData.Custom, "text").Value = "pending ECS"; hierarchy.Refresh();
        Assert.False(hierarchy.CanMove); Assert.False(hierarchy.Move(InspectorFixture.Child, null));
        Assert.Equal(DocumentData.Parent, test.Owner.Document.Read().Content!.Resolved.Entities[DocumentData.Child].ParentId);
        ui.Update(); ui.Focus(inspector.ApplyPart);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter, Control: true)); Refresh();
        Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
        Assert.Equal("pending ECS", test.Owner.Document.Read().Content!.Resolved.Entities[DocumentData.Child].Components[DocumentData.Custom].Properties["text"].Value.GetString());
        Assert.True(hierarchy.CanMove); Assert.True(tree.MoveEnabled);
        ui.Focus(tree); ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Left, Control: true)); Refresh();
        Assert.Null(test.Owner.Document.Read().Content!.Resolved.Entities[DocumentData.Child].ParentId);
        Assert.Equal(2, test.Owner.Document.Read().Content!.UndoCount);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Z, Control: true)); Refresh();
        Assert.Equal(DocumentData.Parent, test.Owner.Document.Read().Content!.Resolved.Entities[DocumentData.Child].ParentId);
        Assert.Equal("pending ECS", Assert.IsType<RichTextEditor>(Field(inspector, (DocumentData.Custom, "text")).Input).Text);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Z, Control: true)); Refresh();
        Assert.False(test.Owner.Document.Read().IsDirty); Assert.Equal(DocumentData.Text, test.Property(DocumentData.Custom, "text").Value);
        ui.SetTheme(Theme.Light); ui.Update(); Assert.Same(inspector, view.FindInspector());
        Assert.Same(explorer, view.FindHierarchy()); Assert.Same(tree, explorer.Tree);
        ui.Dispose(); Assert.True(inspector.IsDisposed); Assert.False(test.Owner.Commands.Read().Closed);
        Assert.True(test.Model.CanChangeComponents);

        void Refresh() { model.Refresh(new(SessionState.Stopped), EditorWorkspaceTests.Status(GameEditorOperation.Idle, false)); ui.Update(); ui.Update(); }
    }

    [Fact]
    public void SelectionAndErrorFollowTheCurrentModelAndUseInspectorRoleStyles()
    {
        using var test = new InspectorFixture();
        var workspace = new EditorWorkspace(EditorScene.Demo());
        workspace.SetDocument(test.Owner.Document.Read().Content);
        workspace.Select(InspectorFixture.Child);
        using var model = new EditorViewModel(workspace, new((_, _) => Task.CompletedTask, CancellationToken.None));
        var replacementWorkspace = new EditorWorkspace(EditorScene.Demo());
        replacementWorkspace.SetDocument(test.Owner.Document.Read().Content);
        replacementWorkspace.Select(InspectorFixture.Parent);
        using var replacement = new EditorViewModel(replacementWorkspace, new((_, _) => Task.CompletedTask, CancellationToken.None));
        var runtime = new SessionStatus(SessionState.Stopped);
        var idle = EditorWorkspaceTests.Status(GameEditorOperation.Idle, false);
        model.Refresh(runtime, idle, new IOException("initial error"));
        var view = new EditorView(model, new EditorViewStyle(), new()
        {
            Inspector = new(new Factory<EditorInspectorView>(() => new(test.Model, new EditorInspectorViewStyle())))
        });
        using var ui = InspectorFixture.Ui(view);
        ui.Update();
        var selection = view.FindSelectionLabel();
        var error = view.FindErrorLabel();
        Assert.Equal(model.SelectedName, selection.Value);
        Assert.Equal(new Thickness(0, 0, 0, 6), selection.Margin);
        Assert.Equal(selection.Margin, selection.Parent!.Children[0].Margin);
        Assert.True(error.IsVisible);
        Assert.Equal("Ошибка: initial error", error.Value);
        Assert.Equal(60f, error.MaxHeight);
        Assert.Equal(error.Theme.Error, error.Foreground);

        view.DataContext = replacement;
        ui.Update();
        Assert.Same(selection, view.FindSelectionLabel());
        Assert.Same(error, view.FindErrorLabel());
        Assert.Equal(replacement.SelectedName, selection.Value);
        Assert.False(error.IsVisible);
        Assert.Empty(error.Value);

        model.Refresh(runtime, idle, new IOException("stale error"));
        ui.Update();
        Assert.False(error.IsVisible);
        Assert.Empty(error.Value);

        replacement.Refresh(runtime, idle, new IOException("current error"));
        ui.SetTheme(Theme.Light);
        ui.Update();
        Assert.True(error.IsVisible);
        Assert.Equal("Ошибка: current error", error.Value);
        Assert.Equal(Theme.Light.Error, error.Foreground);
        replacement.Refresh(runtime, idle);
        ui.Update();
        Assert.False(error.IsVisible);
        Assert.Empty(error.Value);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InspectorFactoryFailure_DisposesDocumentViewAndKeepsBorrowedOwners(bool factoryThrows)
    {
        using var test = new InspectorFixture(); using var documents = new EditorDocumentViewModel(test.Owner.Commands);
        var workspace = new EditorWorkspace(EditorScene.Demo()); workspace.SetDocument(test.Owner.Document.Read().Content);
        using var model = new EditorViewModel(workspace, new((_, _) => Task.CompletedTask, CancellationToken.None), documents, test.Model);
        EditorDocumentView product = null!;
        var resource = new Cleanup();
        var failure = new InvalidOperationException("Inspector creation failed.");
        var inspectorCalled = false;
        using var view = new EditorView(model, new EditorViewStyle(), new()
        {
            Documents = new(new Factory<EditorDocumentView>(() =>
            {
                product = new(documents, new EditorDocumentViewStyle());
                product.Own(resource);
                return product;
            })),
            Inspector = new(new Factory<EditorInspectorView>(() =>
            {
                inspectorCalled = true;
                return factoryThrows ? throw failure : null!;
            }))
        });
        var error = Assert.Throws<InvalidOperationException>(() => { using var ui = InspectorFixture.Ui(view); });
        Assert.True(inspectorCalled);
        if (factoryThrows) Assert.Same(failure, error);
        Assert.True(product.IsDisposed);
        Assert.Equal(1, resource.Disposals);
        Assert.False(test.Owner.Commands.Read().Closed); Assert.Equal(0, test.Owner.Authoring.Products[0].Disposals);
        test.Refresh(); test.Property(DocumentData.Custom, "text").Value = "owner survives"; test.Model.Apply();
        Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
    }

    [Fact]
    public void RootStyleFailure_DisposesCreatedInspectorExactlyOnceAndLeavesItsBorrowedModelAlive()
    {
        using var test = new InspectorFixture();
        var workspace = new EditorWorkspace(EditorScene.Demo()); workspace.SetDocument(test.Owner.Document.Read().Content);
        using var model = new EditorViewModel(workspace, new((_, _) => Task.CompletedTask, CancellationToken.None), transform: test.Model);
        EditorInspectorView product = null!; var resource = new Cleanup(); var failure = new IOException("root style failed");
        using var view = new EditorView(model, new FailingStyle(failure), new()
        {
            Inspector = new(new Factory<EditorInspectorView>(() => { product = new(test.Model, new EditorInspectorViewStyle()); product.Own(resource); return product; }))
        });
        var error = Assert.Throws<IOException>(() => { using var ui = InspectorFixture.Ui(view); });
        Assert.Same(failure, error); Assert.Equal(1, resource.Disposals); Assert.True(product.IsDisposed);
        Assert.Null(product.Child);
        Assert.Empty(RenderedFieldRows(product));
        Assert.False(view.IsAttached); Assert.False(view.IsDisposed); Assert.Null(view.Child);
        test.Refresh(); test.Property(DocumentData.Custom, "flag").BooleanValue = true; test.Model.Apply();
        Assert.True(test.Owner.Document.Read().Content!.Resolved.Entities[DocumentData.Child].Components[DocumentData.Custom].Properties["flag"].Value.GetBoolean());
        Assert.False(test.Owner.Commands.Read().Closed);
    }

    private sealed class Cleanup : IDisposable { public int Disposals; public void Dispose() => Disposals++; }
    private sealed class FailingStyle(Exception failure) : IViewStyle<EditorView>
    { public void Configure(IViewStyleBuilder<EditorView> styles) { styles.Root().FontSize(13); throw failure; } }
}
