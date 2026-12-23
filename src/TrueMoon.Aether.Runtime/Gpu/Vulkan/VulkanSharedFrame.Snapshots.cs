using System.Collections.Immutable;
using System.Diagnostics;
using TrueMoon.Aether.Runtime.Gpu.Surfaces;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Resources;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

public sealed partial class VulkanSharedFrame
{
    internal (int Count, int Moved, int Depth) MaskStats => _meshRenderer?.MaskStats ?? default;
    internal VulkanDrawGpuTiming? SnapshotDrawGpuTiming { get; private set; }
    internal MaskFragmentCounters? MaskFragments { get; private set; }
    internal ulong VisibilityBytes => _meshRenderer?.VisibilityBytes ?? 0;
    internal ProbeUploadStats? SnapshotUpload => _meshRenderer?.UploadStats;
    internal ulong SnapshotDepthAllocationBytes => _meshRenderer?.DepthAllocationBytes ?? 0;
    internal EnvironmentProfile SkyProfile { get; init; }
    internal VulkanSunCounters[]? SnapshotSunCounters { get; private set; }
    internal VulkanSkyCounters[]? SnapshotSkyCounters { get; private set; }
    private VulkanShadowHistory? _shadowHistory;

    private VulkanShadowHistory GetShadowHistory()
    {
        if (_deviceOwner != null) return _deviceOwner.GetShadowHistory();
        if (_shadowHistory != null) return _shadowHistory;
        var history = new VulkanShadowHistory(_vk!, _physical, _device, _width, _height);
        try { history.Initialize(); }
        catch { history.Dispose(); throw; }
        return _shadowHistory = history;
    }

    internal IFactory<IRenderSnapshotSubmission, RenderSnapshotData> SnapshotSubmissions(GpuFrameStamp stamp, RenderSnapshotResources resources,
        ImmutableArray<RenderPrimitive> overlay, VulkanProbeLightingData? lighting = null, bool measureGpu = false, GpuFrameWork? work = null)
        => new Factory<IRenderSnapshotSubmission, RenderSnapshotData>(data => new SnapshotUse(this, stamp, resources, data, overlay, lighting, measureGpu, work));

