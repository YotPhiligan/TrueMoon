using System.Diagnostics;
using System.Collections.Immutable;
using System.Numerics;
using System.Runtime.InteropServices;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Gpu.Surfaces;
using TrueMoon.Aether.Runtime.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal sealed record DdaSnapshotLightingOptions(DdaPointLight? Lamp = null, Action<DdaSnapshotLightingFrame>? Observe = null,
    RenderBounds? Region = null, DdaLightingInspection? Inspection = null, bool PerPixel = true, bool MeasureGpu = false,
    DdaProbeKernel ProbeKernel = DdaProbeKernel.Workgroup, DdaPixelProbeLookup PixelProbeLookup = DdaPixelProbeLookup.Auto,
    int? ProfileProbeCount = null,
    RenderBounds? ProfileSpreadRegion = null, DdaLightingView View = DdaLightingView.Combined, bool RebuildGrid = false,
    bool TemporalShadows = false, bool FourShadowRaysOnReset = false, bool ExtraShadowRaysOnMixedReset = false,
    bool ExtraShadowRaysOnPenumbraReset = false, bool FourShadowRaysOnReprojectionReject = false,
    int ShadowNeighborPenumbraRadius = 0, bool FourShadowRaysForPenumbraOnCameraMotion = false,
    float DirectLightRange = 0, bool DirectLightTiles = false, bool IgnoreProbeLightRange = false,
    RenderBounds? ProbePlacementRegion = null, int? ProbeDirections = null, int? ProbeRayBudget = null,
    bool PrioritizeProbeChanges = false, bool ObserveProbeUpdates = false, int ProbeAgeLimitFrames = 0,
    DdaDirectLightBenchmark? DirectLightBenchmark = null, bool DirectOnly = false,
    EnvironmentLighting? Environment = null, bool DynamicEnvironment = false, int DirectionalShadowCascades = 0,
    EnvironmentProfile ProfileEnvironment = EnvironmentProfile.Full, bool SplitGrid = false, bool ProfileDdaStages = false,
    bool ReprojectSkyline = false, bool CacheRayBoxes = false,
    bool SkipShortGroups = false, bool IncrementalCells = false, bool AdaptiveDomain = false)
{
    internal static DdaSnapshotLightingOptions PlayerDefaults { get; } = new(
        TemporalShadows: true, ExtraShadowRaysOnPenumbraReset: true, ShadowNeighborPenumbraRadius: 4, PrioritizeProbeChanges: true,
        ProbeAgeLimitFrames: VulkanDdaSnapshotLighting.DefaultProbeAgeLimitFrames);
}

internal enum DdaGridUpdate { Unchanged, Rebuilt, Local, Split }

internal sealed record DdaSplitStats(int StaticRanges, int StaticTriangles, int DynamicTriangles,
    int Transforms, int Meshes, int Slots, int Vertices, int Colors, int Entities, int RayFlags, long BufferBytes,
    int PacketReferences = 0, int PacketUpdates = 0, long PacketBytes = 0);

internal sealed record DdaLightingInspection(ImmutableArray<ulong> Ticks, ImmutableArray<DdaProbeReceiver> Receivers);
internal readonly record struct DdaLightingObservation(float? CeilingDistance, int VisibleProbes, float Red, float Green, float Blue,
    int? CellCandidates = null);
internal sealed record DdaProbeLayoutBounds(float[] Minimum, float[] Maximum);

internal readonly record struct DdaSnapshotLightingFrame(ulong FrameId, ulong Tick, int Probes, int UpdatedProbes, int ReservedRays,
    int LitDraws, float PeakIrradiance, double GeometryMilliseconds, double UpdateMilliseconds, double SamplingMilliseconds,
    int GeometryRanges = 0, DdaLightingObservation[]? Observations = null, int PixelDraws = 0, double PixelPackingMilliseconds = 0,
    double? ProbeUpdateGpuMilliseconds = null, double? MeshVisibilityGpuMilliseconds = null, double? DrawGpuMilliseconds = null,
    int MaxIndexedProbeCandidates = 0, int LayoutAgeFrames = 0, DdaProbeLayoutBounds? LayoutBounds = null, int IndexedPixelDraws = 0,
    DdaGridUpdate GridUpdate = DdaGridUpdate.Unchanged, int GridCells = 0, int CellListsChanged = 0, double GridUpdateMilliseconds = 0,
    int ShadowHistoryFrames = 0, int ShadowDirtyRegions = 0, bool ShadowReprojectsCamera = false,
    double LightTileBuildMilliseconds = 0, int PrioritizedProbes = 0, int[]? UpdatedProbeIndices = null,
    int ProbeAgeLimitFrames = 0, int AgeLimitedProbes = 0, int ActiveDirectLights = 0,
    double? RenderPassGpuMilliseconds = null, double? LightListBuildGpuMilliseconds = null,
    double? LightListTransitionGpuMilliseconds = null, double? DirectionalDepthGpuMilliseconds = null,
    int ShadowCascades = 0, int ShadowTriangles = 0, int RayBoxes = 0, int BoxedReferences = 0, int SkyMapSize = 0, double? SkyBoundsGpuMilliseconds = null,
    bool SunPacket = false, int SkyTileCapacity = 0, VulkanSkyCounters[]? SkyCounters = null,
    int SkyPoolPages = 0, ulong DepthAllocationBytes = 0, int SkySplitBlocks = 0, SkyProjectionSample? SkyProjection = null,
    int MaskDraws = 0, int MaskMoved = 0, int MaskDepthDraws = 0, string GridReason = "Unchanged", int GridFirstRange = -1, DdaSplitStats? GridSplit = null,
    DdaStageTimings? DdaStages = null, int GridColumns = 0, bool DomainCompacted = false,
    MaskFragmentCounters? MaskFragments = null, ulong VisibilityBytes = 0, MaskStageTimings? MaskStages = null,
    VulkanSunCounters[]? SunCounters = null, SunProjectionSample? SunProjection = null,
    ProbeUploadStats? Upload = null);

