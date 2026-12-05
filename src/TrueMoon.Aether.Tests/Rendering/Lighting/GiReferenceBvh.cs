using System.Numerics;
using TrueMoon.Aether.Rendering;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

internal readonly record struct GiTriangle(Vector3 A, Vector3 B, Vector3 C, int Material)
{
    internal RenderBounds Bounds => new(Vector3.Min(A, Vector3.Min(B, C)), Vector3.Max(A, Vector3.Max(B, C)));
}

internal readonly record struct GiHit(double Distance, Vector3 Normal, int Material, int TriangleIndex);

// Test oracle over world-space triangles. Triangle IDs are the original input indices.
internal sealed class GiReferenceBvh
{
    private readonly Primitive[] _primitives;
    private readonly Node? _root;

    internal GiReferenceBvh(ReadOnlySpan<GiTriangle> triangles)
    {
        _primitives = new Primitive[triangles.Length];
        for (var index = 0; index < triangles.Length; index++)
        {
            var triangle = triangles[index];
            if (!IsFinite(triangle.A) || !IsFinite(triangle.B) || !IsFinite(triangle.C))
                throw new ArgumentException("Triangle vertices must be finite.", nameof(triangles));
            _primitives[index] = new(triangle, triangle.Bounds, Normal(triangle), index);
        }

        if (_primitives.Length > 0) _root = Build(0, _primitives.Length);
    }

    // Both endpoints are inclusive. Equal distances choose the smallest input index.
    internal GiHit? Trace(Ray3 ray, double minimumDistance = 0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(ray.MaximumDistance, 0d, nameof(ray));
        if (!double.IsFinite(minimumDistance) || minimumDistance < 0 || minimumDistance > ray.MaximumDistance)
            throw new ArgumentOutOfRangeException(nameof(minimumDistance));

        GiHit? hit = null;
        if (_root is { } root) Visit(root, new ProjectedRay(ray), minimumDistance, ref hit);
        return hit;
    }

    private Node Build(int start, int count)
    {
        var first = _primitives[start].Bounds;
        var minimum = first.Minimum;
        var maximum = first.Maximum;
        for (var index = start + 1; index < start + count; index++)
        {
            var bounds = _primitives[index].Bounds;
            minimum = Vector3.Min(minimum, bounds.Minimum);
            maximum = Vector3.Max(maximum, bounds.Maximum);
        }

        var nodeBounds = new RenderBounds(minimum, maximum);
        if (count <= 4) return new(nodeBounds, start, count);

        var axis = LargestAxis(maximum - minimum);
        Array.Sort(_primitives, start, count, Comparer<Primitive>.Create((left, right) =>
        {
            var leftCenter = (double)left.Bounds.Minimum[axis] + left.Bounds.Maximum[axis];
            var rightCenter = (double)right.Bounds.Minimum[axis] + right.Bounds.Maximum[axis];
            var order = leftCenter.CompareTo(rightCenter);
            return order == 0 ? left.Index.CompareTo(right.Index) : order;
        }));
        var leftCount = count / 2;
        return new(nodeBounds, start, count, Build(start, leftCount), Build(start + leftCount, count - leftCount));
    }

    private void Visit(Node node, ProjectedRay ray, double minimum, ref GiHit? hit)
    {
        if (!IntersectsBounds(node.Bounds, ray.WorldRay, minimum, hit?.Distance ?? ray.WorldRay.MaximumDistance)) return;
        if (node.Left is { } left)
        {
            Visit(left, ray, minimum, ref hit);
            Visit(node.Right!, ray, minimum, ref hit);
            return;
        }

        for (var index = node.Start; index < node.Start + node.Count; index++)
        {
            var primitive = _primitives[index];
            if (primitive.Normal == Vector3.Zero) continue;
            var maximum = hit?.Distance ?? ray.WorldRay.MaximumDistance;
            if (!ray.TryIntersect(primitive.Triangle, minimum, maximum, out var distance)) continue;
            if (hit is { } previous && distance == previous.Distance && primitive.Index >= previous.TriangleIndex) continue;
            hit = new(distance, primitive.Normal, primitive.Triangle.Material, primitive.Index);
        }
    }

