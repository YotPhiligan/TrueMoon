using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using Silk.NET.Vulkan;
using TrueMoon.Aether.Ecs.Rendering;
using TrueMoon.Aether.Ecs.Transforms;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Builds;
using TrueMoon.Aether.Runtime.Ecs.Transforms;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Aether.Runtime.Scenes;
using TrueMoon.Aether.Scenes;
using TrueMoon.Aether.Tests.Ecs.Rendering;
using TrueMoon.Aether.Tests.Rendering.Resources;
using Xunit;
using Xunit.Abstractions;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

public sealed class VulkanDdaTalesFactAttribute : FactAttribute
{
    public VulkanDdaTalesFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("TRUEMOON_AETHER_TEST_VULKAN_DDA") != "1" ||
            string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TRUEMOON_AETHER_TALES_ROUTE_SCENE")))
            Skip = "Supply the Tales route scene and matching build to enable isolated Vulkan timings.";
    }
}

public sealed class VulkanDdaTalesCostTests(ITestOutputHelper output)
{
    [VulkanDdaTalesFact]
    public async Task IsometricRoute_MeasuresCoarseAndRefinedDispatches()
    {
        var scenePath = Environment.GetEnvironmentVariable("TRUEMOON_AETHER_TALES_ROUTE_SCENE")!;
        var buildDirectory = Environment.GetEnvironmentVariable("TRUEMOON_AETHER_TALES_ROUTE_BUILD");
        Assert.False(string.IsNullOrWhiteSpace(buildDirectory));
        var route = Load(scenePath, buildDirectory!);
        var validation = Environment.GetEnvironmentVariable("TRUEMOON_AETHER_TEST_VULKAN_DDA_VALIDATION") == "1";
        List<DdaDispatchMeasurement> measurements = [];
        var backend = new VulkanRenderResourceBackend(
            ResourceTestFixture.Request(ResourceTestFixture.Content()) with { EnableValidation = validation }, QueueFlags.ComputeBit)
        { DdaMeasurements = measurements };
        var options = new DdaProbePlacementOptions(1.25f, .18f, 2.5f, 24);
        const float radius = 1.75f;
        const int repeats = 20;

        await using (backend)
        {
            var geometry = new VulkanDdaGrid(route.Triangles);
            var stations = route.Landmarks.Select((item, index) => Station(backend, geometry, index, item.Bounds)).ToArray();
            var receivers = stations.SelectMany(station => station.Points).ToArray();
            var coarse = VulkanDdaProbePlacement.Place(backend, geometry, options);
            var refined = VulkanDdaProbePlacement.Refine(backend, geometry, coarse, receivers, options, radius, maxAdded: 4);
            var coarsePositions = coarse.Select(probe => probe.Position).ToArray();
            var refinedPositions = refined.Select(probe => probe.Position).ToArray();
            Assert.Equal(24, coarsePositions.Length);
            Assert.InRange(refinedPositions.Length, 24, 28);
            Assert.Equal(5, stations.Length);
            Assert.All(stations, station => Assert.NotEmpty(station.Points));
            output.WriteLine($"Tales Build {route.BuildId}, scene {route.SceneHash}, content {route.ContentHash}, revision {route.Revision}.");
            output.WriteLine($"{route.Triangles.Length} triangles, {route.Albedos.Length} material values, {receivers.Length} surface receivers, probes {coarsePositions.Length} -> {refinedPositions.Length}.");

            // Warm both sizes and every route station before the recorded passes.
            foreach (var station in stations)
            {
                Evaluate("coarse", station, coarsePositions, -1);
                Evaluate("refined", station, refinedPositions, -1);
            }

            for (var index = 0; index < repeats; index++)
            {
                Measure("shared", "grid", -1, index, () => new VulkanDdaGrid(route.Triangles));
                Measure("coarse", "placement", -1, index, () => VulkanDdaProbePlacement.Place(backend, geometry, options));
                Measure("refined", "refinement", -1, index, () => VulkanDdaProbePlacement.Refine(backend, geometry, coarse, receivers, options, radius, 4));
                Measure("coarse", "bounce64", stations[0].Index, index, () => VulkanDdaRayTracer.SampleOneBounce(backend, geometry,
                    coarsePositions, route.Albedos, new DdaPointLight(stations[0].Lamp, new(24)), 64, 12));
                foreach (var station in stations)
                {
                    // Alternate the order so one layout does not always pay the first dispatch cost.
                    if ((index & 1) == 0)
                    {
                        Evaluate("coarse", station, coarsePositions, index);
                        Evaluate("refined", station, refinedPositions, index);
                    }
                    else
                    {
                        Evaluate("refined", station, refinedPositions, index);
                        Evaluate("coarse", station, coarsePositions, index);
                    }
                }
            }

            void Evaluate(string layout, RouteStation station, Vector3[] positions, int index)
            {
                var lamp = new DdaPointLight(station.Lamp, new(24));
                var light = Measure(layout, "bounce", station.Index, index,
                    () => VulkanDdaRayTracer.SampleOneBounce(backend, geometry, positions, route.Albedos, lamp, 512, 12));
                var result = Measure(layout, "visibility", station.Index, index,
                    () => VulkanDdaProbeSampling.Sample(backend, geometry, positions, light, station.Points, radius));
                Assert.Equal(station.Points.Length, result.Length);
                if (index == 0) output.WriteLine($"Station {route.Landmarks[station.Index].Name}, {layout}, covered {result.Count(point => point.VisibleProbes > 0)}/{result.Length}.");
            }

            T Measure<T>(string layout, string stage, int station, int index, Func<T> operation)
            {
                measurements.Clear();
                var begin = Stopwatch.GetTimestamp();
                var result = operation();
                var hostMs = Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
                if (index < 0) return result;

                var gpuMs = measurements.Sum(timing => timing.GpuMilliseconds);
                var submitWaitMs = measurements.Sum(timing => timing.SubmitWaitMilliseconds);
                var peakBuffer = measurements.Count == 0 ? 0 : measurements.Max(timing => timing.BufferBytes);
                var peakAllocation = measurements.Count == 0 ? 0 : measurements.Max(timing => timing.AllocationBytes);
                var invocations = measurements.Sum(timing => (long)timing.Invocations);
                Assert.True(stage == "grid" ? measurements.Count == 0 : gpuMs > 0);
                output.WriteLine(string.Create(CultureInfo.InvariantCulture,
                    $"timing,{layout},{stage},{station},{index},{gpuMs:R},{hostMs:R},{submitWaitMs:R},{invocations},{measurements.Count},{peakBuffer},{peakAllocation}"));
                return result;
            }
        }

        var diagnostics = backend.Diagnostics;
        Assert.Equal(validation, diagnostics.ValidationEnabled);
        Assert.True(diagnostics.Errors == 0 && diagnostics.Warnings == 0, string.Join(Environment.NewLine, diagnostics.Messages));
        Assert.Equal(1, diagnostics.DevicesReleased);
        Assert.Equal(diagnostics.BuffersCreated, diagnostics.BuffersReleased);
        Assert.Equal(diagnostics.AllocationsCreated, diagnostics.AllocationsReleased);
        output.WriteLine($"Vulkan device {diagnostics.DeviceName}. Validation enabled {diagnostics.ValidationEnabled}. Errors {diagnostics.Errors}, warnings {diagnostics.Warnings}.");
    }

