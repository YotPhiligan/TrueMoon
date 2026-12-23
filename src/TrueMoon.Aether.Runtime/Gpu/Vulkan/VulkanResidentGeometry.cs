using System.Runtime.InteropServices;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal readonly record struct ResidentStats(int StaticTriangles, int DynamicTriangles,
    int ReusedTriangles, int Writes, bool Reset, int CapacityBytes,
    int AddressedReferences = 0, double AddressMilliseconds = 0, int RemapBytes = 0);

// Owned by one fenced frame slot. A token denotes identical positions, never a
// material index or a logical ID. Retired entries are bounded by the arena size.
internal sealed class VulkanResidentGeometry
{
    internal const int Stride = 10;
    private readonly Dictionary<object, int> _offsets = new(ReferenceEqualityComparer.Instance);
    private int _used;
    private uint[] _remap = [];
    private int _mapped;

    internal static int StaticCount(ReadOnlySpan<object?> tokens, ReadOnlySpan<int> ends)
    {
        int count = 0;
        for (int i = 0; i < tokens.Length; i++)
            if (tokens[i] != null) count += ends[i] - (i == 0 ? 0 : ends[i - 1]);
        return count;
    }

    internal const int AddressLimit = 1 << 21;

    // The logical packet remains valid for other slots. Translate directly into
    // write-combined memory, touching each reference once. Group heads live in
    // the first word of each consecutive eight-word box, not in the CSR array.
    internal static int CopyAddressed(ReadOnlySpan<uint> packet, Span<uint> destination, int boxCount, int moving)
    {
        int begin = (int)packet[6], count = (int)packet[begin - 1];
        int boxes = begin + count, table = (int)packet[7];
        int end = boxes + boxCount * 8;
        if (end >= table) throw new InvalidOperationException("Missing DDA address boundary.");
        var map = packet[table..(int)packet[11]];
        packet[..begin].CopyTo(destination);
        for (int i = begin; i < boxes; i++)
        {
            uint word = packet[i];
            destination[i] = (int)word < 0 ? word : Address(word, map, (uint)moving);
        }
        for (int i = boxes; i < end; i += 8)
        {
            destination[i] = Address(packet[i], map, (uint)moving);
            packet.Slice(i + 1, 7).CopyTo(destination[(i + 1)..]);
        }
        packet[end..(table - 1)].CopyTo(destination[end..]);
        destination[table - 1] = (uint)moving;
        packet[table..].CopyTo(destination[table..]);
        return count;
    }

    private static uint Address(uint reference, ReadOnlySpan<uint> map, uint moving)
    {
        const uint mask = AddressLimit - 1;
        uint address = map[(int)(reference & mask) * 2];
        uint id = (address & 0x7fffffffu) / Stride + (address >> 31) * moving;
        if (id > mask) throw new InvalidOperationException("DDA triangle address overflow.");
        return (reference & ~mask) | id;
    }

    // Prepare sequential writes in L1-sized blocks. A delta affects only the
    // low 21 bits. Pointers stay intact and the box head is resolved separately.
    internal int CopyPacked(ReadOnlySpan<uint> packet, Span<uint> destination, int boxCount, int moving)
    {
        int begin = (int)packet[6], count = (int)packet[begin - 1];
        int boxes = begin + count, table = (int)packet[7];
        int end = boxes + boxCount * 8;
        if (end >= table || packet[11] - packet[7] != 2 * _mapped)
            throw new InvalidOperationException("Missing physical DDA map.");
        var map = _remap.AsSpan(0, _mapped);
        Span<uint> block = stackalloc uint[1024];
        packet[..begin].CopyTo(destination);
        for (int first = begin; first < boxes; first += block.Length)
        {
            int length = Math.Min(block.Length, boxes - first);
            var input = packet.Slice(first, length);
            var output = block[..length];
            for (int i = 0; i < input.Length; i++)
            {
                uint word = input[i];
                output[i] = (int)word < 0 ? word : word ^ map[(int)(word & (AddressLimit - 1))];
            }
            output.CopyTo(destination[first..]);
        }
        for (int first = boxes; first < end; first += block.Length)
        {
            int length = Math.Min(block.Length, end - first);
            var output = block[..length];
            packet.Slice(first, length).CopyTo(output);
            for (int i = 0; i < length; i += 8)
                output[i] ^= map[(int)(output[i] & (AddressLimit - 1))];
            output.CopyTo(destination[first..]);
        }
        packet[end..(table - 1)].CopyTo(destination[end..]);
        destination[table - 1] = (uint)moving;
        packet[table..].CopyTo(destination[table..]);
        return count;
    }

