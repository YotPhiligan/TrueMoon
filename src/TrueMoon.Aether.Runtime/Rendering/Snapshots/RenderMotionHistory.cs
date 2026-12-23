using System.Numerics;
using TrueMoon.Aether.Ecs;
using TrueMoon.Aether.Ecs.Rendering;
using TrueMoon.Aether.Ecs.Transforms;
using TrueMoon.Aether.Runtime.Ecs;

namespace TrueMoon.Aether.Runtime.Rendering.Snapshots;

// Lives under RuntimeMeshRenderHost's capture gate. Never retain a World,
// a mesh resource, or a reference to a submitted frame in the motion history.
internal sealed class RenderMotionHistory
{
    private sealed record Endpoint(ulong Tick, EntityHandle Camera, ulong Revision, Matrix4x4 Eye,
        CameraCutaway? Cutaway, Dictionary<EntityHandle, Matrix4x4> Parts);
    private Endpoint? _previous, _current;

    internal void Reset() => _previous = _current = null;

    internal RenderPose? Sample(RenderSceneSource source, ulong tick, float phase)
    {
        var camera = source.Camera.Entity;
        if (source.MotionTargets.IsDefaultOrEmpty || camera == default)
        {
            Reset();
            return null;
        }
        if (source.MotionTargets.Length > 256 || !float.IsFinite(source.MaximumMotionStep) ||
            source.MaximumMotionStep <= 0 || source.OrbitHeight is { } y && !float.IsFinite(y))
            throw new InvalidDataException("Invalid motion targets or camera orbit.");
        if (_current == null || _current.Tick != tick || _current.Camera != camera || _current.Revision != source.CameraRevision)
        {
            var world = source.World;
            var parts = new Dictionary<EntityHandle, Matrix4x4>(source.MotionTargets.Length);
            foreach (var entity in source.MotionTargets)
            {
                if (world.IsAlive(entity) && world.TryGetComponent<MeshRenderer>(entity, out var mesh) && mesh.Enabled &&
                    world.TryGetComponent<WorldTransform>(entity, out var transform) && transform.Tick == tick)
                    parts[entity] = transform.Matrix;
            }
            _previous = _current;
            _current = new(tick, camera, source.CameraRevision, world.GetComponent<WorldTransform>(camera).Matrix,
                world.TryGetComponent<CameraCutaway>(camera, out var target) ? target : null, parts);
        }
        if (phase >= 1 || _previous is not { } a || a.Tick >= tick || tick - a.Tick != 1 ||
            a.Camera != camera || a.Revision != source.CameraRevision) return null;
        var b = _current;
        var eye = Blend(a.Eye, b.Eye, phase, source.MaximumMotionStep, source.OrbitHeight);
        Dictionary<EntityHandle, Matrix4x4>? changes = null;
        foreach (var (entity, current) in b.Parts)
        {
            if (!a.Parts.TryGetValue(entity, out var old) || old == current) continue;
            var pose = Blend(old, current, phase, source.MaximumMotionStep);
            if (pose != current) (changes ??= new())[entity] = pose;
        }
        CameraCutaway? cutaway = null;
        if (a.Cutaway is { } first && b.Cutaway is { } last && first != last &&
            Vector3.Distance(first.Center, last.Center) <= source.MaximumMotionStep)
            cutaway = last with { Center = Vector3.Lerp(first.Center, last.Center, phase) };
        return changes == null && eye == b.Eye && cutaway == null ? null : new(eye, cutaway, changes);
    }

    internal static Matrix4x4 Blend(Matrix4x4 a, Matrix4x4 b, float t, float step, float? plane = null)
    {
        if (t >= 1 || a == b) return b;
        var destination = b;
        var x = a.Translation;
        var y = b.Translation;
        a.Translation = b.Translation = Vector3.Zero;
        if (a == b)
        {
            b.Translation = Vector3.Distance(x, y) <= step ? Vector3.Lerp(x, y, t) : y;
            return b;
        }
        // Preserve the optical pivot during an orbit. Lerp of the camera's
        // world position alone would move it along a chord through the scene.
        var radius = 0f;
        if (plane is { } height && MathF.Abs(a.M32) > .0001f && MathF.Abs(b.M32) > .0001f)
        {
            var ra = (x.Y - height) / a.M32;
            var rb = (y.Y - height) / b.M32;
            x -= ra * new Vector3(a.M31, a.M32, a.M33);
            y -= rb * new Vector3(b.M31, b.M32, b.M33);
            radius = float.Lerp(ra, rb, t);
        }
        if (Vector3.Distance(x, y) > step || !Matrix4x4.Decompose(a, out var sa, out var qa, out _) ||
            !Matrix4x4.Decompose(b, out var sb, out var qb, out _) || Vector3.DistanceSquared(sa, sb) > 1e-8f ||
            MathF.Abs(Quaternion.Dot(qa, qb)) < .9f)
            return destination;
        var result = Matrix4x4.CreateScale(sb) * Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(Quaternion.Slerp(qa, qb, t)));
        result.Translation = Vector3.Lerp(x, y, t) + radius * new Vector3(result.M31, result.M32, result.M33);
        return result;
    }
}

internal sealed class RenderPose(Matrix4x4 eye, CameraCutaway? cutaway, Dictionary<EntityHandle, Matrix4x4>? parts)
{
    internal Matrix4x4 Eye => eye;
    internal CameraCutaway? Cutaway => cutaway;
    internal int EstimatedBytes => 192 + (parts?.Count ?? 0) * 160;
    internal Matrix4x4 Resolve(EntityHandle entity, Matrix4x4 current) =>
        parts != null && parts.TryGetValue(entity, out var pose) ? pose : current;
}
