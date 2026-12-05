using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Windows;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.Tests.Inspector;
using TrueMoon.Aether.Editor.Tests.Projects;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Diagnostics;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Editor.UI.Hierarchy;
using TrueMoon.Aether.Tooling.Hosting;
using TrueMoon.Aether.Tooling.Projects;
using TrueMoon.Aether.Tooling.Scenes;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Argentis;
using TrueMoon.Dependencies;
using TrueMoon.Extensions.DependencyInjection;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests;

public sealed class EditorWindowCompositionTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothProviders_StandardFactoryBorrowsInjectedStyleAndViewsAndDoesNotCreateGpuOrOwnProducts(bool microsoft)
    {
        using var files = new ProjectFixture(); using var h = new EditorMainWindowFixture(); var runtime = new EditorWindowNeverRuntime();
        using var app = EditorWindowTestGraph.Build(files, runtime, microsoft, context =>
        {
            context.Services(services => services.Singleton<EditorViewModel>(_ => h.Model)
                .Singleton<IEditorDocuments>(_ => new EditorDocuments(h.Documents.Service)).ViewFactory<IEditorView>(_ => h.Views)
                .Singleton<IViewStyle<EditorMainWindow>>(_ => h.RootStyle));
        }, context => context.UseAetherEditorWindow(EditorWindowTestGraph.Fonts));
        Assert.Equal(0, h.ViewCreations); Assert.Equal(0, h.RootStyle.Configurations); Assert.Equal(0, runtime.Launches);
        var factory = app.Services.Resolve<IFactory<IEditorMainWindow, EditorMainWindowArguments>>()!;
        Assert.Same(factory, app.Services.Resolve<IFactory<IEditorMainWindow, EditorMainWindowArguments>>());
        Assert.Same(h.RootStyle, app.Services.Resolve<IViewStyle<EditorMainWindow>>());
        var first = (EditorMainWindow)factory.Create(new("First", new(1280, 800)))!;
        var second = (EditorMainWindow)factory.Create(new("Second", new(1500, 900)))!;
        Assert.Same(h.Model, first.DataContext!.EditorModel); Assert.Same(h.Model, second.EditorView.DataContext);
        Assert.NotSame(first.EditorView, second.EditorView); Assert.Equal(2, h.ViewCreations); Assert.Equal(0, h.RootStyle.Configurations);
        Assert.Equal(0, h.ViewStyle.Configurations);
        var engine = app.Services.Resolve<AetherHost>()!;
        Assert.Equal(0, engine.Gpu.ResourceCount); Assert.Equal(0, engine.Gpu.OpenHandleCount); Assert.Equal(0, runtime.Launches);
        Assert.False(Directory.Exists(Path.Combine(files.Root, "reports")));
        first.Dispose(); Assert.False(second.IsDisposed); Assert.Equal(0, h.RootStyle.Disposals);
        app.Dispose(); Assert.False(second.IsDisposed); Assert.Equal(1, h.RootStyle.Disposals);
        second.Dispose(); Assert.True(second.EditorView.IsDisposed); Assert.Equal(1, h.RootStyle.Disposals);
        Assert.Equal(0, h.ViewStyle.Configurations);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothProviders_WindowCaptionAndAccessiblePathFollowTheCurrentDocumentWithoutPanelModel(bool microsoft)
    {
        using var files = new ProjectFixture(); var runtime = new EditorWindowNeverRuntime();
        using var app = EditorWindowTestGraph.Build(files, runtime, microsoft, before: context => context.Services(services => services
            .Singleton<EditorDocumentViewModel>(_ => throw new InvalidOperationException("The window must not resolve the document panel model."))
            .ViewFactory<IEditorView>(r => new Factory<IEditorView>(() => new EditorView(r.Resolve<EditorViewModel>()!, new EditorViewStyle())))),
            after: context => context.UseAetherEditorWindow(EditorWindowTestGraph.Fonts));
        var projects = app.Services.Resolve<EditorProjects>()!;
        var documents = app.Services.Resolve<EditorDocumentService>()!;
        var initialSubscribers = DocumentUiFixture.Subscribers(documents);
        var factory = app.Services.Resolve<IFactory<IEditorMainWindow, EditorMainWindowArguments>>()!;
        using var root = Assert.IsType<EditorMainWindow>(factory.Create(new("Editor", new(1280, 800))));
        var editor = root.Editor;
        Assert.Equal(initialSubscribers + 1, DocumentUiFixture.Subscribers(documents));
        using var ui = DocumentUiFixture.Ui(root);
        ui.Update();

        DocumentUiFixture.Wait(projects.OpenAsync(files.Manifest));
        var project = projects.Active!;
        var scene = project.Documents!;
        var firstPath = Path.Combine(project.Project.ScenesDirectory, "first.aetherscene");
        var secondPath = Path.Combine(project.Project.ScenesDirectory, "second.aetherscene");
        var captionPrefix = "Editor · " + project.Project.Description.Name;
        DocumentUiFixture.Wait(scene.LoadAsync(firstPath));
        documents.Refresh(); ui.Update();
        var firstTitle = captionPrefix + " · first.aetherscene";
        Assert.Equal(firstTitle, root.Title);
        Assert.Equal(firstTitle + "\n" + firstPath, root.AccessibleName);

        DocumentUiFixture.Wait(scene.LoadAsync(secondPath));
        documents.Refresh(); ui.Update();
        var secondTitle = captionPrefix + " · second.aetherscene";
        Assert.Equal(secondTitle, root.Title);
        Assert.Equal(secondTitle + "\n" + secondPath, root.AccessibleName);
        Assert.Same(editor, root.Editor);

        ui.Dispose();
        Assert.Equal(initialSubscribers, DocumentUiFixture.Subscribers(documents));
        Assert.False(project.IsClosed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothProviders_EmbeddedCompositionRetainsRawFactoryAndRegistersNoStandaloneRoot(bool microsoft)
    {
        using var files = new ProjectFixture(); var runtime = new EditorWindowNeverRuntime();
        using var app = EditorWindowTestGraph.Build(files, runtime, microsoft, after: context =>
        {
            context.Services(services =>
            {
                Assert.False(services.Exist<EditorWindow>());
                Assert.False(services.Exist<IViewStyle<EditorMainWindow>>());
                Assert.False(services.Exist<IFactory<IEditorMainWindow, EditorMainWindowArguments>>());
            });
            DocumentUiFixture.ConfigureHeadless(context);
        });
        var view = (EditorView)app.Services.Resolve<IFactory<IEditorView>>()!.Create()!;
        Assert.False((object)view is Window); Assert.Null(view.Parent); Assert.False(view.IsAttached);
        Assert.Null(view.Child);
        using var ui = DocumentUiFixture.HostedUi(app, view); ui.Update();
        Assert.NotNull(view.Child);
        app.Services.Resolve<EditorSession>()!.Present(ui, view);
        Assert.Same(view, ui.Root); Assert.Same(app.Services.Resolve<EditorViewModel>(), view.DataContext);
        Assert.False(view.IsDisposed); Assert.Equal(0, runtime.Launches); Assert.Equal(0, app.Services.Resolve<AetherHost>()!.Gpu.ResourceCount);
        ui.Dispose(); Assert.True(view.IsDisposed);
    }

    [Theory]
    [InlineData(false, false, "TrueMoon Aether Editor", 1280, 800)]
    [InlineData(true, false, "TrueMoon Aether Editor", 1280, 800)]
    [InlineData(false, true, "Custom caption", 1500, 900)]
    [InlineData(true, true, "", 1100, 700)]
    public void StandardRootCallback_UsesCopiedEffectiveSettingsAndPreservesCustomFactoryBeforeNativeAllocation(
        bool microsoft, bool custom, string expectedTitle, int width, int height)
    {
        using var files = new ProjectFixture(); var runtime = new EditorWindowNeverRuntime(); var calls = 0;
        EditorMainWindowArguments? seen = null; SilkUiWindowOptions configured = null!;
        IFactory<IEditorMainWindow, EditorMainWindowArguments> factory = new Factory<IEditorMainWindow, EditorMainWindowArguments>(arguments =>
        { calls++; seen = arguments; return null!; });
        var app = EditorWindowTestGraph.Build(files, runtime, microsoft,
            context => context.Services(services => services.Singleton<IFactory<IEditorMainWindow, EditorMainWindowArguments>>(_ => factory)),
            context => context.UseAetherEditorWindow(EditorWindowTestGraph.Fonts, options =>
            {
                configured = options;
                if (custom) { options.Title = expectedTitle; options.Width = width; options.Height = height; }
            }));
        Exception? startup = null;
        try
        {
            Assert.Same(factory, app.Services.Resolve<IFactory<IEditorMainWindow, EditorMainWindowArguments>>()); Assert.Equal(0, calls);
            configured.Title = "changed after setup"; configured.Width = 1; configured.Height = 2;
            var hosted = app.Services.Resolve<HostedUiWindow>()!;
            startup = Record.Exception(() => DocumentUiFixture.Wait(hosted.StartAsync()));
            Assert.IsType<InvalidOperationException>(startup); Assert.Contains("window factory returned null", startup.Message);
            Assert.Same(startup, Record.Exception(() => DocumentUiFixture.Wait(hosted.Completion)));
            Assert.Equal(1, calls); Assert.NotNull(seen); Assert.Equal(expectedTitle, seen.Title); Assert.Equal(new Size(width, height), seen.ClientSize);
            Assert.False(hosted.IsClosed); Assert.Null(hosted.AppearanceCapabilities);
            Assert.Equal(0, app.Services.Resolve<AetherHost>()!.Gpu.ResourceCount); Assert.Equal(0, runtime.Launches);
            Assert.Equal(0, app.Services.Resolve<AetherHost>()!.Gpu.OpenHandleCount);
        }
        finally { EditorWindowTestGraph.DisposeAfterRejectedStartup(app, startup); }
    }

    [Fact]
    public void DefaultHeaderCallback_ChainingReceivesOriginalEditorAndUsesBaseTitleExactlyOnce()
    {
        using var files = new ProjectFixture(); var runtime = new EditorWindowNeverRuntime();
        SilkUiWindowOptions configured = null!; Element? callbackContent = null; var callbackCalls = 0;
        var rootFactoryCalls = 0;
        var app = EditorWindowTestGraph.Build(files, runtime, false, context => context.Services(services => services
            .Singleton<IFactory<IEditorMainWindow, EditorMainWindowArguments>>(_ => new Factory<IEditorMainWindow, EditorMainWindowArguments>(_ => { rootFactoryCalls++; return null!; }))),
            context => context.UseAetherEditorWindow(EditorWindowTestGraph.Fonts, options =>
            {
                options.Title = "Custom Editor"; configured = options;
                var original = options.ConfigureDefaultTitleBar!;
                options.ConfigureDefaultTitleBar = (title, content, close) => { callbackCalls++; callbackContent = content; original(title, content, close); };
            }));
        Exception? startup = null;
        try
        {
            var hosted = app.Services.Resolve<HostedUiWindow>()!;
            startup = Record.Exception(() => DocumentUiFixture.Wait(hosted.StartAsync())); Assert.IsType<InvalidOperationException>(startup);
            var projects = app.Services.Resolve<EditorProjects>()!; DocumentUiFixture.Wait(projects.OpenAsync(files.Manifest));
            DocumentUiFixture.Wait(projects.Active!.Documents!.NewAsync(DocumentData.Scene()));
            app.Services.Resolve<EditorDocumentService>()!.Refresh();
            var model = new EditorMainWindowViewModel(app.Services.Resolve<EditorViewModel>()!, app.Services.Resolve<IEditorDocuments>()!, "Custom Editor");
            var root = new EditorMainWindow(model, app.Services.Resolve<IFactory<IEditorView>>()!,
                app.Services.Resolve<IViewStyle<EditorMainWindow>>()!, new("Custom Editor", new(1280, 800)));
            var close = 0; var frame = WindowFrame.CreateDefault(root.Title, root);
            Assert.Null(root.Child); Assert.Null(root.EditorView.Parent);
            Assert.Null(root.EditorView.Child);
            configured.ConfigureDefaultTitleBar!(frame.DefaultTitleBar!, root, () => close++);
            Assert.Null(root.EditorView.Child);
            // Borrow the App's panel factories for a distinct CPU-only session.
            using var rasterApp = App.Build(context =>
            {
                context.Services(services => services
                    .ViewFactory<IEditorHierarchyView>(_ => app.Services.Resolve<IFactory<IEditorHierarchyView>>()!)
                    .ViewFactory<IEditorDocumentView>(_ => app.Services.Resolve<IFactory<IEditorDocumentView>>()!)
                    .ViewFactory<IEditorInspectorView>(_ => app.Services.Resolve<IFactory<IEditorInspectorView>>()!)
                    .ViewFactory<IEditorDiagnosticsView>(_ => app.Services.Resolve<IFactory<IEditorDiagnosticsView>>()!));
                DocumentUiFixture.ConfigureHeadless(context);
            });
            using var ui = InspectorFixture.HostedUi(rasterApp, frame); ui.Update();
            Assert.Same(root.EditorView, root.Child); Assert.Same(root.EditorView.FindOverlays(), root.EditorView.Child);
            var expected = "Custom Editor · " + files.Resolved.Description.Name + " · Новая сцена *";
            var header = Assert.IsType<EditorHeaderView>(frame.DefaultTitleBar!.HeaderContent);
            Assert.Equal(expected, root.Title); Assert.Equal(expected, header.Caption.Value);
            Assert.Equal(root.AccessibleName, header.Caption.AccessibleName);
            Assert.Same(root.EditorView, callbackContent); Assert.Equal(1, callbackCalls); Assert.Equal(1, rootFactoryCalls);
            Assert.NotNull(app.Services.Resolve<IEditorSimulation>());
            Assert.Same(root, frame.Content); Assert.Single(DocumentUiFixture.Tree(frame).OfType<WindowFrame>());
            header.Menu.OpenGroup("file", ui); ui.Update();
            Assert.NotNull(root.EditorView.FindOverlays().Popup); Assert.Same(header.Menu, root.EditorView.FindOverlays().PopupOwner);
            header.Menu.Groups.Single(group => group.Id == "file").Actions.Single(action => action.Id == "file.exit").Command.Execute();
            Assert.Equal(1, close); Assert.False(app.Services.Resolve<EditorDocumentCommands>()!.Read().Exiting);
            Assert.Equal(0, runtime.Launches); Assert.Equal(0, app.Services.Resolve<AetherHost>()!.Gpu.ResourceCount);
            ui.Dispose();
        }
        finally { EditorWindowTestGraph.DisposeAfterRejectedStartup(app, startup); }
    }

    [Theory]
    [InlineData(1099, 800)]
    [InlineData(1098, 800)]
    [InlineData(1280, 699)]
    [InlineData(1280, 698)]
    public void StandardChromeMinimum_RejectsInvalidAdjacentAndLaterBlockedSizesBeforeAnyRoot(int width, int height)
    {
        using var files = new ProjectFixture(); var runtime = new EditorWindowNeverRuntime(); var roots = 0;
        var error = Record.Exception(() => EditorWindowTestGraph.Build(files, runtime, false,
            context => context.Services(services => services.Singleton<IFactory<IEditorMainWindow, EditorMainWindowArguments>>(_ =>
                new Factory<IEditorMainWindow, EditorMainWindowArguments>(_ => { roots++; return null!; }))),
            context => context.UseAetherEditorWindow(EditorWindowTestGraph.Fonts, window => { window.Width = width; window.Height = height; })));
        Assert.IsType<ArgumentOutOfRangeException>(error); Assert.Equal(0, roots); Assert.Equal(0, runtime.Launches);
        Assert.False(Directory.Exists(Path.Combine(files.Root, "reports")));
    }

    [Theory]
    [InlineData("missing-editor")]
    [InlineData("duplicate")]
    [InlineData("configure-error")]
    public void RegistrationFailures_DoNotCreateWindowOrRuntime(string kind)
    {
        using var files = new ProjectFixture(); var runtime = new EditorWindowNeverRuntime(); var configured = 0;
        var failure = new IOException("configure");
        var error = Record.Exception(() =>
        {
            if (kind == "missing-editor") App.Builder(_ => { }).Setup(context => context.UseAetherEditorWindow(EditorWindowTestGraph.Fonts)).Build();
            else EditorWindowTestGraph.Build(files, runtime, false, after: context =>
            {
                context.UseAetherEditorWindow(EditorWindowTestGraph.Fonts, _ => { configured++; if (kind == "configure-error") throw failure; });
                context.UseAetherEditorWindow(EditorWindowTestGraph.Fonts);
            });
        });
        if (kind == "configure-error") Assert.Same(failure, error); else Assert.IsType<InvalidOperationException>(error);
        Assert.Equal(kind == "missing-editor" ? 0 : 1, configured); Assert.Equal(0, runtime.Launches);
        Assert.False(Directory.Exists(Path.Combine(files.Root, "reports")));
        Assert.Throws<ArgumentNullException>(() => EditorWindowConfigurationExtensions.UseAetherEditorWindow(null!, EditorWindowTestGraph.Fonts));
        Assert.Throws<ArgumentNullException>(() => App.Builder(_ => { }).Setup(context => context.UseAetherEditorWindow(null!)).Build());
    }
}

internal static class EditorWindowTestGraph
{
    private static readonly Lazy<SkiaFontCatalog> FontCatalog = new(() => SkiaFontCatalog.Load("EditorWindowTests",
        new Dictionary<string, string> { ["EditorWindowTests"] = Path.Combine(AppContext.BaseDirectory, "Assets/Fonts/NotoSans-Regular.ttf") }));
    internal static SkiaFontCatalog Fonts => FontCatalog.Value;
    internal static T Complete<T>(Task<T> task) => task.WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult();
    internal static IApp Build(ProjectFixture files, EditorWindowNeverRuntime runtime, bool microsoft = false,
        Action<IAppConfigurationContext>? before = null, Action<IAppConfigurationContext>? after = null) =>
        App.Builder(configuration => { if (microsoft) configuration.UseDI(); }).Setup(context =>
        {
            context.Services(services => services.Singleton<IProjectStore>(_ => new TrueMoon.Aether.Editor.Tests.Projects.EditorProjectsTests.Store(files.Resolved))
                .Singleton<IProjectToolchain>(_ => new TrueMoon.Aether.Editor.Tests.Projects.EditorProjectsTests.Toolchain())
                .Singleton<ISceneDocumentStore>(_ => new DocumentStore()));
            before?.Invoke(context);
            context.UseAetherEditor(options =>
            {
                options.HostContractId = new('a', 64); options.GameBuildId = new('0', 64);
                options.ReportDirectory = Path.Combine(files.Root, "reports"); options.RuntimeFactory = _ => runtime;
            });
            after?.Invoke(context);
        }).Build();
    internal static void DisposeAfterRejectedStartup(IApp app, Exception? startup)
    {
        var cleanup = Record.Exception(app.Dispose);
        if (cleanup == null) return;
        Assert.NotNull(startup);
        var errors = cleanup is AggregateException aggregate ? aggregate.Flatten().InnerExceptions.ToArray() : [cleanup];
        Assert.All(errors, error => Assert.Same(startup, error));
    }
}
internal sealed class EditorWindowNeverRuntime : IRuntimeFactory, IDisposable
{
    internal int Launches, Disposals;
    public IRuntimeLease Create(SessionLaunch launch) { Launches++; throw new InvalidOperationException("No child is expected in window composition tests."); }
    public void Dispose() => Disposals++;
}