internal readonly record struct SkyProjectionSample(float X, float Y, float Z, float CameraYawDegrees)
{
    internal static SkyProjectionSample Read(uint[] words, Matrix4x4 camera)
    {
        int first = (int)words[9] + DirectionalShadowLayout.SkyOffset + 1;
        return new(BitConverter.UInt32BitsToSingle(words[first]), BitConverter.UInt32BitsToSingle(words[first+1]),
            BitConverter.UInt32BitsToSingle(words[first+2]), MathF.Atan2(camera.M31, camera.M33) * (180f / MathF.PI));
    }
}

// Experimental preview. Both draw paths share placement, probe updates and scene geometry.
internal sealed partial class VulkanDdaSnapshotLighting(DdaSnapshotLightingOptions options)
{
    // Keep one dominant projection axis across the disk, as in scalar DDA,
    // including samples on its rim, and keep projection roundoff within the shader pad.
    internal static bool UseSunPacket(EnvironmentLighting? environment, RenderBounds? bounds, int cascades,
        bool temporal, EnvironmentProfile profile)
    {
        if (temporal || cascades == 0 || profile is EnvironmentProfile.SunDda or EnvironmentProfile.NoSun
            or EnvironmentProfile.NoEnvironment || environment is not { Sources.Length: > 0 } || bounds is not { } box)
            return false;
        var source = environment.Sources[0];
        if (source.AngularRadius is <= 0 or > .14f) return false;
        var axis = source.TowardLight;
        var limit = new Vector3(1024);
        float radius = MathF.Tan(source.AngularRadius);
        float margin = 2 * radius + .0001f;
        float x = MathF.Abs(axis.X), z = MathF.Abs(axis.Z);
        // Keep the Y-layer footprint bounded for oblique light. Near the horizon
        // or across an axis tie, use scalar DDA with per-ray projection.
        bool up = axis.Y > MathF.Max(x, z) + margin;
        bool oblique = axis.Y > .35f + radius && radius <= .05f &&
            MathF.Max(x, z) > MathF.Max(axis.Y, MathF.Min(x, z)) + margin;
        return (up || oblique) &&
            Vector3.LessThanOrEqualAll(Vector3.Abs(box.Minimum), limit) &&
            Vector3.LessThanOrEqualAll(Vector3.Abs(box.Maximum), limit) &&
            Vector3.LessThanOrEqualAll(box.Maximum - box.Minimum, new Vector3(256));
    }

    internal const int Directions = 64;
    internal const int RayBudget = 1024;
    internal const int DefaultProbeAgeLimitFrames = 96;
    private const float RayDistance = 12;
    private const float ReceiverRadius = 1.75f;
    private static readonly DdaProbePlacementOptions Placement = new(1.25f, .18f, 2.5f, 24);
    private RenderSnapshotData? _previous;
    private ImmutableArray<RenderGiRange> _geometry = [];
    private RenderBounds[] _rangeBounds = [];
    private VulkanDdaGrid? _grid;
    private Vector3[] _albedos = [];
    private DdaProbeReceiver[] _receivers = [];
    private int[] _drawIndices = [];
    private VulkanDdaProbeUpdater? _probes;
    private RenderBounds? _placementBounds;
    private VulkanDdaProbeNeighborhood? _neighborhood;
    private int _layoutAgeFrames;
    private int _shadowFrames;
    private int _shadowPair;
    private readonly List<DdaDispatchMeasurement>? _measurements = options.MeasureGpu ? [] : null;

