using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Editor.UI.Hierarchy;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Tooling.Editing;
using TrueMoon.Argentis;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests.Hierarchy;

public sealed class EditorHierarchyShellTests
{
    [Fact]
    public void Shell_TreeSelectionTransformCommitParentMoveAndKeyboardHistoryShareOneRetainedDocument()
    {
        using var test = new HierarchyFixture(); using var documents = new EditorDocumentViewModel(test.Owner.Commands);
        using var model = new EditorViewModel(test.Workspace, new((_, _) => Task.CompletedTask, CancellationToken.None), documents, test.Transform, test.Model);
        var products = 0;
        var view = new EditorView(model, new EditorViewStyle(), new()
        {
            Documents = new(new Factory<EditorDocumentView>(() => new(documents, new EditorDocumentViewStyle()))),
            Hierarchy = EditorPanelSource<IEditorHierarchyView>.Registered,
            Transform = new(new Factory<EditorTransformView>(() => new(test.Transform, new EditorTransformViewStyle())))
        });
        using var app = DocumentUiFixture.HierarchyApp(() => { products++; return new EditorHierarchyView(test.Model, new EditorHierarchyViewStyle()); });
        using var ui = DocumentUiFixture.HostedUi(app, view); Refresh();
        Assert.Equal(1, products);
        Assert.Empty(new SemanticUiInput(ui).TargetIds("editor.scene.entity"));
        var hierarchy = Assert.IsType<EditorHierarchyView>(view.FindHierarchy()); var tree = hierarchy.Tree; var transform = view.FindTransform()!; var input = transform.Fields["x"];
        hierarchy.Tree.Select(HierarchyFixture.Parent); ui.Update();
        Assert.Equal(HierarchyFixture.Parent, model.SelectedId); Assert.Equal("2", input.Value);
        hierarchy.Tree.Select(HierarchyFixture.Child); ui.Update(); ui.Focus(input);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true)); ui.HandleInput(new(InputKind.Text, Text: "45"));
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter, Control: true)); Refresh();
        Assert.Equal(45, DocumentData.X(test.Owner.Document.Read().Content!)); Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
        Assert.Contains(model.Properties, property => property.Key == "x" && property.Value == "45");
        ui.Focus(tree); ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Left, Control: true)); Refresh();
        Assert.Null(test.Owner.Document.Read().Content!.Resolved.Entities[DocumentData.Child].ParentId);
        Assert.Equal(2, test.Owner.Document.Read().Content!.UndoCount); Assert.Equal("45", input.Value);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Z, Control: true)); Refresh();
        Assert.Equal(DocumentData.Parent, test.Owner.Document.Read().Content!.Resolved.Entities[DocumentData.Child].ParentId); Assert.Equal("45", input.Value);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Z, Control: true)); Refresh();
        Assert.Equal("4", input.Value); Assert.False(test.Owner.Document.Read().IsDirty); Assert.Equal(0, test.Owner.Document.Read().Content!.UndoCount);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Y, Control: true)); Refresh();
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Y, Control: true)); Refresh();
        Assert.Null(test.Owner.Document.Read().Content!.Resolved.Entities[DocumentData.Child].ParentId); Assert.Equal("45", input.Value);
        ui.SetTheme(Theme.Light); ui.Update();
        Assert.Same(hierarchy, view.FindHierarchy()); Assert.Same(tree, hierarchy.Tree); Assert.Same(transform, view.FindTransform()); Assert.Same(input, transform.Fields["x"]);
        Assert.Equal(HierarchyFixture.Child, tree.SelectedId); Assert.True(tree.IsFocused);
        ui.Dispose(); Assert.True(hierarchy.IsDisposed); Assert.True(tree.IsDisposed); Assert.True(transform.IsDisposed);
        Assert.False(test.Owner.Commands.Read().Closed); test.Model.Select(HierarchyFixture.Parent); Assert.Equal(HierarchyFixture.Parent, test.Workspace.SelectedId);

        void Refresh() { model.Refresh(new(SessionState.Stopped), EditorWorkspaceTests.Status(GameEditorOperation.Idle, false)); ui.Update(); }
    }

    [Fact]
    public void InlineNameDraft_ConsumesWindowShortcutsAndRestoresSaveAndCloseAfterCommit()
    {
        const string tree = "editor.hierarchy.tree";
        const string name = "editor.hierarchy.name";
        using var test = new HierarchyFixture(); using var documents = new EditorDocumentViewModel(test.Owner.Commands);
        using var model = new EditorViewModel(test.Workspace, new((_, _) => Task.CompletedTask, CancellationToken.None), documents, test.Transform, test.Model);
        var view = new EditorView(model, new EditorViewStyle(), new()
        {
            Documents = new(new Factory<EditorDocumentView>(() => new(documents, new EditorDocumentViewStyle()))),
            Hierarchy = EditorPanelSource<IEditorHierarchyView>.Registered,
            Transform = new(new Factory<EditorTransformView>(() => new(test.Transform, new EditorTransformViewStyle())))
        });
        using var app = DocumentUiFixture.HierarchyApp(() => new EditorHierarchyView(test.Model, new EditorHierarchyViewStyle()));
        using var ui = DocumentUiFixture.HostedUi(app, view); ui.Update();
        var input = new SemanticUiInput(ui);
        ui.Focus(input.Control(tree));
        input.Send(tree, new(InputKind.KeyDown, Key: UiKey.F2));
        input.Send(name, new(InputKind.Text, Text: "Draft"));
        foreach (var (key, shift) in new[]
        {
            (UiKey.S, false), (UiKey.S, true), (UiKey.W, false), (UiKey.W, true), (UiKey.Z, false), (UiKey.Y, false),
            (UiKey.D, false), (UiKey.D, true), (UiKey.F, false), (UiKey.Insert, false), (UiKey.Insert, true)
        })
        {
            input.Send(name, new(InputKind.KeyDown, Key: key, Control: true, Shift: shift));
            ui.HandleInput(new(InputKind.KeyUp, Key: key, Control: true, Shift: shift));
            Assert.True(input.IsFocused(name));
        }
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Insert));
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Delete));
        Assert.True(input.IsFocused(name));
        Assert.Null(documents.PathRequest);
        Assert.Empty(test.Owner.Store.Writes); Assert.NotNull(test.Owner.Document.Read().Content);
        Assert.Equal(7, test.Owner.Document.Read().Content!.Document.Revision); Assert.Equal("Draft", test.Model.RenameText);
        input.Send(name, new(InputKind.KeyDown, Key: UiKey.Enter));
        Assert.True(input.IsFocused(tree));
        input.Send(new(InputKind.KeyDown, Key: UiKey.S, Control: true)); test.Owner.Complete();
        Assert.Single(test.Owner.Store.Writes); Assert.Equal("Draft", test.Owner.Store.Writes[0].Document.Entities.Single(entity => entity.Id == DocumentData.Child).Name);
        input.Send(new(InputKind.KeyDown, Key: UiKey.W, Control: true)); test.Owner.Complete();
        Assert.Null(test.Owner.Document.Read().Content);
        Assert.Single(test.Owner.Store.Writes);
    }

    [Fact]
    public void NullHierarchyFactoryProduct_CleansAlreadyCreatedViewsAndPreservesBorrowedOwners()
    {
        using var test = new HierarchyFixture(); using var documents = new EditorDocumentViewModel(test.Owner.Commands);
        using var model = new EditorViewModel(test.Workspace, new((_, _) => Task.CompletedTask, CancellationToken.None), documents, test.Transform, test.Model);
        EditorDocumentView createdDocument = null!; EditorTransformView createdTransform = null!;
        using var view = new EditorView(model, new EditorViewStyle(), new()
        {
            Documents = new(new Factory<EditorDocumentView>(() => createdDocument = new(documents, new EditorDocumentViewStyle()))),
            Hierarchy = EditorPanelSource<IEditorHierarchyView>.Registered,
            Transform = new(new Factory<EditorTransformView>(() => createdTransform = new(test.Transform, new EditorTransformViewStyle())))
        });
        using var app = DocumentUiFixture.HierarchyApp(() => null!);
        var error = Assert.Throws<InvalidOperationException>(() => { using var ui = DocumentUiFixture.HostedUi(app, view); });
        Assert.Equal($"The hosted View factory for '{typeof(IEditorHierarchyView)}' returned null.", error.Message);
        Assert.True(createdDocument.IsDisposed); Assert.True(createdTransform.IsDisposed);
        Assert.False(test.Owner.Commands.Read().Closed); Assert.Equal(0, test.Owner.Authoring.Products[0].Disposals);
        Assert.True(test.Model.Move(HierarchyFixture.Child, null)); Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
    }

    [Fact]
    public void RootStyleFailure_DisposesFactoryCreatedHierarchyOnceWithoutOwningItsModel()
    {
        using var test = new HierarchyFixture();
        using var model = new EditorViewModel(test.Workspace, new((_, _) => Task.CompletedTask, CancellationToken.None));
        EditorHierarchyView created = null!;
        var cleanup = new Cleanup(); var failure = new IOException("shell style failed");
        using var view = new EditorView(model, new FailingStyle(failure), new()
        {
            Hierarchy = EditorPanelSource<IEditorHierarchyView>.Registered
        });
        using var app = DocumentUiFixture.HierarchyApp(() =>
        {
            created = new(test.Model, new EditorHierarchyViewStyle());
            created.Own(cleanup);
            return created;
        });
        var error = Assert.Throws<IOException>(() => { using var ui = DocumentUiFixture.HostedUi(app, view); });
        Assert.Same(failure, error); Assert.True(created.IsDisposed); Assert.Null(created.Child); Assert.Equal(1, cleanup.Count);
        Assert.False(view.IsAttached); Assert.False(view.IsDisposed); Assert.Null(view.Child);
        Assert.True(test.Model.Move(HierarchyFixture.Child, null)); Assert.False(test.Owner.Commands.Read().Closed);
    }

    private sealed class Cleanup : IDisposable { public int Count; public void Dispose() => Count++; }
    private sealed class FailingStyle(Exception error) : IViewStyle<EditorView>
    { public void Configure(IViewStyleBuilder<EditorView> styles) { styles.Root().FontSize(13); throw error; } }
}
