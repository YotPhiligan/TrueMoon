using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using TrueMoon;
using TrueMoon.Aether.Ecs;
using TrueMoon.Aether.Ecs.Rendering;
using TrueMoon.Aether.Ecs.Transforms;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime;
using TrueMoon.Aether.Runtime.Ecs;
using TrueMoon.Aether.Runtime.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;
using TrueMoon.Aether.Scenes;
using TrueMoon.Aether.Sessions;
using TrueMoon.Diagnostics;
using TrueMoon.Services;

namespace RenderSurface.Game;

/// <summary>Two fixed-light receivers with a sliding door and a moving block.</summary>
public sealed class ShadowGame : IRenderSnapshotGameSession, IGameSessionEntry, IGameScenarioObservationSource
{
    private const int DoorTick = 90;
    private const int BlockStartTick = 150;
    private const int BlockStopTick = 162;
    private const float BlockStartX = 5.2f;
    private const float BlockStopX = 3;
    private static readonly SceneId Scene = new(new Guid("3d4c82ee-1f91-4ff5-b542-fb7aa42c674c"));
    private readonly IFactory<World> _worlds;
    private readonly IEventsSource? _events;
    private readonly RenderContentManifest _content;
    private World? _world;
    private EntityHandle _camera;
    private EntityHandle _door;
    private EntityHandle _block;
    private float _blockX = BlockStartX;
    private float _shadowRadius;
    private float _cameraTravel;
    private float _cameraPan;

    private ShadowGame(IFactory<World> worlds, IEventsSource? events)
    {
        _worlds = worlds;
        _events = events;
        var build = RenderContentHash.FromBytes(SHA256.HashData(File.ReadAllBytes(typeof(ShadowGame).Assembly.Location)));
        _content = BuiltinRenderContent.Create(new("4716d534-193a-4b12-a058-73a71d1fb340"), build, Guid.NewGuid());
    }

    public static IGameSession Create(IServiceResolver? services) => new ShadowGame(
        services?.Resolve<IFactory<World>>() ?? new Factory<World>(() => new()),
        services?.TryResolve<IEventsSourceFactory>()?.Create("TrueMoon.Aether.ShadowFixture"));

    public ulong TickNumber { get; private set; }
    public long Revision { get; private set; } = -1;
    public uint PatternColor => 0xff000000;

    public void Load(SceneSnapshot scene)
    {
        if (_world != null) throw new InvalidOperationException("Use a fresh game for a new scene.");
        Revision = scene.Revision;
        // The non-rendering marker is a fixture input, with X carrying the light radius.
        var markers = scene.CopyEntities();
        _shadowRadius = markers.SingleOrDefault(entity => entity.Id == "shadow-radius")?.X ?? 0;
        _cameraTravel = markers.SingleOrDefault(entity => entity.Id == "shadow-camera")?.X ?? 0;
        _world = _worlds.Create();
        _camera = _world.CreateEntity();
        _world.AddComponent(_camera, new OrthographicCamera(8, .1f, 20, uint.MaxValue, new(.04f, .05f, .07f)));
        _world.AddComponent(_camera, new WorldTransform(
            Matrix4x4.CreateWorld(new Vector3(0, 10, 0), -Vector3.UnitY, -Vector3.UnitZ), TickNumber));
        AddBox(new(0, -.1f, 0), new(12, .2f, 6), new(.19f, .19f, .19f));
        AddBox(new(0, 1.45f, 0), new(.18f, 2.9f, 6), new(.35f, .35f, .35f));
        AddBox(new(-3, 1.15f, -2.95f), new(6, 2.3f, .1f), new(.55f, .20f, .12f));
        AddBox(new(3, 1.15f, -2.95f), new(6, 2.3f, .1f), new(.12f, .38f, .55f));
        AddBox(new(-4, 1.1f, -.7f), new(.25f, 2.2f, .24f), new(.30f, .27f, .17f));
        AddBox(new(-2, 1.1f, -.7f), new(.25f, 2.2f, .24f), new(.30f, .27f, .17f));
        _door = AddBox(new(-3, 1, -.7f), new(1.65f, 2, .18f), new(.37f, .27f, .17f));
        _block = AddBox(new(BlockStartX, .9f, -.55f), new(1, 1.8f, .8f), new(.18f, .35f, .25f));
        AddLight(new(-3, 3.8f, -1.85f), new(1, .83f, .66f), 68);
        AddLight(new(3, 3.8f, -1.85f), new(.64f, .84f, 1), 68);
    }

