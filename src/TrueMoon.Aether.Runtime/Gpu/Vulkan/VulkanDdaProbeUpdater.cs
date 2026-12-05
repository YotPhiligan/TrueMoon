using System.Numerics;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal readonly record struct DdaProbeUpdate(int UpdatedProbes, int ReservedRays, int PrioritizedProbes = 0, int AgeLimitedProbes = 0);

internal sealed class VulkanDdaProbeUpdater
{
    private const int MaximumPriorityFrames = 3;
    private readonly Vector3[] _positions;
    private readonly DdaProbeIrradiance[] _irradiance;
    private readonly Vector3[] _batch;
    private readonly uint[] _batchLightMasks;
    private readonly int[] _batchIndices;
    private readonly float[] _priorityDistance;
    private readonly long[] _lastUpdated;
    private readonly int _guaranteedUpdates;
    private readonly int _samples;
    private readonly int _rayBudget;
    private readonly DdaProbeKernel _kernel;
    private int _next;
    private int _pending;
    private int _priorityFrames;
    private long _frame;

    internal VulkanDdaProbeUpdater(ReadOnlySpan<Vector3> positions, int samples, int rayBudget,
        DdaProbeKernel kernel = DdaProbeKernel.Workgroup, int maximumAgeFrames = 0)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(positions.Length, VulkanDdaProbes.MaximumProbes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(samples);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(samples, VulkanDdaProbes.MaximumSamples);
        ArgumentOutOfRangeException.ThrowIfNegative(maximumAgeFrames);
        // Every direction may trace a primary ray and a shadow ray.
        ArgumentOutOfRangeException.ThrowIfLessThan(rayBudget, 2 * samples);
        _samples = samples;
        _rayBudget = rayBudget;
        _kernel = kernel;
        _positions = positions.ToArray();
        _irradiance = new DdaProbeIrradiance[positions.Length];
        _batch = new Vector3[Math.Min(positions.Length, rayBudget / samples)];
        _batchLightMasks = new uint[_batch.Length];
        _batchIndices = new int[_batch.Length];
        _priorityDistance = new float[positions.Length];
        Array.Fill(_priorityDistance, float.PositiveInfinity);
        _guaranteedUpdates = Math.Clamp(rayBudget / (samples * (1 + RenderPointLight.MaximumActiveLights)), 1,
            Math.Max(1, positions.Length));
        if (maximumAgeFrames > 0)
            ProbeAgeLimitFrames = Math.Max(maximumAgeFrames, (positions.Length + _guaranteedUpdates - 1) / _guaranteedUpdates);
        _lastUpdated = ProbeAgeLimitFrames > 0 ? new long[positions.Length] : [];
    }

    internal ReadOnlySpan<Vector3> Positions => _positions;
    internal ReadOnlySpan<DdaProbeIrradiance> Irradiance => _irradiance;
    internal int ProbeAgeLimitFrames { get; }
    internal ReadOnlySpan<int> UpdatedIndices(DdaProbeUpdate update) => _batchIndices.AsSpan(0, update.UpdatedProbes);

    internal void PrioritizeNear(RenderBounds area, float radius)
    {
        var radiusSquared = radius * radius;
        for (var index = 0; index < _positions.Length; index++)
        {
            var position = _positions[index];
            var distance = Vector3.DistanceSquared(position, Vector3.Clamp(position, area.Minimum, area.Maximum));
            if (distance > radiusSquared || distance >= _priorityDistance[index]) continue;
            if (float.IsPositiveInfinity(_priorityDistance[index])) _pending++;
            _priorityDistance[index] = distance;
        }
    }

    // Keep serving all probes even when geometry or light changes every frame.
    internal DdaProbeUpdate Advance(VulkanRenderResourceBackend backend, VulkanDdaGrid grid,
        ReadOnlySpan<Vector3> albedos, DdaPointLight lamp, float rayDistance, List<DdaDispatchMeasurement>? measurements = null)
        => AdvanceScene(backend, grid, albedos, new ReadOnlySpan<DdaPointLight>(in lamp), rayDistance, measurements);

