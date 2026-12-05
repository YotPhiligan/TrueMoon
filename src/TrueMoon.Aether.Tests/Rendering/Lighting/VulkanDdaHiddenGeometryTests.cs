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
