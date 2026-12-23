using System.Numerics;
using Silk.NET.Vulkan;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Aether.Tests.Rendering.Resources;
using Xunit;
using Xunit.Abstractions;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

public sealed class VulkanDdaTheoryAttribute : TheoryAttribute
{
    public VulkanDdaTheoryAttribute()
    {
        if (Environment.GetEnvironmentVariable("TRUEMOON_AETHER_TEST_VULKAN_DDA") != "1")
            Skip = "Enable TRUEMOON_AETHER_TEST_VULKAN_DDA=1 on a Vulkan compute host.";
    }
}

public sealed class VulkanDdaComparisonTests(ITestOutputHelper output)
{
    private static readonly Dictionary<string, Lazy<Task<SceneHits>>> Scenes = GiRayCorpus.Scenes.ToDictionary(
        scene => scene.Name, scene => new Lazy<Task<SceneHits>>(() => TraceAsync(scene)));

    [VulkanDdaTheory]
    [MemberData(nameof(GiReferenceBvhTests.ControlRayIds), MemberType = typeof(GiReferenceBvhTests))]
    public async Task ControlRay_MatchesCpuBvh(string sceneName, string rayName)
    {
        var scene = await Scenes[sceneName].Value;
        output.WriteLine($"Vulkan device {scene.Diagnostics.DeviceName}. Validation enabled {scene.Diagnostics.ValidationEnabled}.");
        var (actual, expected) = scene.Hits[rayName];
        if (expected is not { } hit)
        {
            Assert.Null(actual);
            return;
        }

        var gpu = Assert.IsType<DdaHit>(actual);
        Assert.InRange(Math.Abs(hit.Distance - gpu.Distance), 0, 1e-6);
        Assert.InRange(Vector3.Distance(hit.Normal, gpu.Normal), 0, 1e-6f);
        Assert.Equal(hit.Material, gpu.Material);
        Assert.Equal(hit.TriangleIndex, gpu.TriangleIndex);
    }

    [VulkanDdaTheory]
    [InlineData(68288)]
    public async Task OnlyHitBeyondSixteenBitIndexMatchesCpuBvh(int count)
    {
        GiTriangle offRay = new(new(2, 0, 0), new(3, 0, 0), new(2, 1, 0), 1);
        GiTriangle target = new(Vector3.Zero, Vector3.UnitX, Vector3.UnitY, 7);
        var scene = await TraceAsync(new("Dense",
            [.. Enumerable.Repeat(offRay, count - 1), target],
            [new("Last", new(new(.25f, .25f, 1), -Vector3.UnitZ, 2), 0, null)]));
        var (actual, expected) = scene.Hits["Last"];
        var cpu = Assert.IsType<GiHit>(expected);
        var gpu = Assert.IsType<DdaHit>(actual);
        Assert.Equal(count - 1, cpu.TriangleIndex);
        Assert.Equal(cpu.TriangleIndex, gpu.TriangleIndex);
        Assert.Equal(cpu.Material, gpu.Material);
        Assert.Equal(cpu.Distance, gpu.Distance);
    }

    private static async Task<SceneHits> TraceAsync(GiRayScene scene)
    {
        var triangles = scene.Triangles.Select(triangle => new DdaTriangle(triangle.A, triangle.B, triangle.C, triangle.Material)).ToArray();
        var rays = scene.Rays.Select(ray => new DdaRay(ray.Ray, ray.MinimumDistance)).ToArray();
        var grid = new VulkanDdaGrid(triangles);
        var oracle = new GiReferenceBvh(scene.Triangles.AsSpan());
        var validation = Environment.GetEnvironmentVariable("TRUEMOON_AETHER_TEST_VULKAN_DDA_VALIDATION") == "1";
        var request = ResourceTestFixture.Request(ResourceTestFixture.Content()) with { EnableValidation = validation };
        var backend = new VulkanRenderResourceBackend(request, QueueFlags.ComputeBit);
        DdaHit?[] traced;
        await using (backend) traced = VulkanDdaRayTracer.Trace(backend, grid, rays);
        var diagnostics = backend.Diagnostics;
        Assert.Equal(validation, diagnostics.ValidationEnabled);
        Assert.True(diagnostics.Errors == 0 && diagnostics.Warnings == 0, string.Join(Environment.NewLine, diagnostics.Messages));
        Assert.Equal(1, diagnostics.DevicesCreated);
        Assert.Equal(diagnostics.DevicesCreated, diagnostics.DevicesReleased);
        Assert.Equal(1, diagnostics.BuffersCreated);
        Assert.Equal(diagnostics.BuffersCreated, diagnostics.BuffersReleased);
        Assert.Equal(1, diagnostics.AllocationsCreated);
        Assert.Equal(diagnostics.AllocationsCreated, diagnostics.AllocationsReleased);

        var hits = new Dictionary<string, (DdaHit?, GiHit?)>();
        for (var index = 0; index < rays.Length; index++)
            hits.Add(scene.Rays[index].Name, (traced[index], oracle.Trace(rays[index].Segment, rays[index].MinimumDistance)));
        return new(hits, diagnostics);
    }

    private sealed record SceneHits(Dictionary<string, (DdaHit? Actual, GiHit? Expected)> Hits, VulkanResourceDiagnostics Diagnostics);
}
