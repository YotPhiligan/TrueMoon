using System.Numerics;
using TrueMoon.Aether.Rendering;

namespace TrueMoon.Aether.Runtime.Ecs.Rendering;

// Row-vector camera, Vulkan clip depth 0..w. Default accepts all bounds.
internal readonly record struct Frustum(Vector4 Left, Vector4 Right, Vector4 Bottom, Vector4 Top, Vector4 Near, Vector4 Far)
{
    internal static Frustum From(Matrix4x4 viewProjection)
    {
        var m = Matrix4x4.Transpose(viewProjection);
        var x = new Vector4(m.M11, m.M12, m.M13, m.M14);
        var y = new Vector4(m.M21, m.M22, m.M23, m.M24);
        var z = new Vector4(m.M31, m.M32, m.M33, m.M34);
        var w = new Vector4(m.M41, m.M42, m.M43, m.M44);
        return new(w + x, w - x, w + y, w - y, z, w - z);
    }

    internal bool Intersects(RenderBounds bounds) => this == default ||
        (Inside(Left, bounds) && Inside(Right, bounds) && Inside(Bottom, bounds) &&
         Inside(Top, bounds) && Inside(Near, bounds) && Inside(Far, bounds));

    private static bool Inside(Vector4 plane, RenderBounds bounds)
    {
        // Keep touching boxes and a relative rounding margin at large world coordinates.
        float x = plane.X * (plane.X >= 0 ? bounds.Maximum.X : bounds.Minimum.X);
        float y = plane.Y * (plane.Y >= 0 ? bounds.Maximum.Y : bounds.Minimum.Y);
        float z = plane.Z * (plane.Z >= 0 ? bounds.Maximum.Z : bounds.Minimum.Z);
        float margin = 1e-5f * (1 + MathF.Abs(x) + MathF.Abs(y) + MathF.Abs(z) + MathF.Abs(plane.W));
        return x + y + z + plane.W >= -margin;
    }
}