    internal (VulkanProbeLightingData? Graphics, DdaSnapshotLightingFrame Frame) Prepare(GpuFrameStamp stamp, RenderSnapshotRecording recording,
        bool unobstructedHistory = true)
    {
        var snapshot = recording.Snapshot;
        var environment = options.DynamicEnvironment && snapshot.Environment is { } scene
            ? scene.Resolve(options.Environment, snapshot.Directions) : options.Environment;
        var frameId = GpuFrameData.FrameNumber(stamp);
        if (snapshot.GiGeometry.IsEmpty || (options.Lamp == null && snapshot.GiLights.IsEmpty && environment == null))
        {
            ResetShadowHistory();
            _probes = null;
            _neighborhood = null;
            return (null, new(frameId, snapshot.Tick, 0, 0, 0, 0, 0, 0, 0, 0));
        }
        Span<DdaPointLight> lights = stackalloc DdaPointLight[options.DirectLightBenchmark.HasValue
            ? RenderPointLight.MaximumBenchmarkLights : RenderPointLight.MaximumActiveLights];
        var lightCount = 0;
        if (options.Lamp is { } profileLamp) lights[lightCount++] = profileLamp;
        else
            foreach (var source in snapshot.GiLights)
                lights[lightCount++] = new(source.Position, source.LinearIntensity, source.ShadowRadius, source.InfluenceRadius);
        var begin = Stopwatch.GetTimestamp();
        var sameScene = _previous != null && snapshot.Identity == _previous.Identity && snapshot.SceneId == _previous.SceneId &&
            snapshot.SourceRevision == _previous.SourceRevision && snapshot.ManifestDigest == _previous.ManifestDigest;
        var manifest = recording.Resources.Manifest;
        var geometryRegion = options.ProfileSpreadRegion ?? options.Region;
        var geometryRanges = geometryRegion is { } region
            ? snapshot.GiGeometry.Where(range => Intersects(range.Bounds, region)).ToImmutableArray()
            : snapshot.GiGeometry;
        var adaptiveDomain = options.AdaptiveDomain && options.DirectOnly && options.Lamp == null;
        var gridUpdate = DdaGridUpdate.Unchanged;
        string reason = "Unchanged";
        int first = -1;
        DdaSplitStats? split = null;
        var stages = options.ProfileDdaStages ? new DdaStageTimings { ReprojectSkyline = options.ReprojectSkyline, CacheRayBoxes = options.CacheRayBoxes } : null;
        var changedCells = 0;
        var gridUpdateMilliseconds = 0.0;
        if (options.RebuildGrid || !sameScene || !geometryRanges.AsSpan().SequenceEqual(_geometry.AsSpan()))
        {
            var gridBegin = Stopwatch.GetTimestamp();
            var previousBounds = _grid?.GeometryBounds;
            reason = options.RebuildGrid ? "Forced" : _grid == null ? "Initial" : !sameScene ? "SceneChanged" :
                geometryRanges.IsEmpty ? "Empty" : geometryRanges.Length != _geometry.Length ? "RangeCount" : "MotionOnly";
            var updated = false;
            if (reason == "MotionOnly" || (reason == "RangeCount" && options.SplitGrid &&
                options.DirectOnly && options.Lamp == null && _geometry.Length != 0))
            {
                if (options.SplitGrid && options.DirectOnly && options.Lamp == null)
                {
                    updated = TrySplitGrid(geometryRanges.AsSpan(), manifest, ref reason, ref first, out split, stages, options.IncrementalCells, adaptiveDomain,
                        options.MeasureGpu && options.ProfileEnvironment.Resident());
                    if (updated)
                    {
                        gridUpdate = DdaGridUpdate.Split;
                        changedCells = _active!.ChangedLists;
                    }
                }
                else
                {
                    updated = TryUpdateGrid(geometryRanges.AsSpan(), manifest, out changedCells, ref reason, ref first);
                    if (updated) gridUpdate = DdaGridUpdate.Local;
                }
            }
            if (!updated)
            {
                if (!sameScene) LocalUpdatePreparation.EnsureInitialized();
                _rangeBounds = options.RebuildGrid ? [] : new RenderBounds[geometryRanges.Length];
                _grid = BuildGrid(geometryRanges.AsSpan(), manifest, out _albedos, _rangeBounds,
                    reserveMotionCells: options.Lamp == null, previous: sameScene ? _grid : null, adaptiveDomain: adaptiveDomain);
                gridUpdate = DdaGridUpdate.Rebuilt;
            }
            gridUpdateMilliseconds = Stopwatch.GetElapsedTime(gridBegin).TotalMilliseconds;
            if (!sameScene || (geometryRegion != null && _grid.GeometryBounds != previousBounds) ||
                (options.Lamp == null && ProbeVolumeChanged(_grid.GeometryBounds)))
                _probes = null;
            if (options.PrioritizeProbeChanges && _probes != null &&
                (changedCells > 0 || gridUpdate == DdaGridUpdate.Rebuilt) &&
                TryGetShadowDirtyBounds(_geometry.AsSpan(), geometryRanges.AsSpan(), out var movedBounds))
            {
                foreach (var bounds in movedBounds) _probes.PrioritizeNear(bounds, ReceiverRadius * 2);
            }
            _geometry = geometryRanges;
        }
        if (options.DirectLightBenchmark is { } benchmark)
        {
            _previous = snapshot;
            var geometryMs = Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            var packingStart = Stopwatch.GetTimestamp();
            var reuseWord = benchmark is DdaDirectLightBenchmark.GpuCompactTilesWordReuse or DdaDirectLightBenchmark.GpuCompactTilesWordReuseRead;
            var compact = reuseWord || benchmark is DdaDirectLightBenchmark.GpuCompactTiles or DdaDirectLightBenchmark.GpuCompactTilesRead
                or DdaDirectLightBenchmark.GpuCompactTilesNoDda;
            var diagnostic = benchmark switch
            {
                DdaDirectLightBenchmark.GpuTilesRead or DdaDirectLightBenchmark.GpuCompactTilesRead
                    or DdaDirectLightBenchmark.GpuCompactTilesWordReuseRead => DdaLightListDiagnostic.Read,
                DdaDirectLightBenchmark.GpuTilesNoDda or DdaDirectLightBenchmark.GpuCompactTilesNoDda => DdaLightListDiagnostic.NoDda,
                _ => DdaLightListDiagnostic.None
            };
            VulkanDdaGpuLightGrid? lightGrid = benchmark == DdaDirectLightBenchmark.Forward ? null :
                new(snapshot.Configuration.Width, snapshot.Configuration.Height, benchmark == DdaDirectLightBenchmark.GpuClusters ? 32 : 1, compact);
            var words = VulkanDdaPixelLighting.Pack(_grid!, [], [], snapshot.ViewProjection, snapshot.CameraWorld,
                ReceiverRadius, directLights: lights[..lightCount], view: DdaLightingView.Direct, gpuGrid: lightGrid, cutaway: snapshot.Cutaway);
            return (new(null, words, GpuLightGroups: lightGrid.HasValue ? lightCount : 0, SplitGpuTiming: true,
                    CompactLightGroups: lightGrid?.CompactionGroups ?? 0, LightListDiagnostic: diagnostic, ReuseCompactLightWord: reuseWord),
                new(frameId, snapshot.Tick, 0, 0, 0, 0, 0, geometryMs, 0, 0,
                    geometryRanges.Length, PixelDraws: snapshot.Draws.Length,
                    PixelPackingMilliseconds: Stopwatch.GetElapsedTime(packingStart).TotalMilliseconds,
                    GridUpdate: gridUpdate, GridReason: reason, GridFirstRange: first, GridSplit: split, GridCells: _grid!.CellCount, CellListsChanged: changedCells,
                    GridUpdateMilliseconds: gridUpdateMilliseconds, ActiveDirectLights: lightCount));
        }
        if (options.PrioritizeProbeChanges && options.Lamp == null && _probes != null && sameScene &&
            !_previous!.GiLights.AsSpan().SequenceEqual(snapshot.GiLights.AsSpan()))
        {
            PrioritizeChangedLights(_probes, _previous.GiLights.AsSpan(), snapshot.GiLights.AsSpan());
            PrioritizeChangedLights(_probes, snapshot.GiLights.AsSpan(), _previous.GiLights.AsSpan());
        }
        var rebuildReceivers = _probes == null ||
            (!options.PerPixel && (!sameScene || !snapshot.Draws.AsSpan().SequenceEqual(_previous!.Draws.AsSpan())));
        // Current probes only bounce point lights. Keep sky and distant light active without a lamp.
        var directOnly = options.DirectOnly || lightCount == 0;
        if (!directOnly && rebuildReceivers)
            BuildReceivers(snapshot, manifest);
        var temporal = options.TemporalShadows && unobstructedHistory && options.PerPixel && options.Region == null &&
            options.Lamp == null && options.View != DdaLightingView.Indirect && !snapshot.Draws.IsEmpty && _grid!.GeometryBounds != null &&
            snapshot.GiLights.Any(light => light.ShadowRadius > 0);
        DdaShadowReprojection? reprojection = null;
        var movingCamera = false;
        if (temporal && _shadowFrames > 0 && sameScene && snapshot.ViewId == _previous!.ViewId &&
            snapshot.GiLights.AsSpan().SequenceEqual(_previous.GiLights.AsSpan()) &&
            TryGetShadowDirtyBounds(_previous.GiGeometry.AsSpan(), snapshot.GiGeometry.AsSpan(), out var changed) &&
            Matrix4x4.Invert(_previous.ViewProjection, out var inversePrevious))
        {
            movingCamera = snapshot.ViewProjection != _previous.ViewProjection;
            reprojection = new(_previous.ViewProjection, inversePrevious, changed);
        }
        else ResetShadowHistory();
        uint shadowHistory = 0;
        if (temporal)
        {
            _shadowFrames = Math.Min(8, _shadowFrames + 1);
            shadowHistory = (uint)(_shadowFrames | (_shadowPair << 8) | (movingCamera ? 1 << 16 : 0) |
                (options.FourShadowRaysOnReset ? 1 << 17 : 0) |
                (options.ExtraShadowRaysOnMixedReset || options.ExtraShadowRaysOnPenumbraReset ? 1 << 18 : 0) |
                (options.ExtraShadowRaysOnPenumbraReset ? 1 << 19 : 0) |
                (options.FourShadowRaysOnReprojectionReject ? 1 << 20 : 0) |
                (options.ShadowNeighborPenumbraRadius << 21) |
                (options.FourShadowRaysForPenumbraOnCameraMotion ? 1 << 24 : 0));
            _shadowPair = (_shadowPair + 1) % 8;
        }
        _previous = snapshot;
        if (_grid!.GeometryBounds == null) return (null, new(frameId, snapshot.Tick, 0, 0, 0, 0, 0,
            Stopwatch.GetElapsedTime(begin).TotalMilliseconds, 0, 0, GridUpdate: gridUpdate, GridReason: reason, GridFirstRange: first, GridSplit: split, GridCells: _grid.CellCount,
            CellListsChanged: changedCells, GridUpdateMilliseconds: gridUpdateMilliseconds));

        if (directOnly)
        {
            if (lightCount == 0)
            {
                _probes = null;
                _neighborhood = null;
            }
            var geometryMs = Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            var packingStart = Stopwatch.GetTimestamp();
            var words = VulkanDdaPixelLighting.Pack(_grid, [], [], snapshot.ViewProjection, snapshot.CameraWorld,
                ReceiverRadius, directLights: lights[..lightCount],
                // With zero GI probes, the indirect view skips direct, sky, rim and volume lighting
                // but preserves geometry, material sampling, cascades and the opaque GTAO input.
                view: options.MeasureGpu && options.ProfileEnvironment == EnvironmentProfile.MaskDepthDark
                    ? DdaLightingView.Indirect : DdaLightingView.Direct,
                shadowHistory: shadowHistory, reprojection: reprojection, environment: environment, cutaway: snapshot.Cutaway,
                directionalShadowCascades: options.DirectionalShadowCascades,
                profile: options.MeasureGpu ? options.ProfileEnvironment : EnvironmentProfile.Full, rayBounds: !temporal,
                receivers: snapshot.Draws.AsSpan(), stages: stages, skipShortGroups: options.SkipShortGroups);
            if (split != null && _active is { PacketValid: true } cached)
                split = split with
                {
                    BufferBytes = cached.Bytes + (_scratch?.Bytes ?? 0),
                    PacketReferences = cached.Offsets[^1],
                    PacketUpdates = cached.PacketUpdates,
                    PacketBytes = cached.PacketBytes + (_scratch?.PacketBytes ?? 0)
                };
            var cascades = words[9] == 0 ? 0 : (int)words[words[9]];
            var sunPacket = UseSunPacket(environment, _grid.GeometryBounds, cascades, temporal,
                options.MeasureGpu ? options.ProfileEnvironment : EnvironmentProfile.Full);
            return (new(null, words, TemporalShadows: temporal, SplitGpuTiming: options.MeasureGpu,
                    RayBounds: _grid.RayBoxes > 0, SunPacket: sunPacket,
                    ResidentGrid: options.MeasureGpu && options.ProfileEnvironment.Resident() ? _grid : null),
                new(frameId, snapshot.Tick, 0, 0, 0, 0, 0, geometryMs, 0, 0, geometryRanges.Length,
                    PixelDraws: snapshot.Draws.Length, PixelPackingMilliseconds: Stopwatch.GetElapsedTime(packingStart).TotalMilliseconds,
                    GridUpdate: gridUpdate, GridReason: reason, GridFirstRange: first, GridSplit: split, GridCells: _grid.CellCount, CellListsChanged: changedCells,
                    GridUpdateMilliseconds: gridUpdateMilliseconds, DdaStages: stages, ShadowHistoryFrames: _shadowFrames,
                    GridColumns: _grid.Columns, DomainCompacted: gridUpdate == DdaGridUpdate.Rebuilt && _grid.Compacted,
                    ShadowDirtyRegions: reprojection?.Changed.Length ?? 0, ShadowReprojectsCamera: movingCamera,
                    ActiveDirectLights: lightCount, ShadowCascades: cascades, SunPacket: sunPacket,
                    ShadowTriangles: cascades == 0 ? 0 : _grid.Geometry.Length,
                    RayBoxes: _grid.RayBoxes, BoxedReferences: _grid.BoxedReferences,
                    SunProjection: options.MeasureGpu && cascades == 2 ? SunProjectionSample.Read(words) : null,
                    SkyProjection: options.MeasureGpu && cascades != 0 && words[words[9] + DirectionalShadowLayout.SkyOffset] != 0
                        ? SkyProjectionSample.Read(words, snapshot.CameraWorld) : null,
                    SkySplitBlocks: cascades == 0 ? 0 : (int)words[words[9] + DirectionalShadowLayout.SplitBlocksOffset],
                    SkyPoolPages: cascades == 0 ? 0 : (int)words[words[9] + DirectionalShadowLayout.PoolPagesOffset],
                    SkyTileCapacity: cascades == 0 ? 0 : (int)words[words[9] + DirectionalShadowLayout.TileCapacityOffset],
                    SkyMapSize: cascades == 0 ? 0 : (int)words[words[9] + DirectionalShadowLayout.SkyOffset]));
        }

        var backend = recording.Resources.Device.PreparedBackend as VulkanRenderResourceBackend
            ?? throw new InvalidOperationException("Probe preview needs the snapshot's Vulkan backend.");
        DdaProbeLayoutBounds? layoutBounds = null;
        if (_probes == null)
        {
            // Keep the receiver area's automatic coverage when the profiling probes extend beyond it.
            var spreading = options.ProfileSpreadRegion.HasValue;
            var focus = spreading && options.Region is { } focusRegion
                ? BuildGrid(geometryRanges.Where(range => Intersects(range.Bounds, focusRegion)).ToArray(), manifest, out _)
                : _grid;
            var coarse = VulkanDdaProbePlacement.Place(backend, focus, Placement, fitBounds: options.Lamp == null,
                candidateRegion: options.ProbePlacementRegion);
            ReadOnlySpan<DdaProbeReceiver> receivers = options.ProbePlacementRegion.HasValue && options.Inspection is { } inspection
                ? inspection.Receivers.AsSpan() : _receivers;
            var layout = VulkanDdaProbePlacement.Refine(backend, focus, coarse, receivers, Placement, ReceiverRadius, 1);
            if (options.Lamp == null && !options.ProbePlacementRegion.HasValue && !options.ProfileProbeCount.HasValue)
                layout = VulkanDdaProbePlacement.AddLightCoverage(backend, _grid, layout, Placement, lights[..lightCount]);
            if (options.ProfileProbeCount is { } count)
            {
                var profilePlacement = spreading ? Placement with { Spacing = 2.5f } : Placement;
                layout = VulkanDdaProbePlacement.ExtendProfileLayout(backend, _grid, layout, profilePlacement, count);
            }
            var positions = layout.Select(probe => probe.Position).ToArray();
            _probes = new(positions, options.ProbeDirections ?? Directions, options.ProbeRayBudget ?? RayBudget,
                options.ProbeKernel, options.ProbeAgeLimitFrames);
            _placementBounds = _grid.GeometryBounds;
            _neighborhood = options.PerPixel && options.PixelProbeLookup != DdaPixelProbeLookup.FullScan && positions.Length != 0
                ? new(positions, ReceiverRadius) : null;
            _layoutAgeFrames = 0;
            if ((options.ProfileProbeCount.HasValue || options.ProbePlacementRegion.HasValue) && positions.Length > 0)
            {
                var minimum = positions[0];
                var maximum = minimum;
                foreach (var position in positions.AsSpan(1))
                {
                    minimum = Vector3.Min(minimum, position);
                    maximum = Vector3.Max(maximum, position);
                }
                layoutBounds = new([minimum.X, minimum.Y, minimum.Z], [maximum.X, maximum.Y, maximum.Z]);
            }
        }
        var geometry = Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
        _measurements?.Clear();
        begin = Stopwatch.GetTimestamp();
        ReadOnlySpan<DdaPointLight> probeLights = lights[..lightCount];
        Span<DdaPointLight> unboundedLights = stackalloc DdaPointLight[RenderPointLight.MaximumActiveLights];
        if (options.IgnoreProbeLightRange)
        {
            for (var index = 0; index < lightCount; index++)
                unboundedLights[index] = lights[index] with { InfluenceRadius = 0 };
            probeLights = unboundedLights[..lightCount];
        }
        var work = _probes.AdvanceScene(backend, _grid!, _albedos, probeLights, RayDistance, _measurements);
        _layoutAgeFrames++;
        var update = Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
        var updateGpu = MeasuredGpuMilliseconds();
        var updatedIndices = options.ObserveProbeUpdates ? _probes.UpdatedIndices(work).ToArray() : null;
        if (options.PerPixel)
        {
            begin = Stopwatch.GetTimestamp();
            var mask = options.Region is { } pixelRegion
                ? snapshot.Draws.Select(draw => Intersects(draw.Bounds, pixelRegion)).ToArray()
                : null;
            // Scene lights can illuminate receivers even when placement produced no valid probes.
            ReadOnlySpan<DdaPointLight> directLights = options.Lamp == null ? lights[..lightCount] : [];
            var pixelDraws = _probes.Positions.IsEmpty && directLights.IsEmpty && environment == null
                ? 0 : mask?.Count(draw => draw) ?? snapshot.Draws.Length;
            bool[]? fullScanDraws = null;
            var indexedDraws = _neighborhood == null ? 0 : pixelDraws;
            if (pixelDraws > 0 && _neighborhood is { } neighborhood && options.PixelProbeLookup == DdaPixelProbeLookup.Auto)
            {
                for (var index = 0; index < snapshot.Draws.Length; index++)
                {
                    if (mask?[index] == false || neighborhood.PrefersCells(snapshot.Draws[index].Bounds)) continue;
                    (fullScanDraws ??= new bool[snapshot.Draws.Length])[index] = true;
                    indexedDraws--;
                }
            }
            VulkanDdaLightTiles? tiles = options.DirectLightTiles && options.DirectLightRange > 0 && !directLights.IsEmpty
                ? new(snapshot.Configuration.Width, snapshot.Configuration.Height)
                : null;
            var tileBuildMilliseconds = 0.0;
            var graphics = pixelDraws == 0 ? null : new VulkanProbeLightingData(null,
                VulkanDdaPixelLighting.Pack(_grid!, _probes.Positions, _probes.Irradiance, snapshot.ViewProjection,
                    snapshot.CameraWorld, ReceiverRadius, indexedDraws > 0 ? _neighborhood : null, directLights, options.View,
                    shadowHistory, reprojection, options.DirectLightRange, tiles,
                    options.MeasureGpu && tiles.HasValue ? elapsed => tileBuildMilliseconds = elapsed : null,
                    environment: environment, cutaway: snapshot.Cutaway, directionalShadowCascades: options.DirectionalShadowCascades), mask,
                indexedDraws > 0 ? fullScanDraws : null, TemporalShadows: temporal);
            var preparation = Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            return (graphics, new(frameId, snapshot.Tick, _probes.Positions.Length, work.UpdatedProbes, work.ReservedRays,
                0, 0, geometry, update, 0, geometryRanges.Length, InspectFrame(), pixelDraws, preparation,
                ProbeUpdateGpuMilliseconds: updateGpu, MaxIndexedProbeCandidates: _neighborhood?.MaxCandidates ?? 0,
                LayoutAgeFrames: _layoutAgeFrames, LayoutBounds: layoutBounds, IndexedPixelDraws: indexedDraws,
                GridUpdate: gridUpdate, GridReason: reason, GridFirstRange: first, GridSplit: split, GridCells: _grid.CellCount, CellListsChanged: changedCells, GridUpdateMilliseconds: gridUpdateMilliseconds,
                ShadowHistoryFrames: _shadowFrames, ShadowDirtyRegions: reprojection?.Changed.Length ?? 0, ShadowReprojectsCamera: movingCamera,
                LightTileBuildMilliseconds: tileBuildMilliseconds, PrioritizedProbes: work.PrioritizedProbes,
                UpdatedProbeIndices: updatedIndices, ProbeAgeLimitFrames: _probes.ProbeAgeLimitFrames,
                AgeLimitedProbes: work.AgeLimitedProbes));
        }
        _measurements?.Clear();
        begin = Stopwatch.GetTimestamp();
        var light = VulkanDdaProbeSampling.Sample(backend, _grid!, _probes.Positions, _probes.Irradiance, _receivers, ReceiverRadius, _measurements);
        var colors = new Vector3[snapshot.Draws.Length];
        for (var index = 0; index < colors.Length; index++) colors[index] = snapshot.Draws[index].ColorLinear;
        var lit = 0;
        var peak = 0f;
        for (var index = 0; index < light.Length; index++)
        {
            var drawIndex = _drawIndices[index];
            var indirect = light[index].Irradiance;
            if (indirect.LengthSquared() > 0) lit++;
            peak = MathF.Max(peak, MathF.Max(indirect.X, MathF.Max(indirect.Y, indirect.Z)));
            colors[drawIndex] = Vector3.Min(Vector3.One, colors[drawIndex] * (Vector3.One + indirect));
        }
        var sampling = Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
        return (new(colors), new(frameId, snapshot.Tick, _probes.Positions.Length, work.UpdatedProbes, work.ReservedRays,
            lit, peak, geometry, update, sampling, geometryRanges.Length, InspectFrame(),
            ProbeUpdateGpuMilliseconds: updateGpu, MeshVisibilityGpuMilliseconds: MeasuredGpuMilliseconds(),
            GridUpdate: gridUpdate, GridReason: reason, GridFirstRange: first, GridSplit: split, GridCells: _grid.CellCount, CellListsChanged: changedCells, GridUpdateMilliseconds: gridUpdateMilliseconds,
            PrioritizedProbes: work.PrioritizedProbes, UpdatedProbeIndices: updatedIndices,
            ProbeAgeLimitFrames: _probes.ProbeAgeLimitFrames, AgeLimitedProbes: work.AgeLimitedProbes));

        DdaLightingObservation[]? InspectFrame() => options.Inspection is { } inspection && inspection.Ticks.Contains(snapshot.Tick)
            ? Inspect(backend, inspection.Receivers.AsSpan()) : null;
    }

