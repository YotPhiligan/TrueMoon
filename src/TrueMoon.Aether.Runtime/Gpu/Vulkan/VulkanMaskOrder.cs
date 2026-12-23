using System.Numerics;
using TrueMoon.Aether.Rendering;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

// Reused by one renderer. Only the occupied masked slots change owners.
// Keep original indices for all uploads, GI masks, push constants and vertex offsets.
internal sealed class VulkanMaskOrder
{
    private (float Depth, int Index)[] _keys = [];
    private int[] _slots = [];
    private int[] _order = [];
    private int _count;

    internal void Begin(int capacity)
    {
        if (_order.Length < capacity)
        {
            _order = new int[capacity];
            _slots = new int[capacity];
            _keys = new (float, int)[capacity];
        }
        for (int i = 0; i < capacity; i++) _order[i] = i;
        _count = 0;
    }

    internal void Add(int index, RenderBounds bounds, in Matrix4x4 viewProjection)
    {
        var clip = Vector4.Transform(new Vector4((bounds.Minimum + bounds.Maximum) * .5f, 1), viewProjection);
        float depth = clip.W > 0 ? clip.Z / clip.W : float.PositiveInfinity;
        _slots[_count] = index;
        _keys[_count++] = (depth, index);
    }

    internal int Sort()
    {
        Array.Sort(_keys, 0, _count);
        int moved = 0;
        for (int i = 0; i < _count; i++)
        {
            int slot = _slots[i];
            _order[slot] = _keys[i].Index;
            if (slot != _order[slot]) moved++;
        }
        return moved;
    }

    internal int this[int slot] => _order[slot];
}
