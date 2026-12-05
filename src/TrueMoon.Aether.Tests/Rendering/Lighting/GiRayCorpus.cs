using System.Collections.Immutable;
using System.Numerics;
using TrueMoon.Aether.Rendering;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

internal sealed record GiRayScene(string Name, ImmutableArray<GiTriangle> Triangles, ImmutableArray<GiRayCase> Rays);
internal sealed record GiRayCase(string Name, Ray3 Ray, double MinimumDistance, GiExpectedHit? Expected);
internal readonly record struct GiExpectedHit(double Distance, Vector3 Normal, int Material, int? TriangleIndex = null);

internal static class GiRayCorpus
{
    private const int Stone = 1;
    private const int Wood = 2;
    private const int Plaster = 3;
    private const int Metal = 4;
    private const int Earth = 5;

    private static readonly Vector3 Forward = Vector3.UnitZ;
    private static readonly Vector3 Down = -Vector3.UnitY;

    internal static ImmutableArray<GiRayScene> Scenes { get; } =
        [Cubes(), Stairs(), Slopes(), Doorway(closed: false), Doorway(closed: true), Overhang()];

    private static GiRayScene Cubes()
    {
        var triangles = new List<GiTriangle>();
        AddBox(triangles, Vector3.Zero, Vector3.One, Stone);
        AddBox(triangles, new(0, 0, 3), new(1, 1, 4), Metal);

        return new("Cubes", [.. triangles],
        [
            Hit("NearestOfTwo", new(.25f, .5f, -2), Forward, 2, -Forward, Stone),
            Hit("ReverseDirection", new(.25f, .5f, 6), -Forward, 2, Forward, Metal),
            Hit("OriginInside", new(.25f, .5f, .5f), Forward, .5, Forward, Stone),
            Hit("ObliqueFace", new(-.5f, .25f, -2), new(1, 0, 2), Math.Sqrt(5), -Forward, Stone),
            Hit("SharedFaceDiagonal", new(.5f, .5f, -2), Forward, 2, -Forward, Stone, triangle: 2),
            Hit("ParallelOnBoundary", new(0, .25f, -2), Forward, 2, -Forward, Stone),
            Miss("ParallelOutsideBoundary", new(MathF.BitDecrement(0), .25f, -2), Forward),
            Hit("FarEndpointInclusive", new(.25f, .5f, -2), Forward, 2, -Forward, Stone, maximum: 2),
            Miss("JustBeforeFarEndpoint", new(.25f, .5f, -2), Forward, maximum: Math.BitDecrement(2)),
            Hit("NearEndpointInclusive", new(.25f, .5f, -2), Forward, 2, -Forward, Stone, minimum: 2),
            Hit("SurfaceOriginInclusive", new(.25f, .5f, 0), Forward, 0, -Forward, Stone),
            Hit("NearBiasFindsExit", new(.25f, .5f, 0), Forward, 1, Forward, Stone, minimum: .001),
        ]);
    }

    private static GiRayScene Stairs()
    {
        var triangles = new List<GiTriangle>();
        for (var step = 0; step < 4; step++)
            AddBox(triangles, new(0, 0, step), new(1, (step + 1) * .25f, step + 1), Stone);

        return new("Stairs", [.. triangles],
        [
            Hit("QuarterTread", new(.25f, 2, .5f), Down, 1.75, -Down, Stone),
            Hit("HalfTread", new(.25f, 2, 1.5f), Down, 1.5, -Down, Stone),
            Hit("ThreeQuarterTread", new(.25f, 2, 2.5f), Down, 1.25, -Down, Stone),
            Hit("TopTread", new(.25f, 2, 3.5f), Down, 1, -Down, Stone),
            Hit("RiserBeyondLowerTreads", new(.25f, .625f, -1), Forward, 3, -Forward, Stone),
            Miss("AboveAllTreads", new(.25f, 1.125f, -1), Forward),
        ]);
    }

    private static GiRayScene Slopes()
    {
        var triangles = new List<GiTriangle>();
        AddBlock(triangles, Vector3.Zero, new(1, 2, 1), new(1, 2, 2, 1), Earth);
        AddBlock(triangles, new(2, 0, 0), new(3, 2, 1), new(1, 1, 2, 1), Earth);
        AddBlock(triangles, new(4, 0, 0), new(5, 2, 1), new(2, 1, 2, 1), Earth);

        var facesEast = Vector3.Normalize(new(-1, 1, 0));
        var facesSouth = Vector3.Normalize(new(0, 1, -1));
        var diagonalA = Vector3.Normalize(new(-1, 1, 1));
        var diagonalB = Vector3.Normalize(new(1, 1, -1));
        return new("Slopes", [.. triangles],
        [
            Hit("StraightTop", new(.25f, 3, .5f), Down, 1.75, facesEast, Earth),
            Hit("StraightSide", new(.75f, 1.5f, -1), Forward, 1, -Forward, Earth),
            Miss("EmptyPartOfStraightBounds", new(.25f, 1.5f, -1), Forward),
            Hit("CornerEastFace", new(2.25f, 3, .75f), Down, 1.75, facesEast, Earth),
            Hit("CornerSouthFace", new(2.75f, 3, .25f), Down, 1.75, facesSouth, Earth),
            Hit("DiagonalFirstFace", new(4.25f, 3, .75f), Down, 1.5, diagonalA, Earth),
            Hit("DiagonalSecondFace", new(4.75f, 3, .25f), Down, 1.5, diagonalB, Earth),
            Hit("DiagonalRidgeTie", new(4.5f, 3, .5f), Down, 1, diagonalA, Earth, triangle: 24),
        ]);
    }