    internal void Published(DdaSnapshotLightingFrame frame) => options.Observe?.Invoke(frame);

    internal void ResetShadowHistory() => (_shadowFrames, _shadowPair) = (0, 0);

    private static void PrioritizeChangedLights(VulkanDdaProbeUpdater updater, ReadOnlySpan<RenderPointLight> lights,
        ReadOnlySpan<RenderPointLight> other)
    {
        foreach (var light in lights)
        {
            var unchanged = false;
            foreach (var candidate in other)
            {
                // Indirect lighting samples the center of the light, regardless of its direct shadow radius.
                if ((candidate with { ShadowRadius = light.ShadowRadius }) != light) continue;
                unchanged = true;
                break;
            }
            if (!unchanged)
                updater.PrioritizeNear(new(light.Position, light.Position), ReceiverRadius + MathF.Max(ReceiverRadius, light.InfluenceRadius));
        }
    }

    internal static bool TryGetShadowDirtyBounds(ReadOnlySpan<RenderGiRange> previous, ReadOnlySpan<RenderGiRange> current,
        out RenderBounds[] bounds)
    {
        bounds = [];
        if (previous.Length != current.Length) return false;
        List<RenderBounds>? changed = null;
        for (var index = 0; index < current.Length; index++)
        {
            var old = previous[index];
            var next = current[index];
            if (old.Entity != next.Entity || old.Mesh != next.Mesh || old.Slot != next.Slot || old.Vertices != next.Vertices) return false;
            if (old.World == next.World && old.Bounds == next.Bounds) continue;
            var swept = new RenderBounds(Vector3.Min(old.Bounds.Minimum, next.Bounds.Minimum),
                Vector3.Max(old.Bounds.Maximum, next.Bounds.Maximum));
            // Snapshot ranges are ordered by entity, and material slots share its world bounds.
            if (changed is { Count: > 0 } && changed[^1] == swept) continue;
            if (changed?.Count == 16) return false;
            (changed ??= []).Add(swept);
        }
        if (changed != null) bounds = changed.ToArray();
        return true;
    }

