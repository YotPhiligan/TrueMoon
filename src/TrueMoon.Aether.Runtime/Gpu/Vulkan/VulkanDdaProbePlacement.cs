using System.Numerics;
using System.Runtime.InteropServices;
using TrueMoon.Aether.Rendering;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal readonly record struct DdaProbePlacementOptions(float Spacing, float Clearance, float SurfaceReach, int Budget);
internal readonly record struct DdaPlacedProbe(Vector3 Anchor, Vector3 Position);

internal static class VulkanDdaProbePlacement
{
    private const int MaximumCandidates = 512;
    private const int ProfileMaximumCandidates = 16_384;
    private const int PlacementPasses = 3;
    private const float RayBias = .002f;
    private const float CellOffsetFraction = .45f;

    private static readonly Vector3[] Directions =
    [
        -Vector3.UnitY, Vector3.UnitY, -Vector3.UnitX, Vector3.UnitX, -Vector3.UnitZ, Vector3.UnitZ,
        Vector3.Normalize(new(-1, -1, -1)), Vector3.Normalize(new(-1, -1, 1)),
        Vector3.Normalize(new(-1, 1, -1)), Vector3.Normalize(new(-1, 1, 1)),
        Vector3.Normalize(new(1, -1, -1)), Vector3.Normalize(new(1, -1, 1)),
        Vector3.Normalize(new(1, 1, -1)), Vector3.Normalize(new(1, 1, 1)),
    ];

    internal static DdaPlacedProbe[] AddLightCoverage(VulkanRenderResourceBackend backend, VulkanDdaGrid geometry,
        DdaPlacedProbe[] layout, DdaProbePlacementOptions options, ReadOnlySpan<DdaPointLight> lights)
    {
        if (geometry.GeometryBounds is not { } bounds) return layout;
        ReadOnlySpan<Vector3> offsets = [Vector3.Zero, -Vector3.UnitX, Vector3.UnitX, -Vector3.UnitZ, Vector3.UnitZ];
        var rays = new List<DdaRay>(lights.Length * offsets.Length);
        foreach (var light in lights)
        {
            if (light.InfluenceRadius <= options.Clearance) continue;
            // Keep the normal probe spacing near lights in a large world.
            var spacing = MathF.Min(options.Spacing * 1.6f, light.InfluenceRadius * .5f);
            foreach (var offset in offsets)
            {
                var rangeFraction = offset.Length() * spacing / light.InfluenceRadius;
                var reach = MathF.Min(options.SurfaceReach * 2,
                    light.InfluenceRadius * MathF.Sqrt(1 - rangeFraction * rangeFraction));
                rays.Add(new(new(light.Position + offset * spacing, -Vector3.UnitY, reach), RayBias));
            }
        }

        if (rays.Count == 0) return layout;
        var hits = VulkanDdaRayTracer.Trace(backend, geometry, CollectionsMarshal.AsSpan(rays));
        var candidates = new List<DdaPlacedProbe>(hits.Length);
        var height = options.Spacing * .5f;
        for (var index = 0; index < hits.Length; index++)
        {
            if (hits[index] is not { Normal.Y: > .5f } floor) continue;
            var position = rays[index].Segment.Origin + Vector3.UnitY * (height - floor.Distance);
            if (CanRelocate(position, position, bounds, options.Spacing)) candidates.Add(new(position, position));
        }

        var confirmed = Confirm(backend, geometry, bounds, candidates, options);
        var used = new HashSet<Vector3>(layout.Select(probe => probe.Position));
        var result = new List<DdaPlacedProbe>(layout.Length + confirmed.Count);
        result.AddRange(layout);
        foreach (var probe in confirmed)
        {
            if (result.Count == VulkanDdaProbes.MaximumProbes) break;
            if (used.Add(probe.Position)) result.Add(probe);
        }
        return [.. result];
    }

