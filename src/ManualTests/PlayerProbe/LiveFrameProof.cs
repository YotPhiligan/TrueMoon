using System.Diagnostics;
using System.Text.Json;
using SkiaSharp;
using TrueMoon.Aether.Runtime.Gpu.Surfaces;
using TrueMoon.Aether.Player;
using TrueMoon.Aether.Runtime;
using TrueMoon.Aether.Runtime.Execution;
using TrueMoon.Aether.Runtime.Hosting;
using TrueMoon.Aether.Runtime.Rendering;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Input;
using TrueMoon.Configuration;
using TrueMoon.Dependencies;

namespace TrueMoon.ManualTests.PlayerProbe;

internal static class LiveFrameProof
{
    private sealed record Sample(ulong FrameId, ulong Tick, long Timestamp, long SwapStart, long SwapEnd);

    internal static async Task<int> RunAsync(string artifact, string scene, string output, string profilePath, string[] flags)
    {
        if (flags.Any(f => f is not ("--monitor" or "--unlimited" or "--serial" or "--capture" or "--validation" or "--60" or "--motion" or "--smooth" or "--late" or "--task-trace" or "--resize-stop")) ||
            flags.Count(f => f is "--monitor" or "--unlimited" or "--60") > 1)
            throw new ArgumentException("Expected one rate, optional --serial, --capture and --validation.");
        var mode = flags.Contains("--monitor") ? PlayerFrameRateMode.Monitor :
            flags.Contains("--unlimited") ? PlayerFrameRateMode.Unlimited : PlayerFrameRateMode.Configured;
        var overlap = !flags.Contains("--serial");
        bool motion = flags.Contains("--motion"), smooth = flags.Contains("--smooth"), late = flags.Contains("--late");
        var presses = new List<(ulong Frame, long Time)>();
        bool pulse = false, walking = true;
        var work = new List<GpuFrameWork>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var token = timeout.Token;
        if (Directory.Exists(output)) throw new IOException("Use a fresh profile directory.");
        Directory.CreateDirectory(output);
        var start = await PlayerStart.CaptureAsync(artifact, BuildIdentity.HostId, scene, token: token);
        var fonts = SkiaFontCatalog.Load("Noto Sans", new Dictionary<string, string>
        {
            ["Noto Sans"] = Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", "NotoSans-Regular.ttf")
        });
        var profile = ConfigurationProfiles.Create(builder =>
        {
            builder.AddSchema(AetherRenderPipelineOptions.Schema);
            builder.AddSchema(AetherWorkerOptions.Schema);
            builder.AddJsonFile("render-profile", Path.GetFullPath(profilePath));
        });
        await using var app = App.Build(context =>
        {
            context.UseLayeredConfiguration(profile).UseConfiguredAetherWorkers().UseConfiguredAetherRenderPipeline();
            context.UseAetherPlayer(start, fonts, p =>
            {
                p.Width = 960;
                p.Height = 640;
                p.TargetFramesPerSecond = flags.Contains("--60") ? 60 : 120;
                p.FrameRateMode = mode;
                p.OverlapFrames = overlap;
                p.InterpolateMotion = smooth;
                p.LateInput = late;
                p.Validation = flags.Contains("--validation");
                p.ObserveWork = work.Add;
            });
        });
        var window = app.Services.Resolve<HostedUiWindow>()!;
        var player = app.Services.Resolve<PlayerWindow>()!;
        var viewport = app.Services.Resolve<PlayerViewport>()!;
        var session = app.Services.Resolve<PlayerSession>()!;
        var workers = app.Services.Resolve<AetherWorkers>()!;
        if (flags.Contains("--resize-stop"))
        {
            ulong resized = 0, restored = 0;
            long uploadsBefore = 0, uploadsAtStop = 0;
            try
            {
                await app.StartAsync(token);
                await player.Ready.WaitAsync(token);
                var surface = session.Surface!;
                var initial = surface.Generation;
                window.Resize(800, 450);
                await Until(() => surface.Generation > initial && session.Status.RenderViewReady &&
                    session.Status.State == PlayerState.Playing);
                resized = surface.Generation;
                window.Minimize();
                await Until(() => session.Presentation?.Surface.Width == 0);
                window.Restore();
                await Until(() => surface.Generation > resized && session.Presentation?.Surface.Width > 0 &&
                    session.Status.RenderViewReady && session.Status.State == PlayerState.Playing);
                restored = surface.Generation;
                uploadsBefore = workers.Vulkan.Report().Uploads;
                window.Resize(920, 600);
                await Until(() => surface.Generation > restored && workers.Vulkan.Report().Uploads > uploadsBefore);
                uploadsAtStop = workers.Vulkan.Report().Uploads;
            }
            finally
            {
                await player.StopAsync();
                window.Close();
                await window.Completion.WaitAsync(TimeSpan.FromSeconds(20));
                await app.StopAsync();
            }
            var diagnostics = session.Surface!.Diagnostics;
            var stats = workers.Report();
            await File.WriteAllTextAsync(Path.Combine(output, "resize.json"), JsonSerializer.Serialize(new
            {
                start.Artifact.BuildId, start.SceneHash, resized, restored, uploadsBefore, uploadsAtStop, stats, diagnostics
            }, JsonSerializerOptions.Web));
            if (!session.Surface.IsReleased || diagnostics.Errors != 0 || diagnostics.Warnings != 0 ||
                diagnostics.OpenHandles != 0 || diagnostics.LiveSlots != 0 || diagnostics.SurfacesCreated < 4 ||
                diagnostics.SurfacesCreated != diagnostics.SurfacesReleased || diagnostics.SlotsCreated != diagnostics.SlotsReleased ||
                diagnostics.DevicesCreated != diagnostics.DevicesReleased || stats.Vulkan!.RecordedPairs == 0 ||
                stats.Vulkan.DedicatedSubmits != stats.Vulkan.Submits || uploadsAtStop <= uploadsBefore ||
                stats.Vulkan.Uploads <= uploadsAtStop)
                throw new InvalidDataException("Expected a complete drain after stopping during re-upload.");
            return 0;

            async Task Until(Func<bool> condition)
            {
                while (!condition())
                {
                    if (player.Completion.IsCompleted) throw new InvalidOperationException("Player stopped during resize.", player.Completion.Exception);
                    await Task.Delay(1, token);
                }
            }
        }
        if (flags.Contains("--task-trace")) session.RequestTaskTrace(1024);
        var input = app.Services.Resolve<PlayerInput>()!;
        var frames = new List<Sample>();
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int width = 0, height = 0;
        int captures = 0;
        ulong firstInputTick = 0;
        var saved = new HashSet<ulong>();
        window.FramePresented += ui =>
        {
            if (viewport.Drawn is not { } frame || done.Task.IsCompleted) return;
            var m = frame.Metadata;
            if (m.Tick > 0 && !input.IsCaptured)
            {
                if (frames.Count > 0)
                {
                    done.TrySetException(new InvalidDataException($"Lost input at tick {m.Tick}."));
                    return;
                }
                ui.HandleInput(new UiInput(InputKind.PointerDown, 20, 20, Button: 0));
                if (!input.Key(UiKey.S, true) || !input.Key(UiKey.A, true))
                {
                    done.TrySetException(new InvalidDataException("Player canvas did not acquire input."));
                    return;
                }
                firstInputTick = m.Tick;
                captures++;
            }
            if (frames.Count > 0 && m.FrameId == frames[^1].FrameId) return;
            var swap = window.LastOpenGlSwap;
            if (m.Tick >= 60) frames.Add(new(m.FrameId, m.Tick, Stopwatch.GetTimestamp(), swap.Start, swap.End));
            if (motion)
            {
                if (walking && m.Tick >= 180)
                {
                    input.Key(UiKey.S, false);
                    input.Key(UiKey.A, false);
                    walking = false;
                }
                if (m.Tick is >= 190 and <= 260)
                    input.Move(20 + (m.Tick - 190) * 4, 20);
                // Twelve starts from rest. Keep the shown ticket and the actual
                // input time separate from the tick that consumes the packet.
                bool next = m.Tick is >= 280 and < 472 && (m.Tick - 280) % 16 < 7;
                if (next != pulse)
                {
                    var timestamp = Stopwatch.GetTimestamp();
                    input.Key(UiKey.D, next);
                    if (next) presses.Add((m.FrameId, timestamp));
                    pulse = next;
                }
            }
            if (flags.Contains("--capture") && m.Tick is 75 or 120 or 180 or 240 or 300 or 360 && saved.Add(m.Tick))
            {
                using var image = ((SkiaOpenGLSurface)ui.Rendering).ReadbackImage();
                using var png = image.Encode(SKEncodedImageFormat.Png, 100);
                File.WriteAllBytes(Path.Combine(output, $"tick-{m.Tick}.png"), png.ToArray());
            }
            if (m.Tick < (motion ? 480UL : 360UL)) return;
            width = frame.Presentation.Surface.Width;
            height = frame.Presentation.Surface.Height;
            done.TrySetResult();
        };
        try
        {
            await app.StartAsync(token);
            await player.Ready.WaitAsync(token);
            var finished = await Task.WhenAny(done.Task, player.Completion).WaitAsync(token);
            await finished;
            if (!done.Task.IsCompletedSuccessfully || frames.Count < 2 || !input.IsCaptured)
                throw new InvalidDataException($"Live measurement interrupted at {session.Status.Tick}, {frames.Count} samples, capture {input.IsCaptured}.");
        }
        finally
        {
            input.Release();
            await player.StopAsync();
            window.Close();
            await window.Completion.WaitAsync(TimeSpan.FromSeconds(20));
            await app.StopAsync();
        }
        var d = session.Surface!.Diagnostics;
        if (session.TaskTrace is { } trace)
        {
            if (trace.Dropped != 0 || trace.Ticks.Length < (motion ? 480 : 360) ||
                trace.Ticks.ToArray().Any(t => !t.Completed || t.Executed != trace.Graph.Nodes.Length))
                throw new InvalidDataException("Incomplete live task trace.");
            await using var stream = File.Create(Path.Combine(output, "tasks.json"));
            await JsonSerializer.SerializeAsync(stream, new { start.Artifact.BuildId, start.SceneHash, trace, workers = workers.Report() }, JsonSerializerOptions.Web);
        }
        if (!session.Surface.IsReleased || d.Errors != 0 || d.OpenHandles != 0 || d.LiveSlots != 0 ||
            d.SurfacesCreated != d.SurfacesReleased || d.SlotsCreated != d.SlotsReleased)
            throw new InvalidDataException("Live GPU session did not drain.");
        if (motion && (presses.Count == 0 || !work.Any(w => w.Pose != null)))
            throw new InvalidDataException("Motion profiling requires a visible, registered primary subject and input pulses.");
        var seconds = Stopwatch.GetElapsedTime(frames[0].Timestamp, frames[^1].Timestamp).TotalSeconds;
        await File.WriteAllTextAsync(Path.Combine(output, "live.json"), JsonSerializer.Serialize(new
        {
            start.Artifact.BuildId, start.SceneHash, width, height, Stopwatch.Frequency, seconds, captures,
            mode = mode.ToString(), overlap, player.MonitorHertz, player.EffectiveFramesPerSecond, firstInputTick, work,
            motion, smooth, late, presses = presses.Select(p => new { p.Frame, p.Time }),
            fps = (frames.Count - 1) / seconds,
            simulationHz = (frames[^1].Tick - frames[0].Tick) / seconds,
            distinctTicks = frames.Select(f => f.Tick).Distinct().Count(), frames, diagnostics = d
        }));
        return 0;
    }
}