    private bool ProbeVolumeChanged(RenderBounds? current)
    {
        if (current is not { } bounds || _placementBounds is not { } placed) return current != _placementBounds;
        // Compare with the last placement so streaming is handled without resetting for sub-cell movement.
        var shift = Vector3.Max(Vector3.Abs(bounds.Minimum - placed.Minimum), Vector3.Abs(bounds.Maximum - placed.Maximum));
        return MathF.Max(shift.X, MathF.Max(shift.Y, shift.Z)) >= Placement.Spacing;
    }

    private double? MeasuredGpuMilliseconds() =>
        _measurements is { Count: > 0 } ? _measurements.Sum(dispatch => dispatch.GpuMilliseconds) : null;

    private bool TryUpdateGrid(ReadOnlySpan<RenderGiRange> ranges, RenderContentManifest manifest, out int changedCells,
        ref string reason, ref int first)
    {
        changedCells = 0;

        var bounds = (RenderBounds[])_rangeBounds.Clone();
        var updates = new List<DdaTriangleUpdate>();
        var triangleIndex = 0;
        for (var rangeIndex = 0; rangeIndex < ranges.Length; rangeIndex++)
        {
            var range = ranges[rangeIndex];
            var previous = _geometry[rangeIndex];
            if (Incompatible(in previous, in range) is { } mismatch)
            {
                first = rangeIndex;
                reason = mismatch;
                return false;
            }
            if (range.World == previous.World)
            {
                triangleIndex += (int)range.Slot.IndexCount / 3;
                continue;
            }

            var mesh = (MeshDefinition)manifest.Resolve(range.Mesh).Definition;
            var mirrored = range.World.GetDeterminant() < 0;
            var material = _grid!.MaterialAt(triangleIndex);
            var minimum = new Vector3(float.PositiveInfinity);
            var maximum = new Vector3(float.NegativeInfinity);
            var end = range.Slot.FirstIndex + range.Slot.IndexCount;
            for (var index = (int)range.Slot.FirstIndex; index < end; index += 3)
            {
                var triangle = Triangle(mesh, range.World, index, mirrored, material, range.Vertices);
                updates.Add(new(triangleIndex++, triangle));
                Include(triangle, ref minimum, ref maximum);
            }
            bounds[rangeIndex] = new(minimum, maximum);
        }

        var globalMinimum = bounds[0].Minimum;
        var globalMaximum = bounds[0].Maximum;
        foreach (var range in bounds.AsSpan(1))
        {
            globalMinimum = Vector3.Min(globalMinimum, range.Minimum);
            globalMaximum = Vector3.Max(globalMaximum, range.Maximum);
        }
        if (!_grid!.TryUpdate(CollectionsMarshal.AsSpan(updates), new(globalMinimum, globalMaximum), out changedCells, out reason)) return false;
        _rangeBounds = bounds;
        return true;
    }