    private static GiRayScene Doorway(bool closed)
    {
        var triangles = new List<GiTriangle>();
        AddBox(triangles, Vector3.Zero, new(1, 3, .25f), Plaster);
        AddBox(triangles, new(2, 0, 0), new(3, 3, .25f), Plaster);
        AddBox(triangles, new(1, 2, 0), new(2, 3, .25f), Plaster);
        AddBox(triangles, new(1, 0, 3), new(2, 2, 3.25f), Metal);
        var throughOpening = new Vector3(1.5f, 1, -1);
        if (closed)
        {
            AddBox(triangles, new(1, 0, .125f), new(2, 2, .25f), Wood);
            return new("DoorwayClosed", [.. triangles],
            [
                Hit("PanelBlocksOpening", throughOpening, Forward, 1.125, -Forward, Wood),
                Hit("PanelFromInside", new(1.5f, 1, 2), -Forward, 1.75, Forward, Wood),
            ]);
        }

        return new("DoorwayOpen", [.. triangles],
        [
            Hit("OpeningReachesBackWall", throughOpening, Forward, 4, -Forward, Metal),
            Miss("ClearThroughOpening", throughOpening, Forward, maximum: 3),
            Hit("ThinWallAtJamb", new(.75f, 1, -1), Forward, 1, -Forward, Plaster),
            Hit("LintelAboveOpening", new(1.5f, 2.25f, -1), Forward, 1, -Forward, Plaster),
        ]);
    }

    private static GiRayScene Overhang()
    {
        var triangles = new List<GiTriangle>();
        AddBox(triangles, new(0, -1, 0), new(2, 0, 3), Earth);
        AddBox(triangles, new(0, 2, 0), new(2, 2.5f, 2), Stone);
        AddBox(triangles, new(0, 1, 2), new(2, 2, 2.25f), Stone);

        return new("Overhang", [.. triangles],
        [
            Miss("ClearUnderShelfAndLowBeam", new(.75f, .5f, -1), Forward),
            Hit("ShelfUnderside", new(.75f, .75f, .5f), -Down, 1.25, Down, Stone),
            Hit("GroundUnderShelf", new(.75f, .75f, .5f), Down, .75, -Down, Earth),
            Hit("LowBeamBeyondShelf", new(.75f, 1.5f, -1), Forward, 3, -Forward, Stone),
            Hit("ShelfFrontAboveClearance", new(.75f, 2.125f, -1), Forward, 1, -Forward, Stone),
        ]);
    }

    private static GiRayCase Hit(string name, Vector3 origin, Vector3 direction, double distance, Vector3 normal, int material,
        double maximum = 10, double minimum = 0, int? triangle = null) =>
        new(name, new(origin, direction, maximum), minimum, new GiExpectedHit(distance, normal, material, triangle));

    private static GiRayCase Miss(string name, Vector3 origin, Vector3 direction, double maximum = 10) =>
        new(name, new(origin, direction, maximum), 0, null);

    internal static void AddBox(List<GiTriangle> triangles, Vector3 minimum, Vector3 maximum, int material) =>
        AddBlock(triangles, minimum, maximum, new Vector4(maximum.Y), material);

    // Same top-face diagonal as the Tales block meshes, with outward winding on every face.
    private static void AddBlock(List<GiTriangle> triangles, Vector3 minimum, Vector3 maximum, Vector4 heights, int material)
    {
        var a = new Vector3(minimum.X, heights.X, minimum.Z);
        var b = new Vector3(maximum.X, heights.Y, minimum.Z);
        var c = new Vector3(maximum.X, heights.Z, maximum.Z);
        var d = new Vector3(minimum.X, heights.W, maximum.Z);
        var e = minimum;
        var f = new Vector3(maximum.X, minimum.Y, minimum.Z);
        var g = new Vector3(maximum.X, minimum.Y, maximum.Z);
        var h = new Vector3(minimum.X, minimum.Y, maximum.Z);

        AddQuad(a, d, c, b);
        AddQuad(a, b, f, e);
        AddQuad(b, c, g, f);
        AddQuad(c, d, h, g);
        AddQuad(d, a, e, h);
        AddQuad(e, f, g, h);

        void AddQuad(Vector3 first, Vector3 second, Vector3 third, Vector3 fourth)
        {
            triangles.Add(new(first, second, third, material));
            triangles.Add(new(first, third, fourth, material));
        }
    }
}
