using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Aether.Runtime;
using TrueMoon.Aether.Runtime.Builds;
using TrueMoon.Aether.Tooling.Documents;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using SkiaSharp;
using TrueMoon;
using TrueMoon.Aether.Tooling;
using TrueMoon.Aether.Tooling.Scenes;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Tooling.Projects;
using TrueMoon.Aether.Tooling.Hosting;
using TrueMoon.Aether.Runtime.Hosting;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Runtime.Diagnostics;
using TrueMoon.Aether.Scenes;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Dependencies;
using TrueMoon.Diagnostics;
using TrueMoon.Extensions.DependencyInjection;

namespace AetherGuiConsumer;

internal static class Program
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    internal static readonly Guid CubeId = Guid.Parse("a846e4a2-7c35-4f21-92e8-000000000001");

    private static async Task<int> Main(string[] args)
    {
        if (args is not [var runtime, var report, var composition, var provider, var scenario]) return 2;
        runtime = Path.GetFullPath(runtime); report = Path.GetFullPath(report);
        if (Directory.Exists(report)) throw new IOException("Use a fresh GUI report directory.");
        Directory.CreateDirectory(report);
        try
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(scenario is "numeric-os" or "numeric-pointer" ? 15 : 4));
            await Run(runtime, report, composition == "embedded", provider == "di", scenario, deadline.Token);
            return 0;
        }
        catch (Exception error)
        {
            await File.WriteAllTextAsync(Path.Combine(report, "failure.txt"), error.ToString());
            Console.Error.WriteLine(error); return 1;
        }
    }

    private static async Task Run(string runtime, string report, bool embedded, bool microsoft, string scenario, CancellationToken token)
    {
        var projectRoot = Path.Combine(report, "project");
        Directory.CreateDirectory(Path.Combine(projectRoot, "Game"));
        Directory.CreateDirectory(Path.Combine(projectRoot, "Scenes"));
        Directory.CreateDirectory(Path.Combine(projectRoot, "Content"));
        File.WriteAllText(Path.Combine(projectRoot, "NuGet.Config"), "<configuration><packageSources><clear /></packageSources></configuration>");
        SceneGameSource.Write(Path.Combine(projectRoot, "Game"));
        var project = new ProjectDescription(3, Guid.NewGuid(), "External consumer · Мир", "Game/Game.csproj",
            "Game.Logic.dll", "Game.Logic.ProbeGame", "Scenes", "Content") { Dependencies = ["Game.Shared.dll", "Game.Packaged.dll"], PackageDirectory = "Packages" };
        var manifest = Path.Combine(projectRoot, "consumer.aetherproj");
        File.WriteAllText(manifest, JsonSerializer.Serialize(project, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
        var fontPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", "NotoSans-Regular.ttf");
        var fonts = SkiaFontCatalog.Load("Noto Sans", new Dictionary<string, string> { ["Noto Sans"] = fontPath });
        using var typeface = SKTypeface.FromFile(fontPath);
        Check(typeface.FamilyName == "Noto Sans" && typeface.GlyphCount > 100, "Delivered font was not loaded by native Skia.");
        using var process = Process.GetCurrentProcess();
        var loadedNative = process.Modules.Cast<ProcessModule>().Single(m => m.ModuleName == "libSkiaSharp.dll").FileName;
        Check(Path.GetFullPath(loadedNative) == Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "truemoon-native", "win-x64", "libSkiaSharp.dll")),
            "Skia loaded the stock DLL instead of the extended native asset.");
        var selectedRuntime = new NativeRuntimeLaunch(runtime, Path.ChangeExtension(runtime, ".dll"), ["--console-diagnostics"]);
        var hostId = BuildIdentity.ForRuntime(selectedRuntime.RuntimeAssemblyPath);
        var capture = new EditorViewReference();
        var windowProbe = new WindowRootProbe(); SilkUiWindowOptions? configuredWindow = null;
        var ready = new TaskCompletionSource<IUiSession>(TaskCreationOptions.RunContinuationsAsynchronously);
        var app = App.Builder(c => { if (microsoft) c.UseDI(); }).Setup(c =>
        {
            c.UseDiagnostics(new DiagnosticPipelineOptions { JsonDirectory = Path.Combine(report, "diagnostics", "editor"), JsonUseRunDirectories = true });
            c.Services(s =>
            {
                s.Singleton<SceneWriteProbe>(r => new(new JsonSceneDocumentStore(r.Resolve<SceneFileCodec>())));
                s.Singleton<ISceneDocumentStore>(r => r.Resolve<SceneWriteProbe>());
                if (embedded) s.Singleton<ConsumerViewport>(_ => new());
                if (scenario == "failure") s.Singleton<IViewStyle<EditorView>>(_ => new FailingStyle());
                if (scenario == "windowroot") s.Singleton<IViewStyle<EditorMainWindow>>(_ => windowProbe);
            });
            c.UseAetherEditor(o =>
            {
                o.RuntimeLaunch = selectedRuntime; o.HostContractId = hostId; o.GameBuildId = BuildIdentity.PreviewId; o.ReportDirectory = report;
                if (embedded) o.ViewportTransportFactory = r => r.Resolve<ConsumerViewport>();
            }, o =>
            {
                o.ProjectPath = manifest;
                if (scenario == "sourcewatch")
                {
                    o.SourceTracking.PollInterval = TimeSpan.FromMilliseconds(500);
                    o.SourceTracking.UseFileSystemNotifications = !embedded;
                }
            });
            if (!embedded) c.UseAetherEditorWindow(fonts, options =>
            {
                if (scenario.StartsWith("numeric", StringComparison.Ordinal))
                { options.Title = "Numeric acceptance · " + scenario; options.Width = 1360; options.Height = 840; return; }
                if (scenario != "windowroot") return;
                configuredWindow = options; options.Title = WindowRootProbe.BaseTitle;
                options.Width = (int)WindowRootProbe.Client.Width; options.Height = (int)WindowRootProbe.Client.Height;
                var configureHeader = options.ConfigureDefaultTitleBar;
                options.ConfigureDefaultTitleBar = (bar, content, close) =>
                {
                    Check(content is EditorView, "Public header callback no longer receives EditorView.");
                    windowProbe.HeaderCalls++; windowProbe.HeaderContent = (EditorView)content;
                    configureHeader!(bar, content, close);
                };
            });
            else c.UsePresentation(r =>
            {
                capture.View = (EditorView)r.Resolve<IFactory<IEditorView>>().Create()!;
                capture.Parent = new Border { Padding = new(12) };
                capture.Parent.SetContent(capture.View);
                return capture.Parent;
            }, p => p.ConfigurePresenters(EditorPresenters.Register).UseSkiaOpenGL(fonts).UseSilkWindow(w =>
            {
                w.Title = "Consumer-owned UI · embedded Editor"; w.Width = 1280; w.Height = 800;
                w.FrameMode = UiFrameMode.Continuous;
            }));
            // A custom host defines its own presentation readiness, just like EditorWindow.Ready.
            if (embedded) c.Services(s => s.Singleton<IStartable>(_ => new FirstPresentation(ready.Task)));
        }).Build();
        if (configuredWindow != null)
        { configuredWindow.Title = "late mutation"; configuredWindow.Width = 1600; configuredWindow.Height = 900; }
        var engine = app.Services.Resolve<AetherHost>()!;
        var editor = app.Services.Resolve<EditorSession>()!;
        var projects = app.Services.Resolve<EditorProjects>()!;
        var sessions = app.Services.Resolve<HostedUiSessionFactory>()!;
        var window = app.Services.Resolve<HostedUiWindow>()!;
        var documents = app.Services.Resolve<EditorDocumentCommands>()!;
        var factory = (NativeRuntimeFactory)app.Services.Resolve<TrueMoon.Aether.Runtime.Sessions.IRuntimeFactory>()!;
        using var startup = CancellationTokenSource.CreateLinkedTokenSource(token);
        void Presented(IUiSession ui)
        {
            capture.View ??= EditorMainWindow.FromRoot(ui.Root).EditorView;
            if (embedded) editor.Present(ui, capture.View);
            if (scenario == "cancel") startup.Cancel();
            ready.TrySetResult(ui);
        }
        window.FramePresented += Presented;
        if (embedded) window.Closing += reason => reason == UiCloseReason.Shutdown
            ? StopEditor() : editor.RequestCloseAsync();
        Exception? expectedStartup = null;
        var observedCleanupFaults = new List<string>();
        object? workflow = null; var recreated = false;
        try
        {
            var store = app.Services.Resolve<ISceneDocumentStore>()!;
            await store.WriteAsync(Path.Combine(projectRoot, "Scenes", "Original.aetherscene"), Scene(scenario.StartsWith("numeric", StringComparison.Ordinal)), null, token);
            try { await app.StartAsync(startup.Token); }
            catch (Exception error) when (scenario is "failure" or "cancel") { expectedStartup = error; }
            if (scenario is "failure" or "cancel")
            {
                Check(expectedStartup != null, "Injected startup did not fail/cancel.");
                Check(scenario == "failure" ? Contains(expectedStartup!, "Acceptance: view startup failure") : startup.IsCancellationRequested,
                    "Startup failed for an unrelated reason.");
                Check(scenario == "failure" ? window.AppearanceCapabilities == null && sessions.ActiveSessionCount == 0 : window.AppearanceCapabilities != null,
                    "Startup did not respect early root failure versus native cancellation boundaries.");
            }
            else
            {
                var ui = await ready.Task.WaitAsync(token);
                if (!embedded) await app.Services.Resolve<EditorWindow>()!.Ready.WaitAsync(token);
                else
                {
                    var adapter = app.Services.Resolve<ConsumerViewport>()!;
                    await adapter.Initialize(window, engine, ui, capture, hostId, token);
                    await ui.InvokeAsync(() =>
                    {
                        var old = capture.View!; var model = old.DataContext;
                        var inspector = old.FindInspector() ?? throw new InvalidOperationException("Embedded inspector is missing.");
                        capture.Parent!.SetContent(null); old.Dispose();
                        capture.View = (EditorView)app.Services.Resolve<IFactory<IEditorView>>()!.Create()!;
                        capture.Parent.SetContent(capture.View);
                        Check(old.IsDisposed && inspector.IsDisposed && ReferenceEquals(model, capture.View.DataContext),
                            "Embedded detach/recreate crossed parent/model ownership.");
                        recreated = true;
                    }).WaitAsync(token);
                }
                try
                {
                    workflow = scenario.StartsWith("numeric", StringComparison.Ordinal)
                        ? await NumericWorkflow.Run(report, window, ui, capture.View!, app, scenario is "numeric-os" or "numeric-pointer", scenario == "numeric-os", token)
                        : scenario == "windowroot"
                        ? await WindowRootWorkflow.Run(report, window, ui, capture.View!, app, windowProbe, embedded, token)
                        : scenario == "sourcewatch"
                        ? await SourceWatchWorkflow.Run(report, window, ui, capture.View!, app, token)
                        : scenario.StartsWith("package-", StringComparison.Ordinal)
                        ? await PackageInputWorkflow.Run(report, window, ui, capture.View!, app, scenario, token)
                        : scenario.StartsWith("replace-", StringComparison.Ordinal)
                        ? await ReplaceInterruptWorkflow.Run(report, window, ui, capture.View!, app, scenario, token)
                        : await Workflow.Run(report, window, ui, capture.View!, app, token);
                }
                catch (Exception error)
                {
                    await File.WriteAllTextAsync(Path.Combine(report, "workflow.failure.txt"), error.ToString(), CancellationToken.None);
                    throw;
                }
                await window.Completion.WaitAsync(token);
            }
        }
        finally
        {
            window.FramePresented -= Presented;
            try { await documents.StopAsync(); }
            finally
            {
                try
                {
                    try { await app.StopAsync(); }
                    catch (Exception error) when (scenario == "failure" && IsInjectedFailure(error)) { observedCleanupFaults.Add("Stop: " + error.GetType().FullName); }
                }
                finally
                {
                    if (embedded) app.Services.Resolve<ConsumerViewport>()!.Detach();
                    try { await app.DisposeAsync(); }
                    catch (Exception error) when (scenario == "failure" && IsInjectedFailure(error)) { observedCleanupFaults.Add("Dispose: " + error.GetType().FullName); }
                }
            }
        }
        Check(sessions.ActiveSessionCount == 0 && engine.Gpu.ResourceCount == 0 && engine.Gpu.OpenHandleCount == 0 &&
            engine.Gpu.CleanupError == null && engine.Builds.ProcessId == null && factory.Leases.All(l => l.Reaped && l.ResourcesReleased),
            "Native cleanup retained owned resources.");
        Check(projects.IsClosed && projects.Active == null && (capture.View == null || capture.View.IsDisposed), "UI/project owner did not close.");
        Check(!AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name is "Game.Logic" or "Game.Shared" or "Game.Packaged"), "Editor loaded a private game assembly.");
        var runtimeReports = Directory.GetFiles(report, "runtime-*.json").Select(p => JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(p))).ToArray();
        if (scenario is "workflow" or "windowroot" or "sourcewatch" || scenario.StartsWith("replace-", StringComparison.Ordinal) || scenario.StartsWith("package-", StringComparison.Ordinal))
        {
            if (scenario is "workflow" or "windowroot")
                Check(runtimeReports.Length == 13 && runtimeReports.Count(child => child.GetProperty("GameLoaded").GetBoolean()) == 5,
                    "Missing graceful preview/game validation reports.");
            else Check(runtimeReports.Length == factory.Leases.Count && runtimeReports.All(child => child.GetProperty("GameLoaded").GetBoolean()),
                "Missing graceful validation for an interrupted/recovered game child.");
            foreach (var child in runtimeReports)
            {
                var validation = child.GetProperty("Validation");
                Check(validation.GetProperty("ValidationEnabled").GetBoolean() && validation.GetProperty("Errors").GetInt32() == 0 &&
                    validation.GetProperty("Warnings").GetInt32() == 0 && child.GetProperty("Resources").GetInt32() == 0 && child.GetProperty("Handles").GetInt32() == 0 &&
                    !child.GetProperty("EditorLoaded").GetBoolean() && !child.GetProperty("UiLoaded").GetBoolean(),
                    "Runtime validation, cleanup or role isolation failed.");
                if (child.GetProperty("GameLoaded").GetBoolean())
                {
                    var build = child.GetProperty("Build");
                    var prefix = Path.TrimEndingDirectorySeparator(build.GetProperty("DirectoryPath").GetString()!) + Path.DirectorySeparatorChar;
                    Check(child.GetProperty("GameAssemblyPaths").EnumerateArray().Any(path => Path.GetFileName(path.GetString()!) == "Game.Shared.dll"),
                        "Game did not load its selected ProjectReference payload.");
                    Check(child.GetProperty("GameAssemblyPaths").EnumerateArray().Any(path => Path.GetFileName(path.GetString()!) == "Game.Packaged.dll"),
                        "Game did not load its selected PackageReference payload.");
                    Check(child.GetProperty("GameBuildId").GetString() == build.GetProperty("BuildId").GetString() &&
                        child.GetProperty("GameAssemblyPaths").EnumerateArray().All(path => path.GetString()!.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)),
                        "Game child loaded an unselected artifact.");
                }
                Check(validation.GetProperty("LiveSlots").GetInt32() == 0 && validation.GetProperty("OpenHandles").GetInt32() == 0 &&
                    validation.GetProperty("DevicesCreated").GetInt32() == validation.GetProperty("DevicesReleased").GetInt32() &&
                    validation.GetProperty("SlotsCreated").GetInt32() == validation.GetProperty("SlotsReleased").GetInt32() &&
                    validation.GetProperty("SurfacesCreated").GetInt32() == validation.GetProperty("SurfacesReleased").GetInt32(),
                    "Runtime producer retained native surfaces/slots/devices.");
            }
        }
        await File.WriteAllTextAsync(Path.Combine(report, "report.json"), JsonSerializer.Serialize(new
        {
            Passed = true, Scenario = scenario, Embedded = embedded, MicrosoftDI = microsoft, RecreatedView = recreated, Workflow = workflow,
            StartupError = expectedStartup?.GetType().FullName, ObservedCleanupFaults = observedCleanupFaults, NativeWindowCreated = window.AppearanceCapabilities != null,
            WindowCompleted = window.Completion.IsCompleted, ActiveUiSessions = sessions.ActiveSessionCount,
            GpuResources = engine.Gpu.ResourceCount, GpuHandles = engine.Gpu.OpenHandleCount,
            Native = new { Path = loadedNative, Sha256 = Hash(loadedNative), SkiaVersion = SkiaSharpVersion.Native },
            Font = new { typeface.FamilyName, typeface.GlyphCount, Sha256 = Hash(fontPath) },
            Children = factory.Leases.Select(l => new { l.ProcessId, l.Reaped, l.ResourcesReleased }), RuntimeReports = runtimeReports,
            Assemblies = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic).Select(a => new { Name = a.GetName().Name, Path = a.Location }).ToArray()
        }, Json), token);
        async Task<bool> StopEditor() { await editor.StopAsync(); return true; }
    }

    private sealed class FailingStyle : IViewStyle<EditorView>
    { public void Configure(IViewStyleBuilder<EditorView> styles) => throw new IOException("Acceptance: view startup failure"); }
    private sealed class FirstPresentation(Task<IUiSession> ready) : IStartable
    {
        public async Task StartAsync(CancellationToken cancellationToken = default)
        { cancellationToken.ThrowIfCancellationRequested(); await ready.WaitAsync(cancellationToken); }
    }
    private static SceneDocument Scene(bool numeric = false)
    {
        var definition = new EntityDefinitionId(Guid.Parse("a846e4a2-7c35-4f21-92e8-000000000030"));
        var empty = new EntityDefinitionId(Guid.Parse("a846e4a2-7c35-4f21-92e8-000000000031"));
        var transform = new ComponentId(Guid.Parse("a846e4a2-7c35-4f21-92e8-000000000010"));
        var appearance = new ComponentId(Guid.Parse("a846e4a2-7c35-4f21-92e8-000000000011"));
        static KeyValuePair<string, PropertyValue> Value(string key, double value) => KeyValuePair.Create(key, PropertyValue.From(value));
        return new(new(Guid.Parse("a846e4a2-7c35-4f21-92e8-000000000100")), 7,
            [new(new(CubeId), definition), new(new(Guid.Parse("a846e4a2-7c35-4f21-92e8-000000000002")), empty)],
            [new(definition, new(addedComponents:
            [new(transform, BuiltInComponents.TransformId, 1, numeric
                ? [Value("x", -1.5), Value("y", 1), Value("z", -1), Value("sx", 2), Value("sy", 3), Value("sz", 5)]
                : [Value("x", -1.5), Value("y", 1), Value("z", -1)]),
             new(appearance, BuiltInComponents.AppearanceId, 1, [Value("r", .8), Value("g", .2), Value("b", .15)])])), new(empty, EntityPatch.Empty)], BuiltInComponents.Schemas);
    }
    internal static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static bool Contains(Exception error, string text) => error.ToString().Contains(text, StringComparison.Ordinal);
    private static bool IsInjectedFailure(Exception error) => error is AggregateException aggregate
        ? aggregate.Flatten().InnerExceptions.All(IsInjectedFailure)
        : error is IOException { Message: "Acceptance: view startup failure" };
    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
}
