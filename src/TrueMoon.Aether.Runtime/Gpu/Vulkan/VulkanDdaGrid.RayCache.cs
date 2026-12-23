using System.Numerics;
using System.Runtime.CompilerServices;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal sealed partial class VulkanDdaGrid
{
    internal sealed partial class SplitBuffer
    {
        internal RayBoxCache? RayCache;
        internal RayGroup[] RayGroups = [];
        internal long RayBytes;
    }

    internal readonly record struct RayGroup(long Token, int End);
    internal readonly record struct CachedBox(long Token, int Cell, int Remaining, int Length,
        Vector3 Lower, Vector3 Upper);

    // One writer, shared only across consecutive split snapshots of one grid.
    // Colliding entries replace each other. A hash is never evidence of a match.
    internal sealed class RayBoxCache
    {
        private readonly CachedBox[] _slots;
        private long _next;

        internal RayBoxCache(int triangleCapacity)
        {
            int target = Math.Clamp(triangleCapacity / 8, 64, 8192);
            _slots = new CachedBox[BitOperations.RoundUpToPowerOf2((uint)target)];
        }

        internal long NewToken() => checked(++_next);
        internal long Bytes => (long)_slots.Length * Unsafe.SizeOf<CachedBox>();

        internal ref CachedBox Find(long token, int cell, int remaining)
        {
            uint hash = unchecked((uint)token * 0x9E3779B1u ^ (uint)cell * 0x85EBCA77u ^ (uint)remaining * 0xC2B2AE3Du);
            return ref _slots[(hash ^ (hash >> 16)) & (uint)(_slots.Length - 1)];
        }
    }

    internal void PrepareRayCache(SplitBuffer target, int ranges, bool enabled)
    {
        target.RayCache = enabled ? _split?.RayCache ?? new RayBoxCache(target.Triangles.Length) : null;
        if (enabled && target.RayGroups.Length != ranges) target.RayGroups = new RayGroup[ranges];
        target.RayBytes = (target.RayCache?.Bytes ?? 0) +
            (long)(target.RayGroups.Length + (_split?.RayGroups.Length ?? 0)) * Unsafe.SizeOf<RayGroup>();
    }

    // Negative group tags are CPU-only. The end moves when earlier LOD ranges
    // change size. Keep the token only when world triangles and membership agree.
    internal int TrackRayGroup(SplitBuffer target, int index, int end, int count, bool unchanged)
    {
        if (!unchanged || end == 0 || count < MinRun)
        {
            target.RayGroups[index] = default;
            return end;
        }
        long token = _split?.RayCache == null ? 0 : _split.RayGroups[index].Token;
        target.RayGroups[index] = new(token == 0 ? target.RayCache!.NewToken() : token, end);
        return ~index;
    }
}
