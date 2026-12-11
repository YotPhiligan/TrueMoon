using TrueMoon.Argentis.Painting;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Layout;
using TrueMoon.Dependencies;
using TrueMoon.Extensions.DependencyInjection;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests;

public sealed class EditorViewFactoryTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DiFactory_BorrowsSharedModelAndStyleWhileSessionsOwnIndependentViews(bool di)
    {
        var workspace = new EditorWorkspace(EditorScene.Demo()); var style = new CountingStyle(); var models = 0;
        var app = App.Builder(configuration => { if (di) configuration.UseDI(); }).Setup(context => context.Services(services => services
            .Singleton<EditorWorkspace>(_ => workspace)
            .Singleton<EditorCommands>(_ => new((_, _) => Task.CompletedTask, CancellationToken.None))
            .Singleton<EditorViewModel>(resolver => { models++; return new(resolver.Resolve<EditorWorkspace>()!, resolver.Resolve<EditorCommands>()!); })
            .Singleton<IViewStyle<EditorView>>(_ => style)
            .ViewFactory<IEditorView>(resolver => new Factory<IEditorView>(() =>
                new EditorView(resolver.Resolve<EditorViewModel>()!, resolver.Resolve<IViewStyle<EditorView>>()!))))).Build();
        var factory = app.Services.Resolve<IFactory<IEditorView>>()!; var model = app.Services.Resolve<EditorViewModel>()!;
        var first = (EditorView)factory.Create()!; var second = (EditorView)factory.Create()!;
        var firstOwned = new CleanupCounter(); var secondOwned = new CleanupCounter(); first.Own(firstOwned); second.Own(secondOwned);
        using var firstUi = Create(first); using var secondUi = Create(second); firstUi.Update(); secondUi.Update();
        Assert.Same(model, first.DataContext); Assert.Same(model, second.DataContext); Assert.Equal(1, models); Assert.Equal(2, style.Configurations);
        var firstInput = new SemanticUiInput(firstUi);
        var secondInput = new SemanticUiInput(secondUi);
        var redTarget = UiSemanticId.Create("editor.scene.entity", "red-cube");
        var greenTarget = UiSemanticId.Create("editor.scene.entity", "green-cube");
        Assert.NotSame(first, second); Assert.NotSame(first.Canvas, second.Canvas);
        Assert.NotSame(firstInput.Control(redTarget), secondInput.Control(redTarget));
        model.Select("green-cube"); firstUi.Update(); secondUi.Update();
        Assert.Equal(ControlTone.Accent, Assert.IsType<Button>(firstInput.Control(greenTarget)).Tone);
        Assert.Equal(ControlTone.Accent, Assert.IsType<Button>(secondInput.Control(greenTarget)).Tone);
        firstUi.Dispose(); Assert.Equal(1, firstOwned.Disposals); Assert.Equal(0, secondOwned.Disposals);
        model.Select("switch");
        Assert.Equal(ControlTone.Accent, Assert.IsType<Button>(secondInput.Control(UiSemanticId.Create("editor.scene.entity", "switch"))).Tone);
        app.Dispose();
        Assert.True(first.IsDisposed); Assert.False(second.IsDisposed); Assert.Equal(0, secondOwned.Disposals);
        Assert.Throws<ObjectDisposedException>(() => model.Select("red-cube"));
        secondUi.Dispose(); app.Dispose();
        Assert.Equal(1, firstOwned.Disposals); Assert.Equal(1, secondOwned.Disposals); Assert.Equal(2, style.Configurations);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AttachFailure_DisposesAdoptedTreeAndPreservesBorrowedModelAndErrors(bool cleanupFailure)
    {
        using var model = new EditorViewModel(new(EditorScene.Demo()), new EditorCommands((_, _) => Task.CompletedTask, CancellationToken.None));
        var expected = new IOException("style creation failed"); var cleanup = new IOException("unpublished view cleanup failed");
        var resource = new CleanupCounter(cleanupFailure ? cleanup : null);
        Element? layer = null;
        var style = new FailingStyle(view => { layer = view.Child!; layer.Own(resource); }, expected);
        using var view = new EditorView(model, style);
        var error = Record.Exception(() => Create(view));
        if (cleanupFailure) Assert.Collection(Assert.IsType<AggregateException>(error).Flatten().InnerExceptions,
            cause => Assert.Same(expected, cause), cause => Assert.Same(cleanup, cause));
        else Assert.Same(expected, error);
        Assert.False(view.IsDisposed); Assert.False(view.IsAttached); Assert.Null(view.Child);
        Assert.True(Assert.IsAssignableFrom<Element>(layer).IsDisposed);
        Assert.True(view.Canvas.IsDisposed); Assert.Equal(1, resource.Disposals);
        model.Select("green-cube"); Assert.Equal("green-cube", model.SelectedId); Assert.True(model.CanBuild);
    }

    [Fact]
    public void UnshownEditor_ReleasesCanvasWithoutCreatingOverlayOrPanels()
    {
        using var model = new EditorViewModel(new(EditorScene.Demo()), new EditorCommands((_, _) => Task.CompletedTask, CancellationToken.None));
        var panels = 0;
        using var view = new EditorView(model, new EditorViewStyle(), new()
        {
            Documents = new(new Factory<EditorDocumentView>(() => { panels++; throw new InvalidOperationException("An unshown editor must not create panels."); }))
        });
        var canvas = new CleanupCounter();
        view.Canvas.Own(canvas);
        Assert.Null(view.Child);
        Assert.Null(EditorShellProbe.Find<Element>(view, "editor.overlays"));

        view.Dispose();

        Assert.Equal(0, panels);
        Assert.Equal(1, canvas.Disposals);
        model.Select("green-cube"); Assert.Equal("green-cube", model.SelectedId);
    }

    [Fact]
    public void EmbeddedEditor_ReattachRetainsAnchorsAndRefreshesLegacySelection()
    {
        using var model = new EditorViewModel(new(EditorScene.Demo()), new EditorCommands((_, _) => Task.CompletedTask, CancellationToken.None));
        using var view = new EditorView(model, new EditorViewStyle());
        var canvas = view.Canvas;
        var parent = new Panel().WithChildren(view);
        using var ui = Create(parent); ui.Update();
        var overlays = view.FindOverlays();
        model.Select("red-cube"); ui.Update();
        var input = new SemanticUiInput(ui);
        var greenTarget = UiSemanticId.Create("editor.scene.entity", "green-cube");
        var red = Assert.IsType<Button>(input.Control(UiSemanticId.Create("editor.scene.entity", "red-cube")));
        var green = Assert.IsType<Button>(input.Control(greenTarget));
        Assert.Equal(ControlTone.Accent, red.Tone); Assert.Same(overlays, view.Child); Assert.True(canvas.IsAttached);

        parent.Items.Remove(view);
        model.Select("green-cube"); ui.Update();
        Assert.Equal(ControlTone.Accent, red.Tone); Assert.Equal(ControlTone.Neutral, green.Tone);
        Assert.False(canvas.IsAttached);
        parent.Add(view); ui.Update();

        Assert.Same(overlays, view.Child); Assert.True(canvas.IsAttached);
        Assert.Same(green, input.Control(greenTarget));
        Assert.Equal(ControlTone.Neutral, red.Tone); Assert.Equal(ControlTone.Accent, green.Tone);
    }

    private static IUiSession Create(Element root) => IUiSessionFactory.Attach(root, new Surface(), new(1280, 800));
    private sealed class CountingStyle : IViewStyle<EditorView>
    {
        public int Configurations;
        public void Configure(IViewStyleBuilder<EditorView> styles) { Configurations++; new EditorViewStyle().Configure(styles); }
    }
    private sealed class FailingStyle(Action<EditorView> capture, Exception error) : IViewStyle<EditorView>
    {
        public void Configure(IViewStyleBuilder<EditorView> styles)
        { styles.Part(view => { capture(view); return view.FindErrorLabel(); }).FontSize(13); throw error; }
    }
    private sealed class CleanupCounter(Exception? error = null) : IDisposable
    {
        public int Disposals;
        public void Dispose() { Disposals++; if (error != null) throw error; }
    }
    private sealed class Surface : IUiRenderSurface
    {
        public ITextLayoutService TextLayout { get; } = new TextLayout();
        public void VerifyAvailable() { }
        public void Resize(UiViewport viewport) { }
        public void Render(Element root, UiViewport viewport, UiPresenters? presenters = null) { }
        public void Dispose() { }
    }
    private sealed class TextLayout : ITextLayoutService
    { public Size Measure(string text, float fontSize, string fontFamily) => new(text.Length * fontSize / 2, fontSize); }
}
