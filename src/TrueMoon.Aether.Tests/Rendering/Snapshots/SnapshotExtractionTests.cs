using System.Numerics;
using System.Runtime.CompilerServices;
using TrueMoon.Aether.Ecs.Rendering;
using TrueMoon.Aether.Ecs.Transforms;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Aether.Runtime.Rendering.Resources;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;
using TrueMoon.Aether.Tests.Rendering.Resources;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering.Snapshots;

public sealed class SnapshotExtractionTests
{
    [Fact]
    public async Task SkyProbeIsDetachedAndDoesNotAffectCasters()
    {
        await using var f = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true });
        var field = new VoxelSkyField(1, 1, 1, [SkyOccupancy.Air]);
        f.World.AddComponent(f.First, new MeshSkyVisibility(0) { Probe = field.Sample(0, 0, 0) });
        var frame = await f.CaptureAsync();
        f.Advance(1);
        f.World.SetComponent(f.First, default(MeshSkyVisibility));
        var after = await f.CaptureAsync(1);
        Assert.Equal(1, frame.Draws[0].SkyProbe.Open);
        Assert.Equal(default, after.Draws[0].SkyProbe);
        Assert.Equal(frame.GiGeometry.ToArray(), after.GiGeometry.ToArray());
    }

    [Fact]
    public void BoxRimPreservesNormalMapAndProbeSelection()
    {
        foreach (bool fullScan in new[] { false, true })
        foreach (bool normal in new[] { false, true })
        for (int i = 0; i <= 255; i++)
        {
            var flags = VulkanPrimitiveRenderer.PackDrawFlags(fullScan, normal, i / 255f);
            Assert.Equal((float)i, MathF.Floor(flags / 4));
            Assert.Equal(normal, flags % 4 >= 2);
            Assert.Equal(fullScan, flags % 2 == 0);
        }
    }

    [Theory]
    [InlineData(-.01f)]
    [InlineData(1.01f)]
    [InlineData(float.NaN)]
    public async Task BoxRimIsPerDrawAndValidatedBeforeCulling(float invalid)
    {
        await using var f = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true, FrustumCulling = true });
        f.World.AddComponent(f.First, new MeshBoxRim(.4f));
        var lit = await f.CaptureAsync();
        Assert.Equal(.4f, lit.Draws[0].BoxRimStrength);
        Assert.Equal(0f, lit.Draws[1].BoxRimStrength);
        f.Advance(1);
        f.World.SetComponent(f.First, new MeshBoxRim(0));
        var off = await f.CaptureAsync(1);
        Assert.Equal(0f, off.Draws[0].BoxRimStrength);
        Assert.Equal(lit.GiGeometry.ToArray(), off.GiGeometry.ToArray());
        var hidden = f.AddRenderer(Matrix4x4.CreateTranslation(0, 0, 30));
        f.World.AddComponent(hidden, new MeshBoxRim(invalid));
        f.Advance(2);
        await Assert.ThrowsAsync<RenderContentException>(() => f.CaptureAsync(2));
    }

    [Fact]
    public void ScaledGroupsKeepTheirPrefixesAndUseIndependentPivots()
    {
        Vector3 p = new(1,2,-1);
        var groups = MeshVertexOverrides.ScaleGroups([p,-p], 6, 3, .25f);
        Assert.Equal(p, groups.Pivot(0));
        Assert.Equal(-p, groups.Pivot(1));
        foreach (int i in new[] { 0, 2, 6, 8, 12 }) Assert.Equal(p, groups.Adjust(i,p));
        Assert.Equal(p * .75f, groups.Adjust(3,Vector3.Zero));
        Assert.Equal(p * -.75f, groups.Adjust(11,Vector3.Zero));
        Assert.Equal(0, groups.Offset(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => MeshVertexOverrides.ScaleGroups([],6,3,.5f));
        Assert.Throws<ArgumentOutOfRangeException>(() => MeshVertexOverrides.ScaleGroups([p],6,7,.5f));
        Assert.Throws<ArgumentOutOfRangeException>(() => MeshVertexOverrides.ScaleGroups([p],6,3,float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => MeshVertexOverrides.ScaleGroups([new(6,0,0)],6,3,.5f));
    }

    [Fact]
    public async Task GroupSizeMustAddressTheWholeMeshBeforeUpload()
    {
        await using var f = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true });
        f.World.AddComponent(f.First, MeshVertexOverrides.ScaleGroups([Vector3.Zero],1,1,.5f));
        await Assert.ThrowsAsync<RenderContentException>(() => f.CaptureAsync());
    }

    [Fact]
    public async Task CameraCutawayIsDetachedOptInAndLeavesCastersIntact()
    {
        await using var f = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true });
        f.World.AddComponent(f.First, new MeshFade(.6f) { UseCameraCutaway = true });
        var before = await f.CaptureAsync();
        Assert.Null(before.Cutaway);
        var target = new CameraCutaway(new(1, 2, 3), .45f, .4f, .15f) { SpatialFeather = true };
        f.World.AddComponent(f.Camera, target);
        f.Advance(1);
        var frame = await f.CaptureAsync(1);
        Assert.Equal(target, frame.Cutaway);
        Assert.True(frame.Draws[0].UseCameraCutaway);
        Assert.False(frame.Draws[1].UseCameraCutaway);
        Assert.Equal(.6f, frame.Draws[0].Fade);
        Assert.Equal(before.PayloadBytes + Unsafe.SizeOf<CameraCutaway>(), frame.PayloadBytes);
        Assert.Equal(before.GiGeometry.ToArray(), frame.GiGeometry.ToArray());
        f.World.SetComponent(f.Camera, target with { Feather = float.NaN });
        f.Advance(2);
        await Assert.ThrowsAsync<RenderContentException>(() => f.CaptureAsync(2));
        Assert.Equal(target, frame.Cutaway);
        Assert.Throws<RenderContentException>(() => (target with { Radius = 0 }).Validate());
        Assert.Throws<RenderContentException>(() => (target with { HalfLength = -1 }).Validate());
        Assert.Throws<RenderContentException>(() => (target with { Center = new(float.PositiveInfinity) }).Validate());
    }

    [Theory]
    [InlineData(-.01f)]
    [InlineData(1.01f)]
    [InlineData(float.NaN)]
    public async Task SkyFloorIsPerReceiverAndValidatedEvenWhenCulled(float invalid)
    {
        await using var f = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true, FrustumCulling = true });
        f.World.AddComponent(f.First, new MeshSkyVisibility(.8f));
        var original = await f.CaptureAsync();
        Assert.Equal(.8f, original.Draws[0].MinimumSkyVisibility);
        Assert.Equal(0f, original.Draws[1].MinimumSkyVisibility);
        f.Advance(1);
        f.World.SetComponent(f.First, new MeshSkyVisibility(0));
        var next = await f.CaptureAsync(1);
        Assert.Equal(0f, next.Draws[0].MinimumSkyVisibility);
        Assert.Equal(original.GiGeometry.ToArray(), next.GiGeometry.ToArray());
        var hidden = f.AddRenderer(Matrix4x4.CreateTranslation(0, 0, 30));
        f.World.AddComponent(hidden, new MeshSkyVisibility(invalid));
        f.Advance(2);
        await Assert.ThrowsAsync<RenderContentException>(() => f.CaptureAsync(2));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FrustumAdmissionKeepsIntersectingBoundsAndOffscreenCasters(bool orthographic)
    {
        await using var f = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true, FrustumCulling = true, MaximumDrawRanges = 2 });
        if (orthographic)
        {
            f.World.RemoveComponent<PerspectiveCamera>(f.Camera);
            f.World.AddComponent(f.Camera, new OrthographicCamera(2.25f, .1f, 20, uint.MaxValue, default));
        }
        var behind = f.AddRenderer(Matrix4x4.CreateTranslation(0, 0, 10));
        f.AddRenderer(Matrix4x4.CreateTranslation(-100, 0, 0));
        f.AddRenderer(Matrix4x4.CreateTranslation(0, 100, 0));
        f.AddRenderer(Matrix4x4.CreateTranslation(0, 0, -100000));
        f.World.AddComponent(f.First, new MeshFade(.75f));
        var snapshot = await f.CaptureAsync();
        Assert.Equal(new[] { f.First, f.Second }, snapshot.Draws.Select(draw => draw.Entity));
        Assert.Equal(.75f, snapshot.Draws[0].Fade);
        Assert.Equal(0f, snapshot.Draws[1].Fade);
        Assert.Equal(6, snapshot.GiGeometry.Length);
        f.Advance(1);
        f.World.AddComponent(behind, new MeshFade(float.NaN));
        await Assert.ThrowsAsync<RenderContentException>(() => f.CaptureAsync(1));
    }

    [Fact]
    public async Task LightingSnapshotDetachesWorldPointLightsAndIgnoresCameraLayers()
    {
        await using var t = await SnapshotFixture.CreateAsync(new RenderSnapshotOptions { CaptureGiGeometry = true });
        t.World.SetComponent(t.Second, t.World.GetComponent<MeshRenderer>(t.Second) with { Layers = 2 });
        t.World.SetComponent(t.Camera, PerspectiveCamera.Default with { Layers = 1 });
        var first = t.World.CreateEntity();
        var disabled = t.World.CreateEntity();
        t.World.AddComponent(first, new PointLight(new(1, .5f, .25f), 12));
        t.World.AddComponent(first, new WorldTransform(Matrix4x4.CreateTranslation(3, 5, 7), 0));
        t.World.AddComponent(disabled, new PointLight(Vector3.One, 10, Enabled: false));

        var before = await t.CaptureAsync();
        Assert.Equal(new RenderPointLight(first, new(3, 5, 7), new(12, 6, 3)), Assert.Single(before.GiLights));
        Assert.Equal(t.First, Assert.Single(before.Draws).Entity);
        Assert.Equal(new[] { t.First, t.Second }, before.GiGeometry.Select(item => item.Entity));
        Assert.Equal(256L + Unsafe.SizeOf<RenderDrawRange>() + 2L * Unsafe.SizeOf<RenderGiRange>() +
            Unsafe.SizeOf<RenderPointLight>(), before.PayloadBytes);

        t.Advance(1);
        t.World.SetComponent(first, new WorldTransform(Matrix4x4.CreateTranslation(-2, 4, 6), 1));
        t.World.SetComponent(first, new PointLight(new(.25f, .5f, 1), 8) { ShadowRadius = .5f, InfluenceRadius = 4 });
        var after = await t.CaptureAsync(1);
        Assert.Equal(new RenderPointLight(first, new(-2, 4, 6), new(2, 4, 8), .5f, 4), Assert.Single(after.GiLights));
        Assert.Equal(new Vector3(3, 5, 7), Assert.Single(before.GiLights).Position);
        Assert.Equal(0f, Assert.Single(before.GiLights).InfluenceRadius);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task ExplicitCamera_DetachesOrderedExactRevisionsAffineBoundsAndLinearTint(bool external)
    {
        var content = ResourceTestFixture.ChangedContent(ResourceTestFixture.Content(), .5f);
        await using var t = await SnapshotFixture.CreateAsync(content: content);
        var shear = Matrix4x4.Identity; shear.M21 = 1.5f;
        t.World.SetComponent(t.First, new WorldTransform(shear, 0));
        var renderer = t.World.GetComponent<MeshRenderer>(t.First);
        t.World.SetComponent(t.First, renderer with { TintEnabled = true, TintLinear = new(.5f, 1, 0) });
        // Dense pool order is deliberately reversed; extraction order is entity/slot order.
        var second = t.World.GetComponent<MeshRenderer>(t.Second); t.World.RemoveComponent<MeshRenderer>(t.First); t.World.AddComponent(t.First, renderer with { TintEnabled = true, TintLinear = new(.5f, 1, 0) });
        var configuration = external ? t.Configuration with { Camera = RenderCameraSource.External(Matrix4x4.CreateTranslation(0, 0, 6), PerspectiveCamera.Default) } : t.Configuration;
        var result = await t.CaptureAsync(configuration: configuration);
        Assert.Equal(new[] { t.First, t.Second }, result.Draws.Select(draw => draw.Entity));
        var first = result.Draws[0]; Assert.Equal(shear, first.World);
        Assert.Equal(new Vector3(-1.25f, -.5f, -.5f), first.Bounds.Minimum); Assert.Equal(new Vector3(1.25f, .5f, .5f), first.Bounds.Maximum);
        Assert.InRange(first.ColorLinear.X, .10702f, .10703f); Assert.InRange(first.ColorLinear.Y, .21404f, .21405f); Assert.Equal(0, first.ColorLinear.Z);
        Assert.InRange(result.Draws[1].ColorLinear.X, .21404f, .21405f); Assert.Equal(second, t.World.GetComponent<MeshRenderer>(t.Second));
        Assert.Equal(renderer.Mesh, first.Mesh); Assert.Equal(renderer.Bindings, first.Bindings);
        Assert.Equal(t.Device.Identity, result.Identity); Assert.Equal(t.Content.Digest, result.ManifestDigest);
        Assert.Equal(7, result.SourceRevision); Assert.Equal(0UL, result.Tick); Assert.Equal(1UL, result.BindingRevision); Assert.Equal(1UL, result.Sequence);
        Assert.Equal(t.Device.Generation, result.DeviceGeneration); Assert.Equal(t.View.Id, result.ViewId);
        Assert.Equal(Matrix4x4.CreateTranslation(0, 0, 6), result.CameraWorld);
        Assert.Equal(PerspectiveCamera.Default.CreateViewProjection(result.CameraWorld, 640, 360), result.ViewProjection);
        Assert.Equal(PerspectiveCamera.Default.ClearColorSrgb, result.ClearColorSrgb);
        Assert.Equal(256L + 2L * Unsafe.SizeOf<RenderDrawRange>(), result.PayloadBytes);
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<RenderDrawRange>());
        Assert.Equal(result.PayloadBytes, t.View.Counts.PayloadBytes); Assert.Equal(1, t.View.Counts.Snapshots);
        Assert.Equal(3, t.Host.Content.Counts.LeaseCount); // root, ready binding, one shared current/pending envelope
        t.World.DestroyEntity(t.First); Assert.Equal(shear, result.Draws[0].World); Assert.Equal(renderer.Mesh, result.Draws[0].Mesh);
    }

    [Theory]
    [InlineData(false, 0U, 0U, 0)] [InlineData(true, 0U, uint.MaxValue, 0)]
    [InlineData(false, uint.MaxValue, uint.MaxValue, 0)] [InlineData(true, uint.MaxValue, uint.MaxValue, 1)]
    [InlineData(true, 2U, 1U, 0)] [InlineData(true, 3U, 1U, 1)]
    public async Task EnabledAndMasks_SelectDrawsWithoutChangingWorld(bool enabled, uint layers, uint cameraLayers, int expected)
    {
        await using var t = await SnapshotFixture.CreateAsync(); t.World.DestroyEntity(t.Second);
        var value = t.World.GetComponent<MeshRenderer>(t.First) with { Enabled = enabled, Layers = layers };
        t.World.SetComponent(t.First, value);
        t.World.SetComponent(t.Camera, PerspectiveCamera.Default with { Layers = cameraLayers });
        var result = await t.CaptureAsync(); Assert.Equal(expected, result.Draws.Length); Assert.Equal(value, t.World.GetComponent<MeshRenderer>(t.First));
        Assert.Equal(256L + expected * (long)Unsafe.SizeOf<RenderDrawRange>(), result.PayloadBytes);
    }

    [Fact]
    public async Task OrthographicCamera_PreservesHeightAndDepthWhileResizing()
    {
        await using var t = await SnapshotFixture.CreateAsync();
        t.World.RemoveComponent<PerspectiveCamera>(t.Camera);
        var settings = new OrthographicCamera(4, 1, 9, 1, new(.1f, .2f, .3f));
        t.World.AddComponent(t.Camera, settings);
        t.World.SetComponent(t.Second, t.World.GetComponent<MeshRenderer>(t.Second) with { Layers = 2 });

        var initial = await t.CaptureAsync();
        var resized = await t.CaptureAsync(configuration: t.Configuration with { Width = 960, SurfaceGeneration = 2 });

        Assert.Equal(t.First, Assert.Single(resized.Draws).Entity);
        Assert.Equal(settings.ClearColorSrgb, resized.ClearColorSrgb);
        Assert.Equal(initial.ViewProjection.M22, resized.ViewProjection.M22);
        Assert.Equal(initial.ViewProjection.M11 * 2 / 3, resized.ViewProjection.M11, 6);
        Assert.Equal(new Vector3(0, -.5f, 0), Vector3.Transform(new(0, 1, 5), resized.ViewProjection));
        Assert.Equal(new Vector3(0, -.5f, 1), Vector3.Transform(new(0, 1, -3), resized.ViewProjection));
        Assert.Equal(new(.25f, -.5f, .5f), Vector3.Transform(new(4f / 3, 1, 1), resized.ViewProjection));
    }

    [Theory]
    [InlineData("key")] [InlineData("binding")] [InlineData("tint")] [InlineData("missing-transform")]
    [InlineData("tick")] [InlineData("nan-matrix")] [InlineData("singular")]
    [InlineData("projective")] [InlineData("bounds-overflow")] [InlineData("appearance")]
    public async Task InvalidHiddenRenderer_IsRejectedBeforeVisibilityAndPreservesCurrent(string change)
    {
        await using var t = await SnapshotFixture.CreateAsync(); var previous = await t.CaptureAsync(); t.Advance(1);
        var renderer = t.World.GetComponent<MeshRenderer>(t.First) with { Enabled = false, Layers = 0 };
        switch (change)
        {
            case "key": renderer = renderer with { Mesh = default }; break;
            case "binding": renderer = renderer with { Bindings = renderer.Mesh }; break;
            case "tint": renderer = renderer with { TintLinear = new(float.NaN) }; break;
            case "missing-transform": t.World.RemoveComponent<WorldTransform>(t.First); break;
            case "tick": t.World.SetComponent(t.First, new WorldTransform(Matrix4x4.Identity, 0)); break;
            case "nan-matrix": var nan = Matrix4x4.Identity; nan.M11 = float.NaN; t.World.SetComponent(t.First, new WorldTransform(nan, 1)); break;
            case "singular": t.World.SetComponent(t.First, new WorldTransform(Matrix4x4.CreateScale(0), 1)); break;
            case "projective": var projective = Matrix4x4.Identity; projective.M14 = .1f; t.World.SetComponent(t.First, new WorldTransform(projective, 1)); break;
            case "bounds-overflow": var huge = Matrix4x4.Identity; huge.M41 = float.MaxValue; huge.M11 = float.MaxValue; t.World.SetComponent(t.First, new WorldTransform(huge, 1)); break;
            case "appearance": t.World.AddComponent(t.First, new PrimitiveAppearance(Vector3.One, true)); break;
        }
        t.World.SetComponent(t.First, renderer);
        await Assert.ThrowsAsync<RenderContentException>(() => t.CaptureAsync(1));
        Assert.Same(previous, t.View.Current); Assert.Equal(1, t.View.Counts.Snapshots); Assert.Equal(previous.PayloadBytes, t.View.Counts.PayloadBytes);
        Assert.Equal(3, t.Host.Content.Counts.LeaseCount); Assert.False(t.World.IsFaulted);
    }

    [Theory]
    [InlineData("missing-camera")] [InlineData("foreign")] [InlineData("stale")] [InlineData("missing-transform")]
    [InlineData("tick")] [InlineData("scale")] [InlineData("shear")] [InlineData("reflection")]
    [InlineData("nonfinite")] [InlineData("settings")] [InlineData("ambiguous")] [InlineData("two-projections")]
    public async Task ExplicitCamera_InvalidPartitionsNeverSelectAnotherCamera(string change)
    {
        await using var t = await SnapshotFixture.CreateAsync(); var previous = await t.CaptureAsync(); t.Advance(1);
        var configuration = t.Configuration;
        switch (change)
        {
            case "missing-camera": t.World.RemoveComponent<PerspectiveCamera>(t.Camera); break;
            case "foreign": configuration = configuration with { Camera = RenderCameraSource.FromEntity(new(Guid.NewGuid(), t.Camera.Index, t.Camera.Generation)) }; break;
            case "stale": t.World.DestroyEntity(t.Camera); break;
            case "missing-transform": t.World.RemoveComponent<WorldTransform>(t.Camera); break;
            case "tick": t.World.SetComponent(t.Camera, new WorldTransform(Matrix4x4.Identity, 0)); break;
            case "scale": t.World.SetComponent(t.Camera, new WorldTransform(Matrix4x4.CreateScale(2), 1)); break;
            case "reflection": t.World.SetComponent(t.Camera, new WorldTransform(Matrix4x4.CreateScale(-1, 1, 1), 1)); break;
            case "shear": var shear = Matrix4x4.Identity; shear.M21 = .1f; t.World.SetComponent(t.Camera, new WorldTransform(shear, 1)); break;
            case "nonfinite": var invalid = Matrix4x4.Identity; invalid.M41 = float.PositiveInfinity; t.World.SetComponent(t.Camera, new WorldTransform(invalid, 1)); break;
            case "settings": t.World.SetComponent(t.Camera, PerspectiveCamera.Default with { Near = 0 }); break;
            case "ambiguous": configuration = configuration with { Camera = new(t.Camera, Matrix4x4.Identity, PerspectiveCamera.Default) }; break;
            case "two-projections": t.World.AddComponent(t.Camera, new OrthographicCamera(4, 1, 9, 1, Vector3.Zero)); break;
        }
        configuration = configuration with { CameraRevision = 2 };
        var expected = change == "missing-camera" ? typeof(KeyNotFoundException) : change is "foreign" or "stale" or "ambiguous" ? typeof(RenderResourceException) : typeof(RenderContentException);
        await Assert.ThrowsAsync(expected, () => t.CaptureAsync(1, configuration));
        Assert.Same(previous, t.View.Current); Assert.Equal(1, t.View.Counts.Snapshots); Assert.Equal(3, t.Host.Content.Counts.LeaseCount);
    }

    [Theory]
    [InlineData(0, 2, false)] [InlineData(1, 1, true)] [InlineData(1, 2, false)] [InlineData(2, 2, true)]
    public async Task RangeLimit_BeforeAtAndAfterBoundaryNeverTruncates(int limit, int entities, bool succeeds)
    {
        await using var t = await SnapshotFixture.CreateAsync(new() { MaximumDrawRanges = limit });
        if (entities == 1) t.World.DestroyEntity(t.Second);
        if (succeeds) { var data = await t.CaptureAsync(); Assert.Equal(entities, data.Draws.Length); }
        else { var error = await Assert.ThrowsAsync<RenderResourceException>(() => t.CaptureAsync()); Assert.Equal(RenderResourceError.LimitExceeded, error.Error); Assert.Null(t.View.Current); Assert.Equal(0, t.View.Counts.PayloadBytes); Assert.Equal(2, t.Host.Content.Counts.LeaseCount); }
    }

    [Theory]
    [InlineData(-1, false)] [InlineData(0, true)] [InlineData(1, true)]
    public async Task PayloadLimit_ExactElementBytesBoundaryIsCheckedBeforePublication(int offset, bool succeeds)
    {
        var expected = 256L + 2L * Unsafe.SizeOf<RenderDrawRange>();
        await using var t = await SnapshotFixture.CreateAsync(new() { MaximumPayloadBytes = expected + offset, MaximumRetainedBytes = expected + offset });
        if (succeeds) Assert.Equal(expected, (await t.CaptureAsync()).PayloadBytes);
        else { await Assert.ThrowsAsync<RenderResourceException>(() => t.CaptureAsync()); Assert.Null(t.View.Current); Assert.Equal(0, t.View.Counts.PayloadBytes); Assert.Equal(2, t.Host.Content.Counts.LeaseCount); }
    }
}
