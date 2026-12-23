using System.Numerics;
using System.Runtime.CompilerServices;
using Silk.NET.Vulkan;
using TrueMoon.Aether.Ecs.Rendering;
using TrueMoon.Aether.Ecs.Transforms;
using TrueMoon.Aether.Runtime.Ecs.Rendering;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;
using TrueMoon.Aether.Tests.Rendering.Resources;
using TrueMoon.Aether.Tests.Rendering.Snapshots;
using Xunit;
using Xunit.Abstractions;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

public sealed class VulkanDdaHiddenGeometryTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DirectForwardUsesCellUpdatesWithoutStageTimers(bool probes)
    {
        var pipeline = new TrueMoon.Aether.Runtime.Rendering.AetherRenderPipeline(new() { DirectLighting = true, ProbeGi = probes });
        var options = Assert.IsType<DdaSnapshotLightingOptions>(pipeline.Lighting);
        Assert.Equal(!probes, options.SplitGrid);
        Assert.Equal(!probes, options.AdaptiveDomain);
        Assert.Equal(!probes, options.IncrementalCells);
        Assert.Equal(!probes, options.SkipShortGroups);
        Assert.False(options.ProfileDdaStages);
        Assert.False(options.CacheRayBoxes);
        Assert.False(options.RebuildGrid);
    }

    [Fact]
    public void PartialUploadCoalescesDirtyBlocksAndHandlesShorterAndLongerPackets()
    {
        var before = Enumerable.Range(0, 1536).Select(i => (uint)i).ToArray();
        var after = before.ToArray();
        after[5]++;
        after[511]++;
        after[1024]++;
        var mapped = before.ToArray();
        Assert.Equal((768, 2), VulkanProbeBuffer.CopyGeometry(after, before, mapped));
        Assert.Equal(after, mapped);
        Assert.Equal((0, 0), VulkanProbeBuffer.CopyGeometry(after, after, mapped));
        Assert.Equal((1, 1), VulkanProbeBuffer.CopyGeometry(before.AsSpan(0, 1), after, mapped));
        Array.Fill(mapped, uint.MaxValue, 1, mapped.Length - 1);
        Assert.Equal((1536, 1), VulkanProbeBuffer.CopyGeometry(before, before.AsSpan(0, 1), mapped));
        Assert.Equal(before, mapped);
        Assert.Equal((0, 0), VulkanProbeBuffer.CopyGeometry([], before, mapped));
    }

    [Fact]
    public async Task SectionChangesReuseGeometryAcrossDifferentOrdinalsAndRefreshMaterials()
    {
        await using var fixture = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true });
        var rows = (await fixture.CaptureAsync()).GiGeometry.ToArray();
        var bounds = new TrueMoon.Aether.Rendering.RenderBounds[rows.Length];
        var grid = VulkanDdaSnapshotLighting.BuildGrid(rows, fixture.Content, out _, bounds, true);
        var moved = rows[0] with { World = rows[0].World * Matrix4x4.CreateTranslation(.01f,0,0) };
        RenderGiRange[] more = [rows[1] with { ColorLinear = Vector3.One }, moved,
            rows[0] with { Entity = rows[1].Entity, ColorLinear = Vector3.Zero, UseRayBounds = true }];
        foreach (var next in new[] { more, new[] { rows[0] }, rows })
        {
            var target = new VulkanDdaGrid.SplitBuffer();
            string reason = "RangeCount";
            int first = -1;
            var actual = VulkanDdaSnapshotLighting.SplitGrid(grid, target, rows, bounds, next, fixture.Content,
                out var colors, ref reason, ref first, out var stats, incremental: true);
            Assert.NotNull(actual);
            Assert.Equal(next.Length == 3 ? 2 : 1, stats!.StaticRanges);
            var expected = VulkanDdaSnapshotLighting.BuildGrid(next, fixture.Content, out var reference,
                reserveMotionCells: true, previous: grid);
            Assert.Equal(reference, colors);
            Assert.Equal(expected.PackGeometry(0, out _, true, packetCull: true),
                actual.PackGeometry(0, out _, true, packetCull: true));
            grid = actual;
            rows = next;
            bounds = target.Bounds;
        }
    }

    [Fact]
    public async Task ReturningCasterForcesFreshOffsetsEvenWithStableRangeCount()
    {
        await using var fixture = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true });
        var rows = (await fixture.CaptureAsync()).GiGeometry.ToArray();
        var far = rows.ToArray();
        far[1] = far[1] with { World = far[1].World * Matrix4x4.CreateTranslation(160, 0, 40) };
        var bounds = new TrueMoon.Aether.Rendering.RenderBounds[far.Length];
        var grid = VulkanDdaSnapshotLighting.BuildGrid(far, fixture.Content, out _, bounds, true);
        var before = grid.PackGeometry(0, out _);
        string reason = "MotionOnly";
        int first = -1;
        Assert.Null(VulkanDdaSnapshotLighting.SplitGrid(grid, new(), far, bounds, rows,
            fixture.Content, out _, ref reason, ref first, out _, incremental: true, adaptiveDomain: true));
        Assert.Equal("CompactDomain", reason);
        Assert.Equal(before, grid.PackGeometry(0, out _));
        var packed = VulkanDdaSnapshotLighting.BuildGrid(rows, fixture.Content, out _, bounds, true, grid, true);
        Assert.True(packed.Compacted);
        var fresh = VulkanDdaSnapshotLighting.BuildGrid(rows, fixture.Content, out _, reserveMotionCells: true);
        Assert.Equal(fresh.PackGeometry(0, out _), packed.PackGeometry(0, out _));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SplitGridMatchesFullPackingAcrossTopologyMotionAndNewMaterials(bool profile)
    {
        await using var fixture = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true });
        var snapshot = await fixture.CaptureAsync();
        var rows = snapshot.GiGeometry.ToArray();
        Assert.Equal(2, rows.Length);
        Assert.True(rows[0].Slot.IndexCount >= 6);
        var bounds = new TrueMoon.Aether.Rendering.RenderBounds[rows.Length];
        var grid = VulkanDdaSnapshotLighting.BuildGrid(rows, fixture.Content, out _, bounds, true);
        var buffers = new[] { new VulkanDdaGrid.SplitBuffer(), new VulkanDdaGrid.SplitBuffer() };
        for (int i = 0; i < 6; i++)
        {
            var next = snapshot.GiGeometry.ToArray();
            if (i % 2 == 0) next[0] = next[0] with { Slot = next[0].Slot with { IndexCount = 3 } };
            next[0] = next[0] with { World = next[0].World * Matrix4x4.CreateTranslation(.01f * i, 0, 0) };
            next[1] = next[1] with { ColorLinear = i % 2 == 0 ? Vector3.Zero : next[0].ColorLinear, UseRayBounds = i != 3 };
            var target = buffers[i % 2];
            string reason = "MotionOnly";
            int first = -1;
            var stages = new DdaStageTimings();
            var actual = VulkanDdaSnapshotLighting.SplitGrid(grid, target, rows, bounds, next, fixture.Content,
                out var colors, ref reason, ref first, out var stats, profile ? stages : null, incremental: !profile);
            Assert.Equal(!profile && i > 0, target.Edits != null);
            if (profile)
            {
                Assert.Equal(1, stages.DynamicRanges);
                Assert.True(stages.References >= stats!.DynamicTriangles + stats.StaticTriangles);
            }
            Assert.NotNull(actual);
            Assert.Equal("Slot", reason);
            Assert.Equal(0, first);
            Assert.Equal(1, stats!.StaticRanges);
            Assert.Equal((int)next[1].Slot.IndexCount / 3, stats.StaticTriangles);
            var expected = VulkanDdaSnapshotLighting.BuildGrid(next, fixture.Content, out var reference, reserveMotionCells: true, previous: grid);
            Assert.Equal(reference, colors);
            Assert.Equal(expected.GeometryBounds, actual!.GeometryBounds);
            Assert.Equal(expected.PackGeometry(0, out _), actual.PackGeometry(0, out _));
            var packed = actual.PackGeometry(0, out _, true, profile ? stages : null, skipShortGroups: !profile);
            Assert.Equal(expected.PackGeometry(0, out _, true), packed);
            if (profile) Assert.Equal(packed.Length * sizeof(uint), stages.PacketBytes);
            var baseline = new float[expected.SkyWords];
            var cached = new float[actual.SkyWords];
            Assert.Equal(0, expected.WriteSkyline(baseline));
            Assert.Equal(stats.StaticTriangles + stats.DynamicTriangles, actual.WriteSkyline(cached));
            Assert.Equal(baseline.Select(BitConverter.SingleToInt32Bits), cached.Select(BitConverter.SingleToInt32Bits));
            grid = actual;
            rows = next;
            bounds = target.Bounds;
        }
        var outside = rows.ToArray();
        outside[1] = outside[1] with { World = Matrix4x4.CreateTranslation(500, 0, 0) };
        var before = grid.PackGeometry(0, out _);
        string fallback = "MotionOnly";
        int index = -1;
        Assert.Null(VulkanDdaSnapshotLighting.SplitGrid(grid, buffers[0], rows, bounds, outside, fixture.Content,
            out _, ref fallback, ref index, out _));
        Assert.Equal("OutsideDomain", fallback);
        Assert.Equal(before, grid.PackGeometry(0, out _));
    }

    [VulkanDdaFact]
    public async Task CameraHiddenRoofStillBlocksBounceFromLampAboveIt()
    {
        await using var fixture = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true });
        var world = fixture.World;
        var roof = world.GetComponent<MeshRenderer>(fixture.Second) with { Layers = 2, TintEnabled = true, TintLinear = Vector3.Zero };
        world.SetComponent(fixture.First, world.GetComponent<MeshRenderer>(fixture.First) with { Layers = 1 });
        world.SetComponent(fixture.Second, roof);
        world.SetComponent(fixture.Second, new WorldTransform(Matrix4x4.CreateScale(8, .25f, 8) * Matrix4x4.CreateTranslation(0, 1.75f, 0), 0));
        var camera = PerspectiveCamera.Default with { Layers = 1 };
        world.SetComponent(fixture.Camera, camera);
        var hidden = await fixture.CaptureAsync();
        Assert.Equal(fixture.First, Assert.Single(hidden.Draws).Entity);
        Assert.Equal(2, hidden.GiGeometry.Length);
        Assert.Equal(MeshSnapshotExtraction.HeaderBytes + Unsafe.SizeOf<RenderDrawRange>() + 2 * Unsafe.SizeOf<RenderGiRange>(), hidden.PayloadBytes);

        world.SetComponent(fixture.Camera, camera with { Layers = 3 });
        var visible = await fixture.CaptureAsync(configuration: fixture.Configuration with { CameraRevision = 2 });
        Assert.Equal(2, visible.Draws.Length);
        Assert.Equal(hidden.GiGeometry.ToArray(), visible.GiGeometry.ToArray());

        world.SetComponent(fixture.Second, roof with { Enabled = false });
        fixture.Advance(1);
        var noRoof = await fixture.CaptureAsync(1, fixture.Configuration with { CameraRevision = 2 });
        Assert.Equal(fixture.First, Assert.Single(noRoof.GiGeometry).Entity);

        var validation = Environment.GetEnvironmentVariable("TRUEMOON_AETHER_TEST_VULKAN_DDA_VALIDATION") == "1";
        var backend = new VulkanRenderResourceBackend(ResourceTestFixture.Request(fixture.Content) with { EnableValidation = validation }, QueueFlags.ComputeBit);
        await using (backend)
        {
            var origin = new Vector3(0, .6f, 0);
            DdaRay[] rays = [new(new(origin, Vector3.UnitY, 8), 0)];
            var hiddenGrid = VulkanDdaSnapshotLighting.BuildGrid(hidden.GiGeometry.AsSpan(), fixture.Content, out var hiddenColors);
            var visibleGrid = VulkanDdaSnapshotLighting.BuildGrid(visible.GiGeometry.AsSpan(), fixture.Content, out var visibleColors);
            var clearGrid = VulkanDdaSnapshotLighting.BuildGrid(noRoof.GiGeometry.AsSpan(), fixture.Content, out var clearColors);
            var ceiling = Assert.Single(VulkanDdaRayTracer.Trace(backend, hiddenGrid, rays));
            Assert.NotNull(ceiling);
            Assert.InRange(ceiling.Value.Distance, 1.0249f, 1.0251f);
            Assert.Null(Assert.Single(VulkanDdaRayTracer.Trace(backend, clearGrid, rays)));
            var lamp = new DdaPointLight(new(0, 2.5f, 0), new(24));
            var occluded = Sample(hiddenGrid, hiddenColors);
            var exposed = Sample(clearGrid, clearColors);
            Assert.Equal(occluded, Sample(visibleGrid, visibleColors));
            Assert.InRange(occluded.Length(), 0, 1e-5f);
            Assert.True(exposed.X > .1f, $"Unoccluded irradiance {exposed}");
            output.WriteLine(FormattableString.Invariant($"Ceiling {ceiling.Value.Distance:R}; floor hidden roof {occluded.X:R}, disabled roof {exposed.X:R} linear red."));

            Vector3 Sample(VulkanDdaGrid grid, Vector3[] colors) =>
                Assert.Single(VulkanDdaRayTracer.SampleOneBounce(backend, grid, [origin], colors, lamp, 512, 8)).NegativeY;
        }
        var diagnostics = backend.Diagnostics;
        Assert.True(diagnostics.Errors == 0 && diagnostics.Warnings == 0, string.Join(Environment.NewLine, diagnostics.Messages));
        Assert.Equal(diagnostics.BuffersCreated, diagnostics.BuffersReleased);
        Assert.Equal(diagnostics.AllocationsCreated, diagnostics.AllocationsReleased);
    }
}
