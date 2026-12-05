using System.Text.Json;
using TrueMoon.Aether.Player;
using TrueMoon.Aether.Player.Scenarios;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Alloy.Rendering.Skia;

namespace TrueMoon.ManualTests.PlayerProbe;

internal static class ForwardLightProof
{
    internal static async Task<int> RunAsync(string scenario, string artifact, string scene, string output,
        DdaDirectLightBenchmark mode, int expectedLights)
    {
        var frames = new List<PlayerScenarioFrameTiming>();
        var lighting = new List<DdaSnapshotLightingFrame>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var result = await PlayerScenarioRunner.RunFrameProfileAsync(scenario, artifact, scene, output,
            () => SkiaFontCatalog.Load("Noto Sans", new Dictionary<string, string>
            {
                ["Noto Sans"] = Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", "NotoSans-Regular.ttf")
            }),
            player =>
            {
                player.ProfileFrames = frames.Add;
                player.ProfileFrameStride = 1;
                player.ProbeLighting = new(Observe: lighting.Add, MeasureGpu: true, DirectLightBenchmark: mode);
            }, timeout.Token);
        if (result != 0) return result;

        var presented = frames.Select(frame => (frame.FrameId, frame.Tick)).ToHashSet();
        var measured = lighting.Where(frame => presented.Contains((frame.FrameId, frame.Tick))).ToArray();
        var usesLightLists = mode != DdaDirectLightBenchmark.Forward;
        if (frames.Count == 0 || !frames.Select(frame => (frame.FrameId, frame.Tick))
                .SequenceEqual(measured.Select(frame => (frame.FrameId, frame.Tick))) ||
            measured.Any(frame => frame.ActiveDirectLights != expectedLights || frame.PixelDraws == 0 ||
                frame.Probes != 0 || !HasOrderedGpuTiming(frame, usesLightLists)))
            throw new InvalidDataException(
                $"Forward profile requires the same rendered frames, {expectedLights} direct lights and GPU timestamps. " +
                $"Presented {frames.Count}, lighting callbacks {lighting.Count}, matched {measured.Length}.");

        await File.WriteAllTextAsync(Path.Combine(output, "forward-profile.json"), JsonSerializer.Serialize(new
        {
            Mode = mode.ToString(),
            ActiveLights = expectedLights,
            Frames = frames,
            Lighting = measured
        }), timeout.Token);
        return 0;
    }

    private static bool HasOrderedGpuTiming(DdaSnapshotLightingFrame frame, bool usesLightLists)
    {
        if (frame.DrawGpuMilliseconds is not (> 0 and < double.PositiveInfinity) ||
            frame.RenderPassGpuMilliseconds is not (> 0 and < double.PositiveInfinity) ||
            frame.RenderPassGpuMilliseconds > frame.DrawGpuMilliseconds)
            return false;
        if (!usesLightLists)
            return frame.LightListBuildGpuMilliseconds == null && frame.LightListTransitionGpuMilliseconds == null;
        return frame.LightListBuildGpuMilliseconds is > 0 and < double.PositiveInfinity &&
            frame.LightListTransitionGpuMilliseconds is >= 0 and < double.PositiveInfinity &&
            Math.Abs(frame.DrawGpuMilliseconds.Value - frame.RenderPassGpuMilliseconds.Value -
                frame.LightListBuildGpuMilliseconds.Value - frame.LightListTransitionGpuMilliseconds.Value) < 1e-8;
    }
}
