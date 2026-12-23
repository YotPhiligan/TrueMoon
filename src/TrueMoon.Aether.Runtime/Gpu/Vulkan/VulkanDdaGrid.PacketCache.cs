namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal sealed partial class VulkanDdaGrid
{
    // Keep unboxed entries only. WriteBox mutates the upload, never this cache.
    // The source is always the last split grid in the same integer domain.
    internal sealed partial class SplitBuffer
    {
        internal uint[] Packet = [];
        internal byte[] Heights = [];
        internal bool PacketValid;
        internal int PacketUpdates;
        internal readonly List<(int Old, int Current)> Repairs = [];
        internal long PacketBytes => (long)Packet.Length * sizeof(uint) + Heights.Length +
            Repairs.Capacity * 2L * sizeof(int);

        internal void ReserveHeights()
        {
            if (Heights.Length < Triangles.Length) Heights = new byte[Triangles.Length];
        }

        internal void ReservePacket()
        {
            if (Packet.Length < References.Length) Packet = new uint[References.Length];
        }
    }

    private byte PacketHeight(in DdaTriangle t)
    {
        float top = MathF.Max(t.A.Y, MathF.Max(t.B.Y, t.C.Y));
        return (byte)Math.Clamp(MathF.Ceiling(top * 8) - _minimum.Y * 8, 0, 255);
    }

    private void PackCachedPacket(Span<uint> output)
    {
        if (_split == null)
        {
            PackPacketReferences(output);
            return;
        }
        if (!_split.PacketValid)
        {
            _split.ReservePacket();
            _split.ReserveHeights();
            for (int i = 0; i < _triangleCount; i++)
                _split.Heights[i] = PacketHeight(_triangles[i]);
            PackPacketReferences(_split.Packet);
            _split.PacketUpdates = output.Length;
            _split.PacketValid = true;
        }
        _split.Packet.AsSpan(0, output.Length).CopyTo(output);
    }

    private void SetPacketEntry(SplitBuffer target, int cell, int index, int position)
    {
        var begin = target.Cells[index].Begin;
        int x = cell % _size.X, z = cell / (_size.X * _size.Y);
        target.Packet[position] = (uint)index | (x > begin.X ? 1u << 21 : 0u) |
            (z > begin.Z ? 1u << 22 : 0u) | ((uint)target.Heights[index] << 23);
        target.PacketUpdates++;
    }

    // Membership edits cover insertions and removals. A retained entry also
    // needs repair if motion changes its height or its predecessor flags.
    private void RepairPacket(SplitBuffer target, bool dense, int[] heads)
    {
        foreach (var (old, index) in target.Repairs)
        {
            var a = _split!.Cells[old];
            var b = target.Cells[index];
            bool height = _split.Heights[old] != target.Heights[index];
            for (int z = Math.Max(a.Begin.Z, b.Begin.Z); z <= Math.Min(a.End.Z, b.End.Z); z++)
                for (int y = Math.Max(a.Begin.Y, b.Begin.Y); y <= Math.Min(a.End.Y, b.End.Y); y++)
                    for (int x = Math.Max(a.Begin.X, b.Begin.X); x <= Math.Min(a.End.X, b.End.X); x++)
                    {
                        if (!height && (x > a.Begin.X) == (x > b.Begin.X) &&
                            (z > a.Begin.Z) == (z > b.Begin.Z)) continue;
                        int cell = CellIndex(x, y, z);
                        if (dense && heads[cell] != 0) continue;
                        int start = target.Offsets[cell];
                        int at = Array.BinarySearch(target.References, start, target.Offsets[cell + 1] - start, index);
                        SetPacketEntry(target, cell, index, at);
                    }
        }
        target.PacketValid = true;
    }
}