    private static RouteInput Load(string scenePath, string buildDirectory)
    {
        var buildBytes = File.ReadAllBytes(Path.Combine(buildDirectory, GameBuildArtifact.ManifestFile));
        var buildId = Convert.ToHexString(SHA256.HashData(buildBytes));
        Assert.Equal(Path.GetFileName(Path.TrimEndingDirectorySeparator(buildDirectory)), buildId);
        using var build = JsonDocument.Parse(buildBytes);
        var payload = File.ReadAllBytes(Path.Combine(buildDirectory, GameBuildArtifact.RenderContentFile));
        var contentHash = Convert.ToHexString(SHA256.HashData(payload));
        Assert.Equal(build.RootElement.GetProperty("Content").GetProperty("Sha256").GetString(), contentHash);
        var content = GameBuildRenderContent.Read(payload, RenderContentHash.Parse(buildId));
        var sceneBytes = File.ReadAllBytes(scenePath);
        var sceneHash = Convert.ToHexString(SHA256.HashData(sceneBytes));
        var resolution = new SceneResolutionService(new Factory<EntityResolver, SceneDocument>(scene => new(scene.Definitions, scene.Schemas)));
        var document = new SceneDocumentCodec(resolution).Decode(sceneBytes);
        Assert.Equal(build.RootElement.GetProperty("SourceRevision").GetInt64(), document.Revision);
        using var scene = MeshRenderingFixture.Loader(content).Load(document);
        using var transforms = new TransformSystem(scene.World);
        transforms.InitializeScene(scene);
        transforms.Update(0);
        var names = document.Entities.ToDictionary(entity => entity.Id, entity => entity.Name);
        var landmarks = new Dictionary<string, RenderBounds>(StringComparer.Ordinal);
        var materials = new Dictionary<Vector3, int>();
        var triangles = new List<DdaTriangle>();
        foreach (var id in scene.Scene.HierarchyOrder)
        {
            var handle = scene.Entities[id];
            if (!scene.World.TryGetComponent<MeshRenderer>(handle, out var renderer) || !renderer.Enabled) continue;
            var mesh = (MeshDefinition)content.Resolve(renderer.Mesh).Definition;
            var bindings = (MaterialBindingSetDefinition)content.Resolve(renderer.Bindings).Definition;
            var world = scene.World.GetComponent<WorldTransform>(handle).Matrix;
            if (names[id] is { } name) landmarks.Add(name, mesh.Bounds.Transform(world));
            var mirrored = world.GetDeterminant() < 0;
            for (var slotIndex = 0; slotIndex < mesh.Slots.Length; slotIndex++)
            {
                var material = (OpaqueUnlitMaterialDefinition)content.Resolve(bindings.Bindings[slotIndex].Material).Definition;
                var albedo = material.EffectiveLinearColor(renderer.TintLinear, renderer.TintEnabled);
                if (!materials.TryGetValue(albedo, out var materialIndex)) materials.Add(albedo, materialIndex = materials.Count);
                var slot = mesh.Slots[slotIndex];
                for (var index = (int)slot.FirstIndex; index < slot.FirstIndex + slot.IndexCount; index += 3)
                {
                    var a = Vector3.Transform(mesh.Vertices[(int)mesh.Indices[index]], world);
                    var b = Vector3.Transform(mesh.Vertices[(int)mesh.Indices[index + 1]], world);
                    var c = Vector3.Transform(mesh.Vertices[(int)mesh.Indices[index + 2]], world);
                    triangles.Add(mirrored ? new(a, c, b, materialIndex) : new(a, b, c, materialIndex));
                }
            }
        }

        string[] route = ["Street foundation", "Step 2", "Ramp", "Porch", "Room foundation"];
        return new(buildId, sceneHash, contentHash, document.Revision, [.. triangles],
            materials.OrderBy(entry => entry.Value).Select(entry => entry.Key).ToArray(), route.Select(name => (name, landmarks[name])).ToArray());
    }

