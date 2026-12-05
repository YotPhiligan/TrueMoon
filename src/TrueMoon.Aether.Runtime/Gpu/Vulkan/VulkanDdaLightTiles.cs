using System.Numerics;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal readonly record struct VulkanDdaLightTiles(int Width, int Height)
{
    private const int TileSize = 16;
    internal int Columns => (Width + TileSize - 1) / TileSize;
    private int Rows => (Height + TileSize - 1) / TileSize;
    internal int WordCount => 1 + Columns * Rows;

    internal void Pack(Span<uint> words, Matrix4x4 viewProjection, ReadOnlySpan<DdaPointLight> lights, float radius)
    {
        words[0] = (uint)Columns;
        var columns = Columns;
        for (var index = 0; index < lights.Length; index++)
        {
            var bit = 1u << index;
            if (!TryProject(lights[index].Position, radius, viewProjection, out var minimum, out var maximum))
            {
                for (var tile = 1; tile < words.Length; tile++) words[tile] |= bit;
                continue;
            }

            var first = ToPixel(minimum) - Vector2.One;
            var last = ToPixel(maximum) + Vector2.One;
            if (last.X < 0 || last.Y < 0 || first.X >= Width || first.Y >= Height) continue;
            var firstX = (int)Math.Clamp(first.X, 0, Width - 1) / TileSize;
            var firstY = (int)Math.Clamp(first.Y, 0, Height - 1) / TileSize;
            var lastX = (int)Math.Clamp(last.X, 0, Width - 1) / TileSize;
            var lastY = (int)Math.Clamp(last.Y, 0, Height - 1) / TileSize;
            for (var y = firstY; y <= lastY; y++)
                for (var x = firstX; x <= lastX; x++)
                    words[1 + x + columns * y] |= bit;
        }
    }

    private Vector2 ToPixel(Vector2 ndc) => (ndc + Vector2.One) * new Vector2(Width * .5f, Height * .5f);

    private static bool TryProject(Vector3 center, float radius, Matrix4x4 matrix, out Vector2 minimum, out Vector2 maximum)
    {
        minimum = new(float.PositiveInfinity);
        maximum = new(float.NegativeInfinity);
        // The enclosing box projects conservatively while all corners have positive W.
        // For volumes crossing the camera plane, keep the light in all tile lists.
        for (var corner = 0; corner < 8; corner++)
        {
            var offset = new Vector3((corner & 1) == 0 ? -radius : radius,
                (corner & 2) == 0 ? -radius : radius, (corner & 4) == 0 ? -radius : radius);
            var clip = Vector4.Transform(new Vector4(center + offset, 1), matrix);
            if (!(clip.W > 1e-5f)) return false;
            var xy = new Vector2(clip.X, clip.Y) / clip.W;
            if (!float.IsFinite(xy.X) || !float.IsFinite(xy.Y)) return false;
            minimum = Vector2.Min(minimum, xy);
            maximum = Vector2.Max(maximum, xy);
        }
        return true;
    }
}

internal enum DdaDirectLightBenchmark
{
    Forward, GpuTiles, GpuClusters, GpuCompactTiles, GpuTilesRead, GpuCompactTilesRead, GpuTilesNoDda, GpuCompactTilesNoDda,
    GpuCompactTilesWordReuse, GpuCompactTilesWordReuseRead
}

internal enum DdaLightListDiagnostic { None, Read, NoDda }

internal readonly record struct VulkanDdaGpuLightGrid(int Width, int Height, int Slices, bool Compact = false)
{
    private const int HeaderWords = 6;
    private const int CompactGroupSize = 64;
    private int Columns => (Width + 15) / 16;
    private int Rows => (Height + 15) / 16;
    private int Cells => Columns * Rows * Slices;
    internal int CompactionGroups => Compact ? (Cells + CompactGroupSize - 1) / CompactGroupSize : 0;

    internal int GetWordCount(int lightCount)
    {
        // The extra region holds the arena cursor, an offset/count pair per cell, and up to four indices per word.
        var compactWords = Compact ? checked(1 + Cells * (2 + (lightCount + 3) / 4)) : 0;
        return checked(HeaderWords + Cells * MasksPerCell(lightCount) + compactWords);
    }

    internal void PackHeader(Span<uint> words, int lightCount)
    {
        words[0] = (uint)Columns;
        words[1] = (uint)Rows;
        words[2] = (uint)Slices;
        words[3] = (uint)Width;
        words[4] = (uint)Height;
        words[5] = (uint)MasksPerCell(lightCount);
    }

    private static int MasksPerCell(int lightCount) => (lightCount + 31) / 32;
}
