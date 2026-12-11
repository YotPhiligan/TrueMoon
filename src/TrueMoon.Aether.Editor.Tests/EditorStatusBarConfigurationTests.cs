using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Tooling.Editing;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Dependencies;
using TrueMoon.Extensions.DependencyInjection;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests;

public sealed class EditorStatusBarConfigurationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothProviders_StatusViewsTrackSharedWorkspaceWithoutAnEditorViewModel(bool microsoft)
    {
        using var source = new HeaderFixture();
        source.Model.Dispose();
        var barStyle = new CountingBarStyle(); var popupStyle = new CountingPopupStyle();
        using var app = App.Builder(context => { if (microsoft) context.UseDI(); }).Setup(context =>
        {
            Register(context, source);
            context.Services(services =>
            {
                services.Singleton<IViewStyle<EditorStatusBarView>>(_ => barStyle);
                services.Singleton<IViewStyle<EditorStatusPopupView>>(_ => popupStyle);
            });
            Assert.Same(context, context.UseAetherEditorStatusBar());
        }).Build();
        var factory = app.Services.Resolve<IFactory<IEditorStatusBarView>>()!;
        var popups = app.Services.Resolve<IFactory<IEditorStatusPopupView, EditorStatusPopupArguments>>()!;
        var model = app.Services.Resolve<EditorStatusBarViewModel>()!;
        Assert.Null(app.Services.GetService(typeof(EditorViewModel)));
        Assert.Null(app.Services.GetService(typeof(EditorDocumentViewModel)));
        Assert.Null(app.Services.GetService(typeof(EditorInspectorViewModel)));
        Assert.Same(factory, app.Services.Resolve<IFactory<IEditorStatusBarView>>());
        Assert.Same(popups, app.Services.Resolve<IFactory<IEditorStatusPopupView, EditorStatusPopupArguments>>());
        Assert.Same(model, app.Services.Resolve<EditorStatusBarViewModel>());
        Assert.Same(barStyle, app.Services.Resolve<IViewStyle<EditorStatusBarView>>());
        Assert.Same(popupStyle, app.Services.Resolve<IViewStyle<EditorStatusPopupView>>());
        using var firstHost = new OverlayHost(new Panel());
        using var secondHost = new OverlayHost(new Panel());
        using var first = (EditorStatusBarView)factory.Create()!;
        using var second = (EditorStatusBarView)factory.Create()!;
        ((Panel)firstHost.Content).Add(first); ((Panel)secondHost.Content).Add(second);
        using var firstUi = IUiSessionFactory.Attach(firstHost, new Surface(), new(1280, 800));
        using var secondUi = IUiSessionFactory.Attach(secondHost, new Surface(), new(1280, 800));
        firstUi.Update(); secondUi.Update();
        DocumentUiFixture.Click(firstUi, first.DetailsButton);
        DocumentUiFixture.Click(secondUi, second.PreviewButton);
        firstUi.Update(); secondUi.Update();
        var firstPopup = Assert.IsType<EditorStatusPopupView>(firstHost.Popup);
        var secondPopup = Assert.IsType<EditorStatusPopupView>(secondHost.Popup);
        Assert.Same(model, first.DataContext); Assert.Same(model, second.DataContext);
        Assert.Same(model, firstPopup.DataContext); Assert.Same(model, secondPopup.DataContext);
        var firstSummary = first.SummaryButton; var secondSummary = second.SummaryButton;
        Assert.NotSame(first, second); Assert.NotSame(firstSummary, secondSummary);
        Assert.NotSame(first.Bar, second.Bar);
        var firstError = firstPopup.Error; var secondError = secondPopup.Error;
        Assert.NotSame(firstError, secondError);
        Assert.Equal("Сведения о редакторе", firstPopup.Title.Value); Assert.Equal("Edit Preview", secondPopup.Title.Value);
        Assert.Equal(2, barStyle.Configurations); Assert.Equal(2, popupStyle.Configurations);
        source.Workspace.Refresh(new(SessionState.Playing, Tick: 217, ProcessId: 315),
            EditorWorkspaceTests.Status(GameEditorOperation.Idle, true));
        firstUi.Update(); secondUi.Update();
        Assert.Equal(EditorStatusKind.Running, model.Kind);
        Assert.Contains("Tick 217 · PID 315", model.RuntimeDetails);
        Assert.Equal("Симуляция", first.SummaryButton.Value); Assert.Equal("Симуляция", second.SummaryButton.Value);
        firstUi.Dispose();
        Assert.True(firstSummary.IsDisposed); Assert.True(firstError.IsDisposed);
        Assert.False(second.IsDisposed); Assert.False(secondPopup.IsDisposed);
        Assert.True(firstHost.IsDisposed); Assert.False(secondHost.IsDisposed);
        Assert.Equal(0, barStyle.Disposals); Assert.Equal(0, popupStyle.Disposals);
        source.Workspace.Refresh(new(SessionState.Paused), EditorWorkspaceTests.Status(GameEditorOperation.Idle, true));
        secondUi.Update();
        Assert.Equal("Симуляция на паузе", second.SummaryButton.Value);
        source.Documents.PathDraft = "borrowed models remain usable.aetherscene";
        Assert.Equal("borrowed models remain usable.aetherscene", source.Documents.PathDraft);
        Assert.False(source.Owner.Commands.Read().Closed);
        app.Dispose();
        Assert.False(second.IsDisposed); Assert.False(secondPopup.IsDisposed);
        Assert.Equal(1, barStyle.Disposals); Assert.Equal(1, popupStyle.Disposals);
        Assert.Throws<ObjectDisposedException>(() => model.ShowPreview());
        secondUi.Dispose();
        Assert.True(secondSummary.IsDisposed); Assert.True(secondError.IsDisposed);
    }

    [Theory]
    [InlineData(nameof(EditorWorkspace))]
    [InlineData(nameof(IEditorSimulation))]
    [InlineData(nameof(EditorDocumentService))]
    [InlineData(nameof(EditorSceneEditing))]
    public void Registration_RejectsEachMissingPresentationBoundary(string missing)
    {
        using var source = new HeaderFixture();
        var error = Assert.Throws<InvalidOperationException>(() => App.Builder(_ => { }).Setup(context =>
        {
            Register(context, source, missing); context.UseAetherEditorStatusBar();
        }).Build());
        Assert.Equal("Configure editor presentation and editing before the status bar.", error.Message);
        Assert.False(source.Header.IsDisposed); Assert.False(source.Owner.Commands.Read().Closed);
    }

    [Fact]
    public void Registration_RejectsNullContextAndRepeatedComposition()
    {
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => StatusBarConfigurationExtensions.UseAetherEditorStatusBar(null!)).ParamName);
        using var source = new HeaderFixture();
        var error = Assert.Throws<InvalidOperationException>(() => App.Builder(_ => { }).Setup(context =>
        {
            Register(context, source); context.UseAetherEditorStatusBar(); context.UseAetherEditorStatusBar();
        }).Build());
        Assert.Equal("Editor status bar is already registered.", error.Message);
    }

    [Theory]
    [InlineData("model")]
    [InlineData("bar-factory")]
    [InlineData("popup-factory")]
    public void Registration_RejectsEachPreexistingStatusBoundary(string existing)
    {
        using var source = new HeaderFixture();
        var error = Assert.Throws<InvalidOperationException>(() => App.Builder(_ => { }).Setup(context =>
        {
            Register(context, source);
            context.Services(services =>
            {
                switch (existing)
                {
                    case "model":
                        services.Singleton<EditorStatusBarViewModel>(_ => new(source.Workspace, source.Simulation, source.Documents.Service, source.Transform.Editing)); break;
                    case "bar-factory":
                        services.Singleton<IFactory<IEditorStatusBarView>>(_ =>
                            new Factory<IEditorStatusBarView>(() => throw new InvalidOperationException("must not activate"))); break;
                    case "popup-factory":
                        services.Singleton<IFactory<IEditorStatusPopupView, EditorStatusPopupArguments>>(_ =>
                            new Factory<IEditorStatusPopupView, EditorStatusPopupArguments>(arguments => throw new InvalidOperationException("must not activate"))); break;
                }
            });
            context.UseAetherEditorStatusBar();
        }).Build());
        Assert.Equal("Editor status bar is already registered.", error.Message);
        Assert.False(source.Owner.Commands.Read().Closed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothProviders_DefaultStylesAndInvalidPopupArgumentsPreserveBorrowedModels(bool microsoft)
    {
        using var source = new HeaderFixture();
        using var app = App.Builder(context => { if (microsoft) context.UseDI(); }).Setup(context =>
        { Register(context, source); context.UseAetherEditorStatusBar(); }).Build();
        Assert.IsType<EditorStatusBarViewStyle>(app.Services.Resolve<IViewStyle<EditorStatusBarView>>());
        Assert.IsType<EditorStatusPopupViewStyle>(app.Services.Resolve<IViewStyle<EditorStatusPopupView>>());
        var factory = app.Services.Resolve<IFactory<IEditorStatusBarView>>()!;
        var popups = app.Services.Resolve<IFactory<IEditorStatusPopupView, EditorStatusPopupArguments>>()!;
        var model = app.Services.Resolve<EditorStatusBarViewModel>()!;
        Assert.Throws<ArgumentNullException>(() => popups.Create(null!));
        source.Refresh(SessionState.Playing, candidate: true);
        Assert.Equal(EditorStatusKind.Running, model.Kind);
        source.Documents.PathDraft = "next.aetherscene"; source.Transform.Refresh(null);
        Assert.Equal(SessionState.Playing, source.Model.RuntimeState); Assert.Equal("next.aetherscene", source.Documents.PathDraft);
        Assert.False(source.Owner.Commands.Read().Closed);
        using var bar = (EditorStatusBarView)factory.Create()!; using var popup = (EditorStatusPopupView)popups.Create(new(false))!;
        Assert.Same(model, bar.DataContext); Assert.Same(model, popup.DataContext);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public void StyleFailure_DisposesUnpublishedBarOrPopupAndPreservesBorrowedModels(bool microsoft, bool popup, bool cleanupFailure)
    {
        using var source = new HeaderFixture();
        var failure = new IOException("status style failed"); var cleanup = new IOException("status cleanup failed");
        var resource = new Resource(cleanupFailure ? cleanup : null); Element unpublished = null!;
        Element? preparedDiagnostic = null;
        using var app = App.Builder(context => { if (microsoft) context.UseDI(); }).Setup(context =>
        {
            Register(context, source);
            context.Services(services =>
            {
                if (popup) services.Singleton<IViewStyle<EditorStatusPopupView>>(_ => new FailingPopupStyle(view =>
                {
                    unpublished = view; preparedDiagnostic = view.Error; view.Own(resource);
                }, failure));
                else services.Singleton<IViewStyle<EditorStatusBarView>>(_ => new FailingBarStyle(view =>
                {
                    unpublished = view; preparedDiagnostic = view.SummaryButton; view.Own(resource);
                }, failure));
            });
            context.UseAetherEditorStatusBar();
        }).Build();
        var model = app.Services.Resolve<EditorStatusBarViewModel>()!;
        using var host = new OverlayHost(new Panel());
        var bars = app.Services.Resolve<IFactory<IEditorStatusBarView>>()!;
        var trigger = popup ? (EditorStatusBarView)bars.Create() : null;
        if (trigger != null) ((Panel)host.Content!).Add(trigger);
        using var ui = IUiSessionFactory.Attach(host, new Surface(), new(1280, 800));
        ui.Update();
        if (trigger != null)
        {
            var error = Record.Exception(() => DocumentUiFixture.Click(ui, trigger.DetailsButton));
            if (cleanupFailure)
                Assert.Collection(Assert.IsType<AggregateException>(error).Flatten().InnerExceptions,
                    value => Assert.Same(failure, value), value => Assert.Same(cleanup, value));
            else Assert.Same(failure, error);
        }
        else
        {
            var candidate = (EditorStatusBarView)bars.Create()!;
            var content = Assert.IsType<Panel>(host.Content);
            var error = Record.Exception(() => content.Add(candidate));
            Assert.Empty(content.Children);
            var disposal = Record.Exception(candidate.Dispose);
            Assert.Same(failure, error);
            Assert.Same(cleanupFailure ? cleanup : null, disposal);
        }
        Assert.NotNull(unpublished); Assert.True(unpublished.IsDisposed);
        Assert.All(Tree(unpublished), element => Assert.True(element.IsDisposed));
        Assert.True(preparedDiagnostic!.IsDisposed);
        Assert.Equal(1, resource.Disposals); Assert.False(host.IsDisposed); Assert.Null(host.Popup); Assert.Single(host.Children);
        source.Refresh(SessionState.Playing, candidate: true);
        Assert.Equal(EditorStatusKind.Running, model.Kind);
        source.Documents.PathDraft = "after failure.aetherscene"; source.Transform.Refresh(null);
        Assert.Equal(SessionState.Playing, source.Model.RuntimeState); Assert.Equal("after failure.aetherscene", source.Documents.PathDraft);
        Assert.False(source.Owner.Commands.Read().Closed);
    }

    private static IEnumerable<Element> Tree(Element element)
    { yield return element; foreach (var child in element.Children) foreach (var descendant in Tree(child)) yield return descendant; }

    private static void Register(IAppConfigurationContext context, HeaderFixture source, string? missing = null) => context.Services(services =>
    {
        if (missing != nameof(EditorWorkspace)) services.Singleton<EditorWorkspace>(_ => source.Workspace);
        if (missing != nameof(IEditorSimulation)) services.Singleton<IEditorSimulation>(_ => source.Simulation);
        if (missing != nameof(EditorDocumentService)) services.Singleton<EditorDocumentService>(_ => source.Documents.Service);
        if (missing != nameof(EditorSceneEditing)) services.Singleton<EditorSceneEditing>(_ => source.Transform.Editing);
    });

    private sealed class CountingBarStyle : IViewStyle<EditorStatusBarView>, IDisposable
    {
        public int Configurations, Disposals;
        public void Configure(IViewStyleBuilder<EditorStatusBarView> styles) { Configurations++; new EditorStatusBarViewStyle().Configure(styles); }
        public void Dispose() => Disposals++;
    }
    private sealed class CountingPopupStyle : IViewStyle<EditorStatusPopupView>, IDisposable
    {
        public int Configurations, Disposals;
        public void Configure(IViewStyleBuilder<EditorStatusPopupView> styles) { Configurations++; new EditorStatusPopupViewStyle().Configure(styles); }
        public void Dispose() => Disposals++;
    }
    private sealed class FailingBarStyle(Action<EditorStatusBarView> capture, Exception failure) : IViewStyle<EditorStatusBarView>
    { public void Configure(IViewStyleBuilder<EditorStatusBarView> styles) { styles.Part(view => { capture(view); return view.SummaryButton; }).FontSize(12); throw failure; } }
    private sealed class FailingPopupStyle(Action<EditorStatusPopupView> capture, Exception failure) : IViewStyle<EditorStatusPopupView>
    { public void Configure(IViewStyleBuilder<EditorStatusPopupView> styles) { styles.Part(view => { capture(view); return view.Title; }).FontSize(12); throw failure; } }
    private sealed class Resource(Exception? failure) : IDisposable
    { public int Disposals; public void Dispose() { Disposals++; if (failure != null) throw failure; } }
    private sealed class Surface : IUiRenderSurface
    {
        public ITextLayoutService TextLayout { get; } = new TextLayout();
        public void VerifyAvailable() { } public void Resize(UiViewport viewport) { } public void Render(Element root, UiViewport viewport, UiPresenters? presenters = null) { } public void Dispose() { }
    }
    private sealed class TextLayout : ITextLayoutService
    { public Size Measure(string text, float fontSize, string fontFamily) => new(text.Length * fontSize / 2, fontSize); }
}