    private static RouteStation Station(VulkanRenderResourceBackend backend, VulkanDdaGrid grid, int station, RenderBounds bounds)
    {
        var center = (bounds.Minimum + bounds.Maximum) * .5f;
        const int side = 5;
        var rays = new DdaRay[side * side];
        for (var z = 0; z < side; z++)
            for (var x = 0; x < side; x++)
            {
                var origin = new Vector3(float.Lerp(bounds.Minimum.X, bounds.Maximum.X, (x + .5f) / side),
                    bounds.Maximum.Y + .08f, float.Lerp(bounds.Minimum.Z, bounds.Maximum.Z, (z + .5f) / side));
                rays[z * side + x] = new(new(origin, -Vector3.UnitY, bounds.Maximum.Y - bounds.Minimum.Y + .18f), 0);
            }

        var hits = VulkanDdaRayTracer.Trace(backend, grid, rays);
        var points = new List<DdaProbeReceiver>();
        for (var index = 0; index < rays.Length; index++)
            if (hits[index] is { } hit && hit.Normal.Y > .2f)
                points.Add(new(rays[index].Segment.Origin - new Vector3(0, hit.Distance, 0), hit.Normal));
        return new(station, new(center.X, bounds.Maximum.Y + .85f, center.Z), [.. points]);
    }

    private sealed record RouteInput(string BuildId, string SceneHash, string ContentHash, long Revision,
        DdaTriangle[] Triangles, Vector3[] Albedos, (string Name, RenderBounds Bounds)[] Landmarks);

    private sealed record RouteStation(int Index, Vector3 Lamp, DdaProbeReceiver[] Points);
}
