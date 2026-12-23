namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

// Each direction has its own sharded counters. Tile thresholds are cumulative,
// whereas fallback ray counts are disjoint. A hit stops testing that ray.
internal sealed record VulkanSkyCounters(
    string Direction, long Tiles, long References, long Occupied, long Above8, long Above16, long Above32,
    long OverflowTiles, long Above64, long Above96, long Peak, long ExcessReferences,
    long Rays, long SkylineClear, long MapClear, long MapBlocked, long ListRays, long ListVisits,
    long MaskPassed, long ListTriangleTests, long ListHits, long OverflowRays, long OutsideRays, long EmptyRays,
    long OverflowTriangleTests, long OtherGridTriangleTests, long GridHits, long GridCells,
    long Overflow49To64, long Overflow65To96, long OverflowAbove96, long OverflowCells, long OverflowHits,
    long LateDepthRays, long Tests49To64, long Tests65To96, long TestsAbove96,
    long PoolPagesUsed, long PoolPagesDenied, long PoolRays, long SplitBlocksUsed, long SplitBlocksDenied,
    long SplitTiles, long OverfullChildren, long SplitRays, long SplitTriangleTests, long SplitFallbackRays, long HeightRejected, long CanopyRays)
{
    // Logical fetches of vertex triplets. Hardware cache transactions can differ.
    public long VertexLoads => MaskPassed - HeightRejected;

    // Match sky-counters.glsl. Reduce the maximum separately from additive counters.
    private const int Shards = 64;
    private const int Fields = 48;
    private const int Directions = 5;
    internal const int Words = Directions * Fields * Shards;
    internal const ulong Bytes = Words * sizeof(uint);

    internal static VulkanSkyCounters[] Decode(ReadOnlySpan<uint> words)
    {
        if (words.Length != Words) throw new InvalidDataException("Incomplete sky counter readback.");
        var result = new VulkanSkyCounters[Directions];
        ReadOnlySpan<string> names = ["Up", "+X", "-X", "+Z", "-Z"];
        const long side = DirectionalShadowLayout.SkySide / 4;
        Span<long> f = stackalloc long[Fields];
        for (int ray = 0; ray < Directions; ray++)
        {
            f.Clear();
            for (int field = 0; field < Fields; field++)
            {
                var shards = words.Slice((ray * Fields + field) * Shards, Shards);
                foreach (uint value in shards)
                    f[field] = field == 8 ? Math.Max(f[field], value) : f[field] + value;
            }
            if (f[31] != 0) throw new OverflowException("A GPU sky counter wrapped.");
            if (f[39] + f[40] > f[7] || f[41] > f[39] || f[42] > 4 * f[41] ||
                f[43] + f[38] > f[14] || f[44] > f[17] || f[45] > f[28] ||
                f[36] + f[37] != f[5] || f[38] > f[14] || f[32] > f[10] || f[22] != f[33] + f[34] + f[35] ||
                f[10] != f[11] + f[12] + f[13] + f[14] + f[19] + f[20] + f[21] + f[47] ||
                f[19] != f[26] + f[27] + f[28] || f[15] < f[16] || f[16] < f[17] + f[46] || f[17] < f[18] ||
                f[1] > side * side || f[9] < f[5] || f[0] < f[9] || f[0] - f[9] > f[1] * DirectionalShadowLayout.TileCapacity)
                throw new InvalidDataException("Inconsistent sky counters for " + names[ray]);
            result[ray] = new(names[ray], side * side, f[0], f[1], f[2], f[3], f[4], f[5], f[6], f[7], f[8], f[9],
                f[10], f[11], f[12], f[13], f[14], f[15], f[16], f[17], f[18], f[19], f[20], f[21], f[22], f[23],
                f[24], f[25], f[26], f[27], f[28], f[29], f[30], f[32], f[33], f[34], f[35], f[36], f[37], f[38],
                f[39], f[40], f[41], f[42], f[43], f[44], f[45], f[46], f[47]);
        }
        return result;
    }
}
