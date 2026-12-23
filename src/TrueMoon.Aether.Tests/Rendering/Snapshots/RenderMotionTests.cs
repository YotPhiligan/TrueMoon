using System.Numerics;
using TrueMoon.Aether.Ecs.Rendering;
using TrueMoon.Aether.Ecs.Transforms;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering.Snapshots;

public sealed class RenderMotionTests
{
    [Fact]
    public async Task RepeatedTickBlendsCameraPartsShadowsAndCutawayWithoutWritingWorld()
    {
        await using var f = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true, FrustumCulling = true });
        var history = new RenderMotionHistory();
        var source = new RenderSceneSource(f.World, f.Content, new(Guid.NewGuid()), 7, f.Configuration.Camera)
            { MotionTargets = [f.First] };
        f.World.AddComponent(f.Camera, new CameraCutaway(Vector3.Zero, .4f, .4f, .1f));
        Assert.Null(history.Sample(source, 0, .5f));
        f.Advance(1);
        f.World.SetComponent(f.First, new WorldTransform(Matrix4x4.CreateTranslation(1, 0, 0), 1));
        f.World.SetComponent(f.Camera, new WorldTransform(Matrix4x4.CreateTranslation(1, 0, 6), 1));
        f.World.SetComponent(f.Camera, new CameraCutaway(Vector3.UnitX, .4f, .4f, .1f));
        foreach (float t in new[] { 0f, .5f, 1f })
        {
            var snapshot = await f.CaptureAsync(1, f.Configuration with { Pose = history.Sample(source, 1, t) });
            Assert.Equal(1UL, snapshot.Tick);
            Assert.Equal(t, snapshot.CameraWorld.M41);
            Assert.Equal(t, snapshot.Cutaway!.Value.Center.X);
            Assert.Equal(t, snapshot.Draws[0].World.M41);
            Assert.Equal(snapshot.Draws[0].World, snapshot.GiGeometry[0].World);
            Assert.Equal(snapshot.Draws[0].Bounds, snapshot.GiGeometry[0].Bounds);
            Assert.Equal(2f, snapshot.Draws[1].World.M41);
            Assert.Equal(1f, f.World.GetComponent<WorldTransform>(f.First).Matrix.M41);
        }
        f.Advance(3);
        f.World.SetComponent(f.First, new WorldTransform(Matrix4x4.Identity, 3));
        Assert.Null(history.Sample(source, 3, .5f));
        history.Reset();
        Assert.Null(history.Sample(source, 3, .5f));
    }

    [Fact]
    public void OrbitPreservesRadiusAndTakesShortPathAcrossAngleWrap()
    {
        static Matrix4x4 Eye(float degrees)
        {
            var eye = Matrix4x4.CreateRotationX(-.6f) * Matrix4x4.CreateRotationY(float.DegreesToRadians(degrees));
            eye.Translation = 12 * Vector3.TransformNormal(Vector3.UnitZ, eye);
            return eye;
        }
        var a = Eye(359);
        var b = Eye(1);
        var mid = RenderMotionHistory.Blend(a, b, .5f, 1, 0);
        Assert.True(Vector3.Distance(mid.Translation, Eye(0).Translation) < .0001f);
        Assert.Equal(1f, mid.GetDeterminant(), 5);
        Assert.Equal(b, RenderMotionHistory.Blend(a, b, 1, 1, 0));
        Assert.Equal(Eye(110), RenderMotionHistory.Blend(a, Eye(110), .2f, 1, 0));
    }

    [Fact]
    public void TeleportsAndScaleChangesSnap()
    {
        var jump = Matrix4x4.CreateTranslation(20, 0, 0);
        Assert.Equal(jump, RenderMotionHistory.Blend(Matrix4x4.Identity, jump, .5f, 1));
        var scale = Matrix4x4.CreateScale(2);
        Assert.Equal(scale, RenderMotionHistory.Blend(Matrix4x4.Identity, scale, .5f, 1));
    }
}
