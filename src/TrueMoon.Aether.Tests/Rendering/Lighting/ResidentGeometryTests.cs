using System.Numerics;
using System.Runtime.InteropServices;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

public sealed class ResidentGeometryTests
{
    [Fact]
    public void ReorderedStaticRangesKeepPositionsAndPickUpNewMaterialWhileMovingRangeChanges()
    {
        var arena = new VulkanResidentGeometry();
        object oak = new(), fir = new();
        var stable = new uint[30];
        var live = new uint[30];
        var a = new DdaTriangle(Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, 1);
        var b = a with { A = Vector3.One };
        var c = a with { A = Vector3.Zero };
        arena.Write([a,b,c], [oak,null,fir], [1,2,3], new uint[6], stable, live, true);
        DdaTriangle[] frame = [c with { Material = 4 }, a, c];
        var grid = new VulkanDdaGrid(frame);
        var packet = grid.PackGeometry(0, out var tail, resident: true);
        var map = packet.AsSpan((int)packet[7]);
        Assert.Equal(6, tail - (int)packet[7]);
        var stats = arena.Write(frame, [fir,oak,null], [1,2,3], map, stable, live, false);
        Assert.Equal(2, stats.ReusedTriangles);
        Assert.Equal(new uint[] { 0x8000000a,4,0x80000000,1,0,1 }, map.ToArray());
        Assert.Equal(c, MemoryMarshal.Cast<uint,DdaTriangle>(live.AsSpan())[0]);
        Assert.Equal(c, MemoryMarshal.Cast<uint,DdaTriangle>(stable.AsSpan())[1]);
    }

    [Fact]
    public void PhysicalAddressesPreservePacketFlagsBoxPointersAndLogicalInput()
    {
        const uint flags = 0x7fe00000u;
        uint[] packet = new uint[32];
        packet[6] = 13;
        packet[7] = 25;
        packet[11] = 31;
        packet[12] = 3;
        packet[13] = 0x80000010u;
        packet[14] = flags | 1;
        packet[15] = 2;
        packet[16] = flags;
        packet[17] = 3;
        packet[25] = 0x80000000u | ((VulkanResidentGeometry.AddressLimit - 3) * 10u);
        packet[27] = 10;
        packet[29] = 0;
        var original = packet.ToArray();
        var output = new uint[packet.Length];
        Assert.Equal(3, VulkanResidentGeometry.CopyAddressed(packet, output, 1, 2));
        Assert.Equal(original, packet);
        Assert.Equal(0x80000010u, output[13]);
        Assert.Equal(flags | 1, output[14]);
        Assert.Equal(0u, output[15]);
        Assert.Equal(0x7fffffffu, output[16]);
        Assert.Equal(3u, output[17]);
        Assert.Equal(2u, output[24]);
        Assert.Equal(packet[25..], output[25..]);
        packet[25] += 10;
        Assert.Throws<InvalidOperationException>(() => VulkanResidentGeometry.CopyAddressed(packet, output, 1, 2));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(1024, 1)]
    [InlineData(3111, 132)]
    public void PackedUploadMatchesScalarThroughReorderAndResize(int references, int groups)
    {
        var arena = new VulkanResidentGeometry();
        object oak = new(), fir = new();
        var stable = new uint[60];
        var live = new uint[60];
        int boxes = 13 + references, table = boxes + groups * 8 + 5;
        var packet = new uint[table + 14];
        packet[6] = 13;
        packet[7] = (uint)table;
        packet[11] = (uint)table + 12;
        packet[12] = (uint)references;
        packet[^1] = 0xff00ff00u;
        for (int i = 0; i < references; i++)
            packet[13 + i] = ((uint)i << 21 & 0x7fe00000u) | (uint)(i % 6);
        for (int i = 0; i < groups; i++)
        {
            int box = boxes + 8 * i;
            packet[box] = packet[13 + 13 * i];
            packet[13 + 13 * i] = 0x80000000u | (uint)box;
            packet[box + 1] = 13;
            packet[box + 6] = 0xffffffffu;
        }
        foreach (object?[] tokens in new object?[][] { [oak,null,fir], [fir,oak,null], [], [new object(),fir,oak] })
        {
            var stats = arena.Write(new DdaTriangle[6], tokens, tokens.Length == 0 ? [] : [2,4,6],
                packet.AsSpan(table,12), stable, live, false, packed: true);
            uint[] expected = new uint[packet.Length], actual = new uint[packet.Length];
            var original = packet.ToArray();
            VulkanResidentGeometry.CopyAddressed(packet, expected, groups, stats.DynamicTriangles);
            Assert.Equal(references, arena.CopyPacked(packet, actual, groups, stats.DynamicTriangles));
            Assert.Equal(expected, actual);
            Assert.Equal(original, packet);
        }
    }

    [Fact]
    public void UnifiedMapOffsetsLiveVerticesPastStableCapacity()
    {
        var arena = new VulkanResidentGeometry();
        object oak = new();
        var buffer = new uint[50];
        var table = new uint[4];
        var a = new DdaTriangle(Vector3.One, Vector3.UnitX, Vector3.UnitZ, 0);
        var b = a with { A = Vector3.Zero };
        arena.Write([a,b], [oak,null], [1,2], table, buffer.AsSpan(0,40), buffer.AsSpan(40), true, true);
        Assert.Equal(new uint[] { 0,0,40,0 }, table);
        var stats = arena.Write([b,a], [null,oak], [1,2], table, buffer.AsSpan(0,40), buffer.AsSpan(40), false, true);
        Assert.Equal(1, stats.ReusedTriangles);
        Assert.Equal(new uint[] { 40,0,0,0 }, table);
        Assert.Equal(b, MemoryMarshal.Cast<uint,DdaTriangle>(buffer.AsSpan())[4]);
    }

    [Fact]
    public void ExhaustionRepacksBeforePublishingAddressesAndUnsplitFrameUsesLiveStorage()
    {
        object first = new(), second = new();
        var arena = new VulkanResidentGeometry();
        var stable = new uint[20];
        var live = new uint[20];
        var table = new uint[4];
        var a = new DdaTriangle(Vector3.One, Vector3.UnitX, Vector3.UnitZ, 0);
        var b = a with { A = Vector3.Zero };
        arena.Write([a,b], [first,second], [1,2], table, stable, live, true);
        var stats = arena.Write([b,a], [second,new object()], [1,2], table, stable, live, false);
        Assert.True(stats.Reset);
        Assert.Equal(0, stats.ReusedTriangles);
        Assert.Equal(new[] { b,a }, MemoryMarshal.Cast<uint,DdaTriangle>(stable.AsSpan()).ToArray());
        Assert.Equal(2, arena.Write([a,b], [], [], table, stable, live, false).DynamicTriangles);
        Assert.Equal(new uint[] { 0,0,10,0 }, table);
    }
}
