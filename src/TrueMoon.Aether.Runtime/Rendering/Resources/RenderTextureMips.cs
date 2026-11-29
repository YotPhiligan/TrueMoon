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

    internal void WriteTail(ReadOnlySpan<byte> pixels, Span<byte> tail, CancellationToken token)
    {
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
                for (var row = top; row < bottom; row++)
                for (var column = left; column < right; column++)
                {
                    var offset = (row * previous.Width + column) * 4;
                    sum += new Vector3(LinearChannels[source[offset]], LinearChannels[source[offset + 1]],
                        LinearChannels[source[offset + 2]]);
                }
                var color = RenderColor.Encode(sum / ((right - left) * (bottom - top)));
                var target = (y * next.Width + x) * 4;
                destination[target] = (byte)MathF.Round(color.X * 255);
                destination[target + 1] = (byte)MathF.Round(color.Y * 255);
                destination[target + 2] = (byte)MathF.Round(color.Z * 255);
                destination[target + 3] = 255;
            }
        }
    }
}