    internal DdaProbeUpdate AdvanceScene(VulkanRenderResourceBackend backend, VulkanDdaGrid grid,
        ReadOnlySpan<Vector3> albedos, ReadOnlySpan<DdaPointLight> lights, float rayDistance, List<DdaDispatchMeasurement>? measurements = null)
    {
        if (_batch.Length == 0) return default;

        ArgumentOutOfRangeException.ThrowIfGreaterThan(lights.Length, RenderPointLight.MaximumActiveLights);
        var count = 0;
        var prioritized = 0;
        var reservedRays = 0;
        var next = _next;
        var frame = _frame + 1;
        var requiredByAge = RequiredByAge(frame);
        Span<bool> selected = stackalloc bool[_positions.Length];
        selected.Clear();
        var allowPriority = _priorityFrames < MaximumPriorityFrames;
        while (count < _batch.Length)
        {
            var ageLimited = count < requiredByAge;
            var index = ageLimited ? NextOldest(selected)
                : allowPriority && prioritized < _pending ? NextPriority(selected) : -1;
            var cyclic = index < 0;
            if (cyclic)
            {
                while (selected[next]) next = (next + 1) % _positions.Length;
                index = next;
            }
            var position = _positions[index];
            var mask = LightMask(position, lights, rayDistance);
            var raysPerProbe = _samples * (1 + BitOperations.PopCount(mask));
            if (raysPerProbe > _rayBudget - reservedRays) break;
            selected[index] = true;
            _batchIndices[count] = index;
            _batch[count] = position;
            _batchLightMasks[count] = mask;
            if (cyclic) next = (next + 1) % _positions.Length;
            else if (!ageLimited) prioritized++;
            count++;
            reservedRays += raysPerProbe;
        }
        if (count == 0) throw new ArgumentOutOfRangeException(nameof(lights), "The budget cannot refresh a probe with this many lights.");
        var refreshed = VulkanDdaRayTracer.SampleSceneBounce(backend, grid, _batch.AsSpan(0, count), albedos, lights,
            _samples, rayDistance, measurements, _kernel, _batchLightMasks.AsSpan(0, count));
        for (var offset = 0; offset < count; offset++)
        {
            var index = _batchIndices[offset];
            _irradiance[index] = refreshed[offset];
            if (ProbeAgeLimitFrames > 0) _lastUpdated[index] = frame;
            if (float.IsPositiveInfinity(_priorityDistance[index])) continue;
            _pending--;
            _priorityDistance[index] = float.PositiveInfinity;
        }
        _frame = frame;
        _next = next;
        // A regular frame still advances the cyclic cursor under continuous invalidation.
        _priorityFrames = prioritized == count ? _priorityFrames + 1 : 0;
        return new(count, reservedRays, prioritized, Math.Min(count, requiredByAge));
    }

    private int RequiredByAge(long frame)
    {
        if (ProbeAgeLimitFrames == 0) return 0;
        Span<long> lastUpdated = stackalloc long[_lastUpdated.Length];
        _lastUpdated.CopyTo(lastUpdated);
        lastUpdated.Sort();
        var required = 0;
        for (var index = 0; index < lastUpdated.Length; index++)
        {
            // This prefix shares the slots available through its latest deadline.
            // Refresh the excess now so later deadlines stay feasible.
            var remainingFrames = Math.Clamp(lastUpdated[index] + ProbeAgeLimitFrames - frame, 0, lastUpdated.Length);
            required = Math.Max(required, index + 1 - (int)remainingFrames * _guaranteedUpdates);
        }
        return required;
    }

    private int NextOldest(ReadOnlySpan<bool> selected)
    {
        var oldest = -1;
        var frame = long.MaxValue;
        for (var index = 0; index < selected.Length; index++)
        {
            if (selected[index] || _lastUpdated[index] >= frame) continue;
            oldest = index;
            frame = _lastUpdated[index];
        }
        return oldest;
    }

    private int NextPriority(ReadOnlySpan<bool> selected)
    {
        var next = -1;
        var distance = float.PositiveInfinity;
        for (var index = 0; index < selected.Length; index++)
        {
            if (selected[index] || _priorityDistance[index] >= distance) continue;
            next = index;
            distance = _priorityDistance[index];
        }
        return next;
    }

    private static uint LightMask(Vector3 position, ReadOnlySpan<DdaPointLight> lights, float rayDistance)
    {
        uint mask = 0;
        for (var index = 0; index < lights.Length; index++)
        {
            var light = lights[index];
            // Pad the bound for GPU position rounding at the maximum supported world coordinates.
            var reach = rayDistance + light.InfluenceRadius + .25f;
            if (light.InfluenceRadius == 0 || Vector3.DistanceSquared(position, light.Position) <= reach * reach)
                mask |= 1u << index;
        }
        return mask;
    }
}
