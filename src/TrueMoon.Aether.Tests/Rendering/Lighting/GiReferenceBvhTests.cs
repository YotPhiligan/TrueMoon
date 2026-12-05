using System.Numerics;
using TrueMoon.Aether.Rendering;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

public sealed class GiReferenceBvhTests
{
    private const double DistanceTolerance = 1e-6;
    private const float NormalTolerance = 1e-6f;

    private static readonly Dictionary<string, (GiRayScene Scene, GiReferenceBvh Bvh)> Scenes =
        GiRayCorpus.Scenes.ToDictionary(scene => scene.Name, scene => (scene, new GiReferenceBvh(scene.Triangles.AsSpan())));

    public static IEnumerable<object[]> ControlRayIds()
    {
        foreach (var scene in GiRayCorpus.Scenes)
            foreach (var ray in scene.Rays)
                yield return [scene.Name, ray.Name];
    }

    [Theory]
    [MemberData(nameof(ControlRayIds))]
    public void ControlRay_MatchesAnalyticExpectation(string sceneName, string rayName)
    {
        var (scene, bvh) = Scenes[sceneName];
        var ray = scene.Rays.Single(item => item.Name == rayName);
        var result = bvh.Trace(ray.Ray, ray.MinimumDistance);

        if (ray.Expected is not { } expected)
        {
            Assert.Null(result);
            return;
        }

        var hit = Assert.IsType<GiHit>(result);
        Assert.Equal(expected.Material, hit.Material);
        Assert.InRange(Math.Abs(expected.Distance - hit.Distance), 0, DistanceTolerance);
        Assert.InRange(Vector3.Distance(expected.Normal, hit.Normal), 0, NormalTolerance);
        if (expected.TriangleIndex is { } triangleIndex) Assert.Equal(triangleIndex, hit.TriangleIndex);
    }

    [Fact]
    public void SharedEdgeAcrossLeaves_ChoosesLowestOriginalIndex()
    {
        GiTriangle right = new(new(0, -1, 0), new(0, 1, 0), new(2, 0, 0), 9);
        GiTriangle left = new(new(0, 1, 0), new(0, -1, 0), new(-2, 0, 0), 8);
        var bvh = new GiReferenceBvh([right, left, Offset(right, -8), Offset(right, -6), Offset(right, 6), Offset(right, 8)]);

        var hit = Assert.IsType<GiHit>(bvh.Trace(new(new(0, 0, -2), Vector3.UnitZ, 2)));
        Assert.Equal(new GiHit(2, -Vector3.UnitZ, 9, 0), hit);

        static GiTriangle Offset(GiTriangle triangle, float x)
        {
            var offset = new Vector3(x, 0, 0);
            return new(triangle.A + offset, triangle.B + offset, triangle.C + offset, triangle.Material);
        }
    }

    [Fact]
    public void MultiBoxHierarchy_AgreesWithIndependentAnalyticCubeIntersections()
    {
        Vector3[] boxOrigins = [new(-2, 0, 1), new(0, 1, 0), new(0, 1, 3), new(2, 0, 1), new(2, 2, 2)];
        var triangles = new List<GiTriangle>();
        for (var index = 0; index < boxOrigins.Length; index++)
            GiRayCorpus.AddBox(triangles, boxOrigins[index], boxOrigins[index] + Vector3.One, index + 1);
        var bvh = new GiReferenceBvh(triangles.ToArray());

        var random = new Random(8018);
        var hitCount = 0;
        var missCount = 0;
        for (var index = 0; index < 512; index++)
        {
            var origin = new Vector3(random.NextSingle() * 8 - 4, random.NextSingle() * 5 - 1, -3);
            var direction = new Vector3(random.NextSingle() - .5f, random.NextSingle() - .5f, 1);
            var ray = new Ray3(origin, direction, 3 + random.NextSingle() * 7);
            double? nearest = null;
            var material = 0;
            for (var box = 0; box < boxOrigins.Length; box++)
            {
                var world = Matrix4x4.CreateTranslation(boxOrigins[box] + new Vector3(.5f));
                Assert.True(ray.TryIntersectUnitCube(world, out var distance));
                if (distance is not { } candidate || nearest is { } previous && candidate >= previous) continue;
                nearest = candidate;
                material = box + 1;
            }

            var result = bvh.Trace(ray);
            if (nearest is { } expected)
            {
                var hit = Assert.IsType<GiHit>(result);
                Assert.Equal(material, hit.Material);
                Assert.InRange(Math.Abs(expected - hit.Distance), 0, DistanceTolerance);
                hitCount++;
            }
            else
            {
                Assert.Null(result);
                missCount++;
            }
        }

        Assert.True(hitCount > 0);
        Assert.True(missCount > 0);
    }

    [Fact]
    public void EmptyAndDegenerateGeometry_Misses()
    {
        var ray = new Ray3(new(.5f, 0, -1), Vector3.UnitZ, 2);
        Assert.Null(new GiReferenceBvh([]).Trace(ray));
        Assert.Null(new GiReferenceBvh([new(Vector3.Zero, Vector3.UnitX, new(2, 0, 0), 1)]).Trace(ray));
        Assert.Null(new GiReferenceBvh([new(Vector3.Zero, new(1, 2, 3), new(2, 4, 6), 1)])
            .Trace(new(new(-2, 0, -4), new(3, 2, 7), 10)));
    }

    [Fact]
    public void Build_RejectsNonFiniteVertex()
    {
        Assert.Throws<ArgumentException>("triangles", () => new GiReferenceBvh(
            [new(new(float.NaN, 0, 0), Vector3.UnitX, Vector3.UnitY, 1)]));
    }

    [Fact]
    public void Build_CopiesInputTriangles()
    {
        GiTriangle[] triangles = [new(Vector3.Zero, Vector3.UnitY, Vector3.UnitX, 7)];
        var bvh = new GiReferenceBvh(triangles);
        triangles[0] = default;

        var hit = Assert.IsType<GiHit>(bvh.Trace(new(new(.25f, .25f, -1), Vector3.UnitZ, 2)));
        Assert.Equal(new GiHit(1, -Vector3.UnitZ, 7, 0), hit);
    }

    [Fact]
    public void Trace_RejectsInvalidRayAndInterval()
    {
        var bvh = new GiReferenceBvh([]);
        var ray = new Ray3(Vector3.Zero, Vector3.UnitX, 1);

        Assert.Throws<ArgumentOutOfRangeException>("ray", () => bvh.Trace(default));
        Assert.Throws<ArgumentOutOfRangeException>("minimumDistance", () => bvh.Trace(ray, double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>("minimumDistance", () => bvh.Trace(ray, -.1));
        Assert.Throws<ArgumentOutOfRangeException>("minimumDistance", () => bvh.Trace(ray, Math.BitIncrement(1)));
    }
}
