using System.Numerics;
using TrueMoon.Aether.Ecs.Rendering;
using TrueMoon.Aether.Runtime.Rendering;
using TrueMoon.Aether.Runtime;
using TrueMoon.Aether.Runtime.Execution;
using TrueMoon.Aether.Runtime.Rendering.Resources;
using TrueMoon.Dependencies;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering.Snapshots;

public sealed class ParallelPreparationTests
{
    [Fact]
    public async Task VisibleAndShadowRangesAndLightsKeepTheirIndependentOrder()
    {
        await using var app = App.Build(context => context.UseAetherWorkers(o =>
        {
            o.Backend = WorkerBackend.Dedicated;
            o.WorkerCount = 2;
            o.FrameGrain = 1;
        }));
        await app.StartAsync();
        var pool = app.Services.Resolve<AetherWorkers>()!;
        await using var f = await SnapshotFixture.CreateAsync(new() { Workers = pool, CaptureGiGeometry = true });
        f.World.SetComponent(f.Second, f.World.GetComponent<MeshRenderer>(f.Second) with { Layers = 2 });
        f.World.SetComponent(f.Camera, PerspectiveCamera.Default with { Layers = 1 });
        f.World.AddComponent(f.Second, new PointLight(Vector3.One, 2));
        f.World.AddComponent(f.First, new PointLight(Vector3.One, 3));
        f.World.AddComponent(f.Camera, new SceneEnvironment(Vector3.One, new DirectionalLight(Vector3.UnitY, Vector3.One)));
        var snapshot = await f.CaptureAsync();
        Assert.Equal(f.First, Assert.Single(snapshot.Draws).Entity);
        Assert.Equal(new[] { f.First, f.Second }, snapshot.GiGeometry.Select(item => item.Entity));
        Assert.Equal(new[] { f.First, f.Second }, snapshot.GiLights.Select(item => item.Entity));
        Assert.Equal(Vector3.UnitY, Assert.Single(snapshot.Directions).TowardLight);
        var report = pool.Report().Preparation!;
        Assert.Equal(pool.WorkerCount > 1 ? 2 : 0, report.Batches);
        Assert.Equal(2, report.ShadowRanges);
        Assert.Equal(1, report.DrawRanges);
    }

    [Fact]
    public async Task CancellationDuringBatchDrainsBeforeScratchReuseAndDoesNotPublish()
    {
        await using var app = App.Build(context => context.UseAetherWorkers(o =>
        {
            o.Backend = WorkerBackend.Dedicated;
            o.WorkerCount = 2;
            o.FrameGrain = 1;
        }));
        await app.StartAsync();
        var pool = app.Services.Resolve<AetherWorkers>()!;
        await using var f = await SnapshotFixture.CreateAsync(new() { Workers = pool, CaptureGiGeometry = true });
        var before = await f.CaptureAsync();
        f.Advance(1);
        var next = f.Configuration with { Width = 960, SurfaceGeneration = 2 };
        using var cts = new CancellationTokenSource();
        using var release = new ManualResetEventSlim();
        using var ready = new CountdownEvent(pool.WorkerCount);
        var blockers = new List<Task>();
        Task capture;
        try
        {
            if (pool.WorkerCount > 1)
            {
                for (int i = 0; i < pool.WorkerCount; i++)
                {
                    Assert.True(pool.TrySubmit(new(WorkPriority.Background, () =>
                    {
                        ready.Signal();
                        release.Wait();
                    }), out var done));
                    blockers.Add(done);
                }
                Assert.True(ready.Wait(TimeSpan.FromSeconds(5)));
            }
            else cts.Cancel();
            capture = Task.Run(() => f.View.CaptureAsync(1, next, cts.Token));
            if (pool.WorkerCount > 1)
                Assert.True(SpinWait.SpinUntil(() => pool.Report().Queues.Any(q => q.Pending > 0), TimeSpan.FromSeconds(5)));
            cts.Cancel();
        }
        finally
        {
            release.Set();
            await Task.WhenAll(blockers);
        }
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => capture);
        Assert.Same(before, f.View.Current);
        Assert.Equal(before.GiGeometry.ToArray(), (await f.CaptureAsync(1, next)).GiGeometry.ToArray());
        await Assert.ThrowsAsync<RenderResourceException>(() => f.CaptureAsync(1));
        Assert.All(pool.Report().Queues, q => Assert.Equal(0, q.Pending));
    }
}
