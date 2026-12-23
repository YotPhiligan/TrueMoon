using System.Diagnostics;
using TrueMoon.Aether.Ecs;
using TrueMoon.Aether.Runtime;
using TrueMoon.Aether.Runtime.Ecs;
using TrueMoon.Aether.Runtime.Execution;
using TrueMoon.Dependencies;
using Xunit;
using Xunit.Abstractions;
using Description = TrueMoon.Aether.Runtime.Ecs.EcsSystemDescription;
using Writer = TrueMoon.Aether.Runtime.Ecs.EcsCommandWriter;
using SystemInstance = TrueMoon.Aether.Runtime.Ecs.IEcsSystem;

namespace TrueMoon.Aether.Tests.Ecs;

public sealed class SnapshotSchedulerTests(ITestOutputHelper log)
{
    private readonly record struct Position(int X);
    private readonly record struct Velocity(int X);
    private readonly record struct Age(int Value);
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(20);

    private static IApp Create(int count) => App.Builder(_ => { }).Setup(c => c.UseAetherWorkers(o =>
    {
        o.Backend = count == 0 ? WorkerBackend.Inline : WorkerBackend.Dedicated;
        o.WorkerCount = count;
    })).Build();

    private static EcsSystemRegistration Register(Description description, SystemInstance system)
        => new(description, new Factory<SystemInstance, World>(_ => system));

    private sealed class Intent(int id, int rows, Action<int> compute, List<int> order)
        : EcsSnapshotSystem<int, int>
    {
        protected override ReadOnlyMemory<int> Capture(World world, ulong tick, TimeSpan delta) => new int[rows];
        protected override void Compute(ReadOnlySpan<int> input, Span<int> output, int first, CancellationToken token)
        {
            compute(first);
            for (int i = 0; i < input.Length; i++) output[i] = id * 100 + first + i;
        }
        protected override void Record(Writer writer, ReadOnlySpan<int> commands)
        {
            foreach (int value in commands)
            {
                order.Add(value);
                writer.CreateEntity();
            }
        }
    }

    [Fact]
    public async Task ReverseFinishDoesNotReorderSystemsOrRangesAndDependenciesAreBarriers()
    {
        await using var app = Create(4);
        await app.StartAsync();
        var pool = app.Services.Resolve<AetherWorkers>()!;
        using var world = new World();
        using var first = new ManualResetEventSlim();
        using var second = new ManualResetEventSlim();
        var order = new List<int>();
        using var scheduler = EcsScheduler.Create(world,
        [
            Register(new Description("a").Write<Position>(), new Intent(1, 1, _ =>
            {
                first.Set();
                if (pool.WorkerCount >= 2) Assert.True(second.Wait(TimeSpan.FromSeconds(5)));
            }, order)),
            Register(new Description("b").Read<Velocity>(), new Intent(2, 5, _ =>
            {
                if (pool.WorkerCount >= 2) Assert.True(first.Wait(TimeSpan.FromSeconds(5)));
                second.Set();
            }, order)),
            Register(new Description("c").Read<Position>(), new Intent(3, 1, _ => Assert.Equal(6, order.Count), order)),
            Register(new Description("d").After("c"), new Intent(4, 1, _ => Assert.Equal(7, order.Count), order))
        ], new() { Workers = pool, RangeSize = 2 });
        scheduler.TaskTrace.Enable(1);
        Assert.True(scheduler.Tick(Step));
        Assert.Equal(new[] {100, 200, 201, 202, 203, 204, 300, 400}, order);
        Assert.Equal(8, world.EntityCount);
        Assert.Equal(3, scheduler.Snapshots.Groups);
        Assert.Equal(6, scheduler.Snapshots.Ranges);
        var tasks = scheduler.TaskTrace.Tasks.ToArray();
        Assert.True(tasks[2].Start >= Math.Max(tasks[0].End, tasks[1].End));
        Assert.True(tasks[3].Start >= tasks[2].End);
        if (pool.WorkerCount >= 2) Assert.True(scheduler.Snapshots.OverlappingGroups > 0);
    }

