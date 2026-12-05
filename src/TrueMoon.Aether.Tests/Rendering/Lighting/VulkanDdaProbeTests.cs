using System.Globalization;
using System.Numerics;
using Silk.NET.Vulkan;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Aether.Tests.Rendering.Resources;
using Xunit;
using Xunit.Abstractions;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

public sealed class VulkanDdaFactAttribute : FactAttribute
{
    public VulkanDdaFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("TRUEMOON_AETHER_TEST_VULKAN_DDA") != "1")
            Skip = "Enable TRUEMOON_AETHER_TEST_VULKAN_DDA=1 on a Vulkan compute host.";
    }
}

public sealed class VulkanDdaProbeTests(ITestOutputHelper output)
{
    private const int Absorbing = 0;
    private const int Neutral = 1;
    private const int Colored = 2;

    [VulkanDdaFact]
    public async Task ProfileLayouts_HaveExactCountsAndRetainTheSameProbePrefix()
    {
        var (_, closed) = RoomGrids();
        var options = new DdaProbePlacementOptions(1.25f, .18f, 2.5f, 24);
        var backend = CreateBackend();
        await using (backend)
        {
            var regular = VulkanDdaProbePlacement.Place(backend, closed, options);
            Assert.Equal(24, regular.Length);
            var dense = VulkanDdaProbePlacement.ExtendProfileLayout(backend, closed, regular, options, 256);
            Assert.Equal(256, dense.Select(probe => probe.Position).Distinct().Count());
            Assert.Equal(regular, dense[..regular.Length]);
            foreach (var count in new[] { 25, 64, 128 })
            {
                var layout = VulkanDdaProbePlacement.ExtendProfileLayout(backend, closed, regular, options, count);
                Assert.Equal(dense[..count], layout);
            }
        }

        AssertReleased(backend.Diagnostics);
    }

    [VulkanDdaFact]
    public async Task SingleProbe_MatchesLambertAndPointFalloff_AndUsesShadowRay()
    {
        var fixture = new List<GiTriangle>();
        GiRayCorpus.AddBox(fixture, new(2, 0, -1), new(2.25f, 3, 1), Colored);
        var visible = Grid(fixture);
        // The probe ray passes below this box. The ray from the wall to the lamp must hit it.
        GiRayCorpus.AddBox(fixture, new(1.4f, 1.35f, -.2f), new(1.6f, 1.7f, .2f), Absorbing);
        var shadowed = Grid(fixture);
        var lattice = new DdaProbeLattice(new(0, 1, 0), Vector3.One, 1, 1, 1);
        Vector3 color = new(.75f, .25f, .125f);
        Vector3[] albedos = [Vector3.Zero, Vector3.One, color];
        var lamp = new DdaPointLight(new(1, 2, 0), new(4));
        var backend = CreateBackend();
        await using (backend)
        {
            // The one-sample lattice sends +X. The wall is at (2,1,0) and the lamp is sqrt(2) units away.
            var lit = Assert.Single(VulkanDdaRayTracer.SampleOneBounce(backend, visible, lattice, albedos, lamp, 1, 8));
            var expected = new DdaProbeIrradiance(color * (8 / MathF.Sqrt(2)), default, default, default, default, default);
            Assert.InRange(Vector3.Distance(expected.PositiveX, lit.PositiveX), 0, 2e-6f);
            Assert.All(Directions(lit).Skip(1), rgb => Assert.Equal(Vector3.Zero, rgb));
            Assert.Equal(default, Assert.Single(VulkanDdaRayTracer.SampleOneBounce(backend, shadowed, lattice, albedos, lamp, 1, 8)));
            Assert.Equal(default, Assert.Single(VulkanDdaRayTracer.SampleOneBounce(backend, new VulkanDdaGrid([]), lattice, albedos, lamp, 1, 8)));
            var combined = Assert.Single(VulkanDdaRayTracer.SampleSceneBounce(backend, visible,
                VulkanDdaProbes.Positions(lattice), albedos, [lamp, lamp with { LinearIntensity = new(0, 4, 8) }], 1, 8));
            Assert.InRange(Vector3.Distance(combined.PositiveX, lit.PositiveX * new Vector3(1, 2, 3)), 0, 4e-6f);
            output.WriteLine($"Analytic irradiance {Rgb(expected.PositiveX)} GPU {Rgb(lit.PositiveX)}. Shadowed and empty scene (0, 0, 0).");
        }

        AssertReleased(backend.Diagnostics, 4);
    }

