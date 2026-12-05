using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis.Windows;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.Tests.Inspector;
using TrueMoon.Aether.Editor.Tests.Projects;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Diagnostics;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Diagnostics;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Runtime.Frames;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Tooling;
using TrueMoon.Aether.Tooling.Documents;
using TrueMoon.Aether.Tooling.Hosting;
using TrueMoon.Aether.Tooling.Preview;
using TrueMoon.Aether.Tooling.Projects;
using TrueMoon.Argentis;
using TrueMoon.Dependencies;
using TrueMoon.Extensions.DependencyInjection;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests;

public sealed class AetherEditorCompositionTests
{
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task EmptyApp_RegistrationAndStartupDoNotOpenProjectCreateViewOrLaunchRuntime(bool microsoft)
    {
        using var files = new ProjectFixture();
        var store = new EditorProjectsTests.Store(files.Resolved);
        var toolchain = new EditorProjectsTests.Toolchain();
        var runtime = new NeverRuntime(); var style = new ProbeStyle(); var factories = 0;
        await using var app = Builder(microsoft).Setup(context =>
        {
            context.Services(s => s.Singleton<IProjectStore>(_ => store).Singleton<IProjectToolchain>(_ => toolchain)
                .Singleton<IViewStyle<EditorView>>(_ => style));
            Assert.Same(context, context.UseAetherEditor(engine =>
            { Configure(engine, files, runtime); engine.RuntimeFactory = _ => { factories++; return runtime; }; }));
        }).Build();
        Assert.Equal(0, factories); Assert.Equal(0, style.Configurations); Assert.Equal(0, store.ReadCalls);
        Assert.False(Directory.Exists(Path.Combine(files.Root, "reports")));
        await app.StartAsync();
        var editor = app.Services.Resolve<EditorSession>()!;
        var engine = app.Services.Resolve<AetherHost>()!;
        Assert.Contains(editor, app.Services.ResolveAll<IStartable>());
        Assert.Contains(editor, app.Services.ResolveAll<IStoppable>());
        Assert.False((object)editor is IDisposable); Assert.False((object)editor is IAsyncDisposable);
        Assert.Equal(1, factories); Assert.Equal(0, runtime.Launches); Assert.Equal(0, style.Configurations);
        Assert.Equal(0, store.ReadCalls); Assert.Empty(toolchain.Paths);
        Assert.Null(app.Services.Resolve<EditorProjects>()!.Active);
        Assert.False(app.Services.Resolve<EditorWorkspace>()!.HasProject);
        Assert.Equal(SessionState.Stopped, engine.Supervisor.Status.State);
        Assert.Equal(0, engine.Gpu.ResourceCount); Assert.Equal(0, engine.Gpu.OpenHandleCount);
        await app.StopAsync();
        Assert.True(app.Services.Resolve<EditorProjects>()!.IsClosed);
        Assert.True(app.Services.Resolve<EditorDocumentCommands>()!.Read().Closed);
        Assert.True(engine.Editor.Status.Closed); Assert.Equal(0, runtime.Disposals);
        await app.DisposeAsync(); await app.DisposeAsync();
        Assert.Equal(1, runtime.Disposals); Assert.Equal(1, store.Disposals); Assert.Equal(1, toolchain.Disposals);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void ViewFactory_ParentOwnsIndependentViewsAndAppPreservesInjectedStyle(bool microsoft)
    {
        using var files = new ProjectFixture(); var runtime = new NeverRuntime(); var style = new ProbeStyle();
        using var app = Builder(microsoft).Setup(context =>
        {
            context.Services(s => s.Singleton<IViewStyle<EditorView>>(_ => style));
            context.UseAetherEditor(engine => Configure(engine, files, runtime));
            DocumentUiFixture.ConfigureHeadless(context);
        }).Build();
        var factory = app.Services.Resolve<IFactory<IEditorView>>()!;
        var editor = app.Services.Resolve<EditorSession>()!;
        var model = app.Services.Resolve<EditorViewModel>()!;
        using var first = (EditorView)factory.Create()!; using var second = (EditorView)factory.Create()!;
        Assert.Equal(0, style.Configurations); Assert.Null(first.Child); Assert.Null(second.Child);
        using var firstUi = DocumentUiFixture.HostedUi(app, first); using var secondUi = DocumentUiFixture.HostedUi(app, second);
        var diagnostics = app.Services.Resolve<EditorDiagnosticsViewModel>()!;
        Assert.False(diagnostics.IsOpen);
        Assert.Null(diagnostics.Snapshot().Presentation);
        var firstCanvas = first.FindViewport();
        var secondCanvas = second.FindViewport();
        Assert.Null(firstCanvas.Controller);
        Assert.Null(secondCanvas.Controller);
        firstUi.Update(); secondUi.Update(); editor.Present(firstUi, first); editor.Present(secondUi, second);
        var firstController = Assert.IsType<EditorViewportController>(firstCanvas.Controller);
        var secondController = Assert.IsType<EditorViewportController>(secondCanvas.Controller);
        Assert.NotEqual(firstController.ViewId, secondController.ViewId);
        editor.Present(firstUi, first);
        Assert.Same(firstController, firstCanvas.Controller);
        firstUi.Resize(new(1100, 760, 1.25f));
        Assert.Equal(1100, diagnostics.Snapshot().Presentation!.Width);
        Assert.Equal(1.25f, diagnostics.Snapshot().Presentation!.Scale);
        var viewportState=app.Services.Resolve<EditorViewportState>()!;
        Assert.True(firstController.IsActive); Assert.False(secondController.IsActive);
        Assert.Equal(firstController.ViewId, viewportState.ActiveView);
        Assert.Null(editor.ReadPresentedView(first)); Assert.Null(editor.ReadPresentedView(second));
        Assert.Same(model, first.DataContext); Assert.Same(model, second.DataContext);
        Assert.Same(style, app.Services.Resolve<IViewStyle<EditorView>>()); Assert.Equal(2, style.Configurations);
        Assert.NotSame(first, second); Assert.NotSame(first.FindDocuments(), second.FindDocuments());
        Assert.NotSame(first.FindInspector(), second.FindInspector()); Assert.NotSame(first.FindHierarchy(), second.FindHierarchy());
        Assert.NotSame(firstCanvas, secondCanvas); Assert.NotNull(first.FindStatusBar());
        firstUi.Dispose(); Assert.True(first.IsDisposed); Assert.False(second.IsDisposed);
        Assert.Null(firstCanvas.Controller);
        Assert.False(firstController.Activate());
        Assert.Same(secondController, secondCanvas.Controller);
        Assert.Null(diagnostics.Snapshot().Presentation);
        editor.Present(secondUi, second);
        Assert.Equal(secondUi.Viewport.Width, diagnostics.Snapshot().Presentation!.Width);
        Assert.True(secondController.IsActive); Assert.Equal(secondController.ViewId, viewportState.ActiveView);
        Assert.IsType<InvalidOperationException>(Complete(Task.Run(() => Record.Exception(() => editor.Present(secondUi, second)))));
        using (var third = (EditorView)factory.Create()!)
        {
            Assert.Same(model, third.DataContext);
            Assert.Null(third.Child);
        }
        Assert.Equal(2, style.Configurations);
        Assert.Throws<ObjectDisposedException>(() => editor.Present(firstUi, first));
        Assert.Throws<ObjectDisposedException>(() => editor.ReadPresentedView(first));
        Assert.Equal(0, runtime.Launches);
        var status = app.Services.Resolve<AetherHost>()!.Editor.Status;
        using var unowned = (EditorView)factory.Create()!;
        app.Dispose();
        Assert.True(second.IsDisposed); Assert.False(unowned.IsDisposed);
        Assert.Throws<ObjectDisposedException>(() => model.Refresh(new(SessionState.Stopped), status));
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void ProjectStartup_CopiesOptionsAndUsesSharedDocumentSaveAndClosePolicy(bool microsoft)
    {
        using var files = new ProjectFixture(); var runtime = new NeverRuntime();
        var store = new EditorProjectsTests.Store(files.Resolved); var toolchain = new EditorProjectsTests.Toolchain();
        AetherEditorOptions captured = null!; AetherOptions capturedEngine = null!;
        using var app = Builder(microsoft).Setup(context =>
        {
            context.Services(s => s.Singleton<IProjectStore>(_ => store).Singleton<IProjectToolchain>(_ => toolchain));
            context.UseAetherEditor(engine => { Configure(engine, files, runtime); capturedEngine = engine; },
                options => { options.ProjectPath = files.Manifest; captured = options; });
            InspectorFixture.ConfigureRaster(context);
        }).Build();
        captured.ProjectPath = "changed.csproj"; capturedEngine.HostContractId = "invalid after setup";
        DocumentUiFixture.Wait(app.StartAsync());
        DocumentUiFixture.Wait(app.StartAsync());
        var projects = app.Services.Resolve<EditorProjects>()!; var project = projects.Active!;
        Assert.Equal(files.Manifest, project.Project.ManifestPath); Assert.Equal(1, store.ReadCalls);
        Assert.Equal(new[] { files.Resolved.GameProjectPath }, toolchain.Paths);
        Assert.True(app.Services.Resolve<EditorWorkspace>()!.HasProject);
        var editor = app.Services.Resolve<EditorSession>()!;
        var documents = app.Services.Resolve<EditorDocumentCommands>()!;
        DocumentUiFixture.Wait(project.Documents!.NewAsync(DocumentData.Scene()));
        var view = (EditorView)app.Services.Resolve<IFactory<IEditorView>>()!.Create()!; using var ui = InspectorFixture.HostedUi(app, view);
        ui.Update(); editor.Present(ui, view); ui.Update();
        Assert.Equal(2, app.Services.Resolve<EditorWorkspace>()!.EntityCount);
        Assert.True(documents.Read().Document!.IsDirty); Assert.True(documents.CanExecute(DocumentCommand.Save));
        var close = editor.RequestCloseAsync();
        Assert.True(SpinWait.SpinUntil(() => documents.Read().AwaitingDecision, TimeSpan.FromSeconds(5)));
        Assert.True(documents.Choose(DocumentCloseChoice.Cancel)); Assert.False(Complete(close));
        Assert.False(project.Documents.Read().IsClosed); Assert.False(documents.Read().Closed);
        Assert.True(documents.Execute(DocumentCommand.SaveAs, "saved.aetherscene")); DocumentUiFixture.Wait(documents.Pending);
        Assert.Null(documents.Read().Error); Assert.False(project.Documents.Read().IsDirty);
        Assert.True(File.Exists(Path.Combine(project.Project.ScenesDirectory, "saved.aetherscene")));
        Assert.True(Complete(editor.RequestCloseAsync()));
        ui.Dispose();
        DocumentUiFixture.Wait(app.StopAsync());
        Assert.True(project.IsClosed); Assert.True(project.Documents.Read().IsClosed); Assert.Null(projects.Active);
        Assert.Equal(0, runtime.Launches);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task ProjectStartupFailure_RollsBackEngineAndProjectsAndPreservesOriginalError(bool microsoft)
    {
        using var files = new ProjectFixture(); var runtime = new NeverRuntime(); var expected = new IOException("project read failure");
        var store = new EditorProjectsTests.Store(files.Resolved) { Read = (_, _) => throw expected };
        await using var app = Builder(microsoft).Setup(context =>
        {
            context.Services(s => s.Singleton<IProjectStore>(_ => store));
            context.UseAetherEditor(engine => Configure(engine, files, runtime), editor => editor.ProjectPath = files.Manifest);
        }).Build();
        Assert.Same(expected, await Record.ExceptionAsync(() => app.StartAsync()));
        Assert.True(app.Services.Resolve<EditorProjects>()!.IsClosed); Assert.Null(app.Services.Resolve<EditorProjects>()!.Active);
        Assert.True(app.Services.Resolve<EditorDocumentCommands>()!.Read().Closed);
        Assert.True(app.Services.Resolve<AetherHost>()!.Editor.Status.Closed);
        Assert.Equal(0, runtime.Launches); await app.DisposeAsync(); Assert.Equal(1, runtime.Disposals);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void FirstAttachStyleFailure_RollsBackChildrenAndKeepsRootCallerOwned(bool microsoft)
    {
        using var files = new ProjectFixture(); var runtime = new NeverRuntime(); var style = new ProbeStyle { Fail = true };
        using var app = Builder(microsoft).Setup(context =>
        {
            context.Services(s => s.Singleton<IViewStyle<EditorView>>(_ => style));
            context.UseAetherEditor(engine => Configure(engine, files, runtime));
            DocumentUiFixture.ConfigureHeadless(context);
        }).Build();
        var factory = app.Services.Resolve<IFactory<IEditorView>>()!;
        var model = app.Services.Resolve<EditorViewModel>();
        using var failed = (EditorView)factory.Create()!;
        Assert.Equal(0, style.Configurations);
        Assert.Same(model, failed.DataContext); Assert.Null(failed.Child);
        Assert.Same(style.Error, Assert.Throws<IOException>(() => DocumentUiFixture.HostedUi(app, failed)));
        Assert.Equal(1, style.Configurations);
        Assert.False(failed.IsDisposed); Assert.False(failed.IsAttached); Assert.Null(failed.Child);
        Assert.NotNull(style.UnpublishedDocuments); Assert.True(style.UnpublishedDocuments.IsDisposed);
        Assert.NotNull(style.UnpublishedInspector); Assert.True(style.UnpublishedInspector.IsDisposed);
        Assert.NotNull(style.UnpublishedHierarchy); Assert.True(style.UnpublishedHierarchy.IsDisposed);
        failed.Dispose(); Assert.True(failed.IsDisposed);
        style.Fail = false; using var view = (EditorView)factory.Create()!;
        Assert.Same(model, view.DataContext); Assert.Equal(1, style.Configurations);
        using var ui = DocumentUiFixture.HostedUi(app, view); ui.Update(); app.Services.Resolve<EditorSession>()!.Present(ui, view);
        Assert.Equal(2, style.Configurations);
        Assert.NotNull(view.FindDocuments()); Assert.False(view.FindDocuments().IsDisposed);
        Assert.False(app.Services.Resolve<EditorDocumentCommands>()!.Read().Closed); Assert.Equal(0, runtime.Launches);
    }

    [Theory]
    [InlineData("")] [InlineData(" ")] [InlineData("game.csproj")]
    public void InvalidOptions_AreRejectedBeforeEngineConfiguration(string path)
    {
        var configured = false;
        Assert.Throws<ArgumentException>(() => App.Build(context => context.UseAetherEditor(_ => configured = true, options => options.ProjectPath = path)));
        Assert.False(configured);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void DuplicateOrPreexistingEngine_RejectsAmbiguousOwnership(bool existingEngine)
    {
        using var files = new ProjectFixture(); var runtime = new NeverRuntime();
        Assert.Throws<InvalidOperationException>(() => App.Build(context =>
        {
            if (existingEngine) context.UseAether(engine => Configure(engine, files, runtime));
            else context.UseAetherEditor(engine => Configure(engine, files, runtime));
            context.UseAetherEditor(engine => Configure(engine, files, runtime));
        }));
        Assert.Equal(0, runtime.Launches); Assert.Equal(0, runtime.Disposals);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task CleanupFailure_RemainsObservableAndCanRetryBeforeAppDisposal(bool microsoft)
    {
        using var files = new ProjectFixture(); var runtime = new NeverRuntime(); var expected = new IOException("preview cleanup failed"); var stops = 0;
        var preview = new EditorPreview((_, _) => throw new InvalidOperationException("No preview requested"),
            () => ++stops == 1 ? Task.FromException(expected) : Task.CompletedTask);
        await using var app = Builder(microsoft).Setup(context =>
        {
            context.Services(s => s.Singleton<EditorPreview>(_ => preview));
            context.UseAetherEditor(engine => Configure(engine, files, runtime));
        }).Build();
        await app.StartAsync(); var editor = app.Services.Resolve<EditorSession>()!;
        Assert.Same(preview, app.Services.Resolve<EditorPreview>());
        Assert.Same(expected, await Record.ExceptionAsync(() => editor.StopAsync()));
        Assert.Same(expected, app.Services.Resolve<EditorDocumentCommands>()!.Read().Error);
        Assert.False(app.Services.Resolve<EditorProjects>()!.IsClosed);
        await editor.StopAsync(); Assert.Equal(2, stops);
        Assert.True(app.Services.Resolve<EditorDocumentCommands>()!.Read().Closed);
        await app.StopAsync(); Assert.True(app.Services.Resolve<EditorProjects>()!.IsClosed);
        Assert.Equal(0, runtime.Launches);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task CustomViewport_DoesNotWaitForStandardWindowToStartPreview(bool microsoft)
    {
        using var files = new ProjectFixture(); var runtime = new NeverRuntime();
        await using var app = Builder(microsoft).Setup(context => context.UseAetherEditor(engine =>
        { Configure(engine, files, runtime); engine.ViewportTransport = _ => new CustomTransport(); })).Build();
        await app.StartAsync();
        using var authoring = DocumentData.Factory().Create(DocumentData.Scene());
        var preview = app.Services.Resolve<EditorPreview>()!;
        Assert.True(preview.Show(authoring.Read().Resolved));
        await preview.Pending.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(1, runtime.Launches);
        Assert.Equal("Composition must not start a child.", preview.Read().Error!.Message);
        Assert.False(preview.Read().Busy);
    }

    [Fact]
    public void LibraryArtifact_HasNoEntryPointBootstrapDependencyOrExecutableProbeTypes()
    {
        var assembly = typeof(EditorView).Assembly;
        Assert.Null(assembly.EntryPoint);
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), reference => reference.Name == "TrueMoon");
        Assert.DoesNotContain(assembly.GetTypes(), type => type.Name.EndsWith("Smoke", StringComparison.Ordinal) ||
            type.Name is "EditorApplication" or "EditorLaunchOptions" or "RuntimeEntryPoint" or "ProjectEntryPoint");
    }

    private static IAppBuilder Builder(bool microsoft) => App.Builder(context => { if (microsoft) context.UseDI(); });
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void ProjectPicker_RebindsActualBuildAndClearsContextOnCloseInBothProviders(bool microsoft)
    {
        using var first = new ProjectFixture(); using var next = new ProjectFixture(); var runtime = new NeverRuntime();
        var store = new EditorProjectsTests.Store(first.Resolved);
        using var app = Builder(microsoft).Setup(context =>
        {
            context.Services(s => s.Singleton<IProjectStore>(_ => store).Singleton<IProjectToolchain>(_ => new EditorProjectsTests.Toolchain()));
            context.UseAetherEditor(engine => Configure(engine, first, runtime));
            DocumentUiFixture.ConfigureHeadless(context);
        }).Build();
        DocumentUiFixture.Wait(app.StartAsync());
        var documents = app.Services.Resolve<EditorDocumentCommands>()!; var projects = app.Services.Resolve<EditorProjects>()!;
        var engine = app.Services.Resolve<AetherHost>()!; var session = app.Services.Resolve<EditorSession>()!;
        var view = (EditorView)app.Services.Resolve<IFactory<IEditorView>>()!.Create()!; using var ui = DocumentUiFixture.HostedUi(app, view);
        ui.Update(); session.Present(ui, view); Assert.False(view.DataContext!.CanBuild);
        Assert.True(documents.Execute(DocumentCommand.OpenProject, first.Manifest)); DocumentUiFixture.Wait(documents.Pending);
        Assert.Null(documents.Read().Error); Assert.True(documents.Read().ProjectReady);
        Assert.Equal(first.Resolved.GameProjectPath, engine.Editor.Status.Context!.Build.ProjectPath);
        session.Present(ui, view); ui.Update(); Assert.True(view.DataContext.CanBuild);
        var old = projects.Active!; var version = engine.Editor.Status.ContextVersion;
        store.Project = next.Resolved;
        Assert.True(documents.Execute(DocumentCommand.OpenProject, next.Manifest)); DocumentUiFixture.Wait(documents.Pending);
        Assert.True(old.IsClosed); Assert.Equal(next.Resolved.GameProjectPath, engine.Editor.Status.Context!.Build.ProjectPath);
        Assert.Equal(version + 1, engine.Editor.Status.ContextVersion); Assert.Null(engine.Editor.Status.Candidate);
        session.Present(ui, view); ui.Update(); Assert.Same(projects.Active, app.Services.Resolve<EditorWorkspace>()!.Project);
        Assert.True(documents.Execute(DocumentCommand.CloseProject)); DocumentUiFixture.Wait(documents.Pending);
        Assert.Null(engine.Editor.Status.Context); Assert.Null(projects.Active);
        session.Present(ui, view); ui.Update(); Assert.False(view.DataContext.HasProject); Assert.False(view.DataContext.CanBuild);
        Assert.Null(view.DataContext.SelectedId); Assert.Equal(0, runtime.Launches);
    }
    [Theory] [InlineData(false)] [InlineData(true)]
    public void ScenePlayback_DefaultCompositionEnablesRunForUnsavedDocumentWithoutCandidate(bool microsoft)
    {
        using var files = new ProjectFixture(); var runtime = new NeverRuntime();
        using var app = Builder(microsoft).Setup(context =>
        {
            context.Services(s => s.Singleton<IProjectStore>(_ => new EditorProjectsTests.Store(files.Resolved))
                .Singleton<IProjectToolchain>(_ => new EditorProjectsTests.Toolchain()));
            context.UseAetherEditor(engine => Configure(engine, files, runtime), editor => editor.ProjectPath = files.Manifest);
            InspectorFixture.ConfigureRaster(context);
        }).Build();
        DocumentUiFixture.Wait(app.StartAsync());
        var project = app.Services.Resolve<EditorProjects>()!.Active!;
        DocumentUiFixture.Wait(project.Documents!.NewAsync(DocumentData.Scene()));
        var playback = app.Services.Resolve<EditorScenePlayback>()!;
        Assert.Same(playback, app.Services.Resolve<EditorScenePlayback>());
        using var view = (EditorView)app.Services.Resolve<IFactory<IEditorView>>()!.Create()!;
        using var ui = InspectorFixture.HostedUi(app, view);
        PresentWithSceneCatalogs(app.Services.Resolve<EditorSession>()!, app.Services.Resolve<EditorDocumentCommands>()!, ui, view);

        Assert.Empty(Assert.IsType<ProjectMaterialCatalogSnapshot>(project.Documents.MaterialSnapshot).Materials);
        Assert.Empty(Assert.IsType<ProjectTextureCatalogSnapshot>(project.Documents.TextureSnapshot).Textures);
        Assert.Empty(Assert.IsType<ProjectMeshCatalogSnapshot>(project.Documents.MeshSnapshot).Meshes);
        var model = view.DataContext!;
        Assert.True(model.CanRun); Assert.True(model.CanBuild);
        Assert.Null(app.Services.Resolve<AetherHost>()!.Editor.Status.Candidate);
        Assert.True(project.Documents.Read().IsDirty); Assert.Null(project.Documents.Read().Path); Assert.Equal(0, runtime.Launches);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void Session_PublishesDocumentReplacementAndCommandAdmission(bool microsoft)
    {
        using var files = new ProjectFixture(); var runtime = new NeverRuntime();
        using var app = Builder(microsoft).Setup(context =>
        {
            context.Services(s => s.Singleton<IProjectStore>(_ => new EditorProjectsTests.Store(files.Resolved))
                .Singleton<IProjectToolchain>(_ => new EditorProjectsTests.Toolchain()));
            context.UseAetherEditor(engine => Configure(engine, files, runtime), editor => editor.ProjectPath = files.Manifest);
            InspectorFixture.ConfigureRaster(context);
        }).Build();
        DocumentUiFixture.Wait(app.StartAsync());
        var document = app.Services.Resolve<EditorProjects>()!.Active!.Documents!;
        DocumentUiFixture.Wait(document.NewAsync(DocumentData.Scene()));
        var opening = document.Read().OpeningId;
        var commands = app.Services.Resolve<EditorDocumentCommands>()!;
        var session = app.Services.Resolve<EditorSession>()!;
        var workspace = app.Services.Resolve<EditorWorkspace>()!;
        using var view = (EditorView)app.Services.Resolve<IFactory<IEditorView>>()!.Create()!;
        using var ui = InspectorFixture.HostedUi(app, view);
        PresentWithSceneCatalogs(session, commands, ui, view);

        var hierarchy = view.FindHierarchy()!.DataContext!;
        var model = view.DataContext!;
        var child = DocumentData.Child.Value.ToString("D");
        hierarchy.Select(child);
        Assert.Equal(child, model.SelectedId);
        Assert.Equal(opening, workspace.DocumentEpoch);
        Assert.True(model.CanRun);
        Assert.Equal(SessionState.Stopped, model.RuntimeState);
        var moveToRoot = hierarchy.EntityCommands["root"];
        Assert.True(moveToRoot.CanExecute);
        var changes = new List<bool>();
        moveToRoot.CanExecuteChanged += () => changes.Add(moveToRoot.CanExecute);

        RequestNew();
        session.Present(ui, view);
        session.Present(ui, view);
        Assert.Equal(opening, workspace.DocumentEpoch);
        Assert.Equal(child, hierarchy.SelectedId);
        Assert.False(model.CanRun);
        Assert.False(moveToRoot.CanExecute);
        Assert.Equal(new[] { false }, changes);

        Assert.True(commands.Choose(DocumentCloseChoice.Cancel));
        DocumentUiFixture.Wait(commands.Pending);
        session.Present(ui, view);
        Assert.Equal(opening, workspace.DocumentEpoch);
        Assert.True(model.CanRun);
        Assert.True(moveToRoot.CanExecute);
        Assert.Equal(new[] { false, true }, changes);

        RequestNew();
        Assert.True(commands.Choose(DocumentCloseChoice.Discard));
        DocumentUiFixture.Wait(commands.Pending);
        session.Present(ui, view);
        ui.Update();
        Assert.NotEqual(opening, workspace.DocumentEpoch);
        Assert.Equal(document.Read().OpeningId, workspace.DocumentEpoch);
        Assert.Same(document.Read().Content, workspace.Document);
        Assert.Empty(hierarchy.Items);
        Assert.Null(hierarchy.SelectedId);
        Assert.Null(model.SelectedId);
        Assert.False(moveToRoot.CanExecute);
        Assert.Equal(new[] { false, true, false }, changes);
        Assert.Equal(0, runtime.Launches);

        void RequestNew()
        {
            Assert.True(commands.Execute(DocumentCommand.New));
            Assert.True(SpinWait.SpinUntil(() => commands.Read().AwaitingDecision, TimeSpan.FromSeconds(5)));
        }
    }

    private static void PresentWithSceneCatalogs(EditorSession session, EditorDocumentCommands documents, IUiSession ui, EditorView view)
    {
        ui.Update();
        // The owner accepts material, texture and mesh reads on successive observations.
        for (var read = 0; read < 3; read++)
        {
            session.Present(ui, view);
            DocumentUiFixture.Wait(documents.Pending);
        }
        session.Present(ui, view);
        ui.Update();
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void Diagnostics_MenuAndToolbarToggleTheSameConsoleInBothProviders(bool microsoft)
    {
        using var files = new ProjectFixture(); var runtime = new NeverRuntime();
        using var app = Builder(microsoft).Setup(context =>
        {
            context.UseAetherEditor(engine => Configure(engine, files, runtime));
            InspectorFixture.ConfigureRaster(context);
        }).Build();
        var visibility = app.Services.Resolve<IEditorDiagnosticsVisibility>()!;
        var diagnostics = app.Services.Resolve<IFactory<IEditorDiagnosticsView>>()!;
        using var view = new EditorView(app.Services.Resolve<EditorViewModel>()!, new EditorViewStyle(), new()
        {
            Diagnostics = new(diagnostics)
        });
        using var toolbarUi = InspectorFixture.HostedUi(app, view, width: 1600);

        var overlays = new OverlayHost(new Panel());
        using var frame = WindowFrame.CreateDefault("Editor", overlays);
        var title = frame.DefaultTitleBar!;
        var header = Assert.IsType<EditorHeaderView>(app.Services.Resolve<IFactory<IEditorHeaderView, EditorHeaderArguments>>()!
            .Create(new(title, "Editor", () => { })));
        title.SetHeader(header);
        using var menuUi = InspectorFixture.HostedUi(app, frame, clock: new HeaderClock());
        var toolbarInput = new SemanticUiInput(toolbarUi);
        var menuInput = new SemanticUiInput(menuUi);
        const string diagnosticsButton = "editor.toolbar.diagnostics";
        const string consoleId = "editor.diagnostics";
        toolbarUi.Update(); menuUi.Update();
        var console = Assert.IsType<EditorDiagnosticsView>(toolbarInput.Control(consoleId));

        AssertState(open: false);
        ToggleFromMenu();
        AssertState(open: true);
        toolbarInput.Click(diagnosticsButton);
        AssertState(open: false);
        toolbarInput.Click(diagnosticsButton);
        AssertState(open: true);
        ToggleFromMenu();
        AssertState(open: false);

        void ToggleFromMenu()
        {
            menuInput.Send(new(InputKind.KeyDown, Key: UiKey.F10));
            DocumentUiFixture.Click(menuUi, header.Menu.Headings["view"]);
            menuUi.Update();
            var popup = Assert.IsAssignableFrom<Element>(overlays.Popup);
            var item = Assert.Single(DocumentUiFixture.Tree(popup).OfType<MenuItem>(), row => row.ActionId == "view.diagnostics");
            DocumentUiFixture.Click(menuUi, item);
            Assert.Null(overlays.Popup);
        }

        void AssertState(bool open)
        {
            toolbarUi.Update();
            Assert.Equal(open, visibility.IsOpen);
            Assert.Equal(open, toolbarInput.Node(consoleId).IsVisible);
            Assert.Same(console, toolbarInput.Control(consoleId));
        }
    }

    // Keep all UI access on the test's owner thread, as the neighboring UI fixtures do.
    private static T Complete<T>(Task<T> task) => task.WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult();
    private static void Configure(AetherOptions options, ProjectFixture files, NeverRuntime runtime)
    {
        options.HostContractId = new('a', 64); options.GameBuildId = new('0', 64);
        options.ReportDirectory = Path.Combine(files.Root, "reports"); options.RuntimeFactory = _ => runtime;
    }
    private sealed class NeverRuntime : IRuntimeFactory, IDisposable
    {
        public int Launches, Disposals;
        public IRuntimeLease Create(SessionLaunch launch) { Launches++; throw new InvalidOperationException("Composition must not start a child."); }
        public void Dispose() => Disposals++;
    }
    private sealed class CustomTransport : IGameViewportTransport
    {
        public ViewportTransportKind Kind => ViewportTransportKind.Gpu;
        public Task<IGameViewportConnection> ConnectAsync(IRuntimeLease runtime, CancellationToken token)
            => throw new InvalidOperationException("The runtime must fail before viewport connection.");
    }
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void DocumentSource_CatalogReplacementAndExplicitFactoryStayIndependent(bool microsoft)
    {
        using var files = new ProjectFixture(); var runtime = new NeverRuntime();
        var created = new List<ReplacementDocuments>();
        using var app = Builder(microsoft).Setup(context =>
        {
            context.Services(services => services.ViewFactory<IEditorDocumentView>(resolver => new Factory<IEditorDocumentView>(() =>
            {
                var document = new ReplacementDocuments(resolver.Resolve<EditorDocumentViewModel>()!);
                created.Add(document);
                return document;
            })));
            context.UseAetherEditor(engine => Configure(engine, files, runtime));
            DocumentUiFixture.ConfigureHeadless(context);
        }).Build();
        var shell = Assert.IsType<EditorView>(app.Services.Resolve<IFactory<IEditorView>>()!.Create());
        using (shell)
        {
            Assert.Empty(created);
            using var ui = DocumentUiFixture.HostedUi(app, shell);
            ui.Update();
            var document = Assert.Single(created);
            Assert.True(document.IsAttached);
            Assert.Same(document.Child, new SemanticUiInput(ui).Control("test.document.replacement"));
            ui.Focus(shell.Canvas);
            Assert.False(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.F2)).Handled);
            Assert.Equal(0, document.Shortcuts);
            ui.Focus(new SemanticUiInput(ui).Control("test.document.replacement"));
            Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.F2)).Handled);
            Assert.Equal(1, document.Shortcuts);
            Assert.Same(app.Services.Resolve<EditorDocumentViewModel>(), document.DataContext);
        }
        Assert.True(Assert.Single(created).IsDisposed);

        ReplacementDocuments? explicitDocument = null;
        var editorModel = app.Services.Resolve<EditorViewModel>()!;
        var documentModel = app.Services.Resolve<EditorDocumentViewModel>()!;
        using var explicitShell = new EditorView(editorModel, new EditorViewStyle(), new()
        {
            CompactHeader = true,
            Documents = new(new Factory<IEditorDocumentView>(() => explicitDocument = new ReplacementDocuments(documentModel))),
            Inspector = EditorPanelSource<IEditorInspectorView>.Registered
        });
        Assert.Null(explicitDocument);
        using (var ui = DocumentUiFixture.HostedUi(app, explicitShell))
        {
            ui.Update();
            Assert.True(explicitDocument!.IsAttached);
            Assert.True(explicitShell.FindInspector()!.IsAttached);
            Assert.Single(created);
        }
        Assert.True(explicitDocument!.IsDisposed);
    }

    private sealed class ReplacementDocuments : View<IEditorDocumentViewModel>, IEditorDocumentView
    {
        internal ReplacementDocuments(IEditorDocumentViewModel model) => Content(model, ui =>
            ui.Button("Document replacement").SemanticId("test.document.replacement").OnInput((input, _) =>
            {
                if (input is not { Kind: InputKind.KeyDown, Key: UiKey.F2 }) return false;
                Shortcuts++;
                return true;
            }));
        internal int Shortcuts { get; private set; }
    }

    private sealed class ProbeStyle : IViewStyle<EditorView>
    {
        public int Configurations; public bool Fail;
        public Element? UnpublishedDocuments, UnpublishedInspector, UnpublishedHierarchy;
        public IOException Error { get; } = new("view style failure");
        public void Configure(IViewStyleBuilder<EditorView> styles)
        {
            Configurations++;
            if (Fail)
            {
                styles.Part(view =>
                {
                    UnpublishedDocuments = view.FindDocuments();
                    UnpublishedInspector = view.FindInspector();
                    UnpublishedHierarchy = (Element?)view.FindHierarchy();
                    return view.FindErrorLabel();
                }).FontSize(13);
                throw Error;
            }
            new EditorViewStyle().Configure(styles);
        }
    }
}
