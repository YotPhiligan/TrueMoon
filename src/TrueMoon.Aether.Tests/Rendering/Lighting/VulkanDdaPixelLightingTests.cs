using System.Numerics;
using System.Runtime.InteropServices;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

public sealed class VulkanDdaPixelLightingTests
{
    [Fact]
    public void MaskOrderPreservesTiesAndOpaqueSlotsAcrossFrames()
    {
        var order = new VulkanMaskOrder();
        order.Begin(7);
        order.Add(1, new(Vector3.Zero, Vector3.One), Matrix4x4.Identity);
        order.Add(3, new(Vector3.Zero, Vector3.Zero), Matrix4x4.Identity);
        order.Add(5, new(Vector3.Zero, Vector3.Zero), Matrix4x4.Identity);
        Assert.Equal(3, order.Sort());
        Assert.Equal(new[] { 0, 3, 2, 5, 4, 1, 6 }, Enumerable.Range(0, 7).Select(i => order[i]));
        order.Begin(6);
        Assert.Equal(0, order.Sort());
        Assert.Equal(Enumerable.Range(0, 6), Enumerable.Range(0, 6).Select(i => order[i]));
    }

    [Fact]
    public void ReprojectionCountsTheSharedBoundsOfMovedMaterialSlotsOnce()
    {
        var oldBounds = new RenderBounds(new(-3, 0, 0), new(-2, 2, 1));
        var nextBounds = new RenderBounds(new(-2, 0, 0), new(-1, 2, 1));
        var previous = Enumerable.Range(0, 18)
            .Select(slot => new RenderGiRange(default, Matrix4x4.Identity, oldBounds, default,
                new MeshSlot(Guid.Empty, (uint)slot * 3, 3), Vector3.One)).ToArray();
        var current = previous.Select(range => range with
        {
            World = Matrix4x4.CreateTranslation(1, 0, 0),
            Bounds = nextBounds
        }).ToArray();

        Assert.True(VulkanDdaSnapshotLighting.TryGetShadowDirtyBounds(previous, current, out var changed));
        Assert.Equal(new RenderBounds(oldBounds.Minimum, nextBounds.Maximum), Assert.Single(changed));
    }