    [VulkanDdaFact]
    public async Task LightInfluenceIsTestedAtTheBounceSurface()
    {
        var fixture = new List<GiTriangle>();
        GiRayCorpus.AddBox(fixture, new(2, 0, -1), new(2.25f, 3, 1), Neutral);
        var grid = Grid(fixture);
        Vector3[] probes = [new(0, 1, 0)];
        Vector3[] albedos = [Vector3.Zero, Vector3.One];
        var lamp = new DdaPointLight(new(1.75f, 1, 0), Vector3.One);
        var backend = CreateBackend();
        await using (backend)
        {
            var unbounded = Assert.Single(VulkanDdaRayTracer.SampleOneBounce(backend, grid, probes, albedos, lamp, 1, 8));
            Assert.True(unbounded.PositiveX.X > 0);
            Assert.Equal(unbounded, Assert.Single(VulkanDdaRayTracer.SampleOneBounce(backend, grid, probes, albedos,
                lamp with { InfluenceRadius = .5f }, 1, 8)));
            Assert.Equal(default, Assert.Single(VulkanDdaRayTracer.SampleOneBounce(backend, grid, probes, albedos,
                lamp with { InfluenceRadius = .125f }, 1, 8)));
        }

        AssertReleased(backend.Diagnostics, 3);
    }

    [VulkanDdaFact]
    public async Task BudgetUsesReachableLightsAndRefreshesTheFullProbeCycle()
    {
        var fixture = new List<GiTriangle>();
        GiRayCorpus.AddBox(fixture, new(2, 0, -1), new(2.25f, 3, 1), Neutral);
        var grid = Grid(fixture);
        var probes = Enumerable.Range(0, 12).Select(index => new Vector3(0, 1, index / 32f)).ToArray();
        Vector3[] albedos = [Vector3.Zero, Vector3.One];
        var lamps = Enumerable.Range(0, 8)
            .Select(index => new DdaPointLight(new(64 + index, 1, 0), Vector3.One, InfluenceRadius: 1.5f)).ToArray();
        lamps[^1] = lamps[^1] with { Position = new(1.75f, 1, 0) };
        var backend = CreateBackend();
        await using (backend)
        {
            var expected = VulkanDdaRayTracer.SampleSceneBounce(backend, grid, probes, albedos, lamps, 64, 8);
            Assert.All(expected, sample => Assert.True(sample.PositiveX.X > 0));
            var update = new VulkanDdaProbeUpdater(probes, 64, 1024);
            Assert.Equal(new DdaProbeUpdate(8, 1024), update.AdvanceScene(backend, grid, albedos, lamps, 8));
            Assert.Equal(expected[..8], update.Irradiance[..8].ToArray());
            Assert.All(update.Irradiance[8..].ToArray(), sample => Assert.Equal(default, sample));
            Assert.Equal(new DdaProbeUpdate(8, 1024), update.AdvanceScene(backend, grid, albedos, lamps, 8));
            Assert.Equal(expected, update.Irradiance.ToArray());
            var unbounded = lamps.Select(lamp => lamp with { InfluenceRadius = 0 }).ToArray();
            Assert.Equal(new DdaProbeUpdate(1, 576), update.AdvanceScene(backend, grid, albedos, unbounded, 8));
        }

        AssertReleased(backend.Diagnostics, 4);
    }

    [VulkanDdaFact]
    public async Task PriorityRefreshWritesTheSelectedProbeAndPreservesCyclicProgress()
    {
        var fixture = new List<GiTriangle>();
        GiRayCorpus.AddBox(fixture, new(2, 0, -1), new(2.25f, 3, 1), Neutral);
        var grid = Grid(fixture);
        Vector3[] positions = [new(0, 1, -.6f), new(0, 1, -.2f), new(0, 1, .2f), new(0, 1, .6f)];
        Vector3[] albedos = [Vector3.Zero, Vector3.One];
        var lamp = new DdaPointLight(new(1.75f, 1, 0), Vector3.One);
        var backend = CreateBackend();
        await using (backend)
        {
            var updater = new VulkanDdaProbeUpdater(positions, 64, 128);
            var expected = VulkanDdaRayTracer.SampleOneBounce(backend, grid, positions, albedos, lamp, 64, 8);
            Assert.All(expected, sample => Assert.True(sample.PositiveX.X > 0));
            for (var frame = 0; frame < 12; frame++)
            {
                var regular = (frame + 1) % 4 == 0;
                updater.PrioritizeNear(new(positions[^1], positions[^1]), .1f);
                Assert.Equal(new DdaProbeUpdate(1, 128, regular ? 0 : 1), updater.Advance(backend, grid, albedos, lamp, 8));
                Assert.Equal(expected[^1], updater.Irradiance[^1]);
                var backgroundCount = (frame + 1) / 4;
                Assert.Equal(expected[..backgroundCount], updater.Irradiance[..backgroundCount].ToArray());
                Assert.All(updater.Irradiance[backgroundCount..^1].ToArray(), sample => Assert.Equal(default, sample));
            }
        }
        AssertReleased(backend.Diagnostics, 13);
    }

