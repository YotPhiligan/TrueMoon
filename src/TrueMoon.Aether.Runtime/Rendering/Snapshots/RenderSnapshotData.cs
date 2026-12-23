using System.Collections.Immutable;
using System.Numerics;
using TrueMoon.Aether.Ecs;
using TrueMoon.Aether.Ecs.Rendering;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Resources;
using TrueMoon.Aether.Scenes;

namespace TrueMoon.Aether.Runtime.Rendering.Snapshots;

/// <summary>Detached value draw. The handle grants no ownership or use after its recording/submission owner is released.</summary>
/// <param name="Entity">Transient source identity.</param><param name="World">Complete affine matrix.</param><param name="Bounds">Conservative world AABB.</param>
/// <param name="Mesh">Exact mesh revision.</param><param name="Bindings">Exact binding revision.</param><param name="Material">Exact material revision.</param>
/// <param name="Handle">Prepared device-local mesh handle.</param><param name="Slot">Ordered mesh index range.</param><param name="ColorLinear">Decoded base times effective instance tint.</param>
public readonly record struct RenderDrawRange(EntityHandle Entity, Matrix4x4 World, RenderBounds Bounds, RenderAssetKey Mesh,
    RenderAssetKey Bindings, RenderAssetKey Material, RenderResourceHandle Handle, MeshSlot Slot, Vector3 ColorLinear)
{
    /// <summary>Transform applied before interpolation in the textured vertex stage.</summary>
    public TextureTransform TextureTransform { get; init; }
    /// <summary>Optional world-projected terrain neighbourhood.</summary>
    public TerrainProjection Terrain { get; init; }
    internal int VertexSet { get; init; }
    /// <summary>Screen-door coverage reduction for this draw, independent of GI.</summary>
    public float Fade { get; init; }
    /// <summary>Whether this draw uses the camera's cutaway when available.</summary>
    public bool UseCameraCutaway { get; init; }
    /// <summary>Minimum fraction of unoccluded sky irradiance on this receiver.</summary>
    public float MinimumSkyVisibility { get; init; }
    /// <summary>Static sky classification for this receiver.</summary>
    public VoxelSkyProbe SkyProbe { get; init; }
    /// <summary>Environment rim strength on a centered unit box, independent of GI.</summary>
    public float BoxRimStrength { get; init; }
}

// CPU geometry only. The snapshot's retained manifest resolves the mesh revision.
internal readonly record struct RenderGiRange(EntityHandle Entity, Matrix4x4 World, RenderBounds Bounds, RenderAssetKey Mesh,
    MeshSlot Slot, Vector3 ColorLinear, bool UseRayBounds = false, MeshVertexOverrides Vertices = default);

internal readonly record struct RenderPointLight(EntityHandle Entity, Vector3 Position, Vector3 LinearIntensity,
    float ShadowRadius = 0, float InfluenceRadius = 0)
{
    internal const int MaximumActiveLights = 8;
    internal const int MaximumBenchmarkLights = 128;
}

/// <summary>Detached immutable inspection data, independent of World and native lifetime. Rendering requires a live recording/use owner.</summary>
public sealed class RenderSnapshotData
{
    internal RenderSnapshotData(Guid viewId, RenderResourceIdentity identity, SceneId scene, long sourceRevision, ulong tick,
        ulong sequence, ulong bindingRevision, ulong deviceGeneration, RenderContentHash manifest, RenderViewConfiguration configuration,
        Matrix4x4 cameraWorld, Matrix4x4 viewProjection, Vector3 clear, ImmutableArray<RenderDrawRange> draws, long payloadBytes,
        ImmutableArray<RenderGiRange> giGeometry = default, ImmutableArray<RenderPointLight> giLights = default,
        SceneEnvironment? environment = null, CameraCutaway? cutaway = null)
    { ViewId = viewId; Identity = identity; SceneId = scene; SourceRevision = sourceRevision; Tick = tick; Sequence = sequence;
        BindingRevision = bindingRevision; DeviceGeneration = deviceGeneration; ManifestDigest = manifest; Configuration = configuration;
        CameraWorld = cameraWorld; ViewProjection = viewProjection; ClearColorSrgb = clear; Draws = draws; PayloadBytes = payloadBytes;
        Environment = environment;
        Cutaway = cutaway;
        GiGeometry = giGeometry.IsDefault ? [] : giGeometry; GiLights = giLights.IsDefault ? [] : giLights; }
    /// <summary>Unique process-local view identity.</summary>
    public Guid ViewId { get; }
    /// <summary>Exact session/World/project/build/catalog identity.</summary>
    public RenderResourceIdentity Identity { get; }
    /// <summary>Captured persistent source scene.</summary>
    public SceneId SceneId { get; }
    /// <summary>Initial source authoring revision.</summary>
    public long SourceRevision { get; }
    /// <summary>Complete WorldTransform tick shared by every required transform.</summary>
    public ulong Tick { get; }
    /// <summary>Strictly increasing successful publication sequence; no wrap.</summary>
    public ulong Sequence { get; }
    /// <summary>Exact atomic resource binding revision.</summary>
    public ulong BindingRevision { get; }
    /// <summary>Exact device generation.</summary>
    public ulong DeviceGeneration { get; }
    /// <summary>Exact frozen content fingerprint.</summary>
    public RenderContentHash ManifestDigest { get; }
    /// <summary>Frozen camera selection/external values, extent and generations.</summary>
    public RenderViewConfiguration Configuration { get; }
    /// <summary>Validated proper rigid camera pose.</summary>
    public Matrix4x4 CameraWorld { get; }
    /// <summary>RH row-vector Vulkan depth[0,1] view/projection, Y flipped once.</summary>
    public Matrix4x4 ViewProjection { get; }
    /// <summary>Encoded-sRGB background; do not encode again.</summary>
    public Vector3 ClearColorSrgb { get; }
    /// <summary>Copied draw values ordered by entity index then first index.</summary>
    public ImmutableArray<RenderDrawRange> Draws { get; }
    internal ImmutableArray<MeshVertexOverrides> VertexSets { get; init; } = [];
    internal MeshVertexOverrides Vertices(RenderDrawRange draw) =>
        draw.VertexSet == 0 ? default : VertexSets[draw.VertexSet - 1];
    internal ImmutableArray<RenderGiRange> GiGeometry { get; }
    /// <summary>Detached scene sky and distant light values for this tick, if supplied.</summary>
    public SceneEnvironment? Environment { get; }
    /// <summary>World-space cutaway of the camera used for this snapshot.</summary>
    public CameraCutaway? Cutaway { get; }
    internal ImmutableArray<DirectionalLight> Directions { get; init; }
    internal ImmutableArray<RenderPointLight> GiLights { get; }
    /// <summary>Accounted header plus draw array element bytes. Caller-retained inspection copies do not grant live leases.</summary>
    public long PayloadBytes { get; }
}

/// <summary>View-owned counters, including failed retirement owners.</summary>
/// <param name="Snapshots">Distinct retained envelopes.</param><param name="PayloadBytes">Accounted live buffer bytes.</param>
/// <param name="Submissions">Accepted uncollected uses.</param><param name="HasPending">Latest mailbox entry exists.</param>
/// <param name="HasRecording">A recording is outstanding.</param><param name="Closed">Admission is stopped or fenced.</param>
public sealed record RenderSnapshotCounts(int Snapshots, long PayloadBytes, int Submissions, bool HasPending, bool HasRecording, bool Closed);
