using TrueMoon.Argentis.Input;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using SkiaSharp;
using TrueMoon.Aether.Player;
using TrueMoon.Aether.Player.Scenarios;
using TrueMoon.Aether.Runtime;
using TrueMoon.Aether.Runtime.Builds;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Aether.Runtime.Hosting;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Argentis;
using TrueMoon.Dependencies;
using TrueMoon.Extensions.DependencyInjection;

namespace TrueMoon.ManualTests.PlayerProbe;

internal static class Program
{
    internal static async Task<int> Main(string[] args)
    {
        if (args is ["--forward-plus-profile", var forwardScenario, var forwardBuild, var forwardScene,
            var forwardOutput, var forwardMode, var lightCount] &&
            Enum.TryParse<DdaDirectLightBenchmark>(forwardMode, out var directMode) && Enum.IsDefined(directMode) &&
            int.TryParse(lightCount, out var directLights) && directLights is 8 or 16 or 32 or 64 or 128)
            return await ForwardLightProof.RunAsync(forwardScenario, forwardBuild, forwardScene, forwardOutput, directMode, directLights);

        if (args is ["--gi-transition", var transitionScenario, var transitionBuild, var transitionScene,
            var transitionOutput, var transitionMode] &&
            transitionMode is "budget" or "reference" or "full-64" or "stock" or "stock-reference" or "stock-priority"
                or "motion-cyclic" or "motion-priority" or "motion-age-limit" or "motion-reference"
                or "motion-age-64" or "motion-age-80" or "motion-age-96")
            return await GiTransitionProof.RunAsync(transitionScenario, transitionBuild, transitionScene, transitionOutput, transitionMode);

        if (args is ["--scenario", var scenarioFile, var scenarioBuild, var scenarioScene, var scenarioOutput, .. var flags] &&
            flags.All(flag => flag is "--legacy-scene" or "--headless" or "--experimental-gi" or "--direct-only" or "--indirect-only"
                or "--rebuild-dda" or "--profile-frames" or "--gpu-timestamps" or "--temporal-shadows" or "--shadow-history-view" or "--runtime-soft-shadows"
                or "--four-rays-on-reset" or "--extra-rays-on-mixed-reset" or "--extra-rays-on-penumbra-reset"
                or "--four-rays-on-reprojection-reject" or "--four-rays-on-penumbra-camera-motion" or "--neighbor-penumbra-on-reset"
                or "--neighbor-penumbra-radius=2" or "--neighbor-penumbra-radius=3"
                or "--neighbor-penumbra-radius=4" or "--neighbor-penumbra-radius=5" or "--direct-light-tiles" or "--ignore-probe-light-range"
                || flag.StartsWith("--direct-light-range=", StringComparison.Ordinal)) &&
            flags.Distinct(StringComparer.Ordinal).Count() == flags.Length)
        {
            using var cancellation = new CancellationTokenSource();
            ConsoleCancelEventHandler cancel = (_, e) => { e.Cancel = true; cancellation.Cancel(); };
            Console.CancelKeyPress += cancel;
            try
            {
                var enableGi = flags.Contains("--experimental-gi", StringComparer.Ordinal);
                var directOnly = flags.Contains("--direct-only", StringComparer.Ordinal);
                var indirectOnly = flags.Contains("--indirect-only", StringComparer.Ordinal);
                var rebuildGrid = flags.Contains("--rebuild-dda", StringComparer.Ordinal);
                var profileFrames = flags.Contains("--profile-frames", StringComparer.Ordinal);
                var measureGpu = flags.Contains("--gpu-timestamps", StringComparer.Ordinal);
                var temporalShadows = flags.Contains("--temporal-shadows", StringComparer.Ordinal);
                var runtimeSoftShadows = flags.Contains("--runtime-soft-shadows", StringComparer.Ordinal);
                var fourRaysOnReset = flags.Contains("--four-rays-on-reset", StringComparer.Ordinal);
                var extraRaysOnMixedReset = flags.Contains("--extra-rays-on-mixed-reset", StringComparer.Ordinal);
                var extraRaysOnPenumbraReset = flags.Contains("--extra-rays-on-penumbra-reset", StringComparer.Ordinal);
                var fourRaysOnReprojectionReject = flags.Contains("--four-rays-on-reprojection-reject", StringComparer.Ordinal);
                var fourRaysOnPenumbraCameraMotion = flags.Contains("--four-rays-on-penumbra-camera-motion", StringComparer.Ordinal);
                const string rangePrefix = "--direct-light-range=";
                var rangeArgument = flags.SingleOrDefault(flag => flag.StartsWith(rangePrefix, StringComparison.Ordinal));
                var lightRange = 0f;
                if (rangeArgument != null &&
                    (!float.TryParse(rangeArgument.AsSpan(rangePrefix.Length), System.Globalization.CultureInfo.InvariantCulture, out lightRange) ||
                     lightRange <= 0 || lightRange * lightRange == 0 || !float.IsFinite(lightRange * lightRange)))
                    throw new ArgumentException("Direct light range requires a finite positive radius.");
                var lightTiles = flags.Contains("--direct-light-tiles", StringComparer.Ordinal);
                var ignoreProbeLightRange = flags.Contains("--ignore-probe-light-range", StringComparer.Ordinal);
                if (lightTiles && lightRange == 0)
                    throw new ArgumentException("Direct light tiles require a direct light range.");
                if (lightRange > 0 && !enableGi)
                    throw new ArgumentException("Direct light range requires experimental GI.");
                if (ignoreProbeLightRange && !enableGi)
                    throw new ArgumentException("Ignoring probe light range requires experimental GI.");
                var neighborPenumbraRadius = flags.Contains("--neighbor-penumbra-on-reset", StringComparer.Ordinal) ? 1 : 0;
                if (flags.Contains("--neighbor-penumbra-radius=2", StringComparer.Ordinal)) neighborPenumbraRadius = 2;
                if (flags.Contains("--neighbor-penumbra-radius=3", StringComparer.Ordinal)) neighborPenumbraRadius = 3;
                if (flags.Contains("--neighbor-penumbra-radius=4", StringComparer.Ordinal)) neighborPenumbraRadius = 4;
                if (flags.Contains("--neighbor-penumbra-radius=5", StringComparer.Ordinal)) neighborPenumbraRadius = 5;
                var resetModes = (fourRaysOnReset ? 1 : 0) + (extraRaysOnMixedReset ? 1 : 0) + (extraRaysOnPenumbraReset ? 1 : 0);
                var customReset = resetModes != 0 || fourRaysOnReprojectionReject || neighborPenumbraRadius > 0;
                if (runtimeSoftShadows && (temporalShadows || customReset))
                    throw new ArgumentException("The runtime shadow profile selects its own temporal settings.");
                if (customReset && !temporalShadows)
                    throw new ArgumentException("Extra rays on reset require temporal shadows.");
                if (fourRaysOnPenumbraCameraMotion && !(runtimeSoftShadows || temporalShadows))
                    throw new ArgumentException("Penumbra refresh on camera motion requires temporal shadows.");
                if (resetModes > 1)
                    throw new ArgumentException("Select at most one mode for extra rays on reset.");
                var historyView = flags.Contains("--shadow-history-view", StringComparer.Ordinal);
                if (historyView && (!(temporalShadows || runtimeSoftShadows) || directOnly || indirectOnly))
                    throw new ArgumentException("The shadow history view requires temporal shadows and an exclusive diagnostic view.");
                if (measureGpu && !profileFrames)
                    throw new ArgumentException("GPU timestamps require frame profiling.");
                if (directOnly && indirectOnly || (directOnly || indirectOnly || rebuildGrid || profileFrames || temporalShadows || runtimeSoftShadows) && !enableGi)
                    throw new ArgumentException("Lighting diagnostics require experimental GI and at most one diagnostic lighting view.");
                if (enableGi)
                {
                    if (flags.Contains("--headless", StringComparer.Ordinal))
                        throw new ArgumentException("The experimental GI scenario requires a window.");
                    var timings = new List<PlayerScenarioFrameTiming>();
                    var lighting = new List<DdaSnapshotLightingFrame>();
                    var view = historyView ? DdaLightingView.ShadowHistory : directOnly ? DdaLightingView.Direct :
                        indirectOnly ? DdaLightingView.Indirect : DdaLightingView.Combined;
                    var settings = runtimeSoftShadows ? DdaSnapshotLightingOptions.PlayerDefaults : new(
                        TemporalShadows: temporalShadows, FourShadowRaysOnReset: fourRaysOnReset, ExtraShadowRaysOnMixedReset: extraRaysOnMixedReset,
                        ExtraShadowRaysOnPenumbraReset: extraRaysOnPenumbraReset, FourShadowRaysOnReprojectionReject: fourRaysOnReprojectionReject,
                        ShadowNeighborPenumbraRadius: neighborPenumbraRadius);
                    if (fourRaysOnPenumbraCameraMotion)
                        settings = settings with { FourShadowRaysForPenumbraOnCameraMotion = true };
                    settings = settings with { DirectLightRange = lightRange, DirectLightTiles = lightTiles, IgnoreProbeLightRange = ignoreProbeLightRange };
                    var result = await PlayerScenarioRunner.RunFrameProfileAsync(scenarioFile, scenarioBuild, scenarioScene, scenarioOutput,
                        ScenarioFonts, player =>
                        {
                            player.ExperimentalGlobalIllumination = true;
                            if (view != DdaLightingView.Combined || rebuildGrid || profileFrames || temporalShadows || runtimeSoftShadows ||
                                lightRange > 0 || ignoreProbeLightRange)
                                player.ProbeLighting = settings with
                                {
                                    Observe = profileFrames ? lighting.Add : null,
                                    MeasureGpu = measureGpu,
                                    View = view,
                                    RebuildGrid = rebuildGrid
                                };
                            if (profileFrames)
                            {
                                player.ProfileFrameStride = 1;
                                player.ProfileFrames = timings.Add;
                            }
                        }, cancellation.Token, flags.Contains("--legacy-scene", StringComparer.Ordinal));
                    if (result == 0 && profileFrames)
                        await File.WriteAllTextAsync(Path.Combine(scenarioOutput, "frame-profile.json"),
                            JsonSerializer.Serialize(new { RebuildGrid = rebuildGrid, MeasureGpu = measureGpu, RuntimeSoftShadows = runtimeSoftShadows,
                                    settings.TemporalShadows, FourRaysOnReset = settings.FourShadowRaysOnReset,
                                    ExtraRaysOnMixedReset = settings.ExtraShadowRaysOnMixedReset, ExtraRaysOnPenumbraReset = settings.ExtraShadowRaysOnPenumbraReset,
                                    FourRaysOnReprojectionReject = settings.FourShadowRaysOnReprojectionReject,
                                    settings.FourShadowRaysForPenumbraOnCameraMotion,
                                    settings.DirectLightRange, settings.DirectLightTiles, settings.IgnoreProbeLightRange,
                                    NeighborPenumbraOnReset = settings.ShadowNeighborPenumbraRadius > 0, NeighborPenumbraRadius = settings.ShadowNeighborPenumbraRadius,
                                    View = view, Timings = timings, Lighting = lighting },
                                new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } }), cancellation.Token);
                    return result;
                }
                return await PlayerScenarioRunner.RunAsync(scenarioFile, scenarioBuild, scenarioScene, scenarioOutput,
                    flags.Contains("--legacy-scene", StringComparer.Ordinal),
                    flags.Contains("--headless", StringComparer.Ordinal) ? null : ScenarioFonts,
                    cancellationToken: cancellation.Token);
            }
            finally { Console.CancelKeyPress -= cancel; }

