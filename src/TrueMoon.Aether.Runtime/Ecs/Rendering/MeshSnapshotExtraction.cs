using System.Collections.Immutable;
using TrueMoon.Aether.Runtime.Execution;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using TrueMoon.Aether.Ecs;
using TrueMoon.Aether.Ecs.Rendering;
using TrueMoon.Aether.Ecs.Transforms;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Resources;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;
using TrueMoon.Aether.Scenes;

namespace TrueMoon.Aether.Runtime.Ecs.Rendering;

// Called only at an externally serialized completed-transform boundary. No World access continues after an await.
internal static class MeshSnapshotExtraction
{
    internal const int HeaderBytes = 256;

    // View-owned scratch contains only copied values. No World, leases or material references survive a call.
    internal sealed class Scratch
    {
        internal Row[] Rows = [];
        internal readonly Dictionary<RenderAssetKey, RenderResourceHandle> Handles = new();
    }

    internal struct Row
    {
        internal EntityHandle Entity;
        internal MeshRenderer Value;
        internal MeshVertexOverrides Vertices;
        internal Matrix4x4 Matrix;
        internal MeshFade Fade;
        internal float Rim;
        internal MeshSkyVisibility Sky;
        internal RenderBounds Bounds;
        internal int Slots, DrawStart, ShadowStart, VertexSet;
        internal bool Visible;
        internal RenderResourceHandle Handle;
    }

    internal readonly record struct Plan(int Renderers, int Count, int GiCount, int VertexCount, long Bytes,
        Matrix4x4 Camera, Matrix4x4 ViewProjection, Vector3 ClearColorSrgb, SceneEnvironment? Environment,
        CameraCutaway? Cutaway, RenderPointLight[] Lights, ImmutableArray<DirectionalLight> Directions);