    [VulkanDdaFact]
    public async Task ProbeAgeLimitFitsTheBudgetUnderContinuousPriority()
    {
        var fixture = new List<GiTriangle>();
        GiRayCorpus.AddBox(fixture, new(2, 0, -1), new(2.25f, 3, 1), Neutral);
        var grid = Grid(fixture);
        Vector3[] positions = [new(0, 1, -.6f), new(0, 1, -.2f), new(0, 1, .2f), new(0, 1, .6f)];
        Vector3[] albedos = [Vector3.Zero, Vector3.One];
        var lights = Enumerable.Repeat(new DdaPointLight(new(1.75f, 1, 0), Vector3.One), 8).ToArray();
        var backend = CreateBackend();
        await using (backend)
        {
            foreach (var (budget, requested, effective) in new[] { (9, 6, 6), (9, 2, 4), (18, 1, 2) })
            {
                var updater = new VulkanDdaProbeUpdater(positions, 1, budget, maximumAgeFrames: requested);
                Assert.Equal(effective, updater.ProbeAgeLimitFrames);
                var lastUpdated = new int[positions.Length];
                var ageLimited = 0;
                var prioritized = 0;
                for (var frame = 1; frame <= 18; frame++)
                {
                    updater.PrioritizeNear(new(positions[^1], positions[^1]), .1f);
                    var update = updater.AdvanceScene(backend, grid, albedos, lights, 8);
                    Assert.Equal(budget, update.ReservedRays);
                    foreach (var index in updater.UpdatedIndices(update))
                    {
                        Assert.InRange(frame - lastUpdated[index], 1, effective);
                        lastUpdated[index] = frame;
                    }
                    Assert.All(lastUpdated, previous => Assert.InRange(frame - previous, 0, effective - 1));
                    ageLimited += update.AgeLimitedProbes;
                    prioritized += update.PrioritizedProbes;
                }
                Assert.True(ageLimited > 0);
                if (requested == effective && effective > positions.Length) Assert.True(prioritized > 0);
            }
        }
        AssertReleased(backend.Diagnostics, 54);
    }

    [VulkanDdaFact]
    public async Task TwoRooms_FixedProbeLatticeRespondsToDoorAndLamp()
    {
        var (open, closed) = RoomGrids();
        var lattice = new DdaProbeLattice(new(-2.25f, .75f, -.5f), new(1.5f, .75f, .5f), 4, 2, 3);
        Vector3[] albedos = [Vector3.Zero, new(.16f), new(.8f, .04f, .02f)];
        var lamp = new DdaPointLight(new(-2, 1.4f, .125f), new(24));
        var backend = CreateBackend();
        const int samples = 512;
        const float rayDistance = 12;
        await using (backend)
        {
            var openLit = VulkanDdaRayTracer.SampleOneBounce(backend, open, lattice, albedos, lamp, samples, rayDistance);
            var closedLit = VulkanDdaRayTracer.SampleOneBounce(backend, closed, lattice, albedos, lamp, samples, rayDistance);
            var openDark = VulkanDdaRayTracer.SampleOneBounce(backend, open, lattice, albedos, lamp with { LinearIntensity = Vector3.Zero }, samples, rayDistance);
            var relit = VulkanDdaRayTracer.SampleOneBounce(backend, open, lattice, albedos, lamp, samples, rayDistance);

            Assert.Equal(24, openLit.Length);
            Assert.Equal(openLit, relit);
            Assert.All(openDark, probe => Assert.Equal(default, probe));
            for (var index = 0; index < openLit.Length; index++)
            {
                AssertFiniteNonnegative(openLit[index]);
                AssertFiniteNonnegative(closedLit[index]);
                if (lattice.Position(index).X > 0)
                    Assert.All(Directions(closedLit[index]), rgb => Assert.InRange(rgb.Length(), 0, 1e-5f));
            }

            const int nearLeft = 13;
            const int nearRight = 14;
            Assert.Equal(new Vector3(-.75f, 1.5f, 0), lattice.Position(nearLeft));
            Assert.Equal(new Vector3(.75f, 1.5f, 0), lattice.Position(nearRight));
            var source = closedLit[nearLeft].NegativeX;
            var throughDoor = openLit[nearRight].NegativeX;
            Assert.True(source.X > .1f && source.X > 2 * source.Y && source.X > 2 * source.Z, Rgb(source));
            Assert.True(throughDoor.X > .02f && throughDoor.X > 2 * throughDoor.Y && throughDoor.X > 2 * throughDoor.Z, Rgb(throughDoor));
            output.WriteLine($"Open left {Rgb(openLit[nearLeft].NegativeX)} open right {Rgb(throughDoor)}. Closed left {Rgb(source)} closed right {Rgb(closedLit[nearRight].NegativeX)}. Lamp off right {Rgb(openDark[nearRight].NegativeX)}.");
            WriteProbeMeasurements("open", lattice, openLit);
            WriteProbeMeasurements("closed", lattice, closedLit);
            WriteProbeMeasurements("off", lattice, openDark);
        }

        AssertReleased(backend.Diagnostics, 4);
    }