    internal static DdaPlacedProbe[] Place(VulkanRenderResourceBackend backend, VulkanDdaGrid placementGeometry,
        DdaProbePlacementOptions options, bool fitBounds = false, RenderBounds? candidateRegion = null)
    {
        Validate(options);
        if (placementGeometry.GeometryBounds is not { } bounds) return [];
        if (candidateRegion is { } region)
        {
            var minimum = Vector3.Max(bounds.Minimum, region.Minimum);
            var maximum = Vector3.Min(bounds.Maximum, region.Maximum);
            if (!Vector3.LessThanOrEqualAll(minimum, maximum)) return [];
            bounds = new(minimum, maximum);
        }

        if (fitBounds)
        {
            var extent = bounds.Maximum - bounds.Minimum;
            var spacing = options.Spacing;
            while (CandidateUpperBound(extent, spacing) > MaximumCandidates) spacing *= 2;
            options = options with { Spacing = spacing };
            Validate(options);
        }
        var confirmed = Confirm(backend, placementGeometry, bounds, CreateCandidates(bounds, options.Spacing), options);
        return Distribute(confirmed, (bounds.Minimum + bounds.Maximum) * .5f, options.Budget);
    }

    private static double CandidateUpperBound(Vector3 extent, float spacing) =>
        (Math.Floor(extent.X / spacing) + 1) * (Math.Floor(extent.Y / spacing) + 1) * (Math.Floor(extent.Z / spacing) + 1);

    internal static DdaPlacedProbe[] ExtendProfileLayout(VulkanRenderResourceBackend backend, VulkanDdaGrid geometry,
        ReadOnlySpan<DdaPlacedProbe> existing, DdaProbePlacementOptions options, int target)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(target, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(target, VulkanDdaProbes.MaximumProbes);
        if (existing.Length >= target) return existing[..target].ToArray();
        if (geometry.GeometryBounds is not { } bounds) throw new InvalidOperationException("Probe profile needs placement geometry.");

        // Use the same candidate set and ordering at every density, with the regular layout as the prefix.
        var maximumAdded = VulkanDdaProbes.MaximumProbes - existing.Length;
        ReadOnlySpan<float> spacingFactors = [.4f, .3f, .25f];
        foreach (var factor in spacingFactors)
        {
            var spacing = options.Spacing * factor;
            var dense = options with { Spacing = spacing, Clearance = MathF.Min(options.Clearance, spacing * .4f) };
            Validate(dense);
            var candidates = CreateCandidates(bounds, spacing, ProfileMaximumCandidates);
            var confirmed = Confirm(backend, geometry, bounds, candidates, dense);
            var usedPositions = new HashSet<Vector3>();
            foreach (var probe in existing) usedPositions.Add(probe.Position);
            confirmed.RemoveAll(probe => !usedPositions.Add(probe.Position));
            if (confirmed.Count < maximumAdded) continue;

            var added = Distribute(confirmed, (bounds.Minimum + bounds.Maximum) * .5f, maximumAdded, existing);
            return [.. existing, .. added.AsSpan(0, target - existing.Length)];
        }

        throw new InvalidOperationException($"Probe profile could not populate {VulkanDdaProbes.MaximumProbes} distinct positions within {bounds}.");
    }

