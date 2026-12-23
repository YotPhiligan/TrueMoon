using System.Numerics;
using TrueMoon.Aether.Rendering;

namespace TrueMoon.Aether.Runtime.Rendering.Resources;

internal readonly record struct RenderTextureMipLevel(int Width, int Height, int Offset)
{
    internal int ByteCount => checked(Width * Height * 4);
}

internal sealed class RenderTextureMips
{
    private static readonly float[] LinearChannels = Enumerable.Range(0, 256)
        .Select(value => RenderColor.Decode(value / 255f)).ToArray();

    internal RenderTextureMips(int width, int height, bool generateMips)
    {
        var levels = new List<RenderTextureMipLevel> { new(width, height, 0) };
        while (generateMips && (width > 1 || height > 1))
        {
            var previous = levels[^1];
            width = Math.Max(1, width / 2);
            height = Math.Max(1, height / 2);
            levels.Add(new(width, height, checked(previous.Offset + previous.ByteCount)));
        }
        Levels = [.. levels];
        ByteCount = checked(Levels[^1].Offset + Levels[^1].ByteCount);
    }

    internal RenderTextureMipLevel[] Levels { get; }
    internal int ByteCount { get; }

    internal void WriteTail(ReadOnlySpan<byte> pixels, Span<byte> tail, CancellationToken token, bool preserveCoverage = false)
    {
        int opaque = 0;
        if (preserveCoverage)
            for (int i = 3; i < pixels.Length; i += 4)
                if (pixels[i] >= 128) opaque++;
        var baseBytes = Levels[0].ByteCount;
        for (var index = 1; index < Levels.Length; index++)
        {
            token.ThrowIfCancellationRequested();
            var previous = Levels[index - 1];
            var next = Levels[index];
            var destination = tail.Slice(next.Offset - baseBytes, next.ByteCount);
            Downsample(pixels, previous, destination, next, token);
            pixels = destination;
        }

        // Do this after building the whole tail. Correcting a parent before
        // downsampling would feed the bias back into every smaller level.
        if (!preserveCoverage || opaque == 0 || opaque == baseBytes / 4) return;
        for (int index = 1; index < Levels.Length; index++)
        {
            token.ThrowIfCancellationRequested();
            var level = Levels[index];
            var target = (int)Math.Round((double)opaque * level.ByteCount / baseBytes);
            MatchCoverage(tail.Slice(level.Offset - baseBytes, level.ByteCount), target);
        }
    }

    private static void MatchCoverage(Span<byte> level, int target)
    {
        Span<int> bins = stackalloc int[256];
        bins.Clear();
        for (int i = 3; i < level.Length; i += 4) bins[level[i]]++;

        // Pick the closest reachable covered area. Prefer the original cutoff
        // on ties and bound the gain on tiny, sparsely covered levels.
        int covered = 0, best = 128, error = int.MaxValue;
        for (int threshold = 255; threshold >= 64; threshold--)
        {
            covered += bins[threshold];
            if (threshold > 192) continue;
            int delta = Math.Abs(covered - target);
            if (delta < error || delta == error && Math.Abs(threshold-128) < Math.Abs(best-128))
            {
                best = threshold;
                error = delta;
            }
        }
        if (best == 128) return;
        // Piecewise linear remap preserves empty and solid texels.
        for (int i = 3; i < level.Length; i += 4)
        {
            int a = level[i];
            level[i] = (byte)(a < best ? a * 128 / best : 128 + (a - best) * 127 / (255 - best));
        }
    }

    private static void Downsample(ReadOnlySpan<byte> source, RenderTextureMipLevel previous,
        Span<byte> destination, RenderTextureMipLevel next, CancellationToken token)
    {
        for (var y = 0; y < next.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            var top = y * previous.Height / next.Height;
            var bottom = (y + 1) * previous.Height / next.Height;
            for (var x = 0; x < next.Width; x++)
            {
                var left = x * previous.Width / next.Width;
                var right = (x + 1) * previous.Width / next.Width;
                var sum = Vector3.Zero;
                int coverage = 0;
                for (var row = top; row < bottom; row++)
                for (var column = left; column < right; column++)
                {
                    var offset = (row * previous.Width + column) * 4;
                    int alpha = source[offset + 3];
                    coverage += alpha;
                    sum += new Vector3(LinearChannels[source[offset]], LinearChannels[source[offset + 1]],
                        LinearChannels[source[offset + 2]]) * (alpha / 255f);
                }
                // Average linear RGB weighted by coverage, then store straight RGBA again.
                int count = (right - left) * (bottom - top);
                var color = coverage == 0 ? Vector3.Zero : RenderColor.Encode(sum / (coverage / 255f));
                var target = (y * next.Width + x) * 4;
                destination[target] = (byte)MathF.Round(color.X * 255);
                destination[target + 1] = (byte)MathF.Round(color.Y * 255);
                destination[target + 2] = (byte)MathF.Round(color.Z * 255);
                destination[target + 3] = (byte)((coverage + count / 2) / count);
            }
        }
    }
}
