using System;
using System.Linq;
using System.Numerics;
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
using TrueMoon.Services;

namespace RenderSurface.Game;

public sealed class TexturedMeshGame(IFactory<World> worlds, RenderContentManifest content)
    : IRenderSnapshotGameSession, IGameBuildSessionEntry
{
    private World? _world;
    private EntityHandle _entity;
    private bool _mipDistanceProof;
    private static readonly SceneId Scene = new(new("448edc79-8803-4dc0-b24b-9445695d980b"));

    public static IGameSession Create(IServiceResolver? services, RenderContentManifest content) =>
        new TexturedMeshGame(services?.Resolve<IFactory<World>>() ?? new Factory<World>(() => new()), content);

    public ulong TickNumber { get; private set; }
    public long Revision { get; private set; } = -1;
    public uint PatternColor => 0xff000000;

    public void Load(SceneSnapshot scene)
    {
        if (_world != null) throw new InvalidOperationException("Use a fresh session for a new build.");
        Revision = scene.Revision;
        _mipDistanceProof = scene.Id == "mip-sampler-surface";
        _world = worlds.Create();
        _entity = _world.CreateEntity();
        var bindings = content.Entries.Single(entry => entry.Key.KindId == RenderContentProfile.BindingSetKindId);
        var mesh = ((MaterialBindingSetDefinition)bindings.Definition).Mesh;
        _world.AddComponent(_entity, new MeshRenderer(mesh, bindings.Key, true, uint.MaxValue, false, Vector3.One));
        _world.AddComponent(_entity, new WorldTransform(Matrix4x4.Identity, TickNumber));
    }

    public void Tick()
    {
        var world = _world ?? throw new InvalidOperationException("Load first.");
        world.SetComponent(_entity, new WorldTransform(Matrix4x4.Identity, ++TickNumber));
    }

    public RenderSceneSource ReadRenderScene()
    {
        var far = _mipDistanceProof && TickNumber != 0;
        var distance = _mipDistanceProof ? (far ? 10 : 2) : 4;
        return new(_world ?? throw new InvalidOperationException("Load first."), content, Scene, Revision,
            RenderCameraSource.External(Matrix4x4.CreateTranslation(0, 0, distance), PerspectiveCamera.Default), far ? 2UL : 1UL);
    }

    public void Dispose()
    {
        _world?.Dispose();
        _world = null;
    }
}