    internal static DdaPlacedProbe[] Refine(VulkanRenderResourceBackend backend, VulkanDdaGrid geometry,
        ReadOnlySpan<DdaPlacedProbe> coarse, ReadOnlySpan<DdaProbeReceiver> receivers, DdaProbePlacementOptions options,
        float radius, int maxAdded)
    {
        Validate(options);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(coarse.Length, VulkanDdaProbes.MaximumProbes);
        if (maxAdded < 0 || maxAdded > VulkanDdaProbes.MaximumProbes - coarse.Length)
            throw new ArgumentOutOfRangeException(nameof(maxAdded));
        if (maxAdded == 0 || geometry.GeometryBounds is not { } bounds || receivers.IsEmpty) return coarse.ToArray();
        var fine = options with { Spacing = options.Spacing * .5f };
        Validate(fine);

        var existing = new Vector3[coarse.Length];
        for (var index = 0; index < coarse.Length; index++) existing[index] = coarse[index].Position;
        var links = VulkanDdaProbeSampling.VisibleLinks(backend, geometry, existing, receivers, radius, out var normals);
        var covered = new bool[receivers.Length];
        foreach (var link in links) covered[link.Receiver] = true;

        var missing = new List<DdaProbeReceiver>();
        var anchors = new HashSet<Vector3>();
        var candidates = new List<DdaPlacedProbe>();
        for (var index = 0; index < receivers.Length; index++)
        {
            if (covered[index]) continue;
            var receiver = receivers[index];
            missing.Add(receiver);
            var focus = receiver.Position + normals[index] * (fine.Spacing * .5f);
            var center = new Vector3(MathF.Floor(focus.X / fine.Spacing), MathF.Floor(focus.Y / fine.Spacing),
                MathF.Floor(focus.Z / fine.Spacing)) + new Vector3(.5f);
            for (var z = -1; z <= 1; z++)
                for (var y = -1; y <= 1; y++)
                    for (var x = -1; x <= 1; x++)
                    {
                        if (candidates.Count == VulkanDdaProbes.MaximumProbes) break;
                        var anchor = (center + new Vector3(x, y, z)) * fine.Spacing;
                        if (CanRelocate(anchor, anchor, bounds, fine.Spacing) && anchors.Add(anchor))
                            candidates.Add(new(anchor, anchor));
                    }
        }

        if (candidates.Count == 0) return coarse.ToArray();
        var confirmed = Confirm(backend, geometry, bounds, candidates, fine);
        var usedPositions = new HashSet<Vector3>(existing);
        confirmed.RemoveAll(probe => !usedPositions.Add(probe.Position));
        if (confirmed.Count == 0) return coarse.ToArray();

        var positions = confirmed.Select(probe => probe.Position).ToArray();
        var visibility = VulkanDdaProbeSampling.VisibleLinks(backend, geometry, positions, missing.ToArray(), radius, out _);
        var byProbe = new List<DdaProbeVisibility>[confirmed.Count];
        foreach (var link in visibility) (byProbe[link.Probe] ??= []).Add(link);

        var pending = new bool[missing.Count];
        Array.Fill(pending, true);
        var result = new List<DdaPlacedProbe>(coarse.Length + maxAdded);
        result.AddRange(coarse);
        for (var added = 0; added < maxAdded; added++)
        {
            var best = -1;
            var bestCount = 0;
            var bestDistance = float.PositiveInfinity;
            for (var probe = 0; probe < byProbe.Length; probe++)
            {
                if (byProbe[probe] is not { } visible) continue;
                var count = 0;
                var distance = 0f;
                foreach (var link in visible)
                {
                    if (!pending[link.Receiver]) continue;
                    count++;
                    distance += link.Distance;
                }

                if (count == 0 || count < bestCount || count == bestCount && distance >= bestDistance) continue;
                (best, bestCount, bestDistance) = (probe, count, distance);
            }

            if (best < 0) break;
            result.Add(confirmed[best]);
            foreach (var link in byProbe[best]) pending[link.Receiver] = false;
        }

        return [.. result];
    }

    private static void Validate(DdaProbePlacementOptions options)
    {
        if (!(options.Spacing is >= .05f and <= 256 && options.Clearance >= RayBias &&
            options.Clearance < options.Spacing * CellOffsetFraction && options.SurfaceReach > options.Clearance &&
            options.SurfaceReach <= 256 && options.Budget is >= 1 and <= VulkanDdaProbes.MaximumProbes))
            throw new ArgumentOutOfRangeException(nameof(options));
    }

    private static List<DdaPlacedProbe> Confirm(VulkanRenderResourceBackend backend, VulkanDdaGrid placementGeometry,
        RenderBounds bounds, List<DdaPlacedProbe> candidates, DdaProbePlacementOptions options)
    {
        var confirmed = new List<DdaPlacedProbe>();
        for (var pass = 0; pass < PlacementPasses && candidates.Count > 0; pass++)
        {
            var rays = new DdaRay[candidates.Count * Directions.Length];
            for (var index = 0; index < candidates.Count; index++)
                for (var axis = 0; axis < Directions.Length; axis++)
                    rays[index * Directions.Length + axis] = new(new(candidates[index].Position, Directions[axis], options.SurfaceReach), 0);

            var hits = VulkanDdaRayTracer.TraceBatches(backend, placementGeometry, rays);
            var relocated = new List<DdaPlacedProbe>();
            for (var index = 0; index < candidates.Count; index++)
            {
                var candidate = candidates[index];
                var candidateHits = hits.AsSpan(index * Directions.Length, Directions.Length);
                if (!Classify(candidate.Position, candidateHits, options.Clearance, out var position)) continue;
                if (position == candidate.Position) confirmed.Add(candidate);
                else if (pass + 1 < PlacementPasses && CanRelocate(candidate.Anchor, position, bounds, options.Spacing))
                    relocated.Add(candidate with { Position = position });
            }

            candidates = relocated;
        }

        return confirmed;
    }