    internal static Plan Prepare(Scratch scratch, World world, ulong tick, RenderContentManifest content,
        RenderViewConfiguration view, RenderSnapshotOptions limits, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(world.IsDisposed, world);
        ResourceGuard.Require(!world.IsFaulted, RenderResourceError.Closed, "World is faulted.");
        ResourceGuard.Require(world.EntityCount <= 10000, RenderResourceError.LimitExceeded, "Snapshot profile admits at most10000logical entities.");
        var (camera, projection, layers, clearColor) = ProjectCamera(world, tick, view);
        CameraCutaway? cutaway = null;
        if (view.Camera.Entity != default && world.TryGetComponent<CameraCutaway>(view.Camera.Entity, out var target))
        {
            target.Validate();
            cutaway = view.Pose?.Cutaway ?? target;
        }
        var frustum = limits.FrustumCulling ? Frustum.From(projection) : default;
        var renderers = 0;
        var capacity = Math.Min(world.EntityCount, RenderWorldBinding.MaximumRenderers);
        if (scratch.Rows.Length < capacity)
            scratch.Rows = new Row[Math.Min(RenderWorldBinding.MaximumRenderers, Math.Max(capacity, scratch.Rows.Length * 2))];
        var rows = scratch.Rows;
        world.Query<MeshRenderer>().ForEach((EntityHandle entity, in MeshRenderer value) =>
        {
            token.ThrowIfCancellationRequested();
            ResourceGuard.Require(renderers < rows.Length, RenderResourceError.LimitExceeded, "Renderer count exceeds the snapshot profile.");
            ContentValidation.Require(!world.HasComponent<PrimitiveAppearance>(entity), RenderContentError.InvalidComponent, "Primitive Appearance and MeshRenderer are ambiguous.");
            var matrix = Transform(world, entity, tick).Matrix;
            ref var row = ref rows[renderers++];
            row.Entity = entity;
            row.Value = value;
            world.TryGetComponent(entity, out row.Vertices);
            row.Matrix = view.Pose?.Resolve(entity, matrix) ?? matrix;
            world.TryGetComponent(entity, out row.Fade);
            world.TryGetComponent(entity, out row.Sky);
            row.Rim = world.TryGetComponent<MeshBoxRim>(entity, out var rim) ? rim.Strength : 0;
        });
        var lights = new List<RenderPointLight>();
        SceneEnvironment? environment = null;
        if (limits.CaptureGiGeometry)
        {
            world.Query<SceneEnvironment>().ForEach((EntityHandle _, in SceneEnvironment value) =>
            {
                ResourceGuard.Require(!environment.HasValue, RenderResourceError.Conflict, "Only one scene environment is allowed.");
                environment = value;
            });
            var maximumLights = limits.ExtendedDirectLights ? RenderPointLight.MaximumBenchmarkLights : RenderPointLight.MaximumActiveLights;
            world.Query<PointLight>().ForEach((EntityHandle entity, in PointLight value) =>
            {
                token.ThrowIfCancellationRequested();
                if (!TryReadLight(world, entity, value, tick, view.Pose, out var light)) return;
                ResourceGuard.Require(lights.Count < maximumLights, RenderResourceError.LimitExceeded,
                    "The lighting profile exceeded its active point light limit.");
                lights.Add(light);
            });
        }
        var points = lights.ToArray();
        ImmutableArray<DirectionalLight> directions = default;
        void PrepareLights()
        {
            if (environment is { } sky)
            {
                sky.Validate();
                directions = sky.ResolveDirections();
            }
            Array.Sort(points, static (a, b) => a.Entity.Index.CompareTo(b.Entity.Index));
        }
        FramePreparation.Run(limits.Workers?.Preparation, renderers, (first, end) =>
        {
            for (int i = first; i < end; i++)
            {
                token.ThrowIfCancellationRequested();
                ref var row = ref rows[i];
                ref readonly var value = ref row.Value;
                value.Validate(content);
                ContentValidation.Require(row.Fade.Amount is >= 0 and <= 1, RenderContentError.InvalidComponent, "Invalid mesh fade.");
                ContentValidation.Require(row.Sky.Minimum is >= 0 and <= 1, RenderContentError.InvalidComponent, "Invalid minimum sky visibility.");
                ContentValidation.Require(row.Rim is >= 0 and <= 1, RenderContentError.InvalidComponent, "Invalid box rim strength.");
                var mesh = (MeshDefinition)content.Resolve(value.Mesh).Definition;
                var bounds = mesh.Bounds;
                if (row.Vertices.Count > 0)
                {
                    ContentValidation.Require(row.Vertices.GroupSize > 0
                            ? row.Vertices.Count * row.Vertices.GroupSize == mesh.Vertices.Length
                            : row.Vertices.Count <= mesh.Vertices.Length,
                        RenderContentError.InvalidComponent, "Vertex override count does not match the mesh.");
                    for (int j = 0; j < row.Vertices.Count; j++)
                    {
                        // A contraction stays inside the convex hull of each group and its pivot.
                        var p = row.Vertices.GroupSize > 0 ? row.Vertices.Pivot(j) : row.Vertices.Adjust(j, mesh.Vertices[j]);
                        bounds = new(Vector3.Min(bounds.Minimum, p), Vector3.Max(bounds.Maximum, p));
                    }
                }
                row.Bounds = bounds.Transform(row.Matrix);
                row.Slots = value.Enabled ? mesh.Slots.Length : 0;
                row.Visible = value.Enabled && (value.Layers & layers) != 0 && frustum.Intersects(row.Bounds);
            }
        }, token, environment.HasValue || points.Length > 1 ? PrepareLights : null);

        // A deterministic prefix sum reserves non-overlapping ranges before allocating the payload.
        int count = 0, giCount = 0, vertexCount = 0;
        for (int i = 0; i < renderers; i++)
        {
            ref var row = ref rows[i];
            row.DrawStart = count;
            row.VertexSet = row.Visible && row.Vertices.Count > 0 ? ++vertexCount : 0;
            row.ShadowStart = limits.CaptureGiGeometry && !row.Value.ExcludeFromLightingGeometry ? giCount : -1;
            if (row.Visible) count = checked(count + row.Slots);
            if (row.ShadowStart >= 0) giCount = checked(giCount + row.Slots);
        }
        ResourceGuard.Require(count <= limits.MaximumDrawRanges, RenderResourceError.LimitExceeded, "Draw range admission exhausted; truncation is forbidden.");
        ResourceGuard.Require(giCount <= 4096, RenderResourceError.LimitExceeded, "GI geometry range admission exhausted.");
        var bytes = checked(HeaderBytes + vertexCount * Unsafe.SizeOf<MeshVertexOverrides>() + (directions.IsDefault ? 0 : directions.Length * Unsafe.SizeOf<DirectionalLight>()) + (view.Pose?.EstimatedBytes ?? 0) + (cutaway.HasValue ? Unsafe.SizeOf<CameraCutaway>() : 0) +
            (environment.HasValue ? Unsafe.SizeOf<SceneEnvironment>() : 0) + (long)count * Unsafe.SizeOf<RenderDrawRange>() +
            (long)giCount * Unsafe.SizeOf<RenderGiRange>() + (long)points.Length * Unsafe.SizeOf<RenderPointLight>());
        ResourceGuard.Require(bytes <= limits.MaximumPayloadBytes, RenderResourceError.LimitExceeded, "Snapshot payload admission exhausted.");
        token.ThrowIfCancellationRequested();
        return new(renderers, count, giCount, vertexCount, bytes, camera, projection, clearColor, environment, cutaway, points, directions);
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
            pose = view.Pose?.Eye ?? pose;
            return (pose, orthographicSettings.CreateViewProjection(pose, view.Width, view.Height),
                orthographicSettings.Layers, orthographicSettings.ClearColorSrgb);
        }
        var perspectiveSettings = world.GetComponent<PerspectiveCamera>(source.Entity);
        var perspectivePose = Transform(world, source.Entity, tick).Matrix;
        perspectivePose = view.Pose?.Eye ?? perspectivePose;
        return (perspectivePose, perspectiveSettings.CreateViewProjection(perspectivePose, view.Width, view.Height),
            perspectiveSettings.Layers, perspectiveSettings.ClearColorSrgb);
    }

    internal static RenderSnapshotData Capture(Scratch scratch, Plan plan, Guid viewId, RenderResourceIdentity identity,
        SceneId scene, long sourceRevision, ulong tick, ulong sequence, ulong deviceGeneration,
        RenderSnapshotResources resources, RenderViewConfiguration view, FramePreparation? preparation, CancellationToken token)
    {
        var rows = scratch.Rows;
        var manifest = resources.Manifest;
        var handles = scratch.Handles;
        handles.Clear();
        for (int i = 0; i < plan.Renderers; i++)
        {
            ref var row = ref rows[i];
            if (!row.Visible) continue;
            var key = row.Value.Mesh;
            if (!handles.TryGetValue(key, out row.Handle))
                handles.Add(key, row.Handle = resources.Handle(key));
        }

        var vertexSets = new MeshVertexOverrides[plan.VertexCount];
        var draws = new RenderDrawRange[plan.Count];
        var giGeometry = new RenderGiRange[plan.GiCount];
        FramePreparation.Run(preparation, plan.Renderers, (first, end) =>
        {
            for (int index = first; index < end; index++)
            {
                token.ThrowIfCancellationRequested();
                ref readonly var row = ref rows[index];
                if (row.VertexSet > 0) vertexSets[row.VertexSet - 1] = row.Vertices;
                if (row.Slots == 0 || (!row.Visible && row.ShadowStart < 0)) continue;
                ref readonly var value = ref row.Value;
                var mesh = (MeshDefinition)manifest.Resolve(value.Mesh).Definition;
                var bindings = (MaterialBindingSetDefinition)manifest.Resolve(value.Bindings).Definition;
                for (int i = 0; i < row.Slots; i++)
                {
                    var materialKey = bindings.Bindings[i].Material;
                    var material = (OpaqueMaterialDefinition)manifest.Resolve(materialKey).Definition;
                    var color = material.EffectiveLinearColor(value.TintLinear, value.TintEnabled);
                    var slot = mesh.Slots[i];
                    if (row.Visible)
                        draws[row.DrawStart + i] = new(row.Entity, row.Matrix, row.Bounds, value.Mesh, value.Bindings, materialKey, row.Handle, slot, color)
                        {
                            TextureTransform = value.TextureTransform, Fade = row.Fade.Amount,
                            VertexSet = row.VertexSet, Terrain = value.Terrain, UseCameraCutaway = row.Fade.UseCameraCutaway,
                            MinimumSkyVisibility = row.Sky.Minimum, SkyProbe = row.Sky.Probe, BoxRimStrength = row.Rim
                        };
                    if (row.ShadowStart >= 0)
                        giGeometry[row.ShadowStart + i] = new(row.Entity, row.Matrix, row.Bounds, value.Mesh, slot, color, value.UseRayBounds, row.Vertices);
                }
            }
        }, token);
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
        token.ThrowIfCancellationRequested();
        preparation?.Extracted(plan.Renderers, plan.Count, plan.GiCount, plan.Lights.Length,
            plan.Directions.IsDefault ? 0 : plan.Directions.Length);
        return new(viewId, identity, scene, sourceRevision, tick, sequence, resources.BindingRevision, deviceGeneration, manifest.Digest,
            view, plan.Camera, plan.ViewProjection, plan.ClearColorSrgb, ImmutableCollectionsMarshal.AsImmutableArray(draws), plan.Bytes,
            ImmutableCollectionsMarshal.AsImmutableArray(giGeometry), ImmutableCollectionsMarshal.AsImmutableArray(plan.Lights), plan.Environment, plan.Cutaway)
            { Directions = plan.Directions, VertexSets = ImmutableCollectionsMarshal.AsImmutableArray(vertexSets) };
    }

    private static bool TryReadLight(World world, EntityHandle entity, PointLight value, ulong tick, RenderPose? pose, out RenderPointLight light)
    {
        value.Validate();
        var intensity = value.ColorLinear * value.Intensity;
        light = default;
        if (!value.Enabled || intensity == Vector3.Zero) return false;
        var matrix = Transform(world, entity, tick).Matrix;
        var position = (pose?.Resolve(entity, matrix) ?? matrix).Translation;
        light = new(entity, position, intensity, value.ShadowRadius, value.InfluenceRadius);
        return true;
    }

    private static WorldTransform Transform(World world, EntityHandle entity, ulong tick)
    {
        ContentValidation.Require(world.TryGetComponent<WorldTransform>(entity, out var value) && value.Tick == tick,
            RenderContentError.InvalidComponent, "Required current-tick WorldTransform is missing.");
        return value;
    }
}
