using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis.Windows;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.Tests.Editing;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.Tooling.Hierarchy;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.UI.Hierarchy;
using TrueMoon.Aether.Tooling.Preview;
using TrueMoon.Argentis;
using TrueMoon.Dependencies;
using TrueMoon.Extensions.DependencyInjection;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests.Hierarchy;

public sealed class EditorHierarchyCompositionTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothProviders_ShareModelAndCustomStyleWhileFactoriesCreateIndependentParentOwnedTrees(bool microsoft)
    {
        using var test = new HierarchyFixture(); var style = new CountingStyle();
        using var app = App.Builder(context => { if (microsoft) context.UseDI(); }).Setup(context =>
        {
            context.Services(services => services.Singleton<EditorWorkspace>(_ => test.Workspace)
                .Singleton<EditorDocumentCommands>(_ => test.Owner.Commands)
                .Singleton<EditorSceneEditing>(_ => test.Transform.Editing)
                .Singleton<IViewStyle<EditorHierarchyView>>(_ => style));
            context.UseAetherEditorHierarchy();
        }).Build();
        var model = app.Services.Resolve<EditorHierarchyViewModel>()!; model.Refresh();
        var factory = app.Services.Resolve<IFactory<IEditorHierarchyView>>()!;
        using var first = Assert.IsType<EditorHierarchyView>(factory.Create());
        using var second = Assert.IsType<EditorHierarchyView>(factory.Create());
        Assert.Equal(0, style.Configurations);
        using var ui1 = DocumentUiFixture.Ui(first); using var ui2 = DocumentUiFixture.Ui(second); ui1.Update(); ui2.Update();
        Assert.Same(model, app.Services.Resolve<EditorHierarchyViewModel>()); Assert.Same(factory, app.Services.Resolve<IFactory<IEditorHierarchyView>>());
        Assert.Same(test.Workspace, app.Services.Resolve<EditorWorkspace>()); Assert.Null(app.Services.GetService(typeof(EditorInspectorViewModel)));
        Assert.Same(test.Owner.Commands, app.Services.Resolve<EditorDocumentCommands>()); Assert.Same(style, app.Services.Resolve<IViewStyle<EditorHierarchyView>>());
        Assert.Same(model, first.DataContext); Assert.Same(model, second.DataContext); Assert.NotSame(first, second); Assert.NotSame(first.Tree, second.Tree);
        Assert.Equal(2, style.Configurations);
        Assert.Equal(new Thickness(17), first.Padding);
        Assert.Equal(new Thickness(17), second.Padding);
        first.Tree.Select(HierarchyFixture.Parent); ui1.Update(); ui2.Update();
        Assert.Equal(HierarchyFixture.Parent, second.Tree.SelectedId); Assert.Equal("2", test.Transform.Fields[0].Value);
        ui1.Dispose(); Assert.True(first.IsDisposed); Assert.False(second.IsDisposed); Assert.False(test.Owner.Commands.Read().Closed);
        model.Select(HierarchyFixture.Child); Assert.True(model.Move(HierarchyFixture.Child, null)); ui2.Update();
        var secondTree = second.Tree;
        Assert.Null(secondTree.Items.Single(item => item.Id == HierarchyFixture.Child).ParentId); Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
        app.Dispose();
        Assert.Throws<ObjectDisposedException>(model.Refresh); Assert.False(second.IsDisposed); Assert.True(test.Owner.Commands.Read().Closed);
        Assert.Equal(1, test.Owner.Authoring.Products[0].Disposals);
        ui2.Dispose(); app.Dispose(); Assert.True(secondTree.IsDisposed); Assert.Equal(2, style.Configurations);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EditorView_ComposesTwoHierarchyImplementationsOverOneModelAndClosesThemIndependently(bool microsoft)
    {
        using var test = new HierarchyFixture();
        using var editor = new EditorViewModel(test.Workspace, new((_, _) => Task.CompletedTask, CancellationToken.None),
            hierarchy: test.Model);
        var products = 0;
        using var app = App.Builder(context => { if (microsoft) context.UseDI(); }).Setup(context =>
        {
            context.Services(services => services.ViewFactory<IEditorHierarchyView>(_ => new Factory<IEditorHierarchyView>(() =>
                products++ == 0 ? new EditorHierarchyView(test.Model, new EditorHierarchyViewStyle()) : new AlternateHierarchy(test.Model))));
            DocumentUiFixture.ConfigureHeadless(context);
        }).Build();

        var stockHost = new EditorView(editor, new EditorViewStyle(), new()
        {
            Hierarchy = EditorPanelSource<IEditorHierarchyView>.Registered
        });
        var alternateHost = new EditorView(editor, new EditorViewStyle(), new()
        {
            Hierarchy = EditorPanelSource<IEditorHierarchyView>.Registered
        });
        using var stockFrame = WindowFrame.CreateDefault("Stock", stockHost);
        using var alternateFrame = WindowFrame.CreateDefault("Alternate", alternateHost);
        Assert.Equal(0, products);
        using var stockUi = DocumentUiFixture.HostedUi(app, stockFrame);
        using var alternateUi = DocumentUiFixture.HostedUi(app, alternateFrame);
        stockUi.Update(); alternateUi.Update();

        var stock = Assert.IsType<EditorHierarchyView>(stockHost.FindHierarchy());
        var alternate = Assert.IsType<AlternateHierarchy>(EditorShellProbe.Find<AlternateHierarchy>(alternateHost, "editor.hierarchy"));
        Assert.Same(test.Model, stock.DataContext); Assert.Same(test.Model, alternate.DataContext);
        var stockInput = new SemanticUiInput(stockUi);
        var alternateInput = new SemanticUiInput(alternateUi);
        const string captionTarget = "editor.hierarchy.caption";
        Assert.Same(alternate, alternateHost.FindHierarchyIsland().Child);
        Assert.Equal(test.Model.Caption, stockInput.Node(captionTarget).AccessibleName);
        Assert.Empty(alternateInput.TargetIds("editor.scene.entity"));
        stock.Tree.Select(HierarchyFixture.Parent);
        stockUi.Update(); alternateUi.Update();
        Assert.Equal(HierarchyFixture.Parent, alternateInput.Node(captionTarget).AccessibleName);

        stockUi.Dispose();
        Assert.True(stock.IsDisposed); Assert.False(alternate.IsDisposed); Assert.True(alternate.IsAttached);
        test.Model.Select(HierarchyFixture.Child); alternateUi.Update();
        Assert.Equal(HierarchyFixture.Child, alternateInput.Node(captionTarget).AccessibleName);
        alternateUi.Dispose();
        Assert.True(alternate.IsDisposed); Assert.False(test.Owner.Commands.Read().Closed);
    }

    private sealed class AlternateHierarchy : View<IEditorHierarchyViewModel>, IEditorHierarchyView
    {
        public Text Caption { get; }

        public AlternateHierarchy(IEditorHierarchyViewModel model)
        {
            SemanticId = "editor.hierarchy";
            Caption = OwnDraft(new Text());
            Content(model, ui => ui.Adopt(Caption).SemanticId("editor.hierarchy.caption")
                .Bind(Text.ValueProperty, data => data.SelectedId, static id => id ?? "")
                .Bind(UiProperties.AccessibleName, data => data.SelectedId, static id => id ?? "", fallback: ""));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothProviders_DefaultStyleAndFactoryAreRegisteredWithoutOwningCreatedViews(bool microsoft)
    {
        using var test = new HierarchyFixture();
        using var app = App.Builder(context => { if (microsoft) context.UseDI(); }).Setup(context =>
        {
            context.Services(services => services.Singleton<EditorWorkspace>(_ => test.Workspace)
                .Singleton<EditorDocumentCommands>(_ => test.Owner.Commands)
                .Singleton<EditorSceneEditing>(_ => test.Transform.Editing));
            context.UseAetherEditorHierarchy();
        }).Build();
        Assert.IsType<EditorHierarchyViewStyle>(app.Services.Resolve<IViewStyle<EditorHierarchyView>>());
        app.Services.Resolve<EditorHierarchyViewModel>()!.Refresh();
        var view = Assert.IsType<EditorHierarchyView>(app.Services.Resolve<IFactory<IEditorHierarchyView>>()!.Create());
        using var ui = DocumentUiFixture.Ui(view); ui.Update();
        Assert.Equal(HierarchyFixture.Child, view.Tree.SelectedId); Assert.True(view.Tree.MoveEnabled);
        app.Dispose(); Assert.False(view.IsDisposed); Assert.Equal(1, test.Owner.Authoring.Products[0].Disposals);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothProviders_TreeSelectionDraftAdmissionAndUndoUseServicesWithoutInspector(bool microsoft)
    {
        using var owner = new DocumentUiFixture();
        owner.Run(DocumentCommand.Open, "room.aetherscene");
        var workspace = new EditorWorkspace(EditorScene.Demo());
        using var preview = new EditorPreview((snapshot, _) => Task.FromResult(EditingFixture.Receipt(snapshot)), () => Task.CompletedTask);
        using var app = App.Builder(context => { if (microsoft) context.UseDI(); }).Setup(context =>
        {
            context.Services(services => services.Singleton<EditorWorkspace>(_ => workspace)
                .Singleton<EditorDocumentCommands>(_ => owner.Commands)
                .Singleton<EditorSceneEditing>(r => new(r.Resolve<EditorDocumentCommands>()!, preview, r.Resolve<EditorWorkspace>()!)));
            context.UseAetherEditorHierarchy();
        }).Build();

        Assert.Null(app.Services.GetService(typeof(EditorInspectorViewModel)));
        var editing = app.Services.Resolve<EditorSceneEditing>()!;
        var view = Assert.IsType<EditorHierarchyView>(app.Services.Resolve<IFactory<IEditorHierarchyView>>()!.Create());
        var model = app.Services.Resolve<EditorHierarchyViewModel>()!;
        var opened = owner.Document.Read();
        workspace.SetDocument(opened.Content, opened.OpeningId);
        using var ui = DocumentUiFixture.Ui(view);
        ui.Update();
        view.Tree.SetExpanded(HierarchyFixture.Parent, true);
        ui.Focus(view.Tree);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.End));
        Assert.Equal(HierarchyFixture.Child, workspace.SelectedId);
        Assert.Equal("4", editing.Fields[0].Value);

        editing.Fields[0].Value = "45";
        Assert.False(model.CanMove);
        Assert.False(model.Move(HierarchyFixture.Child, null));
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.End));
        Assert.Equal("45", editing.Fields[0].Value);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Home));
        Assert.Equal(HierarchyFixture.Parent, workspace.SelectedId);
        Assert.Equal("2", editing.Fields[0].Value);
        Assert.False(editing.HasDraft);
        Assert.True(model.CanMove);

        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.End));
        Assert.Equal("4", editing.Fields[0].Value);
        Assert.True(model.Move(HierarchyFixture.Child, null));
        ui.Update();
        Assert.Null(view.Tree.Items.Single(item => item.Id == HierarchyFixture.Child).ParentId);
        Assert.Equal(1, owner.Document.Read().Content!.UndoCount);

        editing.Undo();
        ui.Update();
        Assert.Equal(HierarchyFixture.Parent, view.Tree.Items.Single(item => item.Id == HierarchyFixture.Child).ParentId);
        Assert.Equal(HierarchyFixture.Child, workspace.SelectedId);
        Assert.Equal("4", editing.Fields[0].Value);
        Assert.Equal(0, owner.Document.Read().Content!.UndoCount);
    }

    [Theory]
    [InlineData("workspace", false)]
    [InlineData("workspace", true)]
    [InlineData("commands", false)]
    [InlineData("commands", true)]
    [InlineData("editing", false)]
    [InlineData("editing", true)]
    [InlineData("factory", false)]
    [InlineData("factory", true)]
    [InlineData("duplicate", false)]
    [InlineData("duplicate", true)]
    public void BothProviders_RejectMissingDependenciesAndDuplicateHierarchy(string kind, bool microsoft)
    {
        using var test = new HierarchyFixture();
        Assert.Throws<InvalidOperationException>(() => App.Builder(configuration => { if (microsoft) configuration.UseDI(); }).Setup(context =>
        {
            context.Services(services =>
            {
                if (kind != "workspace") services.Singleton<EditorWorkspace>(_ => test.Workspace);
                if (kind != "commands") services.Singleton<EditorDocumentCommands>(_ => test.Owner.Commands);
                if (kind != "editing") services.Singleton<EditorSceneEditing>(_ => test.Transform.Editing);
                if (kind == "factory") services.Singleton<IFactory<IEditorHierarchyView>>(_ => throw new NotSupportedException());
            });
            context.UseAetherEditorHierarchy();
            if (kind == "duplicate") context.UseAetherEditorHierarchy();
        }).Build());
        Assert.False(test.Owner.Commands.Read().Closed); Assert.True(test.Transform.CanEdit);
    }

    private sealed class CountingStyle : IViewStyle<EditorHierarchyView>
    {
        public int Configurations;
        public void Configure(IViewStyleBuilder<EditorHierarchyView> styles)
        {
            Configurations++;
            styles.Root().Padding(17);
        }
    }
}
