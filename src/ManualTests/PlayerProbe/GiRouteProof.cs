using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using TrueMoon.Aether.Player;
using TrueMoon.Aether.Player.Scenarios;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Alloy.Rendering.Skia;

namespace TrueMoon.ManualTests.PlayerProbe;

internal static class GiRouteProof
{
    internal static async Task<int> RunAsync(string scenario, string artifact, string scene, string output, bool budgeted, bool shelf = false,
        bool perPixel = false, float lampIntensity = 24, bool measureGpu = false, DdaProbeKernel probeKernel = DdaProbeKernel.Workgroup,
        DdaPixelProbeLookup pixelProbeLookup = DdaPixelProbeLookup.Auto, int? profileProbeCount = null, bool spreadProbes = false)
    {
        var frames = new List<PlayerScenarioFrameTiming>();
        var lighting = new List<DdaSnapshotLightingFrame>();
        var lamp = shelf ? new Vector3(8.15f, 3.65f, 15.2f) : new Vector3(0, .85f, 2.75f);
        RenderBounds? region = shelf ? new(new(7, 0, 13.7f), new(19, 6, 16.3f)) : null;
        RenderBounds? spreadRegion = spreadProbes ? new(new(2, 0, 7), new(28, 6, 24)) : null;
        DdaLightingInspection? inspection = shelf ? new([375, 525, 1125, 1725],
            [new(new(8, 2.02f, 15), Vector3.UnitY), new(new(14.5f, 2.02f, 15), Vector3.UnitY),
                new(new(17.8f, 2.02f, 15), Vector3.UnitY)]) : null;
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var result = await PlayerScenarioRunner.RunFrameProfileAsync(scenario, artifact, scene, output,
            () => SkiaFontCatalog.Load("Noto Sans", new Dictionary<string, string>
            {
                ["Noto Sans"] = Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", "NotoSans-Regular.ttf")
            }),
            player =>
            {
                player.ProfileFrames = frames.Add;
                if (budgeted)
                    player.ProbeLighting = new(new(lamp, new Vector3(lampIntensity)), lighting.Add, region, inspection,
                        PerPixel: perPixel, MeasureGpu: measureGpu, ProbeKernel: probeKernel, PixelProbeLookup: pixelProbeLookup,
                        ProfileProbeCount: profileProbeCount, ProfileSpreadRegion: spreadRegion);
            }, timeout.Token);
        if (result != 0) return result;

        const uint warmupTick = 24;
        const int probesPerFrame = VulkanDdaSnapshotLighting.RayBudget / (2 * VulkanDdaSnapshotLighting.Directions);
        const int fullLayoutSweep = (VulkanDdaProbes.MaximumProbes + probesPerFrame - 1) / probesPerFrame;
        if (profileProbeCount != null && lighting.Any(frame => frame.Probes != profileProbeCount ||
            frame.UpdatedProbes != probesPerFrame || frame.ReservedRays != VulkanDdaSnapshotLighting.RayBudget))
            throw new InvalidDataException("Player did not use the requested active probes and fixed ray budget.");
        var warmedFrames = profileProbeCount == null ? null : lighting
            .Where(frame => frame.LayoutAgeFrames > fullLayoutSweep).Select(frame => frame.FrameId).ToHashSet();
        bool Warm(PlayerScenarioFrameTiming frame) => frame.Tick > warmupTick && (warmedFrames?.Contains(frame.FrameId) ?? true);
        var steady = frames.Where(frame => Warm(frame) && !frame.EncodedPng).ToArray();
        var intervals = frames.Zip(frames.Skip(1))
            .Where(pair => Warm(pair.First) && Warm(pair.Second) && !pair.First.EncodedPng && !pair.Second.EncodedPng)
            .Select(pair => Stopwatch.GetElapsedTime(pair.First.PresentedTimestamp, pair.Second.PresentedTimestamp).TotalMilliseconds)
            .ToArray();
        var steadyTicks = steady.Select(frame => frame.Tick).ToHashSet();
        var steadyLighting = lighting.Where(frame => steadyTicks.Contains(frame.Tick)).ToArray();
        if (steady.Length == 0 || intervals.Length == 0 ||
            (budgeted && (steadyLighting.Length != steady.Length ||
                steadyLighting.Any(frame => (!shelf && frame.UpdatedProbes == 0) || frame.ReservedRays > VulkanDdaSnapshotLighting.RayBudget) ||
                !steadyLighting.Any(frame => perPixel ? frame.PixelDraws > 0 : frame.LitDraws > 0))))
            throw new InvalidDataException("Player profile lacks presented frames or valid probe updates.");
        if (measureGpu)
        {
            var expectedFrames = steady.Select(frame => (frame.FrameId, frame.Tick));
            if (!expectedFrames.SequenceEqual(steadyLighting.Select(frame => (frame.FrameId, frame.Tick))) ||
                steadyLighting.Any(frame => !Positive(frame.DrawGpuMilliseconds) ||
                    (frame.UpdatedProbes > 0 && !Positive(frame.ProbeUpdateGpuMilliseconds))) ||
                !steadyLighting.Any(frame => Positive(frame.ProbeUpdateGpuMilliseconds)) ||
                (!perPixel && !steadyLighting.Any(frame => Positive(frame.MeshVisibilityGpuMilliseconds))))
                throw new InvalidDataException("Player GPU timestamps are absent, invalid or belong to another frame.");
        }
        if (perPixel && steadyLighting.Any(frame => pixelProbeLookup switch
            {
                DdaPixelProbeLookup.FullScan => frame.IndexedPixelDraws != 0,
                DdaPixelProbeLookup.Cells => frame.IndexedPixelDraws != frame.PixelDraws,
                _ => frame.IndexedPixelDraws < 0 || frame.IndexedPixelDraws > frame.PixelDraws
            }))
            throw new InvalidDataException("Player did not use the requested pixel probe lookup.");
        await File.WriteAllTextAsync(Path.Combine(output, "gi-profile.json"), JsonSerializer.Serialize(new
        {
            Mode = budgeted ? (perPixel ? "pixel" : "mesh") : "baseline",
            SceneProfile = shelf ? "seed-26-shelf" : "isometric-route",
            WarmupThroughTick = warmupTick,
            WarmupFramesPerLayout = profileProbeCount.HasValue ? fullLayoutSweep : (int?)null,
            RequestedProbeCount = profileProbeCount,
            SpreadRegion = spreadRegion is { } spread ? new
            {
                Minimum = new[] { spread.Minimum.X, spread.Minimum.Y, spread.Minimum.Z },
                Maximum = new[] { spread.Maximum.X, spread.Maximum.Y, spread.Maximum.Z },
            } : null,
            DirectionsPerProbe = budgeted ? VulkanDdaSnapshotLighting.Directions : 0,
            ProbeRayBudget = budgeted ? VulkanDdaSnapshotLighting.RayBudget : 0,
            Lamp = budgeted ? new[] { lamp.X, lamp.Y, lamp.Z } : null,
            LampIntensity = budgeted ? lampIntensity : 0,
            GpuTimestamps = measureGpu,
            ProbeKernel = budgeted ? probeKernel.ToString() : null,
            PixelProbeLookup = perPixel ? pixelProbeLookup switch
            {
                DdaPixelProbeLookup.FullScan => "full-scan",
                DdaPixelProbeLookup.Cells => "cells",
                _ => "auto"
            } : null,
            ObservationPoints = inspection?.Receivers.Select(point => new[] { point.Position.X, point.Position.Y, point.Position.Z }).ToArray(),
            ProduceMilliseconds = Percentiles(steady.Select(frame => frame.ProduceMilliseconds)),
            RequestToPresentMilliseconds = Percentiles(steady.Select(frame => frame.PresentMilliseconds)),
            PresentationIntervalMilliseconds = Percentiles(intervals),
            ProbeUpdateMilliseconds = Percentiles(steadyLighting.Select(frame => frame.UpdateMilliseconds)),
            CpuProbeSamplingMilliseconds = perPixel ? null : Percentiles(steadyLighting.Select(frame => frame.SamplingMilliseconds)),
            PixelPackingMilliseconds = perPixel ? Percentiles(steadyLighting.Select(frame => frame.PixelPackingMilliseconds)) : null,
            GeometryMilliseconds = Percentiles(steadyLighting.Select(frame => frame.GeometryMilliseconds)),
            GpuProbeUpdateMilliseconds = Percentiles(steadyLighting.Select(frame => frame.ProbeUpdateGpuMilliseconds).OfType<double>()),
            GpuMeshVisibilityMilliseconds = Percentiles(steadyLighting.Select(frame => frame.MeshVisibilityGpuMilliseconds).OfType<double>()),
            GpuDrawMilliseconds = Percentiles(steadyLighting.Select(frame => frame.DrawGpuMilliseconds).OfType<double>()),
            GpuMeasuredPassesMilliseconds = Percentiles(steadyLighting
                .Where(frame => frame.ProbeUpdateGpuMilliseconds.HasValue && frame.DrawGpuMilliseconds.HasValue)
                .Select(frame => frame.ProbeUpdateGpuMilliseconds!.Value + (frame.MeshVisibilityGpuMilliseconds ?? 0) + frame.DrawGpuMilliseconds!.Value)),
            Frames = frames,
            Lighting = lighting
        }, new JsonSerializerOptions { WriteIndented = true }), timeout.Token);
        if (shelf && budgeted)
        {
            var underShelfFrame = lighting.Single(frame => frame.Tick == 525);
            var underShelf = underShelfFrame.Observations;
            if (underShelf is not [var bank, var passage, var lintel] || bank.CeilingDistance != null ||
                passage.CeilingDistance is not (>= 1.9f and <= 2.1f) ||
                lintel.CeilingDistance is not (>= .9f and <= 1.1f) ||
                passage.VisibleProbes == 0 || (perPixel && underShelfFrame.PixelDraws == 0))
                throw new InvalidDataException("Player did not observe the open bank, covered passage and lower lintel in the GI geometry.");
        }
        return 0;
    }

    private static bool Positive(double? duration) => duration is > 0 and < double.PositiveInfinity;

    private static TimingSummary? Percentiles(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        return sorted.Length == 0 ? null : new(sorted.Length, At(.5), At(.95), At(.99));
        double At(double percentile) => sorted[(int)Math.Ceiling(sorted.Length * percentile) - 1];
    }

    private sealed record TimingSummary(int Count, double P50, double P95, double P99);
}