    [VulkanDdaFact]
    public async Task TwoRooms_AutoPlacementImprovesWallCoverageAndRetainsDarkCoveredReceivers()
    {
        var (open, closed) = RoomGrids();
        var lattice = new DdaProbeLattice(new(-2.25f, .75f, -.5f), new(1.5f, .75f, .5f), 4, 2, 3);
        var fixedPositions = VulkanDdaProbes.Positions(lattice);
        Vector3[] albedos = [Vector3.Zero, new(.16f), new(.8f, .04f, .02f)];
        var lamp = new DdaPointLight(new(-2, 1.4f, .125f), new(24));
        var options = new DdaProbePlacementOptions(1.25f, .18f, 2.5f, fixedPositions.Length);
        var wallReceivers = WallReceivers();
        var doorReceivers = DoorReceivers();
        var receivers = wallReceivers.Concat(doorReceivers).ToArray();
        const float radius = 1.75f;
        var backend = CreateBackend();
        await using (backend)
        {
            // Use the closed door as the placement proxy. Keep this layout for both light updates.
            var placed = VulkanDdaProbePlacement.Place(backend, closed, options);
            Assert.Equal(placed, VulkanDdaProbePlacement.Place(backend, closed, options));
            Assert.Equal(fixedPositions.Length, placed.Length);
            var relocated = placed.Count(probe => probe.Anchor != probe.Position);
            Assert.True(relocated > 0);
            Assert.Contains(placed, probe => probe.Anchor.Y > 3 && probe.Position.Y < 3);
            Assert.All(placed, probe =>
            {
                Assert.True(Vector3.LessThanOrEqualAll(Vector3.Abs(probe.Position - probe.Anchor), new(.45f * options.Spacing)));
                Assert.InRange(MathF.Abs(probe.Position.X), .125f + options.Clearance - .005f, 4 - options.Clearance + .005f);
                Assert.InRange(probe.Position.Y, options.Clearance - .005f, 3 - options.Clearance + .005f);
                Assert.InRange(MathF.Abs(probe.Position.Z), 0, 2 - options.Clearance + .005f);
            });
            var automatic = placed.Select(probe => probe.Position).ToArray();
            var fixedOpen = Evaluate(open, fixedPositions);
            var fixedClosed = Evaluate(closed, fixedPositions);
            var autoOpen = Evaluate(open, automatic);
            var autoClosed = Evaluate(closed, automatic);

            var fixedWall = Covered(fixedClosed.Take(wallReceivers.Length));
            var autoWall = Covered(autoClosed.Take(wallReceivers.Length));
            var fixedDoor = Covered(fixedClosed.Skip(wallReceivers.Length));
            var autoDoor = Covered(autoClosed.Skip(wallReceivers.Length));
            output.WriteLine($"Same probe budget {automatic.Length}. Relocated {relocated}. Closed walls fixed {fixedWall}/{wallReceivers.Length}, automatic {autoWall}/{wallReceivers.Length}. Closed doorway fixed {fixedDoor}/{doorReceivers.Length}, automatic {autoDoor}/{doorReceivers.Length}.");
            output.WriteLine($"Open walls fixed {Covered(fixedOpen.Take(wallReceivers.Length))}/{wallReceivers.Length}, automatic {Covered(autoOpen.Take(wallReceivers.Length))}/{wallReceivers.Length}. Open doorway fixed {Covered(fixedOpen.Skip(wallReceivers.Length))}/{doorReceivers.Length}, automatic {Covered(autoOpen.Skip(wallReceivers.Length))}/{doorReceivers.Length}.");
            Assert.True(autoWall > fixedWall);
            Assert.True(Covered(autoOpen.Take(wallReceivers.Length)) > Covered(fixedOpen.Take(wallReceivers.Length)));
            Assert.Equal(doorReceivers.Length, autoDoor);
            Assert.Equal(doorReceivers.Length, Covered(autoOpen.Skip(wallReceivers.Length)));
            Assert.True(autoDoor >= fixedDoor);

            var receiverIndex = Array.FindIndex(receivers, point => point.Position == new Vector3(.2f, 1.55f, 0));
            Assert.True(receiverIndex >= 0);
            Assert.True(fixedOpen[receiverIndex].Irradiance.X > .02f);
            Assert.True(autoOpen[receiverIndex].Irradiance.X > .02f);
            output.WriteLine($"Door receiver open fixed {Rgb(fixedOpen[receiverIndex].Irradiance)} auto {Rgb(autoOpen[receiverIndex].Irradiance)}. Closed fixed {Rgb(fixedClosed[receiverIndex].Irradiance)} auto {Rgb(autoClosed[receiverIndex].Irradiance)}.");
            for (var index = 0; index < receivers.Length; index++)
            {
                if (receivers[index].Position.X < 0) continue;
                AssertDarkAndCovered(autoClosed[index]);
                if (index >= wallReceivers.Length || fixedClosed[index].VisibleProbes > 0)
                    AssertDarkAndCovered(fixedClosed[index]);
            }

            for (var index = 0; index < placed.Length; index++)
            {
                WritePlacement("fixed", index, fixedPositions[index], fixedPositions[index]);
                WritePlacement("automatic", index, placed[index].Anchor, placed[index].Position);
            }

            for (var index = 0; index < receivers.Length; index++)
            {
                var point = receivers[index].Position;
                var group = index < wallReceivers.Length ? "wall" : "door";
                output.WriteLine(string.Create(CultureInfo.InvariantCulture,
                    $"receiver,{group},{index},{point.X:R},{point.Y:R},{point.Z:R},{fixedOpen[index].VisibleProbes},{autoOpen[index].VisibleProbes},{fixedClosed[index].VisibleProbes},{autoClosed[index].VisibleProbes},{fixedClosed[index].Irradiance.Length():R},{autoClosed[index].Irradiance.Length():R}"));
            }

            DdaProbeSample[] Evaluate(VulkanDdaGrid geometry, Vector3[] positions)
            {
                var irradiance = VulkanDdaRayTracer.SampleOneBounce(backend, geometry, positions, albedos, lamp, 512, 12);
                return VulkanDdaProbeSampling.Sample(backend, geometry, positions, irradiance, receivers, radius);
            }
        }

        AssertReleased(backend.Diagnostics);
    }