    [Theory]
    [InlineData("stop")]
    [InlineData("cancel")]
    [InlineData("fault")]
    [InlineData("world")]
    [InlineData("limit")]
    public async Task InterruptedGroupDoesNotPublish(string mode)
    {
        await using var app = Create(2);
        await app.StartAsync();
        var pool = app.Services.Resolve<AetherWorkers>()!;
        using var world = new World();
        using var cancellation = new CancellationTokenSource();
        var order = new List<int>();
        EcsScheduler? owner = null;
        using var scheduler = EcsScheduler.Create(world,
        [
            Register(new Description("a"), new Intent(1, 1, _ => { }, order)),
            Register(new Description("b").After("a"), new Intent(2, 6, start =>
            {
                if (start != 2) return;
                switch (mode)
                {
                    case "stop": owner!.RequestStop(); break;
                    case "cancel": cancellation.Cancel(); break;
                    case "fault": throw new InvalidOperationException("range");
                    case "world": world.CreateEntity(); break;
                }
            }, order))
        ], new() { Workers = pool, RangeSize = 2, MaximumCommandsPerPhase = 6 });
        owner = scheduler;
        scheduler.TaskTrace.Enable(1);
        if (mode == "stop") Assert.False(scheduler.Tick(Step));
        else if (mode == "cancel") Assert.ThrowsAny<OperationCanceledException>(() => scheduler.Tick(Step, cancellation.Token));
        else Assert.Throws<InvalidOperationException>(() => scheduler.Tick(Step));
        Assert.Equal(0UL, scheduler.TickNumber);
        Assert.False(scheduler.TaskTrace.Ticks.Span[0].Completed);
        Assert.Equal(0, world.EntityCount);
        Assert.Equal(mode is "stop" or "cancel" ? EcsSchedulerState.Stopped : EcsSchedulerState.Faulted, scheduler.State);
        Assert.All(pool.Report().Queues, q => Assert.Equal(q.Accepted, q.Completed + q.Failed + q.Cancelled));
    }

    private sealed class Integrate(EntityHandle[] entities) : EcsSnapshotSystem<(int X, int V), Position>
    {
        private readonly (int, int)[] _rows = new (int, int)[entities.Length];
        protected override ReadOnlyMemory<(int, int)> Capture(World world, ulong tick, TimeSpan delta)
        {
            for (int i = 0; i < entities.Length; i++)
                _rows[i] = (world.GetComponent<Position>(entities[i]).X, world.GetComponent<Velocity>(entities[i]).X);
            return _rows;
        }
        protected override void Compute(ReadOnlySpan<(int X, int V)> input, Span<Position> output, int first, CancellationToken token)
        {
            for (int i = 0; i < input.Length; i++) output[i] = new(input[i].X + input[i].V);
        }
        protected override void Record(Writer writer, ReadOnlySpan<Position> commands)
        {
            for (int i = 0; i < commands.Length; i++) writer.SetComponent(entities[i], commands[i]);
        }
    }

    private sealed class AgeSystem(EntityHandle[] entities) : EcsSnapshotSystem<Age, Age>
    {
        private readonly Age[] _rows = new Age[entities.Length];
        protected override ReadOnlyMemory<Age> Capture(World world, ulong tick, TimeSpan delta)
        {
            for (int i = 0; i < entities.Length; i++) _rows[i] = world.GetComponent<Age>(entities[i]);
            return _rows;
        }
        protected override void Compute(ReadOnlySpan<Age> input, Span<Age> output, int first, CancellationToken token)
        {
            for (int i = 0; i < input.Length; i++) output[i] = new(input[i].Value + 1);
        }
        protected override void Record(Writer writer, ReadOnlySpan<Age> commands)
        {
            for (int i = 0; i < commands.Length; i++) writer.SetComponent(entities[i], commands[i]);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public async Task IndependentSystemsOnTwentyThousandRows(int count)
    {
        await using var app = Create(count);
        await app.StartAsync();
        var pool = app.Services.Resolve<AetherWorkers>()!;
        using var world = new World();
        var ids = new EntityHandle[20000];
        for (int i = 0; i < ids.Length; i++)
        {
            ids[i] = world.CreateEntity();
            world.AddComponent(ids[i], new Position(i));
            world.AddComponent(ids[i], new Velocity(i % 7));
            world.AddComponent(ids[i], new Age(i % 3));
        }
        using var scheduler = EcsScheduler.Create(world,
        [
            Register(new Description("position").Read<Velocity>().Write<Position>(), new Integrate(ids)),
            Register(new Description("age").Write<Age>(), new AgeSystem(ids))
        ], new() { Workers = pool, RangeSize = 2048, MaximumCommandsPerPhase = 40000 });
        var times = new double[21];
        for (int step = 1; step <= 26; step++)
        {
            var start = Stopwatch.GetTimestamp();
            Assert.True(scheduler.Tick(Step));
            if (step > 5) times[step - 6] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            for (int i = 0; i < ids.Length; i++)
            {
                if (world.GetComponent<Position>(ids[i]).X != i + step * (i % 7) ||
                    world.GetComponent<Age>(ids[i]).Value != i % 3 + step)
                    Assert.Fail($"Unexpected row {i} at step {step}");
            }
        }
        Assert.Equal(520, scheduler.Snapshots.Ranges);
        Assert.Equal(1040000, scheduler.Snapshots.Recorded);
        log.WriteLine($"Workers={pool.WorkerCount}, p50={times.Order().ElementAt(10):F4}ms, overlap={scheduler.Snapshots.OverlappingGroups}/26");
    }
}
