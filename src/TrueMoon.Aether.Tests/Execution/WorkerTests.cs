using System.Numerics;
using TrueMoon.Aether.Ecs.Transforms;
using TrueMoon.Aether.Runtime;
using TrueMoon.Aether.Runtime.Ecs;
using TrueMoon.Aether.Runtime.Ecs.Transforms;
using TrueMoon.Aether.Runtime.Execution;
using TrueMoon.Aether.Tests.Ecs.Transforms;
using TrueMoon.Dependencies;
using TrueMoon.Configuration;
using TrueMoon.Extensions.DependencyInjection;
using Xunit;

namespace TrueMoon.Aether.Tests.Execution;

public sealed class WorkerTests
{
    private sealed class FirstLoad(AetherWorkers workers, Action loaded) : IStartable
    {
        public Task StartAsync(CancellationToken cancellationToken = default)
        {
            workers.RunBatch([new(WorkPriority.Frame, loaded)], cancellationToken);
            return Task.CompletedTask;
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ConfiguredWorkersStartBeforeImmediatePlayerRegistration(bool microsoft)
    {
        var profile = ConfigurationProfiles.Create(builder =>
        {
            builder.AddSchema(AetherWorkerOptions.Schema);
            builder.Override("Aether:Workers:WorkerCount", 2);
        });
        int loads = 0;
        await using var app = App.Builder(context => { if (microsoft) context.UseDI(); }).Setup(context =>
        {
            context.UseLayeredConfiguration(profile).UseConfiguredAetherWorkers(o => o.Backend = WorkerBackend.Dedicated);
            context.Services(s => s.Singleton<IStartable>(r => new FirstLoad(r.Resolve<AetherWorkers>(), () => loads++)));
        }).Build();
        await app.StartAsync();
        Assert.Equal(1, loads);
        Assert.Equal(Math.Clamp(Environment.ProcessorCount - 3, 0, 2), app.Services.Resolve<AetherWorkers>()!.WorkerCount);
        await app.StopAsync();
    }

    private static IApp Create(WorkerBackend backend, int count = 1, bool microsoft = false)
        => App.Builder(context => { if (microsoft) context.UseDI(); }).Setup(context =>
        {
            context.UseAetherWorkers(o =>
            {
                o.Backend = backend;
                o.WorkerCount = count;
                o.Capacity = 8;
                o.TransformGrain = 2;
            }).UseAetherPrimitiveEcs();
        }).Build();

    [Theory]
    [InlineData(WorkerBackend.Dedicated)]
    [InlineData(WorkerBackend.ThreadPool)]
    public async Task BoundedPriorityQueuesDrainAndRestart(WorkerBackend backend)
    {
        await using var app = Create(backend);
        await app.StartAsync();
        var pool = app.Services.Resolve<AetherWorkers>()!;
        if (pool.WorkerCount == 0) { Assert.True(pool.CpuBudget <= 3); return; }
        using var release = new ManualResetEventSlim();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var order = new List<string>();
        var tasks = new List<Task>();
        try
        {
            Assert.True(pool.TrySubmit(new(WorkPriority.Background, () =>
            {
                started.SetResult();
                Assert.True(release.Wait(TimeSpan.FromSeconds(15)));
            }), out var first));
            await started.Task.WaitAsync(TimeSpan.FromSeconds(10));
            tasks.Add(first);
            foreach (var lane in new[] { WorkPriority.Background, WorkPriority.Tick, WorkPriority.Frame })
            {
                for (int i = 0; i < 8; i++)
                {
                    var value = $"{lane}{i}";
                    Assert.True(pool.TrySubmit(new(lane, () => order.Add(value)), out var done));
                    tasks.Add(done);
                }
                Assert.False(pool.TrySubmit(new(lane, () => order.Add("overflow")), out _));
            }
            var drain = pool.StopAsync();
            Assert.False(drain.IsCompleted);
            Assert.Throws<InvalidOperationException>(() => pool.TrySubmit(new(WorkPriority.Frame, () => { }), out _));
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await pool.StartAsync());
            release.Set();
            await drain.WaitAsync(TimeSpan.FromSeconds(10));
        }
        finally { release.Set(); }
        await Task.WhenAll(tasks);
        Assert.Equal(24, order.Count);
        Assert.Equal(new[] { "Frame0", "Frame1", "Tick0", "Frame2", "Frame3", "Tick1", "Background0" }, order.Take(7));
        Assert.All(pool.Report().Queues, q => Assert.True(q.Accepted == q.Completed && q.PeakPending == 8 && q.Pending == 0));
        Assert.Equal(1, pool.Report().PeakRunning);
        await pool.StartAsync();
        pool.RunBatch([new(WorkPriority.Frame, () => order.Add("restart"))]);
        Assert.Equal("restart", order[^1]);
        Assert.Equal(1L, pool.Report().Queues.Sum(q => q.Completed));
        await app.StopAsync();
    }