    [Fact]
    public void ReprojectionPayloadKeepsPreviousMatricesAndOnlyChangedOccluderBounds()
    {
        var original = new RenderGiRange(default, Matrix4x4.Identity, new(new(-3, 0, 0), new(-2, 2, 1)), default, default, Vector3.One);
        var staticRange = original with { Bounds = new(new(2, 0, 0), new(3, 2, 1)) };
        var moving = original with { World = Matrix4x4.CreateTranslation(1, 0, 0), Bounds = new(new(-2, 0, 0), new(-1, 2, 1)) };
        Assert.True(VulkanDdaSnapshotLighting.TryGetShadowDirtyBounds([original, staticRange], [moving, staticRange], out var changed));
        Assert.Equal(new RenderBounds(new(-3, 0, 0), new(-1, 2, 1)), Assert.Single(changed));
        Assert.False(VulkanDdaSnapshotLighting.TryGetShadowDirtyBounds([original], [moving, staticRange], out _));

        var previous = Matrix4x4.CreateTranslation(-.5f, .25f, 4f);
        Assert.True(Matrix4x4.Invert(previous, out var inverse));
        var grid = new VulkanDdaGrid([]);
        var words = VulkanDdaPixelLighting.Pack(grid, [], [], Matrix4x4.Identity, Matrix4x4.Identity, 1.75f,
            shadowHistory: 0x10304, reprojection: new(previous, inverse, changed));
        var config = (int)words[11];
        var offset = (int)words[config + 26];
        Assert.Equal(0x10304u, words[config + 25]);
        Assert.Equal(previous, MatrixAt(offset));
        Assert.Equal(inverse, MatrixAt(offset + 16));
        Assert.Equal(1u, words[offset + 32]);
        Assert.Equal(new[] { -3f, 0, 0, -1, 2, 1 }, words[(offset + 33)..].Select(BitConverter.UInt32BitsToSingle));

        Matrix4x4 MatrixAt(int at) => MemoryMarshal.Read<Matrix4x4>(MemoryMarshal.AsBytes(words.AsSpan(at, 16)));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Pack_PreservesProjectionFacingAndAllSixProbeLobes(bool perspective, bool useNeighborhood)
    {
        var camera = Matrix4x4.CreateRotationY(.5f) * Matrix4x4.CreateTranslation(3, 5, 7);
        Assert.True(Matrix4x4.Invert(camera, out var view));
        var projection = perspective ? Matrix4x4.CreatePerspectiveFieldOfView(1, 2, .1f, 50)
            : Matrix4x4.CreateOrthographic(8, 4, .1f, 50);
        var matrix = view * projection;
        Vector3[] positions = [new(1, 2, 3), new(4, 5, 6)];
        var vector = new Vector3(.1f, .2f, .3f);
        var irradiance = new DdaProbeIrradiance(vector, vector * 2, vector * 3, vector * 4, vector * 5, vector * 6);
        var geometry = new VulkanDdaGrid([new(Vector3.Zero, Vector3.UnitX, Vector3.UnitY, 0)]);
        var neighborhood = useNeighborhood ? new VulkanDdaProbeNeighborhood(positions, 1.75f) : null;
        var packed = VulkanDdaPixelLighting.Pack(geometry, positions, [default, irradiance], matrix, camera, 1.75f, neighborhood);
        Assert.Equal(2u, packed[10]);
        var config = checked((int)packed[11]);
        Assert.Equal(matrix, MemoryMarshal.Read<Matrix4x4>(MemoryMarshal.AsBytes(packed.AsSpan(config, 16))));
        Assert.Equal(perspective ? camera.Translation : new(camera.M31, camera.M32, camera.M33), Read(config + 16));
        Assert.Equal(perspective ? 1u : 0u, packed[config + 19]);
        Assert.Equal(1.75f, BitConverter.UInt32BitsToSingle(packed[config + 20]));
        Assert.All(packed.AsSpan(config + 29, 6).ToArray(), value => Assert.Equal(0u, value));
        var first = config + 35;
        Assert.Equal(positions[0], Read(first));
        Assert.All(packed.AsSpan(first + 3, 18).ToArray(), value => Assert.Equal(0u, value));
        var second = first + 21;
        Assert.Equal(positions[1], Read(second));
        for (var direction = 1; direction <= 6; direction++)
            Assert.Equal(vector * direction, Read(second + direction * 3));
        var afterProbes = second + 21;
        if (neighborhood == null)
        {
            Assert.Equal(0u, packed[config + 21]);
            Assert.Equal(afterProbes, packed.Length);
        }
        else
        {
            Assert.Equal((uint)afterProbes, packed[config + 21]);
            Assert.Equal(neighborhood.Words.ToArray(), packed.AsSpan(afterProbes).ToArray());
        }

        Vector3 Read(int offset) => new(BitConverter.UInt32BitsToSingle(packed[offset]),
            BitConverter.UInt32BitsToSingle(packed[offset + 1]), BitConverter.UInt32BitsToSingle(packed[offset + 2]));
    }

    [Fact]
    public void PackKeepsPointLightsAfterTheProbePayloadAndCellMasks()
    {
        var grid = new VulkanDdaGrid([new(Vector3.Zero, Vector3.UnitX, Vector3.UnitY, 0)]);
        Vector3[] probes = [new(.5f, 1, 0)];
        var neighborhood = new VulkanDdaProbeNeighborhood(probes, 1.75f);
        DdaPointLight[] lamps = [new(new(1, 2, 3), new(4, 5, 6)), new(new(7, 8, 9), new(10, 11, 12), .5f, 4)];
        var packed = VulkanDdaPixelLighting.Pack(grid, probes, [default], Matrix4x4.Identity, Matrix4x4.Identity,
            1.75f, neighborhood, lamps, DdaLightingView.Direct, shadowHistory: 0x304);
        var config = checked((int)packed[11]);
        var cellOffset = checked((int)packed[config + 21]);
        var lightOffset = checked((int)packed[config + 23]);
        Assert.Equal(2u, packed[config + 22]);
        Assert.Equal((uint)DdaLightingView.Direct, packed[config + 24]);
        Assert.Equal(0x304u, packed[config + 25]);
        Assert.Equal(cellOffset + neighborhood.Words.Length, lightOffset);
        Assert.Equal(neighborhood.Words.ToArray(), packed.AsSpan(cellOffset, neighborhood.Words.Length).ToArray());
        Assert.Equal(new[] { 1f, 2, 3, 4, 5, 6, 0, 0, 7, 8, 9, 10, 11, 12, .5f, 16 },
            packed.AsSpan(lightOffset).ToArray().Select(BitConverter.UInt32BitsToSingle));
    }

    [Theory]
    [InlineData(32, 1)]
    [InlineData(33, 2)]
    [InlineData(64, 2)]
    [InlineData(65, 3)]
    [InlineData(96, 3)]
    [InlineData(97, 4)]
    [InlineData(128, 4)]
    public void PackKeepsAllLightsAndClearsEveryGpuClusterMaskWord(int count, int masksPerCell)
    {
        var geometry = new VulkanDdaGrid([]);
        var lamps = Enumerable.Range(0, count)
            .Select(index => new DdaPointLight(new(index, 2, 3), Vector3.One)).ToArray();
        var clusters = new VulkanDdaGpuLightGrid(33, 17, 32);
        var packed = VulkanDdaPixelLighting.Pack(geometry, [], [], Matrix4x4.Identity, Matrix4x4.Identity, 1.75f,
            directLights: lamps, gpuGrid: clusters);

        var config = (int)packed[11];
        var lightOffset = (int)packed[config + 23];
        var listOffset = (int)packed[config + 28];
        Assert.Equal((uint)count, packed[config + 22]);
        Assert.Equal(lightOffset + count * 8, listOffset);
        Assert.Equal(count - 1f, BitConverter.UInt32BitsToSingle(packed[lightOffset + (count - 1) * 8]));
        Assert.Equal(new uint[] { 3, 2, 32, 33, 17, (uint)masksPerCell }, packed[listOffset..(listOffset + 6)]);
        var masks = packed[(listOffset + 6)..];
        Assert.Equal(3 * 2 * 32 * masksPerCell, masks.Length);
        Assert.All(masks, value => Assert.Equal(0u, value));
    }

    [Fact]
    public void PackReservesDisjointWordAlignedCompactListsForEveryPartialTile()
    {
        var geometry = new VulkanDdaGrid([]);
        var lamps = new DdaPointLight[128];
        var grid = new VulkanDdaGpuLightGrid(257, 65, 1, Compact: true);
        var packed = VulkanDdaPixelLighting.Pack(geometry, [], [], Matrix4x4.Identity, Matrix4x4.Identity, 1.75f,
            directLights: lamps, gpuGrid: grid);

        const int tiles = 17 * 5;
        var offset = (int)packed[(int)packed[11] + 28];
        Assert.Equal(2, grid.CompactionGroups);
        Assert.Equal(new uint[] { 17, 5, 1, 257, 65, 4 }, packed[offset..(offset + 6)]);
        var scratch = packed[(offset + 6)..];
        Assert.Equal(tiles * 4 + 1 + tiles * 2 + tiles * 32, scratch.Length);
        Assert.All(scratch, value => Assert.Equal(0u, value));
    }

    [Fact]
    public void PackRejectsBenchmarkLightOverflow()
    {
        var geometry = new VulkanDdaGrid([]);
        var lamps = new DdaPointLight[129];
        Assert.Throws<ArgumentOutOfRangeException>(() => VulkanDdaPixelLighting.Pack(geometry, [], [],
            Matrix4x4.Identity, Matrix4x4.Identity, 1.75f, directLights: lamps, gpuGrid: new(33, 17, 1)));
    }

    [Fact]
    public void LightTilesKeepBothSidesOfScreenTileBoundariesAndDropOffscreenLights()
    {
        DdaPointLight[] lamps = [new(new(-.5f, -.5f, .5f), Vector3.One), new(new(.5f, .5f, .5f), Vector3.One),
            new(new(3, 3, .5f), Vector3.One)];
        var packed = VulkanDdaPixelLighting.Pack(new VulkanDdaGrid([]), [], [], Matrix4x4.Identity, Matrix4x4.Identity,
            1.75f, directLights: lamps, lightRange: .125f, tiles: new VulkanDdaLightTiles(64, 32));
        var config = (int)packed[11];
        var tileOffset = (int)packed[config + 27];
        var lightOffset = (int)packed[config + 23];
        Assert.Equal(.015625f, BitConverter.UInt32BitsToSingle(packed[lightOffset + 7]));
        Assert.Equal(new uint[] { 4, 1, 1, 0, 0, 0, 0, 2, 2 }, packed[tileOffset..]);
    }

    [Fact]
    public void LightTilesKeepCameraPlaneIntersectionsForEveryPartialTile()
    {
        var tiles = new VulkanDdaLightTiles(33, 17);
        var words = new uint[tiles.WordCount];
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(1, 1, .1f, 20);
        tiles.Pack(words, projection, [new(Vector3.Zero, Vector3.One)], .5f);
        Assert.Equal(new uint[] { 3, 1, 1, 1, 1, 1, 1 }, words);
    }

    [Fact]
    public void ReceiverCellsKeepAllInRangeProbesInOrderAcrossCellFaces()
    {
        const float radius = 1.75f;
        Vector3[] positions = [new(-3.75f, .4f, -.8f), new(-1.5f, .4f, 0), new(-.1f, 0, -.8f),
            new(.4f, 1.6f, .95f), new(1.75f, -.25f, .5f), new(5, 1, 0)];
        var neighborhood = new VulkanDdaProbeNeighborhood(positions, radius);
        Assert.True(neighborhood.MaxCandidates < positions.Length);
        Assert.Empty(Candidates(neighborhood, new(50, -50, 50)));

        foreach (var x in Enumerable.Range(-6, 14))
            foreach (var dx in new[] { -.001f, 0, .001f, .6f })
                foreach (var y in new[] { -.99f, -.3f, 0, 1.01f, 2f })
                    foreach (var z in new[] { -1.25f, -.999f, 0, .99f, 1.001f })
                        Check(new(x + dx, y, z));

        void Check(Vector3 receiver)
        {
            var actual = Candidates(neighborhood, receiver);
            Assert.Equal(actual.Order().Distinct(), actual);
            Assert.All(actual, candidate => Assert.InRange(candidate, 0, positions.Length - 1));
            var expected = Enumerable.Range(0, positions.Length)
                .Where(probe => Vector3.DistanceSquared(positions[probe], receiver) < radius * radius);
            Assert.Equal(expected, actual.Where(probe => Vector3.DistanceSquared(positions[probe], receiver) < radius * radius));
        }
    }

    [Fact]
    public void DistantProbeClustersUseBoundedCellsAndKeepTheirOwnCandidates()
    {
        Vector3[] positions = [new(-3999.25f, -3999.25f, -3999.25f), new(4000.75f, 4000.75f, 4000.75f)];
        var neighborhood = new VulkanDdaProbeNeighborhood(positions, 1.75f);
        Assert.Equal(new[] { 0 }, Candidates(neighborhood, positions[0] + Vector3.One));
        Assert.Equal(new[] { 1 }, Candidates(neighborhood, positions[1] - Vector3.One));
        Assert.Empty(Candidates(neighborhood, Vector3.Zero));
        Assert.InRange(neighborhood.Words.Length, 8, 262_200);
    }

    [Fact]
    public void ReceiverCellEnumeratesProbeIdsAcrossMaskWords()
    {
        var positions = Enumerable.Repeat(new Vector3(20, 1, 0), 70).ToArray();
        int[] near = [0, 31, 32, 63, 64, 69];
        foreach (var index in near) positions[index] = new(-1, .5f, 0);
        var neighborhood = new VulkanDdaProbeNeighborhood(positions, 1.75f);
        Assert.Equal(near, Candidates(neighborhood, positions[0]));
        Assert.Equal(3u, neighborhood.Words[7]);
    }

    [Fact]
    public void AutomaticLookupUsesTheDensestCellTouchedByTheDraw()
    {
        var sparse = new Vector3(-6, .5f, 0);
        var dense = new Vector3(4, .5f, 0);
        var positions = Enumerable.Repeat(new Vector3(20, .5f, 0), 256).ToArray();
        Array.Fill(positions, sparse, 0, 32);
        Array.Fill(positions, dense, 32, 33);
        var neighborhood = new VulkanDdaProbeNeighborhood(positions, 1.75f);
        var smallLayout = new VulkanDdaProbeNeighborhood(positions[32..95], 1.75f);

        Assert.True(neighborhood.PrefersCells(new(sparse, sparse)));
        Assert.False(neighborhood.PrefersCells(new(dense, dense)));
        Assert.False(neighborhood.PrefersCells(new(sparse, dense)));
        Assert.True(neighborhood.PrefersCells(new(new(-20), new(-15))));
        Assert.False(smallLayout.PrefersCells(new(new(-20), new(-15))));
    }

    private static int[] Candidates(VulkanDdaProbeNeighborhood neighborhood, Vector3 receiver)
    {
        Span<int> indices = stackalloc int[VulkanDdaProbes.MaximumProbes];
        var count = neighborhood.GetCandidates(receiver, indices);
        return indices[..count].ToArray();
    }
}
