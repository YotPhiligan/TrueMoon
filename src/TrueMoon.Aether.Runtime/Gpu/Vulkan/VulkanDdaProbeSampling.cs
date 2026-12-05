using System.Numerics;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal readonly record struct DdaProbeReceiver(Vector3 Position, Vector3 Normal);
internal readonly record struct DdaProbeSample(Vector3 Irradiance, int VisibleProbes, float? NearestVisibleDistance);
internal readonly record struct DdaProbeVisibility(int Receiver, int Probe, float Distance);

internal static class VulkanDdaProbeSampling
{
    private const float RayBias = .002f;
    internal const int MaximumReceivers = 256;

    // Both layouts use the same local support, distance weights and exact segment visibility.
    internal static DdaProbeSample[] Sample(VulkanRenderResourceBackend backend, VulkanDdaGrid geometry,
        ReadOnlySpan<Vector3> probePositions, ReadOnlySpan<DdaProbeIrradiance> probes,
        ReadOnlySpan<DdaProbeReceiver> receivers, float radius, List<DdaDispatchMeasurement>? measurements = null,
        VulkanDdaProbeNeighborhood? neighborhood = null)
    {
        if (probePositions.Length != probes.Length) throw new ArgumentException("Supply one irradiance value per position.", nameof(probes));
        var visible = VisibleLinks(backend, geometry, probePositions, receivers, radius, out var normals, measurements, neighborhood);
        var accumulators = new Accumulator[receivers.Length];
        foreach (var link in visible)
        {
            ref var accumulator = ref accumulators[link.Receiver];
            var cutoff = (radius - link.Distance) / radius;
            var weight = cutoff * cutoff / MathF.Max(.0001f, link.Distance * link.Distance);
            accumulator.Irradiance += Facing(probes[link.Probe], normals[link.Receiver]) * weight;
            accumulator.Weight += weight;
            accumulator.Nearest = accumulator.Count == 0 ? link.Distance : MathF.Min(accumulator.Nearest, link.Distance);
            accumulator.Count++;
        }

        var result = new DdaProbeSample[receivers.Length];
        for (var index = 0; index < result.Length; index++)
        {
            var sum = accumulators[index];
            if (sum.Count > 0) result[index] = new(sum.Irradiance / sum.Weight, sum.Count, sum.Nearest);
        }

        return result;
    }

    internal static DdaProbeVisibility[] VisibleLinks(VulkanRenderResourceBackend backend, VulkanDdaGrid geometry,
        ReadOnlySpan<Vector3> probePositions, ReadOnlySpan<DdaProbeReceiver> receivers, float radius, out Vector3[] normals,
        List<DdaDispatchMeasurement>? measurements = null, VulkanDdaProbeNeighborhood? neighborhood = null)
    {
        if (!(radius is > RayBias and <= 256)) throw new ArgumentOutOfRangeException(nameof(radius));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(receivers.Length, MaximumReceivers);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(probePositions.Length, VulkanDdaProbes.MaximumProbes);
        foreach (var position in probePositions)
            if (!IsFinite(position)) throw new ArgumentOutOfRangeException(nameof(probePositions));

        var rays = new List<DdaRay>();
        var links = new List<ProbeLink>();
        Span<int> candidates = stackalloc int[VulkanDdaProbes.MaximumProbes];
        normals = new Vector3[receivers.Length];
        for (var receiverIndex = 0; receiverIndex < receivers.Length; receiverIndex++)
        {
            var receiver = receivers[receiverIndex];
            var lengthSquared = receiver.Normal.LengthSquared();
            if (!IsFinite(receiver.Position) || !float.IsFinite(lengthSquared) || lengthSquared <= 0)
                throw new ArgumentOutOfRangeException(nameof(receivers));
            var normal = normals[receiverIndex] = receiver.Normal / MathF.Sqrt(lengthSquared);
            var origin = receiver.Position + normal * RayBias;
            var candidateCount = neighborhood == null ? probePositions.Length : neighborhood.GetCandidates(receiver.Position, candidates);
            for (var index = 0; index < candidateCount; index++)
            {
                var probeIndex = neighborhood == null ? index : candidates[index];
                var position = probePositions[probeIndex];
                var distance = Vector3.Distance(position, receiver.Position);
                if (distance >= radius) continue;
                var toProbe = position - origin;
                var length = toProbe.Length();
                var rayIndex = -1;
                if (length > 0)
                {
                    rayIndex = rays.Count;
                    rays.Add(new(new(origin, toProbe, length), 0));
                }

                links.Add(new(receiverIndex, probeIndex, rayIndex, distance));
            }
        }

        var hits = VulkanDdaRayTracer.TraceBatches(backend, geometry, rays.ToArray(), measurements);
        var visible = new List<DdaProbeVisibility>(links.Count);
        foreach (var link in links)
        {
            if (link.Ray >= 0 && hits[link.Ray] != null) continue;
            visible.Add(new(link.Receiver, link.Probe, link.Distance));
        }

        return [.. visible];
    }

    private static Vector3 Facing(DdaProbeIrradiance probe, Vector3 normal)
    {
        var weight = normal * normal;
        return (normal.X < 0 ? probe.NegativeX : probe.PositiveX) * weight.X +
            (normal.Y < 0 ? probe.NegativeY : probe.PositiveY) * weight.Y +
            (normal.Z < 0 ? probe.NegativeZ : probe.PositiveZ) * weight.Z;
    }

    private static bool IsFinite(Vector3 point) => float.IsFinite(point.X) && float.IsFinite(point.Y) && float.IsFinite(point.Z);

    private readonly record struct ProbeLink(int Receiver, int Probe, int Ray, float Distance);

    private struct Accumulator
    {
        internal Vector3 Irradiance;
        internal float Weight;
        internal float Nearest;
        internal int Count;
    }
}
