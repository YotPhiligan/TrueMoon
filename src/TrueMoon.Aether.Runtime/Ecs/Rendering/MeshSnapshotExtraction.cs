using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using TrueMoon.Aether.Ecs;
using TrueMoon.Aether.Ecs.Rendering;
using TrueMoon.Aether.Ecs.Transforms;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Resources;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;
using TrueMoon.Aether.Scenes;

namespace TrueMoon.Aether.Runtime.Ecs.Rendering;

// Called only at an externally serialized completed-transform boundary. No World access continues after an await.
internal static class MeshSnapshotExtraction
{
    internal const int HeaderBytes = 256;
    internal readonly record struct Plan(int Count, bool CaptureGiGeometry, int GiCount, int LightCount, long Bytes,
        Matrix4x4 Camera, Matrix4x4 ViewProjection, uint Layers, Vector3 ClearColorSrgb);

    internal static Plan Prepare(World world, ulong tick, RenderContentManifest content, RenderViewConfiguration view,
        RenderSnapshotOptions limits, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(world.IsDisposed, world);
        ResourceGuard.Require(!world.IsFaulted, RenderResourceError.Closed, "World is faulted.");
        ResourceGuard.Require(world.EntityCount <= 10000, RenderResourceError.LimitExceeded, "Snapshot profile admits at most10000logical entities.");
        var (camera, projection, layers, clearColor) = ProjectCamera(world, tick, view);
        var count = 0; var giCount = 0; var renderers = 0;
        world.Query<MeshRenderer>().ForEach((EntityHandle entity, in MeshRenderer value) =>
        {
            token.ThrowIfCancellationRequested();
            ResourceGuard.Require(++renderers <= RenderWorldBinding.MaximumRenderers, RenderResourceError.LimitExceeded, "Renderer count exceeds the snapshot profile.");
            var row = Validate(world, entity, value, tick, content);
            if (!value.Enabled) return;
            if (limits.CaptureGiGeometry)
            {
                giCount = checked(giCount + row.Mesh.Slots.Length);
                ResourceGuard.Require(giCount <= 4096, RenderResourceError.LimitExceeded, "GI geometry range admission exhausted.");
            }
            if ((value.Layers & layers) == 0) return;
            count = checked(count + row.Mesh.Slots.Length);
            ResourceGuard.Require(count <= limits.MaximumDrawRanges, RenderResourceError.LimitExceeded, "Draw range admission exhausted; truncation is forbidden.");
        });
        var lightCount = 0;
        if (limits.CaptureGiGeometry)
        {
            var maximumLights = limits.ExtendedDirectLights ? RenderPointLight.MaximumBenchmarkLights : RenderPointLight.MaximumActiveLights;
            world.Query<PointLight>().ForEach((EntityHandle entity, in PointLight value) =>
            {
                token.ThrowIfCancellationRequested();
                if (!TryReadLight(world, entity, value, tick, out _)) return;
                ResourceGuard.Require(++lightCount <= maximumLights, RenderResourceError.LimitExceeded,
                    "The lighting profile exceeded its active point light limit.");
            });
        }
        var bytes = checked(HeaderBytes + (long)count * Unsafe.SizeOf<RenderDrawRange>() +
            (long)giCount * Unsafe.SizeOf<RenderGiRange>() + (long)lightCount * Unsafe.SizeOf<RenderPointLight>());
        ResourceGuard.Require(bytes <= limits.MaximumPayloadBytes, RenderResourceError.LimitExceeded, "Snapshot payload admission exhausted.");
        token.ThrowIfCancellationRequested(); return new(count, limits.CaptureGiGeometry, giCount, lightCount, bytes, camera, projection, layers, clearColor);
    }

    private static (Matrix4x4 World, Matrix4x4 ViewProjection, uint Layers, Vector3 ClearColor)
        ProjectCamera(World world, ulong tick, RenderViewConfiguration view)
    {
        var source = view.Camera;
        if (source.Entity == default)
        {
            var settings = source.ExternalSettings;
            return (source.ExternalWorld, settings.CreateViewProjection(source.ExternalWorld, view.Width, view.Height),
                settings.Layers, settings.ClearColorSrgb);
        }

        ResourceGuard.Require(source.ExternalWorld == default && source.ExternalSettings == default && world.IsAlive(source.Entity),
            RenderResourceError.InvalidIdentity, "Camera source is ambiguous or stale.");
        if (world.TryGetComponent<OrthographicCamera>(source.Entity, out var orthographicSettings))
        {
            ContentValidation.Require(!world.HasComponent<PerspectiveCamera>(source.Entity), RenderContentError.InvalidCamera,
                "A camera entity must have exactly one projection.");
            var pose = Transform(world, source.Entity, tick).Matrix;
            return (pose, orthographicSettings.CreateViewProjection(pose, view.Width, view.Height),
                orthographicSettings.Layers, orthographicSettings.ClearColorSrgb);
        }
        var perspectiveSettings = world.GetComponent<PerspectiveCamera>(source.Entity);
        var perspectivePose = Transform(world, source.Entity, tick).Matrix;
        return (perspectivePose, perspectiveSettings.CreateViewProjection(perspectivePose, view.Width, view.Height),
            perspectiveSettings.Layers, perspectiveSettings.ClearColorSrgb);
    }