    [VulkanDdaFact]
    public async Task ClosedDoor_RejectsBrightProbeAndRetainsVisibleDarkProbe()
    {
        var (open, closed) = RoomGrids();
        Vector3[] positions = [new(-.75f, 1.5f, 0), new(.75f, 1.5f, 0)];
        DdaProbeIrradiance[] light = [new(default, Vector3.UnitX, default, default, default, default), default];
        DdaProbeReceiver[] receivers = [new(new(.2f, 1.5f, 0), -Vector3.UnitX)];
        var backend = CreateBackend();
        await using (backend)
        {
            var visible = Assert.Single(VulkanDdaProbeSampling.Sample(backend, open, positions, light, receivers, 1.75f));
            var blocked = Assert.Single(VulkanDdaProbeSampling.Sample(backend, closed, positions, light, receivers, 1.75f));
            Assert.Equal(2, visible.VisibleProbes);
            Assert.True(visible.Irradiance.X > .05f);
            Assert.Equal(1, blocked.VisibleProbes);
            Assert.Equal(Vector3.Zero, blocked.Irradiance);
            var uncovered = Assert.Single(VulkanDdaProbeSampling.Sample(backend, closed, positions.AsSpan(0, 1), light.AsSpan(0, 1), receivers, 1.75f));
            Assert.Equal(default, uncovered);
        }

        AssertReleased(backend.Diagnostics, 3);
    }

    [VulkanDdaFact]
    public async Task TwoRooms_LocalRefinementFillsWallGapsWithoutLightLeaks()
    {
        var (open, closed) = RoomGrids();
        var receivers = WallReceivers().Concat(DoorReceivers()).ToArray();
        DdaProbeReceiver[] holdouts =
        [
            new(new(-3.94f, .68f, .15f), Vector3.UnitX),
            new(new(-3.94f, 2.31f, 1.56f), Vector3.UnitX),
            new(new(-3.27f, 2.30f, 1.94f), -Vector3.UnitZ),
        ];
        var placement = new DdaProbePlacementOptions(1.25f, .18f, 2.5f, 24);
        Vector3[] albedos = [Vector3.Zero, new(.16f), new(.8f, .04f, .02f)];
        var lamp = new DdaPointLight(new(-2, 1.4f, .125f), new(24));
        const float radius = 1.75f;
        var backend = CreateBackend();
        await using (backend)
        {
            var coarse = VulkanDdaProbePlacement.Place(backend, closed, placement);
            var before = Sample(closed, coarse, receivers);
            var gaps = Enumerable.Range(0, receivers.Length).Where(index => before[index].VisibleProbes == 0).ToArray();
            Assert.Equal(3, gaps.Length);
            foreach (var index in gaps)
                Assert.True(coarse.Min(probe => Vector3.Distance(probe.Position, receivers[index].Position)) > radius);

            var refined = VulkanDdaProbePlacement.Refine(backend, closed, coarse, receivers, placement, radius, maxAdded: 4);
            Assert.InRange(refined.Length, 25, 28);
            Assert.Equal(coarse, refined.Take(coarse.Length));
            Assert.Equal(refined, VulkanDdaProbePlacement.Refine(backend, closed, refined, receivers, placement, radius, maxAdded: 4));
            Assert.All(refined.Skip(coarse.Length), probe =>
            {
                Assert.True(probe.Position.X < -.125f);
                Assert.Contains(gaps, index => Vector3.Distance(probe.Position, receivers[index].Position) < radius);
            });

            var closedRefined = Sample(closed, refined, receivers);
            var openRefined = Sample(open, refined, receivers);
            Assert.Equal(96, Covered(closedRefined));
            Assert.Equal(96, Covered(openRefined));
            Assert.Equal(holdouts.Length, Covered(Sample(closed, refined, holdouts)));
            for (var index = 0; index < receivers.Length; index++)
            {
                if (receivers[index].Position.X > 0) AssertDarkAndCovered(closedRefined[index]);
            }

            var door = Array.FindIndex(receivers, point => point.Position == new Vector3(.2f, 1.55f, 0));
            Assert.True(openRefined[door].Irradiance.X > .02f);
            output.WriteLine($"Refined probes {coarse.Length} -> {refined.Length}. Wall 63/66 -> 66/66. Doorway 30/30. Closed right side 48/48, zero irradiance. Holdouts {holdouts.Length}/{holdouts.Length}.");
            output.WriteLine($"Open door receiver {Rgb(openRefined[door].Irradiance)}, closed {Rgb(closedRefined[door].Irradiance)}.");
            foreach (var index in gaps)
            {
                var location = receivers[index].Position;
                var distance = coarse.Min(probe => Vector3.Distance(probe.Position, location));
                output.WriteLine(string.Create(CultureInfo.InvariantCulture,
                    $"gap,{location.X:R},{location.Y:R},{location.Z:R},{distance:R},{closedRefined[index].VisibleProbes},{closedRefined[index].NearestVisibleDistance:R}"));
            }

            for (var index = 0; index < refined.Length; index++)
                WritePlacement(index < coarse.Length ? "coarse" : "added", index, refined[index].Anchor, refined[index].Position);

            DdaProbeSample[] Sample(VulkanDdaGrid geometry, DdaPlacedProbe[] layout, DdaProbeReceiver[] points)
            {
                var positions = layout.Select(probe => probe.Position).ToArray();
                var light = VulkanDdaRayTracer.SampleOneBounce(backend, geometry, positions, albedos, lamp, 512, 12);
                var reference = VulkanDdaProbeSampling.Sample(backend, geometry, positions, light, points, radius);
                var indexed = VulkanDdaProbeSampling.Sample(backend, geometry, positions, light, points, radius,
                    neighborhood: new(positions, radius));
                Assert.Equal(reference, indexed);
                return indexed;
            }
        }

        AssertReleased(backend.Diagnostics);
    }

