using System.Numerics;
using TrueMoon.Aether.Ecs.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;
using static TrueMoon.Aether.Runtime.Gpu.Vulkan.VulkanDdaGrid;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal readonly record struct DdaProbeLattice(Vector3 Origin, Vector3 Spacing, int CountX, int CountY, int CountZ)
{
    internal Vector3 Position(int index) => Origin + Spacing * new Vector3(index % CountX, index / CountX % CountY, index / (CountX * CountY));
}

internal readonly record struct DdaPointLight(Vector3 Position, Vector3 LinearIntensity, float ShadowRadius = 0, float InfluenceRadius = 0);

// Cosine-weighted irradiance for the six signed world-axis normals.
internal readonly record struct DdaProbeIrradiance(Vector3 PositiveX, Vector3 NegativeX, Vector3 PositiveY,
    Vector3 NegativeY, Vector3 PositiveZ, Vector3 NegativeZ);

internal static class VulkanDdaProbes
{
    private const int ConfigWords = 6;
    private const int LightWords = 7;
    private const int ProbeWords = 4;
    private const int ProbeResultWords = 19;
    internal const int MaximumProbes = 256;
    internal const int MaximumSamples = 512;
    private const int MaximumMaterials = 4096;
    private const float MaximumRayDistance = 256;
    private const float MaximumCoordinate = 1_000_000;

    internal static Vector3[] Positions(DdaProbeLattice lattice)
    {
        if (lattice.CountX is < 1 or > MaximumProbes || lattice.CountY is < 1 or > MaximumProbes ||
            lattice.CountZ is < 1 or > MaximumProbes || !Within(lattice.Spacing, float.Epsilon, MaximumCoordinate))
            throw new ArgumentOutOfRangeException(nameof(lattice));
        var count = lattice.CountX * lattice.CountY * lattice.CountZ;
        if (count > MaximumProbes || !Within(lattice.Origin, -MaximumCoordinate, MaximumCoordinate) ||
            !Within(lattice.Position(count - 1), -MaximumCoordinate, MaximumCoordinate))
            throw new ArgumentOutOfRangeException(nameof(lattice));
        var positions = new Vector3[count];
        for (var index = 0; index < count; index++) positions[index] = lattice.Position(index);
        return positions;
    }

    internal static uint[] Pack(VulkanDdaGrid grid, ReadOnlySpan<Vector3> probePositions, ReadOnlySpan<Vector3> linearAlbedos,
        ReadOnlySpan<DdaPointLight> lights, int samples, float rayDistance, out int outputOffset,
        ReadOnlySpan<uint> lightMasks = default)
    {
        var count = probePositions.Length;
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, MaximumProbes, nameof(probePositions));
        foreach (var position in probePositions)
            if (!Within(position, -MaximumCoordinate, MaximumCoordinate)) throw new ArgumentOutOfRangeException(nameof(probePositions));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(lights.Length, RenderPointLight.MaximumActiveLights);
        if (!lightMasks.IsEmpty && lightMasks.Length != count)
            throw new ArgumentException("Supply one light mask per probe.", nameof(lightMasks));
        var allLights = (1u << lights.Length) - 1u;
        foreach (var mask in lightMasks)
            if ((mask & ~allLights) != 0) throw new ArgumentOutOfRangeException(nameof(lightMasks));
        foreach (var light in lights)
            if (!Within(light.Position, -MaximumCoordinate, MaximumCoordinate) ||
                !Within(light.LinearIntensity, 0, PointLight.MaximumIntensity) ||
                !(light.InfluenceRadius >= 0) || !float.IsFinite(light.InfluenceRadius * light.InfluenceRadius))
                throw new ArgumentOutOfRangeException(nameof(lights));
        if (samples is < 1 or > MaximumSamples) throw new ArgumentOutOfRangeException(nameof(samples));
        if (!(rayDistance > 0 && rayDistance <= MaximumRayDistance)) throw new ArgumentOutOfRangeException(nameof(rayDistance));
        if (linearAlbedos.Length is < 1 or > MaximumMaterials) throw new ArgumentOutOfRangeException(nameof(linearAlbedos));
        foreach (var albedo in linearAlbedos)
            if (!Within(albedo, 0, 1)) throw new ArgumentOutOfRangeException(nameof(linearAlbedos));
        grid.ValidateMaterialIndices(linearAlbedos.Length);

        var words = grid.PackGeometry(ConfigWords + lights.Length * LightWords + linearAlbedos.Length * 3 +
            count * (ProbeWords + ProbeResultWords), out var config);
        var lightOffset = config + ConfigWords;
        var materials = lightOffset + lights.Length * LightWords;
        var positions = materials + linearAlbedos.Length * 3;
        outputOffset = positions + count * ProbeWords;
        words[10] = (uint)count;
        words[11] = (uint)config;
        words[config] = (uint)lightOffset;
        words[config + 1] = (uint)samples;
        words[config + 2] = BitConverter.SingleToUInt32Bits(rayDistance);
        words[config + 3] = (uint)materials;
        words[config + 4] = (uint)positions;
        words[config + 5] = (uint)outputOffset;
        for (var index = 0; index < lights.Length; index++)
        {
            WriteVector(words, lightOffset + index * LightWords, lights[index].Position);
            WriteVector(words, lightOffset + index * LightWords + 3, lights[index].LinearIntensity);
            words[lightOffset + index * LightWords + 6] = BitConverter.SingleToUInt32Bits(lights[index].InfluenceRadius * lights[index].InfluenceRadius);
        }
        for (var index = 0; index < linearAlbedos.Length; index++) WriteVector(words, materials + index * 3, linearAlbedos[index]);
        for (var index = 0; index < count; index++)
        {
            var probeOffset = positions + index * ProbeWords;
            WriteVector(words, probeOffset, probePositions[index]);
            words[probeOffset + 3] = lightMasks.IsEmpty ? allLights : lightMasks[index];
            words[outputOffset + index * ProbeResultWords] = uint.MaxValue;
        }

        return words;
    }

    internal static DdaProbeIrradiance[] Read(ReadOnlySpan<uint> words, int count)
    {
        var probes = new DdaProbeIrradiance[count];
        for (var index = 0; index < count; index++)
        {
            var result = words.Slice(index * ProbeResultWords, ProbeResultWords);
            if (result[0] != 0) throw new InvalidOperationException("DDA probe invocation did not write its irradiance.");
            probes[index] = new(ReadVector(result, 1), ReadVector(result, 4), ReadVector(result, 7),
                ReadVector(result, 10), ReadVector(result, 13), ReadVector(result, 16));
        }

        return probes;

        static Vector3 ReadVector(ReadOnlySpan<uint> result, int offset) => new(BitConverter.UInt32BitsToSingle(result[offset]),
            BitConverter.UInt32BitsToSingle(result[offset + 1]), BitConverter.UInt32BitsToSingle(result[offset + 2]));
    }

    private static bool Within(Vector3 value, float minimum, float maximum) =>
        Vector3.GreaterThanOrEqualAll(value, new Vector3(minimum)) && Vector3.LessThanOrEqualAll(value, new Vector3(maximum));
}