    private static class LocalUpdatePreparation
    {
        // Run once before the first scene grid is built. Crossing a plane exercises
        // cell edits and CSR resizing without touching the actual scene or the GPU.
        static LocalUpdatePreparation()
        {
            var triangle = new DdaTriangle(new(.25f, .25f, .25f), new(.25f, .75f, .25f), new(.25f, .25f, .75f), 0);
            var grid = new VulkanDdaGrid([triangle], reserveMotionCells: true);
            var moved = new DdaTriangle(triangle.A + Vector3.UnitX, triangle.B + Vector3.UnitX, triangle.C + Vector3.UnitX, triangle.Material);
            var (minimum, maximum) = VulkanDdaGrid.Bounds(moved);
            var updates = new List<DdaTriangleUpdate>();
            updates.Add(new(0, moved));
            _ = grid.TryUpdate(CollectionsMarshal.AsSpan(updates), new(minimum, maximum), out _);
        }

        internal static void EnsureInitialized() { }
    }

    internal static VulkanDdaGrid BuildGrid(ReadOnlySpan<RenderGiRange> ranges, RenderContentManifest manifest, out Vector3[] albedos,
        Span<RenderBounds> rangeBounds = default, bool reserveMotionCells = false, VulkanDdaGrid? previous = null, bool adaptiveDomain = false)
    {
        var materials = new Dictionary<Vector3, int>();
        long triangleCount = 0;
        foreach (var range in ranges) triangleCount += range.Slot.IndexCount / 3;
        VulkanDdaGrid.ValidateTriangleCount(triangleCount);
        var triangles = new DdaTriangle[(int)triangleCount];
        int[]? groupEnds = null;
        var cursor = 0;
        for (var rangeIndex = 0; rangeIndex < ranges.Length; rangeIndex++)
        {
            var range = ranges[rangeIndex];
            var mesh = (MeshDefinition)manifest.Resolve(range.Mesh).Definition;
            if (!materials.TryGetValue(range.ColorLinear, out var material)) materials.Add(range.ColorLinear, material = materials.Count);
            var mirrored = range.World.GetDeterminant() < 0;
            var end = range.Slot.FirstIndex + range.Slot.IndexCount;
            var firstTriangle = cursor;
            for (var index = (int)range.Slot.FirstIndex; index < end; index += 3)
                triangles[cursor++] = Triangle(mesh, range.World, index, mirrored, material, range.Vertices);
            if (range.UseRayBounds)
            {
                groupEnds ??= new int[triangles.Length];
                groupEnds.AsSpan(firstTriangle, cursor - firstTriangle).Fill(cursor);
            }
            if (rangeBounds.IsEmpty) continue;
            var minimum = new Vector3(float.PositiveInfinity);
            var maximum = new Vector3(float.NegativeInfinity);
            foreach (var triangle in triangles.AsSpan(firstTriangle, cursor - firstTriangle))
                Include(triangle, ref minimum, ref maximum);
            rangeBounds[rangeIndex] = new(minimum, maximum);
        }
        albedos = materials.OrderBy(entry => entry.Value).Select(entry => entry.Key).ToArray();
        return VulkanDdaGrid.TakeOwnership(triangles, reserveMotionCells, previous, groupEnds, adaptiveDomain);
    }

