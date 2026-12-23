using TrueMoon.Argentis.Input;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using SkiaSharp;
using TrueMoon.Aether.Player;
using TrueMoon.Aether.Player.Scenarios;
using TrueMoon.Aether.Runtime;
using TrueMoon.Aether.Runtime.Execution;
using TrueMoon.Aether.Runtime.Builds;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Aether.Runtime.Hosting;
using TrueMoon.Aether.Runtime.Rendering;
using TrueMoon.Configuration;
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
        if (args is ["--live-profile", var liveArtifact, var liveScene, var liveOutput, var liveProfile, .. var liveFlags])
            return await LiveFrameProof.RunAsync(liveArtifact, liveScene, liveOutput, liveProfile, liveFlags);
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
                || flag.StartsWith("--direct-light-range=", StringComparison.Ordinal)
                || flag.StartsWith("--render-profile=", StringComparison.Ordinal)
                || ((flag.StartsWith("--profile-from=", StringComparison.Ordinal) ||
                     flag.StartsWith("--profile-stride=", StringComparison.Ordinal) ||
                     flag.StartsWith("--profile-light=", StringComparison.Ordinal)) &&
                    args.Any(a => a.StartsWith("--render-profile=", StringComparison.Ordinal)))
                || (flag is "--target-fps=120" or "--task-trace" or "--frame-path" or "--frame-bindings" or "--dda-retain-domain" or "--dda-full-rebuild" or "--dda-split" or "--dda-stages" or "--dda-skyline-reproject" or "--dda-box-cache" or "--dda-skip-short" or "--dda-incremental-cells" && args.Any(a => a.StartsWith("--render-profile=", StringComparison.Ordinal)))) &&
            flags.Distinct(StringComparer.Ordinal).Count() == flags.Length)
        {
            using var cancellation = new CancellationTokenSource();
            ConsoleCancelEventHandler cancel = (_, e) => { e.Cancel = true; cancellation.Cancel(); };
            Console.CancelKeyPress += cancel;
            try
            {
                const string profilePrefix = "--render-profile=";
                var renderProfile = flags.FirstOrDefault(flag => flag.StartsWith(profilePrefix, StringComparison.Ordinal));
                if (renderProfile != null)
                {
                    bool measure = flags.Contains("--gpu-timestamps", StringComparer.Ordinal);
                    bool trace = flags.Contains("--profile-frames", StringComparer.Ordinal);
                    bool fast = flags.Contains("--target-fps=120", StringComparer.Ordinal);
                    bool tasks = flags.Contains("--task-trace", StringComparer.Ordinal);
                    string? Value(string prefix) => flags.SingleOrDefault(f => f.StartsWith(prefix, StringComparison.Ordinal))?[prefix.Length..];
                    var from = Value("--profile-from=");
                    var stride = Value("--profile-stride=");
                    bool splitGrid = flags.Contains("--dda-split", StringComparer.Ordinal);
                    bool retainDomain = flags.Contains("--dda-retain-domain", StringComparer.Ordinal);
                    bool adaptiveDomain = false;
                    if (retainDomain && (!trace || !measure))
                        throw new ArgumentException("--dda-retain-domain requires --profile-frames and --gpu-timestamps.");
                    bool fullRebuild = flags.Contains("--dda-full-rebuild", StringComparer.Ordinal);
                    if (fullRebuild && (splitGrid || !trace || !measure))
                        throw new ArgumentException("--dda-full-rebuild requires --profile-frames and --gpu-timestamps without --dda-split.");
                    bool ddaStages = flags.Contains("--dda-stages", StringComparer.Ordinal);
                    bool reprojectSkyline = flags.Contains("--dda-skyline-reproject", StringComparer.Ordinal);
                    bool boxCache = flags.Contains("--dda-box-cache", StringComparer.Ordinal);
                    bool skipShort = flags.Contains("--dda-skip-short", StringComparer.Ordinal);
                    bool incremental = flags.Contains("--dda-incremental-cells", StringComparer.Ordinal);
                    if ((skipShort || incremental) && (!ddaStages || boxCache))
                        throw new ArgumentException("Cell list profiles require --dda-stages without --dda-box-cache.");
                    if (boxCache && !ddaStages)
                        throw new ArgumentException("--dda-box-cache requires --dda-stages.");
                    if (reprojectSkyline && !ddaStages)
                        throw new ArgumentException("--dda-skyline-reproject requires --dda-stages.");
                    if (ddaStages && !splitGrid)
                        throw new ArgumentException("--dda-stages requires --dda-split.");
                    if (splitGrid && (!trace || !measure))
                        throw new ArgumentException("--dda-split requires --profile-frames and --gpu-timestamps.");
                    bool framePath = flags.Contains("--frame-path", StringComparer.Ordinal);
                    bool bindings = flags.Contains("--frame-bindings", StringComparer.Ordinal);
                    if (bindings && !framePath) throw new ArgumentException("--frame-bindings requires --frame-path.");
                    if (framePath && (!trace || !measure))
                        throw new ArgumentException("--frame-path requires --profile-frames and --gpu-timestamps.");
                    var light = Value("--profile-light=");
                    var firstTick = ulong.Parse(from ?? "0", NumberStyles.None, CultureInfo.InvariantCulture);
                    var interval = int.Parse(stride ?? "1", NumberStyles.None, CultureInfo.InvariantCulture);
                    var environment = light switch
                    {
                        null => EnvironmentProfile.Full,
                        "no-sky" => EnvironmentProfile.NoSky,
                        "no-sun" => EnvironmentProfile.NoSun,
                        "off" => EnvironmentProfile.NoEnvironment,
                        "open-sky" => EnvironmentProfile.OpenSky,
                        "sky-dda" => EnvironmentProfile.SkyDda,
                        "sun-dda" => EnvironmentProfile.SunDda,
                        "sun-skip" => EnvironmentProfile.SunSkip,
                        "sun-lit" => EnvironmentProfile.SunLit,
                        "sun-hard" => EnvironmentProfile.SunHard,
                        "sun-filter" => EnvironmentProfile.SunFilter,
                        "sky-grid" => EnvironmentProfile.SkyGrid,
                        "sky-counters" => EnvironmentProfile.SkyCounters,
                        "sky-fixed" => EnvironmentProfile.SkyFixed,
                        "sky-pool-stress" => EnvironmentProfile.SkyPoolStress,
                        "sky-sparse" => EnvironmentProfile.SkySparse,
                        "sky-unsplit-counters" => EnvironmentProfile.SkyUnsplitCounters,
                        "sky-headers" => EnvironmentProfile.SkyHeaders,
                        "sky-entries" => EnvironmentProfile.SkyEntries,
                        "sky-vertices" => EnvironmentProfile.SkyVertices,
                        "sky-scan" => EnvironmentProfile.SkyScan,
                        "mask-front" => EnvironmentProfile.MaskFront,
                        "mask-depth" => EnvironmentProfile.MaskDepth,
                        "mask-both" => EnvironmentProfile.MaskBoth,
                        "mask-visibility" => EnvironmentProfile.MaskVisibility,
                        "mask-depth-front" => EnvironmentProfile.MaskDepthFront,
                        "mask-depth-fast" => EnvironmentProfile.MaskDepthFast,
                        "mask-depth-fast-count" => EnvironmentProfile.MaskDepthFastCount,
                        "mask-depth-front-count" => EnvironmentProfile.MaskDepthFrontCount,
                        "mask-depth-dark" => EnvironmentProfile.MaskDepthDark,
                        "mask-id-off" => EnvironmentProfile.MaskIdOff,
                        "mask-id-on" => EnvironmentProfile.MaskIdOn,
                        "mask-sun-count" => EnvironmentProfile.MaskSunCount,
                        "mask-sun-focus" => EnvironmentProfile.MaskSunFocus,
                        "mask-sun-focus-count" => EnvironmentProfile.MaskSunFocusCount,
                        "mask-sun-adaptive" => EnvironmentProfile.MaskSunAdaptive,
                        "mask-sun-four" => EnvironmentProfile.MaskSunFour,
                        "mask-sun-smooth" => EnvironmentProfile.MaskSunSmooth,
                        "mask-sun-blend" => EnvironmentProfile.MaskSunBlend,
                        "mask-sun-thin" => EnvironmentProfile.MaskSunThin,
                        "mask-sun-cull" => EnvironmentProfile.MaskSunCull,
                        "mask-sun-unified" => EnvironmentProfile.MaskSunUnified,
                        "mask-sun-packed" => EnvironmentProfile.MaskSunPacked,
                        "mask-sun-address" => EnvironmentProfile.MaskSunAddress,
                        "mask-sun-resident" => EnvironmentProfile.MaskSunResident,
                        "mask-sun-stream" => EnvironmentProfile.MaskSunStream,
                        "mask-sun-cull-count" => EnvironmentProfile.MaskSunCullCount,
                        "mask-packet-headers" => EnvironmentProfile.MaskPacketHeaders,
                        "mask-packet-boxes" => EnvironmentProfile.MaskPacketBoxes,
                        "mask-packet-indices" => EnvironmentProfile.MaskPacketIndices,
                        "mask-packet-vertices" => EnvironmentProfile.MaskPacketVertices,
                        "mask-packet-bounds" => EnvironmentProfile.MaskPacketBounds,
                        "mask-packet-scan" => EnvironmentProfile.MaskPacketScan,
                        "mask-packet-legacy" => EnvironmentProfile.MaskPacketLegacy,
                        "mask-sun-direct" => EnvironmentProfile.MaskSunDirect,
                        "mask-sun-adaptive-count" => EnvironmentProfile.MaskSunAdaptiveCount,
                        "mask-sun-rays" => EnvironmentProfile.MaskSunRays,
                        "mask-fast-reference" => EnvironmentProfile.MaskFastReference,
                        "mask-fast-open" => EnvironmentProfile.MaskFastOpen,
                        "mask-fast-sky-map" => EnvironmentProfile.MaskFastSkyMap,
                        "mask-fast-no-dda" => EnvironmentProfile.MaskFastNoDda,
                        "mask-fast-hard" => EnvironmentProfile.MaskFastHard,
                        "mask-fast-filter" => EnvironmentProfile.MaskFastFilter,
                        "mask-fast-no-gtao" => EnvironmentProfile.MaskFastNoGtao,
                        "mask-fast-no-air" => EnvironmentProfile.MaskFastNoAir,
                        "mask-fast-flat-upper" => EnvironmentProfile.MaskFastFlatUpper,
                        "mask-fast-no-transmission" => EnvironmentProfile.MaskFastNoTransmission,
                        "mask-count" => EnvironmentProfile.MaskCount,
                        "mask-depth-count" => EnvironmentProfile.MaskDepthCount,
                        "mask-visibility-count" => EnvironmentProfile.MaskVisibilityCount,
                        "sky-unsplit" => EnvironmentProfile.SkyUnsplit,
                        "sky-split-stress" => EnvironmentProfile.SkySplitStress,
                        _ => throw new ArgumentException("Expected no-sky, no-sun, off, open-sky, sky-dda, sun-dda, sun-skip, sun-lit, sun-hard, sun-filter, sky-grid, sky-counters, sky-fixed, sky-pool-stress, sky-unsplit, sky-split-stress, sky-unsplit-counters, sky-sparse, sky-headers, sky-entries, sky-vertices, sky-scan, mask-front, mask-depth, mask-both, mask-visibility, mask-count, mask-depth-count, mask-depth-front, mask-depth-fast, mask-depth-fast-count, mask-depth-front-count, mask-depth-dark, mask-id-off, mask-id-on, mask-sun-count, mask-sun-focus, mask-sun-focus-count, mask-sun-adaptive, mask-sun-adaptive-count, mask-sun-four, mask-sun-smooth, mask-sun-blend, mask-sun-thin, mask-sun-cull, mask-sun-stream, mask-sun-resident, mask-sun-unified, mask-sun-address, mask-sun-packed, mask-sun-cull-count, mask-packet-headers, mask-packet-boxes, mask-packet-indices, mask-packet-vertices, mask-packet-bounds, mask-packet-scan, mask-packet-legacy, mask-sun-direct, mask-sun-rays, mask-fast-reference, mask-fast-open, mask-fast-sky-map, mask-fast-no-dda, mask-fast-hard, mask-fast-filter, mask-fast-no-gtao, mask-fast-no-air, mask-fast-flat-upper, mask-fast-no-transmission or mask-visibility-count.")
                    };
                    if (interval < 1 || ((stride != null || from != null) && !trace) || (light != null && !measure))
                        throw new ArgumentException("Sampling requires --profile-frames and positive stride. Light controls also require --gpu-timestamps.");
                    int controls = (retainDomain ? 1 : 0) + (fullRebuild ? 1 : 0) + (incremental ? 1 : 0) + (skipShort ? 1 : 0) + (boxCache ? 1 : 0) + (reprojectSkyline ? 1 : 0) + (ddaStages ? 1 : 0) + (splitGrid ? 1 : 0) + (bindings ? 1 : 0) + (framePath ? 1 : 0) + (from != null ? 1 : 0) + (stride != null ? 1 : 0) + (light != null ? 1 : 0);
                    if (flags.Length != 1 + controls + (measure ? 1 : 0) + (trace ? 1 : 0) + (fast ? 1 : 0) + (tasks ? 1 : 0) || measure && !trace || renderProfile.Length == profilePrefix.Length)
                        throw new ArgumentException("Supply one rendering JSON file and optionally --task-trace or --profile-frames [--gpu-timestamps].");
                    var path = Path.GetFullPath(renderProfile[profilePrefix.Length..]);
                    var profile = ConfigurationProfiles.Create(builder =>
                    {
                        builder.AddSchema(AetherRenderPipelineOptions.Schema);
                        builder.AddSchema(AetherWorkerOptions.Schema);
                        builder.AddJsonFile("render-profile", path);
                    });
                    var times = new List<PlayerScenarioFrameTiming>();
                    var frames = new List<DdaSnapshotLightingFrame>();
                    int exit = await PlayerScenarioRunner.RunFrameProfileAsync(scenarioFile, scenarioBuild, scenarioScene,
                        scenarioOutput, ScenarioFonts, player =>
                        {
                            if (fast) player.TargetFramesPerSecond = 120;
                            if (!trace) return;
                            player.FullRebuild = fullRebuild;
                            player.RetainDomain = retainDomain;
                            player.SplitGrid = splitGrid;
                            player.ObserveLightingOptions = applied =>
                            {
                                adaptiveDomain = applied.AdaptiveDomain;
                                splitGrid = applied.SplitGrid;
                                skipShort = applied.SkipShortGroups;
                                incremental = applied.IncrementalCells;
                            };
                            player.ProfileDdaStages = ddaStages;
                            player.ReprojectSkyline = reprojectSkyline;
                            player.CacheRayBoxes = boxCache;
                            player.SkipShortGroups = skipShort;
                            player.IncrementalCells = incremental;
                            player.ProfileFramePath = framePath;
                            player.ProfileBindings = bindings;
                            player.ProfileFrameStride = interval;
                            player.ProfileFromTick = firstTick;
                            player.ProfileEnvironment = environment;
                            player.ProfileFrames = times.Add;
                            if (measure) player.ProfilePipeline = frames.Add;
                        }, cancellation.Token,
                        configureRendering: context => context.UseLayeredConfiguration(profile).UseConfiguredAetherWorkers()
                            .UseConfiguredAetherRenderPipeline(), traceTasks: tasks);
                    if (exit == 0 && trace)
                        await File.WriteAllTextAsync(Path.Combine(scenarioOutput, "frame-profile.json"),
                            JsonSerializer.Serialize(new { MeasureGpu = measure, AdaptiveDomain = adaptiveDomain, FullRebuild = fullRebuild, SplitGrid = splitGrid, DdaStages = ddaStages, ReprojectSkyline = reprojectSkyline, CacheRayBoxes = boxCache, SkipShortGroups = skipShort, IncrementalCells = incremental, StopwatchFrequency = System.Diagnostics.Stopwatch.Frequency, FirstTick = firstTick, Stride = interval, Light = environment.ToString(), Timings = times, Lighting = frames }), cancellation.Token);
                    return exit;
                }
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