    [Theory]
    [InlineData(WorkerBackend.Dedicated, false)]
    [InlineData(WorkerBackend.ThreadPool, true)]
    [InlineData(WorkerBackend.Inline, false)]
    public async Task FailureAndCancellationDoNotLeaveWorkBehind(WorkerBackend backend, bool microsoft)
    {
        await using var app = Create(backend, 2, microsoft);
        await app.StartAsync();
        var pool = app.Services.Resolve<AetherWorkers>()!;
        int completed = 0;
        var error = Assert.Throws<InvalidDataException>(() => pool.RunBatch([
            new(WorkPriority.Background, () => throw new InvalidDataException("first")),
            new(WorkPriority.Frame, () => throw new FormatException("second")),
            new(WorkPriority.Tick, () => Interlocked.Increment(ref completed))]));
        Assert.Equal("first", error.Message);
        Assert.Equal(1, completed);
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.True(pool.TrySubmit(new(WorkPriority.Tick, () => completed++), out var cancelled, cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
        pool.RunBatch([new(WorkPriority.Background, () =>
            Assert.Throws<InvalidOperationException>(() => pool.RunBatch([new(WorkPriority.Tick, () => { })])))]);
        Assert.Equal(1, completed);
        await app.StopAsync();
        if (pool.WorkerCount == 0) return;
        Assert.Equal(2L, pool.Report().Queues.Sum(q => q.Failed));
        Assert.Equal(1L, pool.Report().Queues.Sum(q => q.Cancelled));
        Assert.InRange(pool.Report().PeakRunning, 1, 2);
    }

    [Theory]
    [InlineData(WorkerBackend.Dedicated)]
    [InlineData(WorkerBackend.ThreadPool)]
    public async Task LocalRangesPreserveHierarchyAndFaultAtomicity(WorkerBackend backend)
    {
        await using var app = Create(backend, 2);
        await app.StartAsync();
        var pool = app.Services.Resolve<AetherWorkers>()!;
        using var world = new World();
        var root = TransformSystemTests.Node(world, new(new(1, 0, 0), Quaternion.Identity, Vector3.One));
        var parent = root;
        for (int i = 0; i < 128; i++)
            parent = TransformSystemTests.Node(world, new(new(0, 1, 0), Quaternion.Identity, Vector3.One), parent);
        using var system = app.Services.Resolve<IFactory<TransformSystem, World>>()!.Create(world)!;
        system.Update(1);
        var original = world.GetComponent<WorldTransform>(parent);
        Assert.Equal(Matrix4x4.CreateTranslation(1, 128, 0), original.Matrix);
        world.SetComponent(root, default(LocalTransform));
        Assert.Throws<TransformEvaluationException>(() => system.Update(2));
        Assert.Equal(original, world.GetComponent<WorldTransform>(parent));
        Assert.Equal(1UL, system.LastTick);
        if (pool.WorkerCount > 0) Assert.Equal(2L * pool.WorkerCount, pool.Report().Queues[1].Accepted);
    }

    [Fact]
    public async Task ReservedOwnersLeaveNoBackgroundThreadsOnSmallBudget()
    {
        await using var app = App.Build(context => context.UseAetherWorkers(o =>
        {
            o.Backend = WorkerBackend.Dedicated;
            o.CpuBudget = 3;
            o.WorkerCount = 8;
        }));
        await app.StartAsync();
        var pool = app.Services.Resolve<AetherWorkers>()!;
        Assert.Equal(0, pool.WorkerCount);
        int caller = Environment.CurrentManagedThreadId;
        pool.RunBatch([new(WorkPriority.Tick, () => Assert.Equal(caller, Environment.CurrentManagedThreadId))]);
        Assert.Equal(1L, pool.Report().DirectBatches);
    }
}