    private static void Include(DdaTriangle triangle, ref Vector3 minimum, ref Vector3 maximum)
    {
        var (lower, upper) = VulkanDdaGrid.Bounds(triangle);
        minimum = Vector3.Min(minimum, lower);
        maximum = Vector3.Max(maximum, upper);
    }

    private void BuildReceivers(RenderSnapshotData snapshot, RenderContentManifest manifest)
    {
        var receivers = new List<DdaProbeReceiver>();
        var indices = new List<int>();
        for (var drawIndex = 0; drawIndex < snapshot.Draws.Length && receivers.Count < VulkanDdaProbeSampling.MaximumReceivers; drawIndex++)
        {
            var draw = snapshot.Draws[drawIndex];
            if (options.Region is { } region && !Intersects(draw.Bounds, region)) continue;
            var mesh = (MeshDefinition)manifest.Resolve(draw.Mesh).Definition;
            var mirrored = draw.World.GetDeterminant() < 0;
            var center = (draw.Bounds.Minimum + draw.Bounds.Maximum) * .5f;
            var receiver = new DdaProbeReceiver(center, Vector3.UnitY);
            var best = 0f;
            var end = draw.Slot.FirstIndex + draw.Slot.IndexCount;
            for (var index = (int)draw.Slot.FirstIndex; index < end; index += 3)
            {
                var (a, b, c, _) = Triangle(mesh, draw.World, index, mirrored, 0, snapshot.Vertices(draw));
                var normal = Vector3.Cross(b - a, c - a);
                var area = normal.LengthSquared();
                // Prefer an upward-facing triangle on floors, ramps and steps.
                var score = normal.Y > 0 ? area : area * .01f;
                if (score <= best) continue;
                best = score;
                receiver = new((a + b + c) / 3, Vector3.Normalize(normal));
            }
            receivers.Add(receiver);
            indices.Add(drawIndex);
        }
        _receivers = [.. receivers];
        _drawIndices = [.. indices];
    }

