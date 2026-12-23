using System.Numerics;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

/// <summary>Nested light-space coverage for a parallel camera, independent of off-screen caster culling.</summary>
internal readonly record struct DirectionalShadowLayout(int Count, int Size, Vector3 X, Vector3 Y,
    Vector3 Light, Vector2 Center, float OuterHalfWidth, Vector3? SkyFocus)
{
    internal const int WordCount = 25;
    internal const int SplitBlocksOffset = 24;
    internal const uint SplitBlocks = 1024;
    // One owner plus four counts and four packed 2x2 lists. See sky-bounds.glsl.
    internal const uint SplitBlockWords = 1 + 4 * (1 + 2 * TileCapacity);
    internal const int PoolPagesOffset = 23;
    // Power of two for double hashing. Each shared page owns 48 more references.
    internal const uint PoolPages = 8192;
    internal const int TileCapacityOffset = 22;
    internal const uint TileCapacity = 48;
    internal const int SkyOffset = 18;
    internal const uint SkySide = 512;

    // Five pairs of lower/upper heights are appended to binding 3, after the last cascade.
    internal static ulong DepthBytes(ReadOnlySpan<uint> words, int header)
    {
        ulong side = words[header + 1], sky = words[header + SkyOffset];
        ulong capacity = words[header + TileCapacityOffset];
        ulong pages = words[header + PoolPagesOffset];
        // Base lists retain their stride. An optional directory and shared pages follow them.
        ulong tiles = capacity == 0 ? 0 : checked(5ul * (sky / 4) * (sky / 4) * (1 + capacity));
        ulong pool = pages == 0 ? 0 : checked(5ul * (sky / 4) * (sky / 4) + pages * (1 + capacity));
        return checked(4ul * (words[header] * side * side + 10ul * sky * sky + tiles + pool +
            (ulong)words[header + SplitBlocksOffset] * SplitBlockWords));
    }

    internal static DirectionalShadowLayout? Create(int count, RenderBounds? bounds, Matrix4x4 vp, EnvironmentLighting? env)
    {
        if (count is not (1 or 2) || env == null || env.Sources.IsEmpty || bounds is not { } box ||
            vp.M14 != 0 || vp.M24 != 0 || vp.M34 != 0 || !Matrix4x4.Invert(vp, out var inv)) return null;

        var axis = env.Sources[0].TowardLight;
        var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(axis.Y) < .95f ? Vector3.UnitY : Vector3.UnitZ, axis));
        var y = Vector3.Cross(axis, x);
        var middle = (box.Maximum + box.Minimum) * .5f;
        // Project the centre of the caster volume onto the camera's optical axis.
        var focus = Vector3.Transform(new Vector3(0, 0, Vector3.Transform(middle, vp).Z), inv);
        float diagonal = Vector3.TransformNormal(new Vector3(1, 1, 0), inv).Length();
        if (!float.IsFinite(focus.LengthSquared()) || !float.IsFinite(diagonal) || diagonal < 1e-4f) return null;
        // Round up the coverage so a camera turn cannot rescale the map by a fraction of a texel.
        float extent = MathF.Ceiling(diagonal * 1.8f * 16) / 16;
        // Keep projection roundoff below the 0.05 texel guard in sky-bounds.comp.
        // Unsupported scales use the original skyline and exact ray traversal.
        var rounded = Vector3.Round(focus);
        Vector3? skyFocus = SupportsSkyCoordinates(box) &&
            Vector3.LessThanOrEqualAll(Vector3.Abs(box.Minimum - rounded), SkyRadius) &&
            Vector3.LessThanOrEqualAll(Vector3.Abs(box.Maximum - rounded), SkyRadius)
            ? rounded : null;
        return new(count, count == 1 ? 1448 : 1024, x, y, axis,
            new(Vector3.Dot(focus, x), Vector3.Dot(focus, y)), extent, skyFocus);
    }

    // Follow the optical axis at the depth of the culled receivers. The caster
    // grid, light basis, texel snapping and coverage of both levels stay fixed.
    internal DirectionalShadowLayout CenterSunOnReceivers(ReadOnlySpan<RenderDrawRange> draws, Matrix4x4 vp)
    {
        if (draws.IsEmpty || !Matrix4x4.Invert(vp, out var inv)) return this;
        var middle = ReceiverCenter(draws);
        var focus = Vector3.Transform(new Vector3(0, 0, Vector3.Transform(middle, vp).Z), inv);
        if (!float.IsFinite(focus.LengthSquared())) return this;
        return this with { Center = new(Vector3.Dot(focus, X), Vector3.Dot(focus, Y)) };
    }

    private static Vector3 ReceiverCenter(ReadOnlySpan<RenderDrawRange> draws)
    {
        var lo = draws[0].Bounds.Minimum;
        var hi = draws[0].Bounds.Maximum;
        foreach (ref readonly var draw in draws[1..])
        {
            lo = Vector3.Min(lo, draw.Bounds.Minimum);
            hi = Vector3.Max(hi, draw.Bounds.Maximum);
        }
        return (lo + hi) * .5f;
    }

    private static readonly Vector3 SkyRadius = new(128);

    private static bool SupportsSkyCoordinates(RenderBounds casters)
    {
        var limit = new Vector3(1024);
        return Vector3.LessThanOrEqualAll(Vector3.Abs(casters.Minimum), limit) &&
               Vector3.LessThanOrEqualAll(Vector3.Abs(casters.Maximum), limit);
    }

    // The CPU draw list already reflects camera culling. Its AABB is symmetric
    // about the midpoint in all five linear sky projections. Keep the full
    // caster grid and solar cascade centers independent of this placement.
    internal DirectionalShadowLayout CenterSkyOnReceivers(ReadOnlySpan<RenderDrawRange> draws, RenderBounds casters)
    {
        // A missing optical-axis focus only rejects that candidate. The caller
        // controls whether sky maps are enabled, independently of placement.
        if (draws.IsEmpty || !SupportsSkyCoordinates(casters)) return this;
        // A whole world unit translates by whole 4x4 tiles (12 or 16 texels).
        // Stay inside the local FP32 envelope used by sky-bounds.comp even
        // when a remote caster or a receiver outside the grid limits motion.
        var max = casters.Maximum - SkyRadius;
        var min = casters.Minimum + SkyRadius;
        var lower = new Vector3(MathF.Ceiling(max.X), MathF.Ceiling(max.Y), MathF.Ceiling(max.Z));
        var upper = new Vector3(MathF.Floor(min.X), MathF.Floor(min.Y), MathF.Floor(min.Z));
        if (!Vector3.LessThanOrEqualAll(lower, upper)) return this;
        var center = Vector3.Round(ReceiverCenter(draws));
        if (!float.IsFinite(center.LengthSquared())) return this;
        return this with { SkyFocus = Vector3.Clamp(center, lower, upper) };
    }

    internal void Write(uint[] words, bool skyBounds = false, bool skyTiles = false, uint poolPages = PoolPages,
        uint splitBlocks = SplitBlocks)
    {
        // Pixel word 9 is free in the absence of a compute ray output array.
        int at = words.Length - WordCount;
        words[9] = (uint)at;
        if (skyBounds && SkyFocus is { } focus)
        {
            words[at + SkyOffset] = SkySide;
            if (skyTiles)
            {
                if (poolPages > PoolPages || (poolPages != 0 && !BitOperations.IsPow2(poolPages)))
                    throw new ArgumentOutOfRangeException(nameof(poolPages));
                words[at + TileCapacityOffset] = TileCapacity;
                words[at + PoolPagesOffset] = poolPages;
                if (splitBlocks > SplitBlocks || (splitBlocks != 0 && !BitOperations.IsPow2(splitBlocks)))
                    throw new ArgumentOutOfRangeException(nameof(splitBlocks));
                words[at + SplitBlocksOffset] = poolPages == 0 ? 0 : splitBlocks;
            }
            VulkanDdaGrid.WriteVector(words, at + SkyOffset + 1, focus);
        }
        words[at] = (uint)Count;
        words[at+1] = (uint)Size;
        VulkanDdaGrid.WriteVector(words, at+2, X);
        VulkanDdaGrid.WriteVector(words, at+5, Y);
        VulkanDdaGrid.WriteVector(words, at+8, Light);
        for (int i = 0; i < Count; ++i)
        {
            float pitch = 2 * OuterHalfWidth * (i == Count-1 ? 1f : .38f) / Size;
            VulkanDdaGrid.WriteVector(words, at+11+3*i, new(MathF.Round(Center.X/pitch),
                MathF.Round(Center.Y/pitch), pitch));
        }
    }
}