            static SkiaFontCatalog ScenarioFonts() => SkiaFontCatalog.Load("Noto Sans", new Dictionary<string, string>
            {
                ["Noto Sans"] = Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", "NotoSans-Regular.ttf")
            });
        }
        if (args is ["--orthographic-route", var artifact, var routeScene, var routeReport])
            return await OrthographicRouteProof.RunAsync(artifact, routeScene, routeReport);
        if (args is ["--gi-route", var giScenario, var giArtifact, var giScene, var giReport, "baseline" or "budgeted"])
            return await GiRouteProof.RunAsync(giScenario, giArtifact, giScene, giReport, args[^1] == "budgeted");
        if (args is [var shelfCommand, var shelfScenario, var shelfArtifact, var shelfScene, var shelfReport, var mode, .. var shelfOptions] &&
            shelfCommand is "--gi-shelf" or "--gi-shelf-gpu" && mode is "baseline" or "budgeted" or "mesh" or "pixel")
        {
            var measureGpu = shelfCommand == "--gi-shelf-gpu";
            var serial = shelfOptions.Contains("--serial-probes", StringComparer.Ordinal);
            var fullScan = shelfOptions.Contains("--full-probe-scan", StringComparer.Ordinal);
            var cells = shelfOptions.Contains("--cell-probe-scan", StringComparer.Ordinal);
            var spread = shelfOptions.Contains("--spread-probes", StringComparer.Ordinal);
            const string probesPrefix = "--probes=";
            var probeOptions = shelfOptions.Where(option => option.StartsWith(probesPrefix, StringComparison.Ordinal)).ToArray();
            var intensityOptions = shelfOptions.Where(option => option is not ("--serial-probes" or "--full-probe-scan" or
                "--cell-probe-scan" or "--spread-probes") &&
                !option.StartsWith(probesPrefix, StringComparison.Ordinal)).ToArray();
            if ((measureGpu || serial) && mode == "baseline") throw new ArgumentException("Probe profiling requires mesh or pixel mode.");
            if ((fullScan || cells) && mode != "pixel") throw new ArgumentException("Probe lookup controls require pixel mode.");
            if (fullScan && cells) throw new ArgumentException("Choose one forced probe lookup.");
            if (intensityOptions.Length > 1 || probeOptions.Length > 1 ||
                shelfOptions.Length != intensityOptions.Length + probeOptions.Length + (serial ? 1 : 0) +
                (fullScan ? 1 : 0) + (cells ? 1 : 0) + (spread ? 1 : 0))
                throw new ArgumentException("Supply an optional lamp intensity and each comparison flag at most once.");
            int? probeCount = null;
            if (probeOptions.Length == 1)
            {
                if (!measureGpu || mode != "pixel") throw new ArgumentException("The probe count override requires the pixel GPU profile.");
                if (!int.TryParse(probeOptions[0].AsSpan(probesPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var count) ||
                    count is < 25 or > VulkanDdaProbes.MaximumProbes)
                    throw new ArgumentOutOfRangeException(nameof(args), $"Probe count must be between 25 and {VulkanDdaProbes.MaximumProbes}.");
                probeCount = count;
            }
            if (spread && !probeCount.HasValue) throw new ArgumentException("The spread profile requires an explicit probe count.");
            var intensity = 24f;
            if (intensityOptions.Length == 1 &&
                (!float.TryParse(intensityOptions[0], NumberStyles.Float, CultureInfo.InvariantCulture, out intensity) || !(intensity is > 0 and <= 65536)))
                throw new ArgumentOutOfRangeException(nameof(args), "Lamp intensity must be in (0, 65536].");
            return await GiRouteProof.RunAsync(shelfScenario, shelfArtifact, shelfScene, shelfReport, mode != "baseline",
                shelf: true, perPixel: mode == "pixel", lampIntensity: intensity, measureGpu: measureGpu,
                probeKernel: serial ? DdaProbeKernel.Serial : DdaProbeKernel.Workgroup,
                pixelProbeLookup: fullScan ? DdaPixelProbeLookup.FullScan : cells ? DdaPixelProbeLookup.Cells : DdaPixelProbeLookup.Auto,
                profileProbeCount: probeCount, spreadProbes: spread);
        }
        if (args is ["--outpost-hud", var outpostArtifact, var outpostScene, var outpostReport])
            return await OutpostHudProof.RunAsync(outpostArtifact, outpostScene, outpostReport);
        if (args.Length is <2 or >4 || args.Length>=3 && args[2] is not ("microsoft" or "cobalt")) throw new ArgumentException("PlayerProbe <compiled-game-directory> <report-directory> [cobalt|microsoft] [selected-snapshot], or PlayerProbe --scenario <scenario.json> <build> <scene> <output> [--legacy-scene] [--headless]");
        var microsoft=args.Length>=3 && args[2]=="microsoft";
        var report = Path.GetFullPath(args[1]); Directory.CreateDirectory(report);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90)); var token = timeout.Token;
        var build = GameBuildArtifact.Open(Path.GetFullPath(args[0]), BuildIdentity.HostId);
        var scenePath = args.Length == 4 ? Path.GetFullPath(args[3]) : Path.Combine(report, "scene.json");
        if (args.Length != 4) await File.WriteAllTextAsync(scenePath, "{\"formatVersion\":1,\"id\":\"player\",\"revision\":41,\"entities\":[]}", token);
        var start = await PlayerStart.CaptureAsync(build.DirectoryPath, BuildIdentity.HostId, scenePath, true, token);
        // The file is no longer a live input after bootstrap capture.
        await File.WriteAllTextAsync(scenePath, "changed after capture", token);
        var fonts = SkiaFontCatalog.Load("Noto Sans", new Dictionary<string,string>
        { ["Noto Sans"] = Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", "NotoSans-Regular.ttf") });
        await using var app = App.Builder(configuration=>{if(microsoft)configuration.UseDI();}).Setup(context => context.UseAetherPlayer(start, fonts,
            options => { options.Width = 640; options.Height = 360; options.Validation = true; })).Build();
        var session = app.Services.Resolve<PlayerSession>()!;
        var player = app.Services.Resolve<PlayerWindow>()!; var window = app.Services.Resolve<HostedUiWindow>()!;
        var input = app.Services.Resolve<PlayerInput>()!;
        Exception? failure = null; var captures = new List<object>(); var gameSeen = false;
        try
        {
            Check(!Loaded("RenderSurface.Game"), "Selected game loaded before App start.");
            await app.StartAsync(token); await player.Ready.WaitAsync(token);
            Check(session.Status.State == PlayerState.Playing && session.Status.RenderViewReady, "No actual presentation/Playing fence.");
            gameSeen = Loaded("RenderSurface.Game");
            Check(gameSeen && !EditorLoaded() && !Loaded("TrueMoon.Aether.Tooling") && !Loaded("TrueMoon.Aether"), "Wrong role assembly graph.");
            Check(!app.Services.ResolveAll<RuntimeEngine>().Any() && !app.Services.ResolveAll<AetherRuntimeHost>().Any(), "Player created a process host.");
            await Capture("white");
            input.Capture(100, 100); input.Key(UiKey.W, true);
            await Wait(() => session.Status.Tick > 5 && player.CopiedFrames > 8); input.Key(UiKey.W, false);
            await Capture("red");
            input.Key(UiKey.E, true); input.Key(UiKey.E, true);
            var before = player.CopiedFrames; await Wait(() => player.CopiedFrames >= before + 5); input.Key(UiKey.E, false);
            await Capture("small");
            var generation = session.Surface!.Generation; window.Resize(800, 450);
            await Wait(() => session.Surface.Generation > generation && session.Status.State == PlayerState.Playing && session.Status.RenderViewReady);
            await Capture("resized");
            window.Minimize(); await Wait(() => session.Presentation?.Surface.Width == 0);
            var tick = session.Status.Tick; await Task.Delay(100, token); Check(session.Status.Tick == tick, "Suspended Player continued ticking.");
            window.Restore(); await Wait(() => session.Presentation?.Surface.Width > 0 && session.Status.State == PlayerState.Playing);
            await Capture("restored");
            window.Close(); await window.Completion.WaitAsync(token); await app.StopAsync(token);
            Check(session.Status.State == PlayerState.Stopped && session.Surface.IsReleased, "Local owners survived window close.");
            var d = session.Surface.Diagnostics;
            Check(d.Errors == 0 && d.Warnings == 0, "Native validation failure.");
            Check(d.SurfacesCreated == d.SurfacesReleased && d.SlotsCreated == d.SlotsReleased && d.OpenHandles == 0, "Native ownership imbalance.");
        }
        catch (Exception error) { failure = error; }
        finally
        {
            try { await player.StopAsync(); window.Close(); await window.Completion.WaitAsync(TimeSpan.FromSeconds(20)); await app.StopAsync(); }
            catch (Exception error) { failure = failure == null ? error : new AggregateException(failure, error); }
            await File.WriteAllTextAsync(Path.Combine(report, "player.json"), JsonSerializer.Serialize(new
            { Pid = Environment.ProcessId, Provider=microsoft?"Microsoft":"Cobalt", HostId = BuildIdentity.HostId, BuildId = build.BuildId, start.SceneHash,
              SceneId = start.Snapshot?.Id, SceneRevision = start.Snapshot?.Revision,
              GameLoaded = gameSeen, GameStillLoadedAfterStop = Loaded("RenderSurface.Game"),
              EditorLoaded = EditorLoaded(), WorkflowLoaded = Loaded("TrueMoon.Aether") || Loaded("TrueMoon.Aether.Tooling"),
              player.CopiedFrames, player.PresentedFrames, State = session.Status, Captures = captures,
              Validation = session.Surface?.Diagnostics, Error = failure?.ToString() }, new JsonSerializerOptions { WriteIndented = true }));
        }
        if (failure != null) { Console.Error.WriteLine(failure); return 1; }
        Console.WriteLine($"Player passed: {captures.Count} captures; {player.CopiedFrames} GPU copies; released."); return 0;

        async Task Wait(Func<bool> condition)
        { while (!condition()) { if (player.Completion.IsFaulted) await player.Completion; token.ThrowIfCancellationRequested(); await Task.Delay(20, token); } }
        async Task Capture(string name)
        {
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void Presented(TrueMoon.Alloy.Runtime.IUiSession ui)
            {
                if (((IPlayerView)ui.Root).Canvas.Drawn is not {} drawn ||
                    !ReferenceEquals(drawn.Presentation, session.Presentation) ||
                    drawn.Presentation.Surface.Generation != session.Surface!.Generation) return;
                try
                {
                    using var image = ((SkiaOpenGLSurface)ui.Rendering).ReadbackImage();
                    using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                    using var file = File.Create(Path.Combine(report, name + ".png")); data.SaveTo(file);
                    using var pixels = SKBitmap.FromImage(image);
                    var foreground = 0; var red = 0; var white = 0;
                    for (var y = 0; y < pixels.Height; y++) for (var x = 0; x < pixels.Width; x++)
                    { var c = pixels.GetPixel(x, y); if (c.Red > 100) foreground++; if (c.Red > 150 && c.Green < 10 && c.Blue < 10) red++; if (c.Red > 245 && c.Green > 245 && c.Blue > 245) white++; }
                    Check(foreground > 500, "No rendered geometry.");
                    if (name == "white") Check(white > 1000 && red == 0, "Initial white geometry mismatch.");
                    if (name == "red") Check(red > 500 && white > 500, "Independent entity tint/input failed.");
                    captures.Add(new { Name = name, pixels.Width, pixels.Height, Foreground = foreground, Red = red, White = white }); done.TrySetResult();
                }
                catch (Exception error) { done.TrySetException(error); }
                finally { window.FramePresented -= Presented; }
            }
            window.FramePresented += Presented; window.RequestFrame(); await done.Task.WaitAsync(token);
        }
    }
    private static bool Loaded(string name) => AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == name);
    private static bool EditorLoaded() => AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name?.StartsWith("TrueMoon.Aether.Editor", StringComparison.Ordinal) == true);
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}