    private DdaLightingObservation[] Inspect(VulkanRenderResourceBackend backend, ReadOnlySpan<DdaProbeReceiver> receivers)
    {
        var rays = new DdaRay[receivers.Length];
        for (var i = 0; i < rays.Length; i++)
            rays[i] = new(new(receivers[i].Position + Vector3.UnitY * .002f, Vector3.UnitY, RayDistance), 0);
        var ceilings = VulkanDdaRayTracer.Trace(backend, _grid!, rays);
        var samples = VulkanDdaProbeSampling.Sample(backend, _grid!, _probes!.Positions, _probes.Irradiance, receivers, ReceiverRadius,
            neighborhood: _neighborhood);
        var result = new DdaLightingObservation[receivers.Length];
        Span<int> candidates = stackalloc int[VulkanDdaProbes.MaximumProbes];
        for (var i = 0; i < result.Length; i++)
        {
            var sample = samples[i];
            var candidateCount = _neighborhood?.GetCandidates(receivers[i].Position, candidates);
            result[i] = new(ceilings[i]?.Distance, sample.VisibleProbes, sample.Irradiance.X, sample.Irradiance.Y, sample.Irradiance.Z,
                candidateCount);
        }
        return result;
    }

    private static DdaTriangle Triangle(MeshDefinition mesh, Matrix4x4 world, int index, bool mirrored, int material,
        MeshVertexOverrides vertices)
    {
        return new(Position(0), Position(mirrored ? 2 : 1), Position(mirrored ? 1 : 2), material);
        Vector3 Position(int corner)
        {
            int vertex = (int)mesh.Indices[index + corner];
            var p = mesh.Vertices[vertex];
            if (vertices.Count > 0) p = vertices.Adjust(vertex, p);
            return Vector3.Transform(p, world);
        }
    }

    private static bool Intersects(RenderBounds left, RenderBounds right) =>
        Vector3.LessThanOrEqualAll(left.Minimum, right.Maximum) && Vector3.LessThanOrEqualAll(right.Minimum, left.Maximum);
}