    private static List<DdaPlacedProbe> CreateCandidates(RenderBounds bounds, float spacing, int candidateLimit = MaximumCandidates)
    {
        var minimum = bounds.Minimum / spacing - new Vector3(.5f);
        var maximum = bounds.Maximum / spacing - new Vector3(.5f);
        var first = (X: (int)MathF.Ceiling(minimum.X), Y: (int)MathF.Ceiling(minimum.Y), Z: (int)MathF.Ceiling(minimum.Z));
        var last = (X: (int)MathF.Floor(maximum.X), Y: (int)MathF.Floor(maximum.Y), Z: (int)MathF.Floor(maximum.Z));
        var count = (long)(last.X - first.X + 1) * (last.Y - first.Y + 1) * (last.Z - first.Z + 1);
        if (count <= 0) return [];
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, (long)candidateLimit, nameof(spacing));
        var candidates = new List<DdaPlacedProbe>((int)count);
        for (var z = first.Z; z <= last.Z; z++)
            for (var y = first.Y; y <= last.Y; y++)
                for (var x = first.X; x <= last.X; x++)
                {
                    var anchor = new Vector3(x + .5f, y + .5f, z + .5f) * spacing;
                    candidates.Add(new(anchor, anchor));
                }

        return candidates;
    }

    private static bool Classify(Vector3 origin, ReadOnlySpan<DdaHit?> hits, float clearance, out Vector3 position)
    {
        var exitDistance = float.PositiveInfinity;
        var wallDistance = float.PositiveInfinity;
        var exitOffset = Vector3.Zero;
        var wallNormal = Vector3.Zero;
        position = origin;
        for (var index = 0; index < hits.Length; index++)
        {
            if (hits[index] is not { } hit) continue;
            var direction = Directions[index];
            var orientation = Vector3.Dot(direction, hit.Normal);
            if (orientation > 0 && hit.Distance < exitDistance)
            {
                exitDistance = hit.Distance;
                exitOffset = direction * hit.Distance + hit.Normal * (clearance + RayBias);
            }
            else if (orientation < 0 && hit.Distance * -orientation < wallDistance)
            {
                wallDistance = hit.Distance * -orientation;
                wallNormal = hit.Normal;
            }
        }

        if (float.IsFinite(exitDistance)) position += exitOffset;
        else if (wallDistance < clearance) position += wallNormal * (clearance - wallDistance + RayBias);
        return float.IsFinite(exitDistance) || float.IsFinite(wallDistance);
    }

    private static bool CanRelocate(Vector3 anchor, Vector3 position, RenderBounds bounds, float spacing) =>
        Vector3.LessThanOrEqualAll(Vector3.Abs(position - anchor), new Vector3(spacing * CellOffsetFraction)) &&
        Vector3.GreaterThanOrEqualAll(position, bounds.Minimum) && Vector3.LessThanOrEqualAll(position, bounds.Maximum);

    private static DdaPlacedProbe[] Distribute(List<DdaPlacedProbe> confirmed, Vector3 center, int budget,
        ReadOnlySpan<DdaPlacedProbe> existing = default)
    {
        if (confirmed.Count <= budget) return [.. confirmed];
        var probes = new DdaPlacedProbe[budget];
        var nearest = new float[confirmed.Count];
        var next = 0;
        var best = float.NegativeInfinity;
        for (var index = 0; index < nearest.Length; index++)
        {
            nearest[index] = float.PositiveInfinity;
            var position = confirmed[index].Position;
            foreach (var probe in existing)
                nearest[index] = MathF.Min(nearest[index], Vector3.DistanceSquared(probe.Position, position));
            var score = existing.IsEmpty ? -Vector3.DistanceSquared(center, position) : nearest[index];
            if (score <= best) continue;
            best = score;
            next = index;
        }

        for (var selected = 0; selected < probes.Length; selected++)
        {
            var probe = confirmed[next];
            probes[selected] = probe;
            nearest[next] = -1;
            var farthest = -1f;
            for (var index = 0; index < nearest.Length; index++)
            {
                nearest[index] = MathF.Min(nearest[index], Vector3.DistanceSquared(probe.Position, confirmed[index].Position));
                if (nearest[index] <= farthest) continue;
                farthest = nearest[index];
                next = index;
            }
        }

        return probes;
    }
}