    internal ResidentStats Write(ReadOnlySpan<DdaTriangle> triangles, ReadOnlySpan<object?> tokens,
        ReadOnlySpan<int> ends, Span<uint> table, Span<uint> stable, Span<uint> live, bool resized, bool unified = false, bool packed = false)
    {
        int count = StaticCount(tokens, ends);
        if (table.Length != triangles.Length * 2 || stable.Length < count * Stride ||
            live.Length < (triangles.Length - count) * Stride ||
            (!tokens.IsEmpty && (ends.Length != tokens.Length || ends[^1] != triangles.Length)) ||
            Marshal.SizeOf<DdaTriangle>() != Stride * sizeof(uint))
            throw new InvalidOperationException("Invalid resident DDA layout.");

        _mapped = 0;
        if (packed)
        {
            if (unified || triangles.Length > AddressLimit)
                throw new InvalidOperationException("Invalid packed DDA geometry.");
            if (_remap.Length < triangles.Length)
                _remap = new uint[Math.Min(AddressLimit, triangles.Length + triangles.Length / 8)];
        }

        // Decide before publishing any address. Resetting midway could overwrite
        // a triangle that is already referenced by this very frame.
        int free = stable.Length / Stride - _used;
        if (!resized && free < count)
            for (int i = 0; i < tokens.Length && free >= 0; i++)
                if (tokens[i] is { } key && !_offsets.ContainsKey(key))
                    free -= ends[i] - (i == 0 ? 0 : ends[i - 1]);
        bool reset = resized || free < 0;
        if (reset)
        {
            _offsets.Clear();
            _used = 0;
        }

        int start = 0, moving = 0, reused = 0, writes = 0;
        for (int i = 0; start < triangles.Length; i++)
        {
            int end = tokens.IsEmpty ? triangles.Length : ends[i];
            int length = end - start;
            int offset;
            uint flag = 0;
            if (!tokens.IsEmpty && tokens[i] is { } key)
            {
                flag = unified ? 0u : 0x80000000u;
                if (_offsets.TryGetValue(key, out offset))
                    reused += length;
                else
                {
                    offset = _used * Stride;
                    MemoryMarshal.Cast<DdaTriangle, uint>(triangles[start..end]).CopyTo(stable[offset..]);
                    _offsets.Add(key, offset);
                    _used += length;
                    writes++;
                }
            }
            else
            {
                offset = moving * Stride;
                MemoryMarshal.Cast<DdaTriangle, uint>(triangles[start..end]).CopyTo(live[offset..]);
                if (unified) offset += stable.Length;
                moving += length;
                writes++;
            }
            if (packed)
            {
                // One division and capacity check per range instead of per reference.
                int physical = offset / Stride + (flag == 0 ? 0 : triangles.Length - count);
                if (physical + length > AddressLimit)
                    throw new InvalidOperationException("DDA triangle address overflow.");
                for (int j = start; j < end; j++, offset += Stride, physical++)
                {
                    _remap[j] = (uint)(physical ^ j);
                    table[2 * j] = flag | (uint)offset;
                }
            }
            else
                for (int j = start; j < end; j++, offset += Stride)
                    table[2 * j] = flag | (uint)offset;
            start = end;
        }
        _mapped = packed ? triangles.Length : 0;
        return new(count, moving, reused, writes, reset, (stable.Length + live.Length) * sizeof(uint),
            RemapBytes: _remap.Length * sizeof(uint));
    }
}