    public void Tick()
    {
        var world = _world ?? throw new InvalidOperationException("Load first.");
        TickNumber++;
        if (_cameraTravel > 0)
        {
            _cameraPan = _cameraTravel * (CameraSweep(40, 112) + CameraSweep(138, 178));
            var position = new Vector3(_cameraPan, 10, .45f * _cameraPan);
            var forward = new Vector3(-.25f * _cameraPan, -10, -.7f * _cameraPan);
            world.SetComponent(_camera, new WorldTransform(Matrix4x4.CreateWorld(position, forward, -Vector3.UnitZ), TickNumber));
        }
        if (TickNumber == DoorTick)
        {
            world.SetComponent(_door, BoxTransform(new(-5.35f, 1, -.7f), new(1.65f, 2, .18f)));
            _events?.Write(DiagnosticLevel.Information, 2301, "ShadowFixture.DoorOpened", "Door opened at tick {Tick}",
                TickProperties);
        }
        if (TickNumber is >= BlockStartTick and <= BlockStopTick)
        {
            var progress = (TickNumber - BlockStartTick) / (float)(BlockStopTick - BlockStartTick);
            _blockX = float.Lerp(BlockStartX, BlockStopX, progress);
            world.SetComponent(_block, BoxTransform(new(_blockX, .9f, -.55f), new(1, 1.8f, .8f)));
            if (TickNumber == BlockStopTick)
                _events?.Write(DiagnosticLevel.Information, 2302, "ShadowFixture.BlockStopped", "Block stopped at tick {Tick}",
                    TickProperties);
        }
        world.Query<WorldTransform>().ForEachWrite((EntityHandle entity, ref WorldTransform transform) =>
            transform = transform with { Tick = TickNumber });
    }

    public RenderSceneSource ReadRenderScene() => new(_world ?? throw new InvalidOperationException("Load first."), _content,
        Scene, Revision, RenderCameraSource.FromEntity(_camera));

    public GameScenarioSnapshot? ReadScenarioObservation() => new(TickNumber, 1,
        [KeyValuePair.Create("door.open", new GameScenarioNumber(TickNumber >= DoorTick ? 1 : 0, "state")),
         KeyValuePair.Create("block.x", new GameScenarioNumber(_blockX, "world-unit")),
         KeyValuePair.Create("light.shadowRadius", new GameScenarioNumber(_shadowRadius, "world-unit")),
         KeyValuePair.Create("camera.pan", new GameScenarioNumber(_cameraPan, "world-unit"))]);

    private float CameraSweep(ulong start, ulong end) => TickNumber > start && TickNumber < end
        ? MathF.Sin(MathF.PI * (TickNumber - start) / (end - start)) : 0;

    private IReadOnlyDictionary<string, string?> TickProperties() =>
        new Dictionary<string, string?> { ["Tick"] = TickNumber.ToString(CultureInfo.InvariantCulture) };

    private EntityHandle AddBox(Vector3 position, Vector3 size, Vector3 tint)
    {
        var entity = _world!.CreateEntity();
        _world.AddComponent(entity, new MeshRenderer(_content.Resolve(RenderContentProfile.CubeAssetId, RenderContentProfile.MeshKindId).Key,
            _content.Resolve(RenderContentProfile.CubeBindingSetAssetId, RenderContentProfile.BindingSetKindId).Key,
            true, uint.MaxValue, true, tint));
        _world.AddComponent(entity, BoxTransform(position, size));
        return entity;
    }

    private WorldTransform BoxTransform(Vector3 position, Vector3 size) =>
        new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(position), TickNumber);

    private void AddLight(Vector3 position, Vector3 color, float intensity)
    {
        var entity = _world!.CreateEntity();
        var light = new PointLight(color, intensity) { ShadowRadius = _shadowRadius };
        light.Validate();
        _world.AddComponent(entity, light);
        _world.AddComponent(entity, new WorldTransform(Matrix4x4.CreateTranslation(position), TickNumber));
    }

    public void Dispose()
    {
        _world?.Dispose();
        _world = null;
    }
}