    [VulkanDdaFact]
    public async Task WorkgroupProbeRgbMatchesSerialAcrossDirectionCounts()
    {
        var (open, closed) = RoomGrids();
        Vector3[] positions = [new(-3.2f, .8f, -.7f), new(-.75f, 1.5f, 0), new(.75f, 1.5f, 0), new(3.2f, 2.4f, .8f)];
        Vector3[] albedos = [Vector3.Zero, new(.16f), new(.8f, .04f, .02f)];
        var lamp = new DdaPointLight(new(-2, 1.4f, .125f), new(24));
        var backend = CreateBackend();
        await using (backend)
        {
            foreach (var count in new[] { 1, 17, 64, 65, 257, 512 })
            {
                var maxError = 0f;
                foreach (var grid in new[] { open, closed })
                {
                    var expected = VulkanDdaRayTracer.SampleOneBounce(backend, grid, positions, albedos, lamp, count, 12, kernel: DdaProbeKernel.Serial);
                    var actual = VulkanDdaRayTracer.SampleOneBounce(backend, grid, positions, albedos, lamp, count, 12, kernel: DdaProbeKernel.Workgroup);
                    for (var index = 0; index < positions.Length; index++)
                    {
                        AssertFiniteNonnegative(actual[index]);
                        foreach (var (reference, result) in Directions(expected[index]).Zip(Directions(actual[index])))
                        {
                            if (reference == Vector3.Zero) Assert.Equal(Vector3.Zero, result);
                            var error = Vector3.Distance(reference, result);
                            Assert.InRange(error, 0, 2e-6f + 2e-5f * reference.Length());
                            maxError = MathF.Max(maxError, error);
                        }
                    }
                }
                output.WriteLine(FormattableString.Invariant($"parity,{count},{maxError:R}"));
            }
        }
        AssertReleased(backend.Diagnostics, 24);
    }

    [VulkanDdaFact]
    public Task TwoRooms_BudgetedUpdatesConvergeAfterDoorAndLampChanges() => VerifyDoorAndLamp(DdaProbeKernel.Workgroup);

    [VulkanDdaFact]
    public Task TwoRooms_SerialReferenceHasSameDoorAndLampLatency() => VerifyDoorAndLamp(DdaProbeKernel.Serial);

