namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

// Each solar query has exactly one outcome. Front faces can trace a disk,
// so a fallback can generate several live directions (or none after shading).
internal sealed record VulkanSunCounters(string Receiver, long Requests, long Inner, long Outer,
    long Outside, long Grazing, long Penumbra, long Forced, long Rays, long BackFaces, long TwoSample = 0, long FourSample = 0,
    long Specular = 0, long PacketCandidates = 0, long PriorX = 0, long PriorZ = 0,
    long BelowOrigin = 0, long RepeatedCandidates = 0)
{
    // We reduce only fully front-facing disks, so all eight samples were eligible.
    public long SavedRays => TwoSample * 6 + FourSample * 4;
    public long Fallbacks => Outside + Grazing + Penumbra + Forced + Specular;

    public long VertexLoads => PacketCandidates - PriorX - PriorZ - BelowOrigin;

    internal static VulkanSunCounters[] Decode(ReadOnlySpan<uint> words)
    {
        if (words.Length != VulkanSkyCounters.Words) throw new InvalidDataException("Incomplete solar readback.");
        ReadOnlySpan<string> names = ["Terrain", "TransmissionUpper", "TransmissionLower", "Other", "Volume"];
        var result = new VulkanSunCounters[names.Length];
        Span<long> fields = stackalloc long[32];
        for (int row = 0; row < names.Length; row++)
        {
            fields.Clear();
            for (int i = 0; i < fields.Length; i++)
                foreach (uint value in words.Slice((row * 48 + i) * 64, 64)) fields[i] += value;
            if (fields[31] != 0) throw new OverflowException("A GPU solar counter wrapped.");
            var c = new VulkanSunCounters(names[row], fields[0], fields[1], fields[2], fields[3], fields[4],
                fields[5], fields[6], fields[7], fields[8], fields[9], fields[10], fields[11],
                fields[12], fields[13], fields[14], fields[15], fields[16]);
            if (c.VertexLoads < 0 || c.RepeatedCandidates > c.PriorX + c.PriorZ ||
                c.Requests != c.Inner + c.Outer + c.Fallbacks || c.BackFaces > c.Requests ||
                c.TwoSample + c.FourSample > c.Grazing || c.TwoSample * 2 + c.FourSample * 4 > c.Rays ||
                (c.Fallbacks == 0 && c.Rays != 0) ||
                (c.Receiver == "Volume" && (c.Grazing + c.Penumbra + c.Specular + c.BackFaces != 0 || c.Rays != c.Fallbacks)))
                throw new InvalidDataException("Inconsistent solar counters for " + c.Receiver);
            result[row] = c;
        }
        return result;
    }
}

internal readonly record struct SunProjectionSample(float InnerX, float InnerY, float InnerPitch,
    float OuterX, float OuterY, float OuterPitch)
{
    internal static SunProjectionSample Read(uint[] words)
    {
        int at = (int)words[9] + 11;
        float Value(int index) => BitConverter.UInt32BitsToSingle(words[at + index]);
        return new(Value(0)*Value(2), Value(1)*Value(2), Value(2), Value(3)*Value(5), Value(4)*Value(5), Value(5));
    }
}
