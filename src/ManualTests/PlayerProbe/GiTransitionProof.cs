using System.Collections.Immutable;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using TrueMoon.Aether.Player;
using TrueMoon.Aether.Player.Scenarios;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Alloy.Rendering.Skia;

namespace TrueMoon.ManualTests.PlayerProbe;

internal static class GiTransitionProof
{
    private static readonly (string Name, DdaProbeReceiver Receiver)[] Points =
    [
        ("source-floor", new(new(13.45f, 3f, 21.35f), Vector3.UnitY)),
        ("source-wall", new(new(14.92f, 4.2f, 21.4f), -Vector3.UnitX)),
        ("hall-threshold", new(new(13.5f, 3f, 19.35f), Vector3.UnitY)),
        ("hall-floor", new(new(13.5f, 3f, 18.75f), Vector3.UnitY)),
        ("hall-offset", new(new(12.7f, 3f, 18.9f), Vector3.UnitY))
    ];

    private static readonly (string Name, DdaProbeReceiver Receiver)[] MotionPoints =
    [
        .. Points,
        ("block-side-floor", new(new(13.45f, 3f, 22.88f), Vector3.UnitY)),
        ("block-side-wall", new(new(14.92f, 3.95f, 22.12f), -Vector3.UnitX))
    ];

    internal static async Task<int> RunAsync(string scenario, string artifact, string scene, string output, string mode)
    {
        var ageLimit = mode switch
        {
            "motion-age-limit" => DdaSnapshotLightingOptions.PlayerDefaults.ProbeAgeLimitFrames,
            "motion-age-64" => 64,
            "motion-age-80" => 80,
            "motion-age-96" => 96,
            _ => 0
        };
        var motion = ageLimit > 0 || mode is "motion-cyclic" or "motion-priority" or "motion-reference";
        var points = motion ? MotionPoints : Points;
        var directions = mode is "reference" or "stock-reference" ? 512 : VulkanDdaSnapshotLighting.Directions;
        var limitedBudget = ageLimit > 0 || mode is "budget" or "stock" or "stock-priority" or "motion-cyclic" or "motion-priority";
        var budget = limitedBudget ? VulkanDdaSnapshotLighting.RayBudget : VulkanDdaProbes.MaximumProbes * directions * 9;
        RenderBounds? region = motion || mode is "stock" or "stock-reference" or "stock-priority"
            ? null : new(new(10.75f, 3.05f, 16.25f), new(15.75f, 5.35f, 23.1f));
        var inspection = new DdaLightingInspection(
            Enumerable.Range(540, motion ? 501 : 261).Select(tick => (ulong)tick).ToImmutableArray(),
            points.Select(point => point.Receiver).ToImmutableArray());
        var timings = new List<PlayerScenarioFrameTiming>();
        var lighting = new List<DdaSnapshotLightingFrame>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(8));
        var exitCode = await PlayerScenarioRunner.RunFrameProfileAsync(scenario, artifact, scene, output,
            () => SkiaFontCatalog.Load("Noto Sans", new Dictionary<string, string>
            {
                ["Noto Sans"] = Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", "NotoSans-Regular.ttf")
            }),
            player =>
            {
                player.ExperimentalGlobalIllumination = true;
                player.ProfileFrames = timings.Add;
                player.ProfileFrameStride = 1;
                player.ProbeLighting = DdaSnapshotLightingOptions.PlayerDefaults with
                {
                    Observe = lighting.Add,
                    View = motion ? DdaLightingView.Combined : DdaLightingView.Indirect,
                    MeasureGpu = motion,
                    ObserveProbeUpdates = motion,
                    ProbePlacementRegion = region,
                    ProbeDirections = directions,
                    ProbeRayBudget = budget,
                    PrioritizeProbeChanges = ageLimit > 0 || mode is "stock-priority" or "motion-priority",
                    ProbeAgeLimitFrames = ageLimit,
                    Inspection = inspection
                };
            }, timeout.Token);
        if (exitCode != 0) return exitCode;
        if (lighting.Count(frame => frame.Observations != null) != inspection.Ticks.Length ||
            lighting.Any(frame => frame.ReservedRays > budget ||
                frame.Probes == 0 || (!limitedBudget && frame.UpdatedProbes != frame.Probes)))
            throw new InvalidDataException("Player did not produce the requested GI budget and inspection samples.");
        if (motion && lighting.Any(frame => frame.Observations != null &&
                (frame.UpdatedProbeIndices?.Length != frame.UpdatedProbes ||
                 !(frame.ProbeUpdateGpuMilliseconds > 0) || !(frame.DrawGpuMilliseconds > 0))))
            throw new InvalidDataException("A motion sample is missing probe indices or Vulkan timestamps.");

        await File.WriteAllTextAsync(Path.Combine(output, "gi-transition.json"), JsonSerializer.Serialize(new
        {
            Mode = mode,
            Directions = directions,
            RayBudget = budget,
            RequestedProbeAgeLimitFrames = ageLimit,
            Receivers = points.Select(point => new
            {
                point.Name,
                Position = Values(point.Receiver.Position),
                Normal = Values(point.Receiver.Normal)
            }),
            Timings = timings,
            Lighting = lighting
        }, new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } }), timeout.Token);
        return 0;
    }

    private static float[] Values(Vector3 vector) => [vector.X, vector.Y, vector.Z];
}