    private async Task VerifyDoorAndLamp(DdaProbeKernel kernel)
    {
        var (open, closed) = RoomGrids();
        var receivers = WallReceivers().Concat(DoorReceivers()).ToArray();
        var doorReceiver = Array.FindIndex(receivers, point => point.Position == new Vector3(.2f, 1.55f, 0));
        Vector3[] albedos = [Vector3.Zero, new(.16f), new(.8f, .04f, .02f)];
        var lamp = new DdaPointLight(new(-2, 1.4f, .125f), new(24));
        var off = lamp with { LinearIntensity = Vector3.Zero };
        var placement = new DdaProbePlacementOptions(1.25f, .18f, 2.5f, 24);
        const int budget = 1024;
        const int directions = 64;
        const float radius = 1.75f;
        const float distance = 12;
        const float threshold = .001f;
        var backend = CreateBackend();
        await using (backend)
        {
            var coarse = VulkanDdaProbePlacement.Place(backend, closed, placement);
            var positions = VulkanDdaProbePlacement.Refine(backend, closed, coarse, receivers, placement, radius, 1)
                .Select(probe => probe.Position).ToArray();
            Assert.Equal(25, positions.Length);
            var update = new VulkanDdaProbeUpdater(positions, directions, budget, kernel);
            var frames = (positions.Length + budget / (2 * directions) - 1) / (budget / (2 * directions));
            DdaProbeSample[] previous = new DdaProbeSample[receivers.Length];
            Run("warmup", closed, lamp, expectedFirst: 0);
            Run("door-open", open, lamp, expectedFirst: 1);
            Assert.True(previous[doorReceiver].Irradiance.X > threshold * 10);
            Run("door-close", closed, lamp, expectedFirst: 1);
            for (var index = 0; index < receivers.Length; index++)
                if (receivers[index].Position.X > 0) AssertDarkAndCovered(previous[index]);
            Run("door-reopen", open, lamp, expectedFirst: 1);
            Run("lamp-off", open, off, expectedFirst: 2);
            Assert.All(previous, AssertDarkAndCovered);
            Run("lamp-on", open, lamp, expectedFirst: 1);
            Assert.True(previous[doorReceiver].Irradiance.X > threshold * 10);

            void Run(string state, VulkanDdaGrid grid, DdaPointLight light, int expectedFirst)
            {
                var full = VulkanDdaRayTracer.SampleOneBounce(backend, grid, positions, albedos, light, directions, distance, kernel: kernel);
                var target = VulkanDdaProbeSampling.Sample(backend, grid, positions, full, receivers, radius);
                var initial = previous[doorReceiver].Irradiance;
                var first = 0;
                var settled = 0;
                for (var frame = 1; frame <= frames; frame++)
                {
                    Assert.Equal(new DdaProbeUpdate(8, budget), update.Advance(backend, grid, albedos, light, distance));
                    previous = VulkanDdaProbeSampling.Sample(backend, grid, update.Positions, update.Irradiance, receivers, radius);
                    var value = previous[doorReceiver].Irradiance;
                    if (first == 0 && Vector3.Distance(initial, value) >= threshold) first = frame;
                    // Track the start of the final in-tolerance interval.
                    if (previous.Zip(target).All(pair => Vector3.Distance(pair.First.Irradiance, pair.Second.Irradiance) <= threshold))
                        settled = settled == 0 ? frame : settled;
                    else
                        settled = 0;
                    output.WriteLine(string.Create(CultureInfo.InvariantCulture,
                        $"response,{kernel},{state},{frame},{value.X:R},{value.Y:R},{value.Z:R},{settled}"));
                }
                Assert.Equal(full, update.Irradiance.ToArray());
                Assert.Equal(target, previous);
                Assert.Equal(frames, settled);
                Assert.Equal(expectedFirst, first);
                output.WriteLine($"{kernel} {state}, right doorway first {first}, all receivers settled {settled}, full sweep {frames} frames.");
            }
        }

        AssertReleased(backend.Diagnostics);
    }

    private static void AssertDarkAndCovered(DdaProbeSample sample)
    {
        Assert.True(sample.VisibleProbes > 0);
        Assert.NotNull(sample.NearestVisibleDistance);
        Assert.InRange(sample.Irradiance.Length(), 0, 1e-5f);
    }

    private static int Covered(IEnumerable<DdaProbeSample> samples) => samples.Count(point => point.VisibleProbes > 0);

    private static DdaProbeReceiver[] WallReceivers()
    {
        var points = new List<DdaProbeReceiver>();
        foreach (var side in new[] { -1, 1 })
            foreach (var y in new[] { .55f, 1.45f, 2.45f })
            {
                foreach (var z in new[] { -1.65f, -.85f, 0f, .85f, 1.65f })
                    points.Add(new(new(side * 3.94f, y, z), -side * Vector3.UnitX));
                foreach (var x in new[] { -3.4f, -1.8f, -.4f, .4f, 1.8f, 3.4f })
                    points.Add(new(new(x, y, side * 1.94f), -side * Vector3.UnitZ));
            }

        return [.. points];
    }

    private static DdaProbeReceiver[] DoorReceivers()
    {
        var points = new List<DdaProbeReceiver>();
        foreach (var side in new[] { -1, 1 })
            foreach (var y in new[] { .55f, 1.55f, 2.25f })
                foreach (var z in new[] { -.84f, -.45f, 0f, .45f, .84f })
                    points.Add(new(new(side * .2f, y, z), -side * Vector3.UnitX));

        return [.. points];
    }