    internal static RenderSnapshotData Capture(Plan plan, Guid viewId, RenderResourceIdentity identity, World world,
        SceneId scene, long sourceRevision, ulong tick, ulong sequence, ulong deviceGeneration,
        RenderSnapshotResources resources, RenderViewConfiguration view, CancellationToken token)
    {
        var draws = new RenderDrawRange[plan.Count]; var count = 0;
        var giGeometry = new RenderGiRange[plan.GiCount]; var giCount = 0;
        world.Query<MeshRenderer>().ForEach((EntityHandle entity, in MeshRenderer value) =>
        {
            token.ThrowIfCancellationRequested(); var row = Validate(world, entity, value, tick, resources.Manifest);
            if (!value.Enabled) return;
            var visible = (value.Layers & plan.Layers) != 0;
            if (!visible && !plan.CaptureGiGeometry) return;
            var handle = visible ? resources.Handle(value.Mesh) : default;
            for (var i = 0; i < row.Mesh.Slots.Length; i++)
            {
                var materialKey = row.Bindings.Bindings[i].Material;
                var material = (OpaqueUnlitMaterialDefinition)resources.Manifest.Resolve(materialKey).Definition;
                var color = material.EffectiveLinearColor(value.TintLinear, value.TintEnabled);
                var slot = row.Mesh.Slots[i];
                if (visible)
                {
                    ResourceGuard.Require(count < draws.Length, RenderResourceError.Conflict, "World changed between extraction passes.");
                    draws[count++] = new(entity, row.World.Matrix, row.Bounds, value.Mesh, value.Bindings, materialKey, handle, slot, color);
                }
                if (plan.CaptureGiGeometry)
                {
                    ResourceGuard.Require(giCount < giGeometry.Length, RenderResourceError.Conflict, "GI geometry changed between extraction passes.");
                    giGeometry[giCount++] = new(entity, row.World.Matrix, row.Bounds, value.Mesh, slot, color);
                }
            }
        });
        ResourceGuard.Require(count == draws.Length, RenderResourceError.Conflict, "World changed between extraction passes.");
        ResourceGuard.Require(giCount == giGeometry.Length, RenderResourceError.Conflict, "GI geometry changed between extraction passes.");
        Array.Sort(draws, static (left, right) =>
        {
            var entity = left.Entity.Index.CompareTo(right.Entity.Index);
            return entity == 0 ? left.Slot.FirstIndex.CompareTo(right.Slot.FirstIndex) : entity;
        });
        Array.Sort(giGeometry, static (left, right) =>
        {
            var entity = left.Entity.Index.CompareTo(right.Entity.Index);
            return entity == 0 ? left.Slot.FirstIndex.CompareTo(right.Slot.FirstIndex) : entity;
        });
        var lights = new RenderPointLight[plan.LightCount];
        if (plan.CaptureGiGeometry)
        {
            var lightCount = 0;
            world.Query<PointLight>().ForEach((EntityHandle entity, in PointLight value) =>
            {
                token.ThrowIfCancellationRequested();
                if (!TryReadLight(world, entity, value, tick, out var light)) return;
                ResourceGuard.Require(lightCount < lights.Length, RenderResourceError.Conflict, "GI lights changed between extraction passes.");
                lights[lightCount++] = light;
            });
            ResourceGuard.Require(lightCount == lights.Length, RenderResourceError.Conflict, "GI lights changed between extraction passes.");
            Array.Sort(lights, static (left, right) => left.Entity.Index.CompareTo(right.Entity.Index));
        }
        token.ThrowIfCancellationRequested();
        return new(viewId, identity, scene, sourceRevision, tick, sequence, resources.BindingRevision, deviceGeneration, resources.Manifest.Digest,
            view, plan.Camera, plan.ViewProjection, plan.ClearColorSrgb, ImmutableCollectionsMarshal.AsImmutableArray(draws), plan.Bytes,
            ImmutableCollectionsMarshal.AsImmutableArray(giGeometry), ImmutableCollectionsMarshal.AsImmutableArray(lights));
    }

    private static bool TryReadLight(World world, EntityHandle entity, PointLight value, ulong tick, out RenderPointLight light)
    {
        value.Validate();
        var intensity = value.ColorLinear * value.Intensity;
        light = default;
        if (!value.Enabled || intensity == Vector3.Zero) return false;
        var position = Transform(world, entity, tick).Matrix.Translation;
        light = new(entity, position, intensity, value.ShadowRadius, value.InfluenceRadius);
        return true;
    }

    private static (MeshDefinition Mesh, MaterialBindingSetDefinition Bindings, WorldTransform World, RenderBounds Bounds)
        Validate(World world, EntityHandle entity, MeshRenderer value, ulong tick, RenderContentManifest content)
    {
        value.Validate(content);
        ContentValidation.Require(!world.HasComponent<PrimitiveAppearance>(entity), RenderContentError.InvalidComponent, "Primitive Appearance and MeshRenderer are ambiguous.");
        var transform = Transform(world, entity, tick);
        var mesh = (MeshDefinition)content.Resolve(value.Mesh).Definition;
        var bindings = (MaterialBindingSetDefinition)content.Resolve(value.Bindings).Definition;
        var bounds = mesh.Bounds.Transform(transform.Matrix);
        return (mesh, bindings, transform, bounds);
    }
    private static WorldTransform Transform(World world, EntityHandle entity, ulong tick)
    {
        ContentValidation.Require(world.TryGetComponent<WorldTransform>(entity, out var value) && value.Tick == tick,
            RenderContentError.InvalidComponent, "Required current-tick WorldTransform is missing.");
        return value;
    }
}