    private static bool IntersectsBounds(RenderBounds bounds, Ray3 ray, double near, double far)
    {
        for (var axis = 0; axis < 3; axis++)
        {
            var origin = (double)ray.Origin[axis];
            var direction = (double)ray.Direction[axis];
            var lower = bounds.Minimum[axis];
            var upper = bounds.Maximum[axis];
            if (direction == 0)
            {
                if (origin < lower || origin > upper) return false;
                continue;
            }

            var first = (lower - origin) / direction;
            var last = (upper - origin) / direction;
            // Pad the broad phase so slab rounding cannot decide a shared-edge tie.
            const double roundoff = 1.7763568394002505e-15;
            var entry = Math.Min(first, last);
            var exit = Math.Max(first, last);
            near = Math.Max(near, entry - Math.Abs(entry) * roundoff);
            far = Math.Min(far, exit + Math.Abs(exit) * roundoff);
            if (near > far) return false;
        }

        return true;
    }

    private static int LargestAxis(Vector3 value)
    {
        if (value.X >= value.Y && value.X >= value.Z) return 0;
        return value.Y >= value.Z ? 1 : 2;
    }

    private static bool IsFinite(Vector3 point) => float.IsFinite(point.X) && float.IsFinite(point.Y) && float.IsFinite(point.Z);

    private static Vector3 Normal(GiTriangle triangle)
    {
        var ax = (double)triangle.B.X - triangle.A.X;
        var ay = (double)triangle.B.Y - triangle.A.Y;
        var az = (double)triangle.B.Z - triangle.A.Z;
        var bx = (double)triangle.C.X - triangle.A.X;
        var by = (double)triangle.C.Y - triangle.A.Y;
        var bz = (double)triangle.C.Z - triangle.A.Z;
        var x = ay * bz - az * by;
        var y = az * bx - ax * bz;
        var z = ax * by - ay * bx;
        var length = Math.Sqrt(x * x + y * y + z * z);
        if (length == 0) return Vector3.Zero;
        return new((float)(x / length), (float)(y / length), (float)(z / length));
    }

    private readonly record struct Primitive(GiTriangle Triangle, RenderBounds Bounds, Vector3 Normal, int Index);
    private sealed record Node(RenderBounds Bounds, int Start, int Count, Node? Left = null, Node? Right = null);

    // Project vertices into the ray's coordinate system so adjacent triangles use the same edge test.
    // https://www.pbr-book.org/4ed/Shapes/Triangle_Meshes
    private readonly struct ProjectedRay
    {
        internal readonly Ray3 WorldRay;
        private readonly int _xAxis;
        private readonly int _yAxis;
        private readonly int _zAxis;
        private readonly double _shearX;
        private readonly double _shearY;
        private readonly double _depthScale;

        internal ProjectedRay(Ray3 ray)
        {
            WorldRay = ray;
            _zAxis = LargestAxis(Vector3.Abs(ray.Direction));
            _xAxis = (_zAxis + 1) % 3;
            _yAxis = (_zAxis + 2) % 3;
            _depthScale = 1d / ray.Direction[_zAxis];
            _shearX = ray.Direction[_xAxis] * _depthScale;
            _shearY = ray.Direction[_yAxis] * _depthScale;
        }

        internal bool TryIntersect(GiTriangle triangle, double minimum, double maximum, out double distance)
        {
            var a = Project(triangle.A);
            var b = Project(triangle.B);
            var c = Project(triangle.C);
            var edgeA = b.X * c.Y - b.Y * c.X;
            var edgeB = c.X * a.Y - c.Y * a.X;
            var edgeC = a.X * b.Y - a.Y * b.X;
            var area = edgeA + edgeB + edgeC;
            distance = default;
            if (area == 0 ||
                (edgeA < 0 || edgeB < 0 || edgeC < 0) && (edgeA > 0 || edgeB > 0 || edgeC > 0)) return false;

            distance = (edgeA * a.Z + edgeB * b.Z + edgeC * c.Z) / area;
            return distance >= minimum && distance <= maximum;
        }

        private (double X, double Y, double Z) Project(Vector3 point)
        {
            var x = (double)point[_xAxis] - WorldRay.Origin[_xAxis];
            var y = (double)point[_yAxis] - WorldRay.Origin[_yAxis];
            var z = (double)point[_zAxis] - WorldRay.Origin[_zAxis];
            return (x - _shearX * z, y - _shearY * z, z * _depthScale);
        }
    }
}