    private async Task ProduceSnapshotAsync(GpuFrameStamp stamp, RenderSnapshotData snapshot, RenderSnapshotResources resources,
        ImmutableArray<RenderPrimitive> overlay, VulkanProbeLightingData? lighting, bool measureGpu, GpuFrameWork? work, CancellationToken token)
    {
        await WaitGatesAsync(token).ConfigureAwait(false);
        try
        {
            EnsureOpen(); Surfaces.GpuSlotLedger.ValidateStamp(stamp, _identity);
            if (!_reusable || _submitted || (_produced && !_retired) || stamp.Slot != Offer.Stamp.Slot ||
                stamp.SurfaceGeneration != Offer.Stamp.SurfaceGeneration || stamp.FrameId != (_produced ? checked(_stamp.FrameId + 1) : 1) ||
                snapshot.Configuration.SurfaceGeneration != stamp.SurfaceGeneration || snapshot.Identity.SessionId != _identity.SessionId)
                throw new InvalidDataException("Snapshot is stale or belongs to another surface/session.");
            if (_meshRenderer == null)
            {
                _meshRenderer = new(_vk!, _physical, _device, _image, _width, _height) { MeshProfile = true, CountSky = _countSky, SkyProfile = SkyProfile };
                // Retain partial renderer ownership before any native creation.
                _meshRenderer.Initialize();
            }
            _stamp = stamp;
            if (measureGpu && _drawTimestamps == null)
            {
                _vk!.GetPhysicalDeviceProperties(_physical, out var properties);
                _drawTimestamps = new(_vk, _device, _timestampValidBits, properties.Limits.TimestampPeriod,
                    VulkanTimestampQuery.MaskDrawCapacity);
            }
            SnapshotDrawGpuTiming = null;
            SnapshotSkyCounters = null;
            SnapshotSunCounters = null;
            if (_countSky && !SkyProfile.SunCounters() && (lighting?.PixelWords is not { } pixels || pixels[9] == 0 ||
                pixels[pixels[9] + DirectionalShadowLayout.TileCapacityOffset] != DirectionalShadowLayout.TileCapacity))
                throw new InvalidOperationException("Sky counters require direct lighting with active sky tiles.");
            var timestamps = measureGpu ? _drawTimestamps : null;
            var shadowHistory = lighting?.TemporalShadows == true ? GetShadowHistory() : null;
            if (work != null) work.Record = Stopwatch.GetTimestamp();
            Submit(false, snapshot: snapshot, resources: resources, overlay: overlay, lighting: lighting, timestamps: timestamps, shadowHistory: shadowHistory, timing: work);
            if (work != null)
            {
                work.Submitted = Stopwatch.GetTimestamp();
                work.Admitted.TrySetResult();
            }
            await FenceAsync(token, timing: work).ConfigureAwait(false);
            if (work != null) work.Fence = Stopwatch.GetTimestamp();
            MaskFragments = _meshRenderer.ReadMaskCounters();
            if (_countSky && SkyProfile.SunCounters()) SnapshotSunCounters = _meshRenderer.ReadSunCounters();
            else if (_countSky) SnapshotSkyCounters = _meshRenderer.ReadSkyCounters();
            shadowHistory?.Published();
            if (timestamps != null)
                SnapshotDrawGpuTiming = lighting?.SplitGpuTiming == true
                    ? timestamps.ReadSplitDrawTiming(lighting.GpuLightGroups > 0, lighting.PixelWords is { } words && words[9] != 0,
                        lighting.PixelWords is { } packed && packed[9] != 0 && packed[packed[9] + DirectionalShadowLayout.SkyOffset] != 0)
                    : new(timestamps.ReadMilliseconds());
            _produced = true; _retired = false;
        }
        finally { ReleaseGates(); }
    }

    private async Task ConfirmSnapshotCleanupAsync()
    {
        await WaitGatesAsync(CancellationToken.None).ConfigureAwait(false);
        try { if (_submitted) await FenceAsync(CancellationToken.None, cleanup: true).ConfigureAwait(false); }
        finally { ReleaseGates(); }
    }

    private sealed class SnapshotUse(VulkanSharedFrame frame, GpuFrameStamp stamp, RenderSnapshotResources resources, RenderSnapshotData data,
        ImmutableArray<RenderPrimitive> overlay, VulkanProbeLightingData? lighting, bool measureGpu, GpuFrameWork? timing)
        : IRenderSnapshotSubmission
    {
        private Task? _work;
        private readonly Lock _workGate = new();
        public bool IsComplete { get; private set; }
        public bool IsReleased { get; private set; }
        public Task ExecuteAsync(CancellationToken cancellationToken)
        {
            lock (_workGate)
            {
                ObjectDisposedException.ThrowIf(IsReleased, this);
                return _work ??= ExecuteCoreAsync(cancellationToken);
            }
        }
        private async Task ExecuteCoreAsync(CancellationToken token)
        { await frame.ProduceSnapshotAsync(stamp, data, resources, overlay, lighting, measureGpu, timing, token).ConfigureAwait(false); IsComplete = true; }
        public async ValueTask DisposeAsync()
        {
            Task? work; lock (_workGate) work = _work;
            if (work != null) { try { await work.ConfigureAwait(false); } catch { /* Original failure belongs to the submission ledger. */ } }
            // A successful submission already observed its own fence. Re-entering
            // the device gate here could wait on an unrelated, newer frame.
            if (!IsComplete) await frame.ConfirmSnapshotCleanupAsync().ConfigureAwait(false);
            IsReleased = true;
        }
    }
}