    private static (VulkanDdaGrid Open, VulkanDdaGrid Closed) RoomGrids()
    {
        var rooms = Rooms();
        var open = Grid(rooms);
        GiRayCorpus.AddBox(rooms, new(-.125f, 0, -.75f), new(.125f, 2.125f, .75f), Absorbing);
        return (open, Grid(rooms));
    }

    private static List<GiTriangle> Rooms()
    {
        var rooms = new List<GiTriangle>();
        GiRayCorpus.AddBox(rooms, new(-4, -.25f, -2), new(4, 0, 2), Neutral);
        GiRayCorpus.AddBox(rooms, new(-4, 3, -2), new(4, 3.25f, 2), Neutral);
        GiRayCorpus.AddBox(rooms, new(-4, 0, -2.25f), new(4, 3, -2), Neutral);
        GiRayCorpus.AddBox(rooms, new(-4, 0, 2), new(4, 3, 2.25f), Neutral);
        GiRayCorpus.AddBox(rooms, new(-4.25f, 0, -2), new(-4, 3, 2), Colored);
        GiRayCorpus.AddBox(rooms, new(4, 0, -2), new(4.25f, 3, 2), Neutral);
        GiRayCorpus.AddBox(rooms, new(-.125f, 0, -2), new(.125f, 3, -.75f), Neutral);
        GiRayCorpus.AddBox(rooms, new(-.125f, 0, .75f), new(.125f, 3, 2), Neutral);
        GiRayCorpus.AddBox(rooms, new(-.125f, 2.125f, -.75f), new(.125f, 3, .75f), Neutral);
        return rooms;
    }

    private static VulkanDdaGrid Grid(IEnumerable<GiTriangle> triangles) => new(
        triangles.Select(triangle => new DdaTriangle(triangle.A, triangle.B, triangle.C, triangle.Material)).ToArray());

    private static bool ValidationRequested => Environment.GetEnvironmentVariable("TRUEMOON_AETHER_TEST_VULKAN_DDA_VALIDATION") == "1";

    private static VulkanRenderResourceBackend CreateBackend() => new(
        ResourceTestFixture.Request(ResourceTestFixture.Content()) with { EnableValidation = ValidationRequested }, QueueFlags.ComputeBit);

    private void AssertReleased(VulkanResourceDiagnostics diagnostics, int? dispatches = null)
    {
        Assert.Equal(ValidationRequested, diagnostics.ValidationEnabled);
        Assert.True(diagnostics.Errors == 0 && diagnostics.Warnings == 0, string.Join(Environment.NewLine, diagnostics.Messages));
        Assert.Equal(1, diagnostics.DevicesCreated);
        Assert.Equal(diagnostics.DevicesCreated, diagnostics.DevicesReleased);
        Assert.True(diagnostics.BuffersCreated > 0);
        if (dispatches is { } count) Assert.Equal(count, diagnostics.BuffersCreated);
        Assert.Equal(diagnostics.BuffersCreated, diagnostics.BuffersReleased);
        Assert.Equal(diagnostics.BuffersCreated, diagnostics.AllocationsCreated);
        Assert.Equal(diagnostics.AllocationsCreated, diagnostics.AllocationsReleased);
        output.WriteLine($"Vulkan device {diagnostics.DeviceName}. Validation enabled {diagnostics.ValidationEnabled}. Errors {diagnostics.Errors}, warnings {diagnostics.Warnings}.");
    }

    private static void AssertFiniteNonnegative(DdaProbeIrradiance probe) => Assert.All(Directions(probe), rgb =>
        Assert.True(float.IsFinite(rgb.X) && float.IsFinite(rgb.Y) && float.IsFinite(rgb.Z) && Vector3.GreaterThanOrEqualAll(rgb, Vector3.Zero), Rgb(rgb)));

    private static Vector3[] Directions(DdaProbeIrradiance probe) =>
        [probe.PositiveX, probe.NegativeX, probe.PositiveY, probe.NegativeY, probe.PositiveZ, probe.NegativeZ];

    private void WritePlacement(string layout, int index, Vector3 anchor, Vector3 point) => output.WriteLine(
        string.Create(CultureInfo.InvariantCulture, $"placement,{layout},{index},{anchor.X:R},{anchor.Y:R},{anchor.Z:R},{point.X:R},{point.Y:R},{point.Z:R}"));

    private void WriteProbeMeasurements(string state, DdaProbeLattice lattice, DdaProbeIrradiance[] probes)
    {
        for (var index = 0; index < probes.Length; index++)
        {
            var position = lattice.Position(index);
            var rgb = probes[index].NegativeX;
            output.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"probe,{state},{index},{position.X:R},{position.Y:R},{position.Z:R},{rgb.X:R},{rgb.Y:R},{rgb.Z:R}"));
        }
    }

    private static string Rgb(Vector3 value) => string.Create(CultureInfo.InvariantCulture, $"({value.X:F6}, {value.Y:F6}, {value.Z:F6})");
}
