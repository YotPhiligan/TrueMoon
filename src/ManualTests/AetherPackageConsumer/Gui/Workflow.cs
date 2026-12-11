using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Windows;
using TrueMoon.Aether.Runtime;
using TrueMoon.Aether.Runtime.Preview;
using TrueMoon.Aether.Tooling.Preview;
using TrueMoon.Aether.Tooling.Documents;
using TrueMoon.Aether.Tooling.Diagnostics;
using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using SkiaSharp;
using TrueMoon;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.UI.Diagnostics;
using TrueMoon.Aether.Editor.Tooling.Diagnostics;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Editor.UI.Hierarchy;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Tooling.Projects;
using TrueMoon.Aether.Tooling.Hosting;
using TrueMoon.Aether.Runtime.Hosting;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Runtime.Diagnostics;
using TrueMoon.Aether.Preview;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Scenes;
using TrueMoon.Aether.Sessions;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Dependencies;
using TrueMoon.Diagnostics;

namespace AetherGuiConsumer;

internal static class Workflow
{
    private const string DiagnosticsId = "editor.diagnostics";
    private sealed record ShortcutSave(string Gesture, string Path, bool Prompted, int Writes);

    internal static EditorHeaderView? FindHeader(IUiSession ui) =>
        (ui.Root as WindowFrame)?.DefaultTitleBar?.HeaderContent as EditorHeaderView;

