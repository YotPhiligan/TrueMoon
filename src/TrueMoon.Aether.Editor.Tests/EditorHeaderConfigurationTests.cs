using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis.Windows;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Dependencies;
using TrueMoon.Extensions.DependencyInjection;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests;

public sealed class EditorHeaderConfigurationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothProviders_HeaderFactoryUsesSharedSimulationWithoutAnEditorViewModel(bool microsoft)
    {
        using var source = new HeaderFixture(); var style = new CountingStyle();
        using var app = App.Builder(context => { if (microsoft) context.UseDI(); }).Setup(context =>
        {
            Register(context, source);
            context.Services(services => services.Singleton<IViewStyle<EditorHeaderView>>(_ => style));
            Assert.Same(context, context.UseAetherEditorHeader());
        }).Build();
        var factory = app.Services.Resolve<IFactory<IEditorHeaderView, EditorHeaderArguments>>()!;
        Assert.Same(factory, app.Services.Resolve<IFactory<IEditorHeaderView, EditorHeaderArguments>>());
        Assert.NotNull(app.Services.Resolve<IFactory<IEditorHeaderViewModel, EditorHeaderModelArguments>>());
        Assert.Same(style, app.Services.Resolve<IViewStyle<EditorHeaderView>>());
        Assert.Null(app.Services.GetService(typeof(EditorViewModel)));
        Assert.Null(app.Services.GetService(typeof(EditorDocumentViewModel)));
        Assert.Null(app.Services.GetService(typeof(EditorInspectorViewModel)));
        var firstOverlays = new OverlayHost(new Panel()); var secondOverlays = new OverlayHost(new Panel());
        var firstFrame = WindowFrame.CreateDefault("First", firstOverlays);
        var secondFrame = WindowFrame.CreateDefault("Second", secondOverlays);
        var firstTitle = firstFrame.DefaultTitleBar!;
        var secondTitle = secondFrame.DefaultTitleBar!;
        var first = (EditorHeaderView)factory.Create(new(firstTitle, "First project", () => { }))!;
        var second = (EditorHeaderView)factory.Create(new(secondTitle, "Second project", () => { }))!;
        firstTitle.SetHeader(first);
        secondTitle.SetHeader(second);
        Assert.Equal(0, style.Configurations);
        var firstModel = Assert.IsType<EditorHeaderViewModel>(first.DataContext);
        var secondModel = Assert.IsType<EditorHeaderViewModel>(second.DataContext);
        Assert.NotSame(firstModel, secondModel);
        Assert.NotSame(firstModel.RunCommand, secondModel.RunCommand);
        var menus = new List<MenuBar>();
        var controls = new UiControlFactories();
        controls.Register(new Factory<MenuBar>(() =>
        {
            var menu = new MenuBar();
            menus.Add(menu);
            return menu;
        }));
        using var ui1 = IUiSessionFactory.Attach(firstFrame, new Surface(), new(1280, 800), null, new(), null, controls);
        using var ui2 = IUiSessionFactory.Attach(secondFrame, new Surface(), new(1280, 800), null, new(), null, controls);
        ui1.Update(); ui2.Update();
        var firstMenu = first.Menu; var secondMenu = second.Menu;
        Assert.Collection(menus, menu => Assert.Same(firstMenu, menu), menu => Assert.Same(secondMenu, menu));
        firstMenu.OpenGroup("file", ui1);
        secondMenu.OpenGroup("file", ui2);
        Assert.Same(firstMenu, firstOverlays.PopupOwner);
        Assert.Same(secondMenu, secondOverlays.PopupOwner);
        var firstRun = first.RunButton; var secondRun = second.RunButton;
        Assert.NotSame(first, second); Assert.NotSame(firstMenu, secondMenu); Assert.NotSame(firstRun, secondRun);
        Assert.Equal(2, style.Configurations);
        Assert.Equal("First project", first.Caption.Value); Assert.Equal("Second project", second.Caption.Value);
        Assert.Equal(firstModel.CaptionDescription, first.Caption.Tooltip);
        Assert.Same(firstModel.RunCommand, firstMenu.Groups.Single(group => group.Id == "simulation").Actions[0].Command);
        firstMenu.CloseMenu();
        secondMenu.CloseMenu();
        source.Refresh(SessionState.Stopped, candidate: true); ui1.Update(); ui2.Update();
        Assert.True(firstRun.IsEnabled); Assert.True(secondRun.IsEnabled);
        Assert.True(source.Model.CanRun);
        DocumentUiFixture.Click(ui1, firstRun);
        DocumentUiFixture.Wait(source.Commands.Pending);
        Assert.Equal([EditorCommand.Start, EditorCommand.Play], source.RuntimeCalls.ToArray());
        ui1.Dispose(); Assert.True(first.IsDisposed); Assert.False(second.IsDisposed);
        Assert.True(firstMenu.IsDisposed); Assert.True(firstRun.IsDisposed);
        Assert.False(secondMenu.IsDisposed); Assert.False(secondRun.IsDisposed);
        source.Refresh(SessionState.Playing, candidate: true); ui2.Update();
        Assert.True(second.PauseButton.IsEnabled); Assert.False(secondRun.IsEnabled);
        Assert.True(source.Model.CanPause);
        source.Model.Execute(EditorCommand.Pause);
        DocumentUiFixture.Wait(source.Commands.Pending);
        DocumentUiFixture.Click(ui2, second.StopButton);
        DocumentUiFixture.Wait(source.Commands.Pending);
        Assert.Equal([EditorCommand.Start, EditorCommand.Play, EditorCommand.Pause, EditorCommand.Stop], source.RuntimeCalls.ToArray());
        app.Dispose(); Assert.False(second.IsDisposed);
        ui2.Dispose(); Assert.True(second.IsDisposed); Assert.True(secondOverlays.IsDisposed);
        Assert.True(secondMenu.IsDisposed); Assert.True(secondRun.IsDisposed);
    }

    [Theory]
    [InlineData(nameof(IEditorSimulation))]
    [InlineData(nameof(EditorDocumentService))]
    [InlineData(nameof(EditorSceneEditing))]
    public void Registration_RejectsEachMissingPresentationBoundary(string missing)
    {
        using var source = new HeaderFixture();
        Assert.Throws<InvalidOperationException>(() => App.Builder(_ => { }).Setup(context =>
        {
            Register(context, source, missing); context.UseAetherEditorHeader();
        }).Build());
        Assert.False(source.Header.IsDisposed); Assert.False(source.Owner.Commands.Read().Closed);
    }

    [Fact]
    public void DisposingViewLeavesSuppliedHeaderModelCurrentUntilItsOwnerDisposesIt()
    {
        using var source = new HeaderFixture();
        using var ui = source.Ui();
        using var model = new EditorHeaderViewModel(source.Simulation, source.Documents.Service, source.Transform.Editing,
            new("Borrowed", () => { }) { Post = ui.Post });
        var panel = new Panel();
        var overlays = new OverlayHost(panel);
        var view = ViewCreation.Prepare(new EditorHeaderView(model), new EditorHeaderViewStyle());
        panel.Add(view);
        using (var presentation = DocumentUiFixture.Ui(overlays)) presentation.Update();
        Assert.True(view.IsDisposed);
        source.Owner.Run(DocumentCommand.Open, "room.aetherscene");
        source.Documents.Refresh();
        ui.Update();
        Assert.EndsWith(" · room.aetherscene", model.Caption);
        Assert.True(model.DocumentCommands[DocumentCommand.Save].CanExecute);
    }

    [Fact]
    public void Registration_RejectsNullContextAndDuplicateHeaderComposition()
    {
        Assert.Throws<ArgumentNullException>(() => HeaderConfigurationExtensions.UseAetherEditorHeader(null!));
        using var source = new HeaderFixture();
        Assert.Throws<InvalidOperationException>(() => App.Builder(_ => { }).Setup(context =>
        {
            Register(context, source); context.UseAetherEditorHeader(); context.UseAetherEditorHeader();
        }).Build());
    }

    [Fact]
    public void DefaultStyle_IsRegisteredAndInvalidCreationArgumentsDoNotDisposeBorrowedModelsOrHost()
    {
        using var source = new HeaderFixture();
        using var app = App.Builder(_ => { }).Setup(context => { Register(context, source); context.UseAetherEditorHeader(); }).Build();
        Assert.IsType<EditorHeaderViewStyle>(app.Services.Resolve<IViewStyle<EditorHeaderView>>());
        var factory = app.Services.Resolve<IFactory<IEditorHeaderView, EditorHeaderArguments>>()!;
        using var window = new Panel();
        Assert.Throws<ArgumentNullException>(() => factory.Create(null!));
        Assert.Throws<ArgumentNullException>(() => factory.Create(new(null!, "Editor", () => { })));
        Assert.Throws<ArgumentNullException>(() => factory.Create(new(window, null!, () => { })));
        Assert.Throws<ArgumentNullException>(() => factory.Create(new(window, "Editor", null!)));
        Assert.False(window.IsDisposed); Assert.Empty(window.Children);
        source.Model.Select("green-cube"); source.Documents.PathDraft = "still usable";
        Assert.Equal("green-cube", source.Model.SelectedId); Assert.False(source.Owner.Commands.Read().Closed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ModelFactoryFailure_DisconnectsQueueAndAllowsRetryWithTheSameHost(bool returnsNull)
    {
        using var source = new HeaderFixture();
        using var windowOwner = new Panel();
        var failure = new InvalidOperationException("Model activation failed.");
        var dispatchers = new List<Action<Action>>();
        using var app = App.Build(context =>
        {
            Register(context, source);
            context.Services(services => services.Singleton<IFactory<IEditorHeaderViewModel, EditorHeaderModelArguments>>(_ =>
                new Factory<IEditorHeaderViewModel, EditorHeaderModelArguments>(arguments =>
                {
                    dispatchers.Add(arguments.Post!);
                    if (dispatchers.Count == 1) return returnsNull ? null! : throw failure;
                    return new EditorHeaderViewModel(source.Simulation, source.Documents.Service, source.Transform.Editing, arguments);
                })));
            context.UseAetherEditorHeader();
        });
        var factory = app.Services.Resolve<IFactory<IEditorHeaderView, EditorHeaderArguments>>()!;
        var window = new EditorHeaderArguments(windowOwner, "Retry", () => { });

        var error = Assert.Throws<InvalidOperationException>(() => factory.Create(window));
        if (returnsNull) Assert.Equal("The header factory must return a model.", error.Message);
        else Assert.Same(failure, error);
        Assert.False(windowOwner.IsDisposed);
        var calls = 0;
        Assert.Single(dispatchers)(() => calls++);
        using var ui = DocumentUiFixture.Ui(windowOwner);
        ui.Update();
        Assert.Equal(0, calls);

        using var header = Assert.IsType<EditorHeaderView>(factory.Create(window));
        Assert.Equal("Retry", header.DataContext!.Caption);
        dispatchers[1](() => calls++);
        ui.Update();
        Assert.Equal(1, calls);
        header.Dispose();
        dispatchers[1](() => calls++);
        ui.Update();
        Assert.Equal(1, calls);
    }

    private static void Register(IAppConfigurationContext context, HeaderFixture source, string? missing = null) => context.Services(services =>
    {
        if (missing != nameof(IEditorSimulation)) services.Singleton<IEditorSimulation>(_ => source.Simulation);
        if (missing != nameof(EditorDocumentService)) services.Singleton<EditorDocumentService>(_ => source.Documents.Service);
        if (missing != nameof(EditorSceneEditing)) services.Singleton<EditorSceneEditing>(_ => source.Transform.Editing);
    });
    private sealed class CountingStyle : IViewStyle<EditorHeaderView>
    { public int Configurations; public void Configure(IViewStyleBuilder<EditorHeaderView> styles) { Configurations++; new EditorHeaderViewStyle().Configure(styles); } }
    private sealed class Surface : IUiRenderSurface
    {
        public ITextLayoutService TextLayout { get; } = new TextLayout();
        public void VerifyAvailable() { } public void Resize(UiViewport viewport) { } public void Render(Element root, UiViewport viewport, UiPresenters? presenters = null) { } public void Dispose() { }
    }
    private sealed class TextLayout : ITextLayoutService
    { public Size Measure(string text, float fontSize, string fontFamily) => new(text.Length * fontSize / 2, fontSize); }
}