    internal static async Task<object> Run(string directory, HostedUiWindow window, IUiSession ui, EditorView view, IApp app, CancellationToken token,
        Func<Task<bool>>? requestClose = null, bool verifySaveShortcuts = false)
    {
        var projects = app.Services.Resolve<EditorProjects>()!;
        var document = projects.Active!.Documents!;
        var documents = app.Services.Resolve<EditorDocumentCommands>()!;
        var workspace = app.Services.Resolve<EditorWorkspace>()!;
        var preview = app.Services.Resolve<EditorPreview>()!;
        var engine = app.Services.Resolve<AetherHost>()!;
        var writes = app.Services.Resolve<SceneWriteProbe>()!;
        var shortcutSaves = new List<ShortcutSave>();
        var runtimes = (NativeRuntimeFactory)app.Services.Resolve<IRuntimeFactory>()!;
        var panel = view.FindInspector()!;
        var model = (EditorInspectorViewModel)panel.DataContext!;
        var captures = new List<object>(); var revisions = new List<long>(); var notificationThreads = new HashSet<int>();
        var owner = 0; var crashedPid = 0; var maxLive = 0;
        var source = Path.Combine(projects.Active.Project.ScenesDirectory, "Original.aetherscene");
        var sourceBytes = await File.ReadAllBytesAsync(source, token);
        await ui.InvokeAsync(() => { owner = Environment.CurrentManagedThreadId; model.PropertyChanged += Changed; }).WaitAsync(token);
        try
        {
            await Doc(DocumentCommand.Open, "Original.aetherscene");
            await ui.InvokeAsync(() => workspace.Select(Program.CubeId.ToString("D"))).WaitAsync(token);
            var field = await ReadTransformX();
            var form = await ReadControl(() => panel.FormPart);
            var original = document.Read().Content!;
            await Set(field, "NaN");
            await Until(() => !panel.ApplyPart.IsEnabled && model.Fields[0].Error.Length != 0);
            Program.Check(ReferenceEquals(original, document.Read().Content) && !document.Read().IsDirty, "Invalid draft committed.");
            await ui.InvokeAsync(() => ui.SetTheme(Theme.Light with { FontFamily = "Noto Sans" })).WaitAsync(token);
            await Until(() => panel.Theme.Surface == Theme.Light.Surface);
            await ui.InvokeAsync(() => Program.Check(ReferenceEquals(field, TransformX()) && field.Value == "NaN",
                "Theme discarded draft/rebuilt controls.")).WaitAsync(token);
            await ClickPart(() => panel.CancelPart); await Until(() => field.Value == "-1.5");
            await StartPreview(); await Preview(); await Capture("opened.png", -1.5f);
            await Edit(field, "1.5"); await Preview(); await Capture("edited.png", 1.5f);
            Program.Check(document.Read().Content!.UndoCount == 1, "Transform was not one history transaction.");
            await ClickPart(() => panel.UndoPart); await Until(() => !document.Read().IsDirty); await Preview(); await Capture("undo.png", -1.5f);
            await ClickPart(() => panel.RedoPart); await Until(() => document.Read().IsDirty); await Preview(); await Capture("redo.png", 1.5f);
            await ui.InvokeAsync(() => Program.Check(ReferenceEquals(field, TransformX()) && ReferenceEquals(form, panel.FormPart),
                "Committed edits rebuilt the retained inspector.")).WaitAsync(token);

            var retained = document.Read().Content;
            var closing = requestClose?.Invoke() ?? window.RequestCloseAsync();
            await Until(() => documents.Read().AwaitingDecision);
            Program.Check(documents.Choose(DocumentCloseChoice.Cancel), "Cancel close choice was unavailable.");
            Program.Check(!await closing.WaitAsync(token) && !window.Completion.IsCompleted && ReferenceEquals(retained, document.Read().Content),
                "Cancelled close lost the window/document.");
            writes.FailNext();
            closing = requestClose?.Invoke() ?? window.RequestCloseAsync(); await Until(() => documents.Read().AwaitingDecision);
            Program.Check(documents.Choose(DocumentCloseChoice.Save), "Save close choice was unavailable.");
            Program.Check(!await closing.WaitAsync(token) && !window.Completion.IsCompleted && document.Read().IsDirty &&
                ReferenceEquals(retained, document.Read().Content) && documents.Read().Error?.ToString().Contains("Acceptance: failed save during close", StringComparison.Ordinal) == true,
                "Failed save/close did not preserve the document/history.");
            if (verifySaveShortcuts) await SaveShortcut(saveAs: true);
            else await Doc(DocumentCommand.SaveAs, "Edited.aetherscene");
            var currentSource = await File.ReadAllBytesAsync(source, token);
            Program.Check(!document.Read().IsDirty && sourceBytes.SequenceEqual(currentSource), "SaveAs mutated the source fixture.");
            await Doc(DocumentCommand.Close); await Doc(DocumentCommand.Open, "Edited.aetherscene");
            await ui.InvokeAsync(() => workspace.Select(Program.CubeId.ToString("D"))).WaitAsync(token);
            await Until(() => SelectedTransformX()?.Value == "1.5");
            Program.Check(document.Read().Content!.UndoCount == 0 && !document.Read().IsDirty && document.Read().Content!.Document.Id == original.Document.Id,
                "Save/reopen lost identity/value or retained ephemeral history.");
            var hierarchy = view.FindHierarchy() as EditorHierarchyView ?? throw new InvalidOperationException("Missing hierarchy.");
            var hierarchyModel = (TrueMoon.Aether.Editor.Tooling.Hierarchy.EditorHierarchyViewModel)hierarchy.DataContext!;
            await Until(() => hierarchyModel.CanRename);
            await ui.InvokeAsync(() =>
            {
                ui.Focus(hierarchy.Tree);
                Program.Check(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.F2)).Handled, "F2 did not reach the hierarchy.");
            }).WaitAsync(token);
            await Until(() => ReferenceEquals(ui.FocusedElement, hierarchy.NameEditor));
            await ui.InvokeAsync(() =>
            {
                Program.Check(ui.HandleInput(new(InputKind.Text, Text: "Scene Guardian")).Handled &&
                    ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter)).Handled, "Rename input did not reach the focused field.");
            }).WaitAsync(token);
            await Until(() => document.Read().Content!.Resolved.Entities[new(Program.CubeId)].Name == "Scene Guardian");
            await ui.InvokeAsync(() => ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Down, Control: true))).WaitAsync(token);
            await Until(() => document.Read().Content!.Resolved.Roots[^1] == new EntityId(Program.CubeId));
            Program.Check(document.Read().Content!.UndoCount == 2 && workspace.SelectedId == Program.CubeId.ToString("D"), "Name/order did not share history and selection.");
            await ClickPart(() => panel.UndoPart); await Until(() => document.Read().Content!.Resolved.Roots[0] == new EntityId(Program.CubeId));
            await ClickPart(() => panel.RedoPart); await Until(() => document.Read().Content!.Resolved.Roots[^1] == new EntityId(Program.CubeId));
            if (verifySaveShortcuts) await SaveShortcut(saveAs: false);
            else await Doc(DocumentCommand.Save);
            await Doc(DocumentCommand.Close); await Doc(DocumentCommand.Open, "Edited.aetherscene");
            await ui.InvokeAsync(() => workspace.Select(Program.CubeId.ToString("D"))).WaitAsync(token);
            await Until(() => SelectedTransformX()?.Value == "1.5");
            Program.Check(document.Read().Content!.Resolved.Entities[new(Program.CubeId)].Name == "Scene Guardian" &&
                document.Read().Content!.Resolved.Roots[^1] == new EntityId(Program.CubeId) && document.Read().Content!.UndoCount == 0 && !document.Read().IsDirty,
                "Name/order did not survive Save/reopen with a clean history.");
            var entityProof = await EntityOperations();
            var projectProof = await ProjectOperations();
            var scenePlaybackProof = await ScenePlayback();
            field = await ReadTransformX();
            await StartPreview(); await Preview();
            await Capture("hierarchy-named.png", 1.5f);
            await Edit(field, "1.25"); await Preview();
            retained = document.Read().Content; var selected = workspace.SelectedId;
            var framesBeforeCrash = window.PresentedFrames;
            var crashedLease = CurrentLease();
            crashedPid = crashedLease.ProcessId;
            Program.Check(!crashedLease.ResourcesReleased, "Crash target is not this App's owned child.");
            await Until(() => crashedLease.ChildDiagnosticsStatus?.RuntimeObservation is
                { Collector: not null, GraphicsDevice: not null });
            using (var child = Process.GetProcessById(crashedPid)) { child.Kill(); await child.WaitForExitAsync(token); }
            await Until(() => engine.Supervisor.Status.State is SessionState.Faulted or SessionState.Stopped);
            await Until(() => window.PresentedFrames > framesBeforeCrash + 1);
            Program.Check(!window.Completion.IsCompleted && ReferenceEquals(retained, document.Read().Content) && document.Read().IsDirty &&
                document.Read().Content!.UndoCount == 1 && workspace.SelectedId == selected, "Runtime crash changed the document/history/selection or closed the UI.");
            await preview.StopAsync();
            await StartPreview();
            await Preview(); await Capture("recovered.png", 1.25f);
            var consoleProof = await Diagnostics(crashedLease);
            await Doc(DocumentCommand.Save);
            Program.Check(!document.Read().IsDirty, "Save after recovery failed.");
            var savedPath = document.Read().Path!;
            Program.Check(await (requestClose?.Invoke() ?? window.RequestCloseAsync()).WaitAsync(token), "Clean close was vetoed.");
            await window.Completion.WaitAsync(token);
            Program.Check(notificationThreads.SetEquals([owner]) && runtimes.Leases.Count == 14 && maxLive == 1, "Owner-thread or child generation count changed.");
            return new { Captures = captures, PresentedRevisions = revisions, OwnerThread = owner, NotificationThreads = notificationThreads,
                MaxLive = maxLive, CrashedPid = crashedPid, CancelClosePreserved = true, FailedSavePreserved = true, CrashPreserved = true,
                Recovered = true, SourceUnchanged = true, StableInspector = true, HierarchyMetadataPersisted = true, EntityOperations = entityProof,
                ProjectOperations = projectProof, ScenePlayback = scenePlaybackProof, SavedScene = savedPath, Diagnostics = consoleProof,
                ShortcutSaves = shortcutSaves };
        }
        finally { model.PropertyChanged -= Changed; }

        NativeRuntimeLease CurrentLease()
        {
            var status = engine.Supervisor.Status;
            return runtimes.Leases.Single(lease => lease.Identity == status.Identity && lease.ProcessId == status.ProcessId);
        }

        void Changed(object? sender, System.ComponentModel.PropertyChangedEventArgs args) => notificationThreads.Add(Environment.CurrentManagedThreadId);
        void Progress(string text) { File.AppendAllText(Path.Combine(directory, "progress.log"), text + Environment.NewLine); Console.WriteLine(text); }
        async Task Until(Func<bool> condition, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
        {
            var waiting = Stopwatch.StartNew();
            while (true)
            {
                var ready = false;
                await ui.InvokeAsync(() => { ready = condition(); maxLive = Math.Max(maxLive, runtimes.Leases.Count(l => !l.ResourcesReleased)); }).WaitAsync(token);
                if (ready) return;
                if (waiting.Elapsed > TimeSpan.FromSeconds(30))
                {
                    await ui.InvokeAsync(() =>
                    {
                        var console = FindConsole(ui);
                        var data = app.Services.GetService(typeof(EditorDiagnosticsViewModel)) as EditorDiagnosticsViewModel;
                        File.WriteAllText(Path.Combine(directory, "condition-timeout.json"), JsonSerializer.Serialize(new
                        {
                            Line = line, ui.NeedsUpdate, Open = data?.IsOpen, Visible = console?.IsVisible, data?.RetainedCount,
                            data?.Source, data?.Session, data?.Generation, data?.ExportStatus,
                            Rows = data?.Entries.Take(32).Select(entry => new { entry.Count, entry.Record.Sequence, entry.Record.EventName }),
                            SourceInput = console?.Source.Value, SessionInput = console?.Session.Value, GenerationInput = console?.Generation.Value
                        }));
                    }).WaitAsync(token);
                    throw new TimeoutException($"Workflow condition at line {line} did not complete in 30 seconds.");
                }
                await Task.Delay(10, token);
            }
        }
        async Task<object> ProjectOperations()
        {
            Progress("Project picker/switch workflow");
            var initial = projects.Active!; var manifest = initial.Project.ManifestPath;
            var alternate = Path.Combine(Path.GetDirectoryName(manifest)!, "alternate.aetherproj");
            var alternateGame = Path.Combine(Path.GetDirectoryName(manifest)!, "Game2", "Game.csproj");
            Directory.CreateDirectory(Path.GetDirectoryName(alternateGame)!);
            File.Copy(initial.Project.GameProjectPath, alternateGame);
            var description = initial.Project.Description with { Id = Guid.NewGuid(), Name = "Switched project", GameProject = "Game2/Game.csproj" };
            await File.WriteAllTextAsync(alternate, JsonSerializer.Serialize(description, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }), token);
            var field = await ReadTransformX();
            await Edit(field, "1.75"); var before = document.Read().Content!; var selected = workspace.SelectedId;
            await RequestProject(alternate, capture: true);
            await Until(() => documents.Read().AwaitingDecision);
            await Click(await ReadControl(() => view.FindDocuments()!.CancelChoice)); await documents.Pending.WaitAsync(token);
            Program.Check(ReferenceEquals(initial, projects.Active) && ReferenceEquals(before.Document, document.Read().Content?.Document) &&
                document.Read().Content!.UndoCount == before.UndoCount && workspace.SelectedId == selected, "Cancelled project switch changed the document/history/selection.");
            await ClickPart(() => panel.UndoPart); await Until(() => !document.Read().IsDirty);
            await Doc(DocumentCommand.New); await Until(() => ((EditorHierarchyView)view.FindHierarchy()!).CubeButton.IsEffectivelyEnabled);
            await ClickPart(() => ((EditorHierarchyView)view.FindHierarchy()!).CubeButton);
            field = await ReadTransformX(() => document.Read().Content!.Document.Entities.Length == 1);
            var savedId = document.Read().Content!.Document.Id; var savedEntity = workspace.SelectedId!;
            await Edit(field, "2.75");
            await StartPreview(); await Preview(); var previewLease = CurrentLease();
            await RequestProject(alternate);
            await Until(() => documents.Read().AwaitingDecision && view.FindDocuments()!.SavePathInput.IsEffectivelyEnabled);
            await Set(await ReadControl(() => view.FindDocuments()!.SavePathInput), "ProjectSwitchSaved.aetherscene");
            await Click(await ReadControl(() => view.FindDocuments()!.SaveChoice)); await documents.Pending.WaitAsync(token);
            Program.Check(documents.Read().Error == null && projects.Active != null && !ReferenceEquals(initial, projects.Active), "Save project switch failed: " + documents.Read().Error);
            document = projects.Active!.Documents!;
            await Until(() => ReferenceEquals(workspace.Project, projects.Active) && workspace.EntityCount == 0 && workspace.SelectedId == null);
            Program.Check(initial.IsClosed && engine.Editor.Status.Context!.Build.ProjectPath == alternateGame && engine.Editor.Status.Candidate == null && documents.Read().ProjectReady,
                "Project publication kept the old game context/candidate.");
            Program.Check(!preview.Read().Active && engine.Supervisor.Status.State == SessionState.Stopped &&
                previewLease is { Reaped: true, ResourcesReleased: true }, "Switch published before preview reap/release.");
            await CapturePanel("project-switched.png");
            await ui.InvokeAsync(() =>
            {
                if (FindHeader(ui) is { } header) header.DataContext!.DocumentCommands[DocumentCommand.CloseProject].Execute();
                else ((EditorDocumentViewModel)view.FindDocuments()!.DataContext!).Request(DocumentCommand.CloseProject);
            }).WaitAsync(token);
            await documents.Pending.WaitAsync(token);
            await Until(() => projects.Active == null && !workspace.HasProject && workspace.EntityCount == 0);
            Program.Check(engine.Editor.Status.Context == null && engine.Editor.Status.Candidate == null, "Project close kept the old game context.");
            await CapturePanel("project-closed.png");
            await RequestProject(manifest); await documents.Pending.WaitAsync(token);
            Program.Check(documents.Read().Error == null && projects.Active != null, "Project reopen failed.");
            document = projects.Active!.Documents!;
            await Until(() => ReferenceEquals(workspace.Project, projects.Active));
            await Doc(DocumentCommand.Open, "ProjectSwitchSaved.aetherscene");
            await ui.InvokeAsync(() => workspace.Select(savedEntity)).WaitAsync(token);
            await Until(() => SelectedTransformX()?.Value == "2.75");
            Program.Check(document.Read().Content!.Document.Id == savedId && document.Read().Content!.UndoCount == 0 && !document.Read().IsDirty,
                "Save-before-switch did not reopen with stable IDs/value and clean history.");
            var savedScene = document.Read().Path!;
            await Doc(DocumentCommand.Close); await Doc(DocumentCommand.Open, "Edited.aetherscene");
            await ui.InvokeAsync(() => workspace.Select(Program.CubeId.ToString("D"))).WaitAsync(token);
            await Until(() => SelectedTransformX()?.Value == "1.5");
            return new { CancelledPreserved = true, SavedBeforeSwitch = true, BuildContextRebound = true, ClosedContextCleared = true,
                ReopenedClean = true, PreviewReapedBeforePublish = true, OriginalManifest = manifest, AlternateManifest = alternate, AlternateGame = alternateGame, SavedScene = savedScene, SavedId = savedId };

            async Task RequestProject(string path, bool capture = false)
            {
                await Until(() => ((EditorDocumentViewModel)view.FindDocuments()!.DataContext!).CanOpenProject);
                if (FindHeader(ui) is { } header)
                {
                    await ui.InvokeAsync(() => header.Menu.OpenGroup("project", ui)).WaitAsync(token);
                    await Until(() => view.FindOverlays().Popup != null);
                    if (capture) await CapturePanel("project-menu.png");
                    await ClickPart(() => view.FindOverlays().Popup!.Children.OfType<MenuItem>().Single(row => row.ActionId == "document.OpenProject"));
                }
                else await ui.InvokeAsync(() => ((EditorDocumentViewModel)view.FindDocuments()!.DataContext!).Request(DocumentCommand.OpenProject)).WaitAsync(token);
                await Until(() => view.FindDocuments()!.PathInput.IsEffectivelyEnabled && view.FindDocuments().DataContext!.PathRequest == DocumentCommand.OpenProject);
                await Set(await ReadControl(() => view.FindDocuments()!.PathInput), path);
                if (capture) await CapturePanel("project-path.png");
                await Click(await ReadControl(() => view.FindDocuments()!.ConfirmPath));
            }
        }

        async Task<object> ScenePlayback()
        {
            Progress("Scene Build/Play/Pause/Step/Stop workflow");
            var playback = app.Services.Resolve<EditorScenePlayback>()!;
            var field = await ReadTransformX();
            await Edit(field, "1.65"); var content = document.Read().Content!; var selected = workspace.SelectedId;
            await StartPreview(); await Preview(); var previewLease = CurrentLease();
            var builds = new List<string>(); var pids = new List<int>(); var runtimeIdentities = new List<SessionIdentity>(); var inputs = new List<string>();
            var compilations = new List<string>(); var capturedFiles = new List<int>(); var capturedBytes = new List<long>();
            var preparationFingerprints = new List<string>(); var preparationCosts = new List<object>(); var startMilliseconds = new List<double>();
            var reusedArtifacts = new List<bool>();
            object? replacement = null;
            using var ownProcess = Process.GetCurrentProcess(); var handlesBefore = ownProcess.HandleCount;
            for (var run = 0; run < 2; run++)
            {
                await Until(() => view.DataContext!.CanRun);
                var startClock = Stopwatch.StartNew();
                if (FindHeader(ui) is { } header) await Click(await ReadControl(() => header.RunButton));
                else await ui.InvokeAsync(() => view.DataContext!.RunSimulation()).WaitAsync(token);
                // Build and prestart verification have compiler-owned budgets; wait for the admitted operation.
                await playback.Pending.WaitAsync(token);
                await Until(() => playback.Error != null || engine.Supervisor.Status.State == SessionState.Playing && playback.Pending.IsCompleted);
                Program.Check(playback.Error == null, "Scene game failed: " + playback.Error);
                startMilliseconds.Add(startClock.Elapsed.TotalMilliseconds);
                var identity = engine.Supervisor.Status.Identity!; builds.Add(identity.GameBuildId); runtimeIdentities.Add(identity); pids.Add(engine.Supervisor.Status.ProcessId!.Value);
                using (var witness = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(engine.Builds.DiagnosticsDirectory!, "verify.inputs.json"), token)))
                {
                    inputs.Add(witness.RootElement.GetProperty("Fingerprint").GetString()!);
                    Program.Check(engine.Editor.Status.Context!.Build.TrackInputs && witness.RootElement.GetProperty("Files").GetArrayLength() > 2,
                        "Scene Build/Play did not verify observed SDK inputs.");
                    ReadPreparation(witness.RootElement, "verify", run);
                }
                var buildJob = engine.Builds.ReadDiagnostics(16, 0).Single(job => job.Source == "Build" && job.GameBuildId == identity.GameBuildId);
                var buildDirectory = Path.Combine(Path.GetDirectoryName(engine.Builds.DiagnosticsDirectory!)!, buildJob.JobId!);
                using (var reuse = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(buildDirectory, "reuse.json"), token)))
                {
                    var reused = reuse.RootElement.GetProperty("Reused").GetBoolean(); reusedArtifacts.Add(reused);
                    Program.Check(reused == (run == 1) && (run == 0 || reuse.RootElement.GetProperty("PreviousBuildId").GetString() == builds[0]) &&
                        File.Exists(Path.Combine(buildDirectory, "prepare.json")) == !reused &&
                        File.Exists(Path.Combine(buildDirectory, "build.stdout.log")) == !reused,
                        "Scene restart did not verify and reuse the last payload without compiling again.");
                }
                foreach (var phase in new[] { "before", "after" })
                {
                    using var witness = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(buildDirectory, phase + ".inputs.json"), token));
                    ReadPreparation(witness.RootElement, phase, run);
                }
                Program.Check(engine.Editor.Status.Context!.Build.CapturePreparation &&
                    !Directory.Exists(Path.Combine(buildDirectory, "preparation")) &&
                    !Directory.Exists(Path.Combine(engine.Builds.DiagnosticsDirectory!, "preparation")),
                    "Scene Start did not freeze preparation or release its staging before game startup.");
                using (var compilation = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(buildDirectory, "capture.json"), token)))
                {
                    var references = compilation.RootElement.GetProperty("Projects");
                    Program.Check(references.GetArrayLength() == 1 && references[0].GetProperty("EntryAssembly").GetString() == "Game.Shared.dll" &&
                        engine.Editor.Status.Context!.Build.CaptureProjectReferences, "Scene compilation did not capture its private project graph.");
                    Program.Check(engine.Editor.Status.Context!.Build.PackageDirectory != null && compilation.RootElement.GetProperty("Files").EnumerateArray().Any(file =>
                        file.GetProperty("Path").GetString()!.EndsWith(Path.Combine("packages", "game.packaged", "1.0.0", "Game.Packaged.dll"))),
                        "Scene compilation did not capture its locked package DLL.");
                    compilations.Add(compilation.RootElement.GetProperty("Fingerprint").GetString()!);
                    capturedFiles.Add(compilation.RootElement.GetProperty("Files").GetArrayLength());
                    capturedBytes.Add(compilation.RootElement.GetProperty("TotalBytes").GetInt64());
                    Program.Check(engine.Editor.Status.Context!.Build.CaptureCompilation && capturedFiles[^1] > 100 && capturedBytes[^1] > 1024 * 1024 &&
                        !Directory.Exists(Path.Combine(buildDirectory, "capture")), "Scene compilation did not capture compiler inputs or release its staging before Start.");
                }
                Program.Check(!preview.Read().Active && previewLease is { Reaped: true, ResourcesReleased: true },
                    "Game startup preceded preview reap/release.");
                Program.Check(engine.Editor.Status.Context!.Scene.Id == content.Document.Id.Value.ToString("D") &&
                    engine.Editor.Status.Context.Scene.Revision == content.Document.Revision && !documents.CanExecute(DocumentCommand.Save),
                    "Game did not use the captured scene or left authoring admission open.");
                await Until(() => view.DataContext!.CanPause);
                if (FindHeader(ui) is { } pauseHeader) await Click(await ReadControl(() => pauseHeader.PauseButton));
                else await ui.InvokeAsync(() => view.DataContext!.Execute(EditorCommand.Pause)).WaitAsync(token);
                await Until(() => engine.Supervisor.Status.State == SessionState.Paused && playback.Pending.IsCompleted);
                var tick = engine.Supervisor.Status.Tick;
                await ui.InvokeAsync(() => view.DataContext!.Execute(EditorCommand.Step)).WaitAsync(token);
                await Until(() => playback.Pending.IsCompleted && engine.Supervisor.Status.Tick == tick + 1);
                if (run == 0) await Capture("scene-play-paused.png", 1.65f, game: true);
                var activeLease = CurrentLease();
                if (run == 1) { replacement = await ReplaceGame(); activeLease = CurrentLease(); }
                await Until(() => view.DataContext!.CanStop);
                if (FindHeader(ui) is { } stopHeader) await Click(await ReadControl(() => stopHeader.StopButton));
                else await ui.InvokeAsync(() => view.DataContext!.Execute(EditorCommand.Stop)).WaitAsync(token);
                await Until(() => playback.Pending.IsCompleted && engine.Supervisor.Status.State == SessionState.Stopped);
                Program.Check(playback.Error == null && !playback.OwnsRuntime && activeLease is { Reaped: true, ResourcesReleased: true },
                    "Scene game Stop did not complete cleanup.");
                Program.Check(ReferenceEquals(content, document.Read().Content) && document.Read().IsDirty && content.UndoCount == 1 && workspace.SelectedId == selected,
                    "Scene game modified authoring state/history/selection or its dirty checkpoint.");
            }
            Program.Check(builds.Distinct().Count() == 2 && runtimeIdentities.Distinct().Count() == 2, "Restart reused a stale build or child.");
            Program.Check(inputs.Distinct().Count() == 1, "Unchanged source inputs did not retain the same fingerprint across fresh builds.");
            Program.Check(compilations.Distinct().Count() == 1, "Unchanged captured compiler inputs did not retain the same fingerprint.");
            Program.Check(preparationFingerprints.Count == 6 && preparationFingerprints.Distinct().Count() == 1,
                "Before/after/prestart preparation closure changed across fresh builds.");
            ownProcess.Refresh(); var handlesAfter = ownProcess.HandleCount;
            await Until(() => panel.UndoPart.IsEffectivelyEnabled); await ClickPart(() => panel.UndoPart);
            await Until(() => !document.Read().IsDirty && field.Value == "1.5");
            return new { FreshBuilds = builds, RuntimePids = pids, InputFingerprints = inputs, InputsValidated = true,
                CompilationFingerprints = compilations, CapturedFiles = capturedFiles, CapturedBytes = capturedBytes, CapturedCompilation = true,
                PreparationFingerprints = preparationFingerprints, PreparationCosts = preparationCosts, FrozenPreparation = true,
                StartMilliseconds = startMilliseconds, HandlesBefore = handlesBefore, HandlesAfter = handlesAfter,
                ReusedArtifacts = reusedArtifacts, CapturedPackages = true,
                Replacement = replacement,
                PreviewPid = previewLease.ProcessId, PreviewReapedBeforeGame = true,
                DraftCopy = true, PauseStepStop = true, HistoryDirtySelectionPreserved = true, Capture = "scene-play-paused.png" };

            async Task<object> ReplaceGame()
            {
                Progress("Document-aware Replace");
                var source = Path.Combine(Path.GetDirectoryName(projects.Active!.Project.GameProjectPath)!, "Game.cs");
                var original = await File.ReadAllTextAsync(source, token);
                var changed = original.Replace("0xff2080c0", "0xff2080c1", StringComparison.Ordinal);
                Program.Check(changed != original, "Missing consumer-owned code replacement marker.");
                var before = engine.Supervisor.Status; var oldLease = CurrentLease(); var oldPid = oldLease.ProcessId; var oldBuild = before.Identity!.GameBuildId;
                await File.WriteAllTextAsync(source, changed, token);
                await ReplaceCommand();
                var replaced = engine.Supervisor.Status;
                Program.Check(playback.Error == null && replaced.State == SessionState.Paused && replaced.Tick == before.Tick &&
                    replaced.Identity != before.Identity && replaced.Identity!.GameBuildId != oldBuild &&
                    oldLease is { Reaped: true, ResourcesReleased: true },
                    "Replacement lost paused state/checkpoint, used a stale build or preceded old-child cleanup.");
                await Capture("scene-replaced-paused.png", 1.65f, game: true);
                var successIdentity = replaced.Identity; var successLease = CurrentLease(); var successPid = successLease.ProcessId;
                await File.WriteAllTextAsync(source, "invalid C# replacement", token);
                await ReplaceCommand();
                Program.Check(playback.Error is TrueMoon.Aether.Tooling.Builds.GameBuildException && engine.Supervisor.Status.Identity == successIdentity &&
                    engine.Supervisor.Status.State == SessionState.Paused && !successLease.ResourcesReleased,
                    "Compiler failure changed or stopped the old game.");
                await File.WriteAllTextAsync(source, changed.Replace("RejectRestore = false", "RejectRestore = true", StringComparison.Ordinal), token);
                await ui.InvokeAsync(() => view.DataContext!.Execute(EditorCommand.Play)).WaitAsync(token); await playback.Pending.WaitAsync(token);
                await Until(() => engine.Supervisor.Status.State == SessionState.Playing && view.DataContext!.CanReplace);
                var playingTick = engine.Supervisor.Status.Tick;
                await ReplaceCommand();
                var failure = playback.Error as GameReplacementException; var recovered = engine.Supervisor.Status;
                Program.Check(failure is { RollbackAttempted: true, RollbackSucceeded: true, RecoveryError: null } &&
                    recovered.State == SessionState.Playing && recovered.Identity != successIdentity &&
                    recovered.Identity!.GameBuildId == successIdentity!.GameBuildId && recovered.Tick >= playingTick &&
                    successLease is { Reaped: true, ResourcesReleased: true } && playback.OwnsRuntime,
                    "Rejected candidate did not roll back the old code/state/mode under scene ownership.");
                await File.WriteAllTextAsync(source, changed, token);
                await ui.InvokeAsync(() => view.DataContext!.Execute(EditorCommand.Pause)).WaitAsync(token); await playback.Pending.WaitAsync(token);
                await Until(() => engine.Supervisor.Status.State == SessionState.Paused && view.DataContext!.CanReplace);
                Program.Check(ReferenceEquals(content, document.Read().Content) && document.Read().IsDirty && content.UndoCount == 1 && workspace.SelectedId == selected,
                    "Replace/failure/rollback modified authoring state or selection.");
                await Capture("scene-rollback-paused.png", 1.65f, game: true);
                return new { OldBuild = oldBuild, CandidateBuild = successIdentity.GameBuildId, OldPid = oldPid, CandidatePid = successPid,
                    RecoveredPid = recovered.ProcessId, PausedTickPreserved = true, CompilerFailureKeptOld = true,
                    RollbackStateAndPlayingMode = true, ParentDocumentPreserved = true };
            }
            async Task ReplaceCommand()
            {
                await Until(() => view.DataContext!.CanReplace);
                await ui.InvokeAsync(() => view.DataContext!.Execute(EditorCommand.Replace)).WaitAsync(token);
                await playback.Pending.WaitAsync(token);
            }

            void ReadPreparation(JsonElement witness, string phase, int run)
            {
                var preparation = witness.GetProperty("Preparation"); var files = preparation.GetProperty("Files").EnumerateArray().ToArray();
                var elapsed = preparation.GetProperty("ElapsedMilliseconds").GetDouble();
                var source = preparation.GetProperty("SourceMilliseconds").GetDouble();
                var toolchain = preparation.GetProperty("ToolchainMilliseconds").GetDouble();
                var enumeration = preparation.GetProperty("ToolchainEnumerationMilliseconds").GetDouble();
                var opening = preparation.GetProperty("ToolchainOpenMilliseconds").GetDouble();
                var hashing = preparation.GetProperty("ToolchainHashMilliseconds").GetDouble();
                var toolchainFiles = preparation.GetProperty("ToolchainFiles").GetInt32(); var toolchainBytes = preparation.GetProperty("ToolchainBytes").GetInt64();
                Program.Check(double.IsFinite(elapsed) && elapsed > 0 && source > 0 && toolchain > 0 && elapsed >= source + toolchain &&
                    enumeration > 0 && opening > 0 && hashing > 0 && toolchain >= enumeration + opening + hashing &&
                    files.Length > 2 && files.Any(file => file.GetProperty("Path").GetString()!.EndsWith("game.packaged.1.0.0.nupkg", StringComparison.Ordinal)) &&
                    files.Any(file => file.GetProperty("Path").GetString()!.EndsWith("packages.lock.json", StringComparison.Ordinal)) &&
                    toolchainFiles is > 0 and <= 8192 && toolchainBytes is > 0 and <= 1024L * 1024 * 1024,
                    "Preparation cost/closure evidence is missing or exceeds its supported budget.");
                preparationFingerprints.Add(preparation.GetProperty("Fingerprint").GetString()!);
                preparationCosts.Add(new { Run = run, Phase = phase, ElapsedMilliseconds = elapsed, SourceMilliseconds = source,
                    ToolchainMilliseconds = toolchain, SourceFiles = files.Length, SourceBytes = files.Sum(file => file.GetProperty("Length").GetInt64()),
                    ToolchainFiles = toolchainFiles, ToolchainBytes = toolchainBytes,
                    ToolchainEnumerationMilliseconds = enumeration, ToolchainOpenMilliseconds = opening, ToolchainHashMilliseconds = hashing,
                    SdkVersion = preparation.GetProperty("SdkVersion").GetString(), RuntimeVersion = preparation.GetProperty("RuntimeVersion").GetString(),
                    ToolchainFingerprint = preparation.GetProperty("ToolchainFingerprint").GetString(),
                    EnvironmentFingerprint = preparation.GetProperty("EnvironmentFingerprint").GetString() });
            }
        }

        async Task<object> EntityOperations()
        {
            Progress("Entity creation/deletion workflow");
            var hierarchy = (EditorHierarchyView)view.FindHierarchy()!;
            await Doc(DocumentCommand.New); await Until(() => hierarchy.CreateButton.IsEffectivelyEnabled && document.Read().Content!.Document.Entities.Length == 0);
            await ClickPart(() => hierarchy.CubeButton);
            await ReadTransformX(() => document.Read().Content!.Document.Entities.Length == 1);
            var rootId = workspace.SelectedId!; var sceneId = document.Read().Content!.Document.Id;
            await ui.InvokeAsync(() => { ui.Focus(hierarchy.Tree); ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.F10, Shift: true)); }).WaitAsync(token);
            await Until(() => view.FindOverlays().Popup is MenuPopup);
            await CapturePanel("entity-actions.png");
            await ClickPart(() => view.FindOverlays().Popup!.Children.OfType<MenuItem>().Single(item => item.ActionId == "create.child"));
            var field = await ReadTransformX(() => document.Read().Content is { } content && content.Document.Entities.Length == 2 &&
                Guid.TryParse(workspace.SelectedId, out var selected) &&
                content.Resolved.Entities.TryGetValue(new EntityId(selected), out var child) && child.ParentId == new EntityId(Guid.Parse(rootId)));
            var childId = workspace.SelectedId!;
            await Edit(field, "2.25"); await Until(() => !model.HasDraft);
            await ui.InvokeAsync(() => { hierarchy.Tree.Select(rootId); ui.Focus(hierarchy.Tree); ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.D, Control: true)); }).WaitAsync(token);
            await Until(() => document.Read().Content!.Document.Entities.Length == 4); var copied = workspace.SelectedId!;
            Program.Check(copied != rootId && document.Read().Content!.Resolved.Children[new(Guid.Parse(copied))].Length == 1, "Subtree duplication did not remap child identity.");
            await ui.InvokeAsync(() => ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Delete))).WaitAsync(token);
            await Until(() => document.Read().Content!.Document.Entities.Length == 2 && workspace.SelectedId == null);
            await ui.InvokeAsync(() => ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Z, Control: true))).WaitAsync(token);
            await Until(() => document.Read().Content!.Document.Entities.Length == 4);
            await ui.InvokeAsync(() => ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Y, Control: true))).WaitAsync(token);
            await Until(() => document.Read().Content!.Document.Entities.Length == 2);
            await SetPart(() => hierarchy.Search, childId); await ui.InvokeAsync(() => ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter))).WaitAsync(token);
            await Until(() => workspace.SelectedId == childId && hierarchy.Tree.IsExpanded(rootId));
            await Doc(DocumentCommand.SaveAs, "Created.aetherscene"); await Doc(DocumentCommand.Close);
            await Until(() => hierarchy.Tree.Items.Count == 0);
            await Doc(DocumentCommand.Open, "Created.aetherscene");
            await Until(() =>
            {
                if (!hierarchy.Tree.Items.Any(item => item.Id == childId)) return false;
                hierarchy.Tree.Select(childId);
                return true;
            });
            await Until(() => SelectedTransformX()?.Value == "2.25");
            var restored = document.Read().Content!;
            Program.Check(restored.Document.Id == sceneId && restored.UndoCount == 0 && restored.Document.Entities.Length == 2 &&
                restored.Resolved.Entities[new(Guid.Parse(childId))].ParentId == new EntityId(Guid.Parse(rootId)) && !document.Read().IsDirty,
                "Created scene lost identities, parent, values or clean history after reopen.");
            await CapturePanel("created-entities.png"); var saved = document.Read().Path!;
            await Doc(DocumentCommand.Close); await Doc(DocumentCommand.Open, "Edited.aetherscene");
            await ui.InvokeAsync(() => workspace.Select(Program.CubeId.ToString("D"))).WaitAsync(token);
            await Until(() => SelectedTransformX()?.Value == "1.5");
            await SetPart(() => hierarchy.Search, "");
            return new { CreatedScene = saved, Root = rootId, Child = childId, Duplicate = copied, RemappedSubtree = true, DeleteUndoRedo = true,
                SearchRevealed = true, ReopenedClean = true, Captures = new[] { "entity-actions.png", "created-entities.png" } };
        }
        async Task<object> Diagnostics(NativeRuntimeLease crashedLease)
        {
            Progress("Diagnostics console");
            var data = app.Services.Resolve<EditorDiagnosticsViewModel>()!;
            var retained = document.Read().Content; var selected = workspace.SelectedId;
            var emitter = app.Services.Resolve<IEventsSourceFactory>()!.Create("TrueMoon.Acceptance.Console");
            var diagnosticThreads = new HashSet<int>();
            void Notification(object? sender, System.ComponentModel.PropertyChangedEventArgs args) => diagnosticThreads.Add(Environment.CurrentManagedThreadId);
            await ui.InvokeAsync(() =>
            {
                data.PropertyChanged += Notification;
                // Use the registered header command in the standard host; embedded consumers choose their own controls.
                if (FindHeader(ui) is { } header) header.Menu.Groups.Single(group => group.Id == "view").Actions.Single(action => action.Id == "view.diagnostics").Command.Execute();
                else data.IsOpen = true;
                data.FollowTail = false;
            }).WaitAsync(token);
            try
            {
                var correlation = Guid.NewGuid().ToString("D");
                for (var i = 0; i < 21; i++)
                    emitter.Write(DiagnosticLevel.Warning, 8801, "Console.Native", "acceptance diagnostic PRIVATE_CONSOLE_TEXT", () =>
                        new Dictionary<string, string?> { ["SessionId"] = correlation, ["Generation"] = i == 20 ? "701" : "700", ["RuntimeRole"] = "Acceptance", ["Nonce"] = "PRIVATE_CONSOLE_NONCE" });
                var console = await ObserveConsole(data, open: true);
                var details = await ReadControl(() => console.Details);
                await Until(() => data.Snapshot().Records.Count(record => record.EventName == "Console.Native") == 21);
                Progress("Diagnostics live events visible");
                await SetPart(() => console.Source, "Acceptance.Console"); await SetPart(() => console.Session, correlation);
                await Until(() => data.Entries.Count == 2 && data.Entries[0].Count == 20);
                Progress("Diagnostics filters and groups");
                EditorDiagnosticEntry oldEntry = null!;
                string selectedText = "";
                await ui.InvokeAsync(() =>
                {
                    oldEntry = data.Entries[0];
                    console.Events.Select(oldEntry.Id);
                }).WaitAsync(token);
                await Until(() => data.SelectedId == oldEntry.Id && details.Text == data.Details);
                await ui.InvokeAsync(() =>
                {
                    details.Select(0, 12);
                    selectedText = details.SelectedText;
                    Program.Check(details.SelectionLength == 12 && selectedText.Length == 12, "Diagnostic text was not selected.");
                }).WaitAsync(token);
                await SetPart(() => console.Generation, "701"); await Until(() => data.Entries.Count == 1 && data.Entries[0].Record.Properties["Generation"] == "701");
                await ObserveConsole(data, open: true, retained: console);
                await ui.InvokeAsync(() => Program.Check(data.SelectedId == oldEntry.Id && ReferenceEquals(console.Details, details) &&
                    details.SelectionLength == 12 && details.SelectedText == selectedText,
                    "Filtering discarded the inspected old generation.")).WaitAsync(token);
                await SetPart(() => console.Generation, "");
                Progress("Diagnostics inspected old generation");
                var crashedIdentity = crashedLease.Identity;
                bool IsCrashedProcess(TrueMoon.Aether.Runtime.Diagnostics.ProcessDiagnosticSnapshot process) =>
                    process.ProcessId == crashedPid && process.SessionId == crashedIdentity.SessionId && process.Generation == crashedIdentity.Generation;
                await Until(() => data.Processes?.Processes.Any(process => IsCrashedProcess(process) &&
                    process.Delivery?.RuntimeObservation is { Collector: not null, GraphicsDevice: not null }) == true);
                const int resizedWidth = 1180, resizedHeight = 730;
                UiViewport beforeResize = default, afterResize = default;
                await ui.InvokeAsync(() => beforeResize = ui.Viewport).WaitAsync(token);
                Program.Check(beforeResize.Width / beforeResize.Scale > resizedWidth && beforeResize.Height / beforeResize.Scale > resizedHeight,
                    "The initial Editor window is too small to exercise shrinking.");
                window.Resize(resizedWidth, resizedHeight);
                await Until(() =>
                {
                    var viewport = ui.Viewport;
                    if (Math.Abs(viewport.Width / viewport.Scale - resizedWidth) >= 2 ||
                        Math.Abs(viewport.Height / viewport.Scale - resizedHeight) >= 2 || !Ready(console.Export)) return false;
                    Program.Check(data.SelectedId == oldEntry.Id && ReferenceEquals(console.Details, details) &&
                        details.SelectionLength == 12 && details.SelectedText == selectedText && !data.FollowTail,
                        "Native resize lost the inspected diagnostic or changed follow-tail.");
                    afterResize = viewport;
                    return true;
                });
                await ObserveConsole(data, open: true, retained: console);
                Progress("Diagnostics retained selection and layout after native resize");
                var exportPath = Path.Combine(directory, "console-report.json");
                await SetPart(() => console.ExportPath, exportPath); await ClickPart(() => console.Export);
                await Until(() => !data.IsExporting && data.ExportStatus.Contains("сохранён", StringComparison.Ordinal));
                Progress("Diagnostics report exported");
                var bytes = await File.ReadAllBytesAsync(exportPath, token); using var report = JsonDocument.Parse(bytes);
                Program.Check(bytes.Length <= EditorDiagnosticReportWriter.DefaultMaximumBytes && report.RootElement.GetProperty("partial").GetBoolean() &&
                    !System.Text.Encoding.UTF8.GetString(bytes).Contains("PRIVATE_CONSOLE", StringComparison.Ordinal), "Console report leaked text/secrets or exceeded its bound.");
                var crashedObservation = report.RootElement.GetProperty("runtimeObservations").EnumerateArray().Single(row =>
                    row.GetProperty("ProcessId").GetInt32() == crashedPid &&
                    row.GetProperty("SessionId").GetGuid() == crashedIdentity.SessionId && row.GetProperty("Generation").GetUInt64() == crashedIdentity.Generation);
                Program.Check(crashedObservation.GetProperty("CollectorAvailable").GetBoolean() && crashedObservation.GetProperty("DeviceAvailable").GetBoolean() &&
                    crashedObservation.GetProperty("GraphicsDevice").GetProperty("Backend").GetString() == "Vulkan" &&
                    crashedObservation.GetProperty("Collector").GetProperty("Sinks").GetArrayLength() > 0 &&
                    report.RootElement.GetProperty("presentation").GetProperty("Device").GetString()!.Length > 0,
                    "Report lost the last child sink/device observation or actual presentation device.");
                var presentation = report.RootElement.GetProperty("presentation");
                Program.Check(presentation.GetProperty("Width").GetInt32() == afterResize.Width &&
                    presentation.GetProperty("Height").GetInt32() == afterResize.Height &&
                    presentation.GetProperty("Scale").GetSingle() == afterResize.Scale,
                    "Console export did not observe the resized native window.");
                var imported = 0; var crashedHistory = false;
                await ui.InvokeAsync(() =>
                {
                    var history = data.Snapshot(); imported = history.Records.Count(record => record.Origin != null);
                    crashedHistory = history.Records.Any(record => record.ProcessId == crashedPid && record.Origin != null);
                    Program.Check(imported > 0 && crashedHistory, "Console lost retained child/crashed-generation diagnostics.");
                }).WaitAsync(token);
                await CapturePanel("diagnostics.png");
                window.Resize((int)MathF.Round(beforeResize.Width / beforeResize.Scale), (int)MathF.Round(beforeResize.Height / beforeResize.Scale));
                await Until(() => ui.Viewport == beforeResize);
                await SetPart(() => console.Source, ""); await SetPart(() => console.Session, "");
                await ClickPart(() => console.Mode);
                await Until(() => data.Mode == EditorDiagnosticMode.StandardOutput && data.Processes?.Processes.Any(process =>
                    IsCrashedProcess(process) && process.StandardOutput?.Output.TotalCharacters > 0) == true);
                TrueMoon.Aether.Runtime.Diagnostics.ProcessDiagnosticSnapshot raw = null!;
                await ui.InvokeAsync(() =>
                {
                    raw = data.Processes!.Processes.Single(IsCrashedProcess);
                    console.Events.Select(raw.Id);
                    Program.Check(data.Details.Contains("RAW STDOUT", StringComparison.Ordinal) && raw.Completed && raw.ResourcesReleased &&
                        raw.StandardOutput!.ReadFinished && raw.StandardOutput.FileFinished && !data.Rows.Any(row => row.Warning), "Raw stdout snapshot lost its identity, completion or stream classification.");
                }).WaitAsync(token);
                await CapturePanel("diagnostics-stdout.png");
                await ClickPart(() => console.Mode); await Until(() => data.Mode == EditorDiagnosticMode.StandardError);
                await ui.InvokeAsync(() =>
                {
                    console.Events.Select(raw.Id);
                    Program.Check(data.Details.Contains("RAW STDERR", StringComparison.Ordinal) && raw.StandardError is { ReadFinished: true, FileFinished: true } &&
                        !data.Rows.Any(row => row.Warning), "Raw stderr availability/severity handling failed.");
                }).WaitAsync(token);
                await CapturePanel("diagnostics-stderr.png");
                await ClickPart(() => console.Mode); await Until(() => data.Mode == EditorDiagnosticMode.Health && data.CollectorHealth?.Sinks.Any(sink => sink.Written > 0) == true);
                await ui.InvokeAsync(() =>
                {
                    console.Events.Select("process:" + raw.Id);
                    Program.Check(data.Details.Contains("Delivery:", StringComparison.Ordinal) && data.Details.Contains("file dropped", StringComparison.Ordinal) &&
                        data.CollectorHealth != null && data.Details.Contains("Child sink jsonl", StringComparison.Ordinal) &&
                        data.Details.Contains("Last runtime device: Vulkan", StringComparison.Ordinal), "Health view did not expose collector/delivery/capture independently.");
                }).WaitAsync(token);
                await CapturePanel("diagnostics-health.png");
                Progress("Diagnostics return to structured");
                for (var mode = 0; mode < 5 && data.Mode != EditorDiagnosticMode.Structured; mode++) await ClickPart(() => console.Mode);
                await Until(() => data.Mode == EditorDiagnosticMode.Structured);
                Progress("Diagnostics structured selected");
                await SetPart(() => console.Source, "Acceptance.Console"); await SetPart(() => console.Session, correlation);
                Progress("Diagnostics structured filters restored");
                await Until(() => data.Entries.Count == 2 && data.SelectedId == oldEntry.Id);
                Progress("Diagnostics raw stdout/stderr and health");
                await ClickPart(() => console.Close); await ObserveConsole(data, open: false, retained: console);
                await ui.InvokeAsync(() => data.IsOpen = true).WaitAsync(token);
                await ObserveConsole(data, open: true, retained: console);
                Program.Check(ReferenceEquals(retained, document.Read().Content) && workspace.SelectedId == selected && data.SelectedId == oldEntry.Id &&
                    diagnosticThreads.SetEquals([owner]) && data.RetainedCount <= 512 && data.RetainedBytes <= 1024 * 1024, "Console changed domain state, owner thread or budgets.");
                await ClickPart(() => console.Close);
                return new { PartialExport = exportPath, Bytes = bytes.Length, Imported = imported, CrashedHistory = crashedHistory,
                    Groups = 2, RetainedDetails = true, Reopened = true, OwnerThreads = diagnosticThreads, Capture = "diagnostics.png",
                    NativeResize = new { Before = beforeResize, After = afterResize },
                    RawStdoutCharacters = raw.StandardOutput!.Output.TotalCharacters, RawStderrAvailable = raw.StandardError != null,
                    RawOldProcessReleased = raw.ResourcesReleased, CollectorHealthAvailable = data.CollectorHealth != null,
                    CrashedChildObservation = crashedObservation.Clone(), PresentationDevice = report.RootElement.GetProperty("presentation").GetProperty("Device").GetString(),
                    RawCaptures = new[] { "diagnostics-stdout.png", "diagnostics-stderr.png", "diagnostics-health.png" } };
            }
            finally { data.PropertyChanged -= Notification; }
        }
        static EditorDiagnosticsView? FindConsole(IUiSession current) =>
            InspectorUiProbe.Find<EditorDiagnosticsView>(current.Root, DiagnosticsId);

        async Task<EditorDiagnosticsView> ObserveConsole(EditorDiagnosticsViewModel data, bool open, EditorDiagnosticsView? retained = null)
        {
            await Until(() => data.IsOpen == open);
            var observed = new TaskCompletionSource<EditorDiagnosticsView>(TaskCreationOptions.RunContinuationsAsynchronously);
            void Presented(IUiSession current)
            {
                if (current.NeedsUpdate) { window.RequestFrame(); return; }
                window.FramePresented -= Presented;
                try
                {
                    var snapshot = current.CaptureSemantics(maximumNodes: 4096);
                    var node = snapshot.Nodes.SingleOrDefault(item => item.Id == DiagnosticsId);
                    Program.Check(!snapshot.IsTruncated && node?.IsVisible == open && data.IsOpen == open,
                        "The diagnostic console visibility differs from the ViewModel.");
                    var console = FindConsole(current) ?? throw new InvalidOperationException("Missing console view.");
                    Program.Check(retained == null || ReferenceEquals(retained, console), "The diagnostic console was recreated.");
                    observed.TrySetResult(console);
                }
                catch (Exception failure) { observed.TrySetException(failure); }
            }
            window.FramePresented += Presented; window.RequestFrame();
            try { return await observed.Task.WaitAsync(TimeSpan.FromSeconds(30), token); }
            finally { window.FramePresented -= Presented; }
        }

        async Task SaveShortcut(bool saveAs)
        {
            const string file = "Edited.aetherscene";
            var path = Path.Combine(Path.GetDirectoryName(source)!, file);
            var gesture = saveAs ? "Ctrl+Shift+S" : "Ctrl+S";
            var command = saveAs ? DocumentCommand.SaveAs : DocumentCommand.Save;
            var tools = view.FindDocuments()!;
            var data = (EditorDocumentViewModel)tools.DataContext!;
            var before = writes.WriteAttempts;
            var prompted = false;
            Progress($"Document {gesture}");
            await Until(() => documents.CanExecute(command) && !data.AwaitingDecision && data.PathRequest == null);
            await ui.InvokeAsync(() =>
            {
                Program.Check(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.S, Control: true, Shift: saveAs)).Handled,
                    $"{gesture} did not reach the window shortcut.");
                ui.HandleInput(new(InputKind.KeyUp, Key: UiKey.S, Control: true, Shift: saveAs));
                prompted = data.PathRequest == DocumentCommand.SaveAs;
                Program.Check(saveAs ? prompted && writes.WriteAttempts == before && !File.Exists(path) : data.PathRequest == null,
                    $"{gesture} used the wrong path or wrote without confirmation.");
            }).WaitAsync(token);
            if (saveAs)
            {
                var input = await ReadControl(() => tools.PathInput);
                await Until(() => ReferenceEquals(ui.FocusedElement, input));
                await Set(input, file);
                await ClickPart(() => tools.ConfirmPath);
            }
            await documents.Pending.WaitAsync(token);
            await Until(() => !documents.Read().Busy && data.PathRequest == null);
            var current = document.Read();
            var count = writes.WriteAttempts - before;
            Program.Check(documents.Read().Error == null && !current.IsDirty && current.Path == path && count == 1 && File.Exists(path),
                $"{gesture} did not save exactly once to {file}: {documents.Read().Error}");
            shortcutSaves.Add(new(gesture, path, prompted, count));
            Progress($"Document {gesture} verified");
        }

        async Task Doc(DocumentCommand command, string path = "")
        {
            Progress("Document " + command + " " + path);
            await Until(() => documents.CanExecute(command));
            await ui.InvokeAsync(() => Program.Check(documents.Execute(command, path), "Document action was rejected.")).WaitAsync(token);
            await documents.Pending.WaitAsync(token);
            Program.Check(documents.Read().Error == null, "Document action failed: " + documents.Read().Error);
            await Until(() => !documents.Read().Busy && ReferenceEquals(((EditorDocumentViewModel)view.FindDocuments()!.DataContext!).Document?.Content?.Document, document.Read().Content?.Document));
        }
        async Task StartPreview()
        {
            Progress("Start preview");
            await Until(() =>
            {
                var button = view.FindStatusBar()!.PreviewButton;
                if (!Ready(button)) return false;
                ClickInput(button);
                return true;
            });
            await Until(() =>
            {
                if (view.FindOverlays().Popup is not EditorStatusPopupView popup) return false;
                var button = popup.StartPreview;
                if (!Ready(button)) return false;
                ClickInput(button);
                return true;
            });
            await ui.InvokeAsync(() => ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape))).WaitAsync(token);
        }
        async Task Preview()
        {
            await Until(() => preview.Read() is { Busy: false, Presented: { } stamp } && stamp.Revision == document.Read().Content!.Document.Revision || preview.Read().Error != null);
            Program.Check(preview.Read().Error == null && engine.Preview.LastPresented?.Document == preview.Read().Presented, "Preview failed: " + preview.Read().Error);
            revisions.Add(preview.Read().Presented!.Revision); Progress("Preview " + revisions[^1]);
        }
        async Task Edit(TextBox field, string value)
        {
            await Set(field, value);
            await ui.InvokeAsync(() => ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter, Control: true))).WaitAsync(token);
            await Until(() => document.Read().IsDirty && !model.HasDraft);
        }
        TextBox? SelectedTransformX()
        {
            if (!Guid.TryParse(workspace.SelectedId, out var selected) || model.Selection.EntityId != new EntityId(selected) ||
                document.Read().Content is not { } content || !content.Resolved.Entities.TryGetValue(new EntityId(selected), out var entity))
                return null;
            var transform = entity.Components.Values.SingleOrDefault(component => component.TypeId == BuiltInComponents.TransformId);
            return transform == null ? null : InspectorUiProbe.Find<TextBox>(panel, $"editor.inspector.transform.{transform.Id.Value:N}.x");
        }
        TextBox TransformX() => SelectedTransformX() ?? throw new InvalidOperationException("Selected Transform x field is not available.");
        async Task<TextBox> ReadTransformX(Func<bool>? selectionReady = null)
        {
            TextBox field = null!;
            await Until(() =>
            {
                if (selectionReady?.Invoke() == false || SelectedTransformX() is not { } candidate || !Ready(candidate)) return false;
                field = candidate;
                return true;
            });
            return field;
        }
        async Task SetPart(Func<TextBox> part, string value) => await Set(await ReadControl(part), value);
        async Task ClickPart(Func<Button> part) => await Click(await ReadControl(part));

        async Task Set(TextBox field, string value)
        {
            await Until(() => Ready(field));
            var invoke = ui.InvokeAsync(() =>
            {
                ClickInput(field); ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
                ui.HandleInput(value.Length == 0 ? new(InputKind.KeyDown, Key: UiKey.Delete) : new(InputKind.Text, Text: value));
            }, token);
            try { await invoke.WaitAsync(TimeSpan.FromSeconds(10), token); }
            catch (Exception error) when (error is TimeoutException or OperationCanceledException)
            {
                // Directed diagnostics of this owned acceptance window; no mutation or reliance on private state for behavior.
                var failure = typeof(HostedUiWindow).GetField("_failure", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(window) as Exception;
                await File.WriteAllTextAsync(Path.Combine(directory, "ui-owner-failure.txt"), failure?.ToString() ?? "No HostedUiWindow failure captured.", CancellationToken.None);
                throw;
            }
            await Until(() => field.Value == value);
        }
        async Task Click(Button button)
        {
            await Until(() => Ready(button));
            await ui.InvokeAsync(() => ClickInput(button)).WaitAsync(token);
        }
        async Task<T> ReadControl<T>(Func<T> read) where T : Element
        {
            T control = null!;
            await ui.InvokeAsync(() => control = read()).WaitAsync(token);
            return control;
        }
        static bool Visible(Element element)
        { for (Element? current = element; current != null; current = current.Parent) if (!current.IsVisible) return false; return true; }
        bool Ready(Element element) => element.IsAttached && element.IsEffectivelyEnabled &&
            element.Bounds.Width > 0 && element.Bounds.Height > 0 && Visible(element) && !ui.NeedsUpdate;
        void ClickInput(Element element)
        {
            var bounds = element.Bounds; Program.Check(bounds.Width > 0 && bounds.Height > 0, "Control has no actual layout.");
            ui.HandleInput(new(InputKind.PointerDown, bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2));
            ui.HandleInput(new(InputKind.PointerUp, bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2));
        }
        async Task CapturePanel(string name)
        {
            Progress("Capture " + name);
            var captured = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void CaptureConsole(IUiSession current)
            {
                if (current.NeedsUpdate) return;
                window.FramePresented -= CaptureConsole;
                try
                {
                    using var image = current.ReadbackOpenGLImage(); using var png = image.Encode(SKEncodedImageFormat.Png, 100);
                    using var output = File.Create(Path.Combine(directory, name)); png.SaveTo(output); captured.TrySetResult();
                }
                catch (Exception failure) { captured.TrySetException(failure); }
            }
            window.FramePresented += CaptureConsole; window.RequestFrame();
            try { await captured.Task.WaitAsync(token); } finally { window.FramePresented -= CaptureConsole; }
            Progress("Captured " + name);
        }
        async Task Capture(string name, float x, bool game = false)
        {
            var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void CaptureFrame(IUiSession current)
            {
                if (current.NeedsUpdate || view.Canvas.DrawnFrame is not { } frame) return;
                if (game ? !ReferenceEquals(frame.Presentation, engine.Frames.Presentation) : engine.Preview.Describe(frame)?.Document != preview.Read().Presented) return;
                window.FramePresented -= CaptureFrame;
                try
                {
                    using var image = current.ReadbackOpenGLImage(); using var bitmap = SKBitmap.FromImage(image);
                    var bounds = view.Canvas.ImageBounds;
                    var projection = new PrimitiveScene(PreviewGameSession.Camera, 0, Vector3.One).CreateViewProjection(640, 360);
                    var clip = Vector4.Transform(new Vector4(x, 1, -1, 1), projection);
                    var pixel = bitmap.GetPixel((int)((bounds.X + bounds.Width * (clip.X / clip.W + 1) / 2) * current.Viewport.Scale),
                        (int)((bounds.Y + bounds.Height * (clip.Y / clip.W + 1) / 2) * current.Viewport.Scale));
                    Program.Check(Math.Abs(pixel.Red - 204) <= 2 && Math.Abs(pixel.Green - 51) <= 2 && Math.Abs(pixel.Blue - 38) <= 2,
                        "Actual preview pixel differs: " + pixel);
                    using var data = image.Encode(SKEncodedImageFormat.Png, 100); using var file = File.Create(Path.Combine(directory, name)); data.SaveTo(file);
                    captures.Add(new { Name = name, Pixel = pixel.ToString(), X = x, Revision = game ? engine.Editor.Status.Context!.Scene.Revision : preview.Read().Presented!.Revision, Game = game });
                    ready.TrySetResult();
                }
                catch (Exception error) { ready.TrySetException(error); }
            }
            window.FramePresented += CaptureFrame; window.RequestFrame();
            try { await ready.Task.WaitAsync(token); } finally { window.FramePresented -= CaptureFrame; }
        }
    }
}
