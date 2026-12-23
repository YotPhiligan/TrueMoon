using System.Numerics;
using TrueMoon.Aether.Ecs.Rendering;
using TrueMoon.Aether.Ecs.Transforms;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Resources;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;
using TrueMoon.Aether.Runtime;
using TrueMoon.Aether.Runtime.Gpu;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Aether.Runtime.Rendering;
using TrueMoon.Aether.Tests.Runtime;
using TrueMoon.Aether.Tests.Rendering.Snapshots;
using TrueMoon.Configuration;
using TrueMoon.Dependencies;
using TrueMoon.Extensions.DependencyInjection;
using Xunit;

namespace TrueMoon.Aether.Tests.Configuration;

public sealed class RenderPipelineTests
{
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, 1, 1)]
    [InlineData(4, 1, 1)]
    [InlineData(5, 2, 1)]
    [InlineData(58010, 14503, 1)]
    [InlineData(131072, 32768, 1)]
    [InlineData(131073, 32768, 2)]
    [InlineData(2097152, 32768, 16)]
    public void SkyDispatchCoversPartialGroupsAndRows(uint triangles, uint columns, uint rows)
    {
        Assert.Equal((columns, rows), VulkanPrimitiveRenderer.SkyDispatch(triangles));
    }

    [Fact]
    public void HeightFogIntegratesOnlyTheVisibleSegmentAndFollowsTheEnvironment()
    {
        var box = new ForwardVolume(Vector3.Zero, Vector3.One, .1f, Vector3.One, 0, 0)
            { Shafts = new(1, 0, 1) };
        var options = new AetherRenderPipelineOptions().UseSkyLight(Vector3.One).UseForwardVolume(box);
        var env = new AetherRenderPipeline(options).Lighting!.Environment;
        Assert.Equal(box, new SceneEnvironment(Vector3.One).Resolve(env).Volume);
        Assert.Equal(0, box.OpacityToward(Vector3.UnitX * 2, Vector3.UnitZ));
        Assert.Equal(0, box.OpacityToward(Vector3.UnitZ, Vector3.UnitZ));
        Assert.InRange(box.OpacityToward(-2 * Vector3.UnitZ, 5 * Vector3.UnitZ), .157f, .159f);
        Assert.InRange(box.OpacityToward(Vector3.Zero, Vector3.UnitZ), .082f, .083f);
        var layered = box with { Shafts = new(1, 1, 1) };
        Assert.True(layered.OpacityToward(-Vector3.UnitY * .5f, Vector3.UnitZ) >
            layered.OpacityToward(Vector3.UnitY * .5f, Vector3.UnitZ));
        Assert.Throws<ArgumentOutOfRangeException>(() => box.OpacityToward(Vector3.Zero, Vector3.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => options.UseForwardVolume(box with { Shafts = new(1, -1, 1) }));
        Assert.Throws<ArgumentOutOfRangeException>(() => options.UseForwardVolume(box with { Shafts = new(float.NaN, 1, 1) }));
        Assert.Throws<ArgumentOutOfRangeException>(() => options.UseForwardVolume(box with { Shafts = new(1, 1, 2) }));
    }

    [Fact]
    public void ScreenContactsRequireCascadesAndRespectDynamicLighting()
    {
        var box = new ForwardVolume(Vector3.Zero, Vector3.One, .04f, Vector3.One, .65f, .42f);
        Assert.False(box.ScreenSpace);
        var screen = box with { ScreenSpace = true };
        var options = new AetherRenderPipelineOptions().UseSkyLight(Vector3.One).UseForwardVolume(screen);
        Assert.Throws<InvalidOperationException>(() => new AetherRenderPipeline(options));
        options.DirectionalShadowCascades = 2;
        var env = new AetherRenderPipeline(options).Lighting!.Environment;
        Assert.Equal(screen, new SceneEnvironment(Vector3.One).Resolve(env).Volume);
        options.TemporalShadows = true;
        Assert.Throws<InvalidOperationException>(() => new AetherRenderPipeline(options));
    }

    [Fact]
    public void VolumeIsOptionalValidatedAndSurvivesSceneLightingOverrides()
    {
        var box = new ForwardVolume(Vector3.Zero, Vector3.One, .04f, Vector3.One, .6f, .4f);
        var options = new AetherRenderPipelineOptions().UseSkyLight(Vector3.One).UseForwardVolume(box);
        var profile = new AetherRenderPipeline(options).Lighting!.Environment;
        Assert.Equal(box, new SceneEnvironment(Vector3.One).Resolve(profile).Volume);
        Assert.Throws<ArgumentOutOfRangeException>(() => options.UseForwardVolume(box with { Contact = float.NaN }));
        Assert.Throws<ArgumentOutOfRangeException>(() => options.UseForwardVolume(box with { Extent = Vector3.Zero }));
        options.UseForwardVolume(box with { Contact = 0, Density = 0 });
        Assert.Null(new AetherRenderPipeline(options).Lighting!.Environment!.Volume);
        Assert.Null(options.UseUnlit().Volume);
    }

    [Fact]
    public void ProfilingKeepsTheDepthMapsWhenIsolatingLightContributions()
    {
        var pipeline = new AetherRenderPipeline(new AetherRenderPipelineOptions()
            .UseDirectionalShadowMaps(2).UseSkyLight(Vector3.One)
            .AddDirectionalLight(Vector3.UnitY, Vector3.One, .018f));
        var grid = new VulkanDdaGrid([new(Vector3.Zero, Vector3.UnitX, Vector3.UnitY, 0)]);
        uint[] Pack(EnvironmentProfile profile, int count = 2) => VulkanDdaPixelLighting.Pack(grid, [], [],
            Matrix4x4.CreateOrthographic(15, 10, .1f, 80), Matrix4x4.Identity, 1,
            environment: pipeline.Lighting!.Environment, directionalShadowCascades: count, profile: profile);

        var full = Pack(EnvironmentProfile.Full);
        var layout = (int)full[9];
        var sky = (int)full[layout + 17];
        var env = (int)full[8];
        Assert.Equal(2u, full[layout]);
        Assert.Equal(grid.SkyWords, env - sky);
        foreach (var mode in Enum.GetValues<EnvironmentProfile>())
        {
            // The mask controls require screen GTAO, a volume and ray bounds.
            // This fixture deliberately has none of them.
            if (mode.FastLight() || mode.SunCounters() || mode.FocusedSun())
            {
                Assert.Throws<InvalidOperationException>(() => Pack(mode));
                continue;
            }
            var words = Pack(mode);
            Assert.Equal(full[..sky], words[..sky]);
            Assert.Equal(full[layout..], words[layout..]);
            Assert.Equal(mode is EnvironmentProfile.NoSky or EnvironmentProfile.NoEnvironment ? 0f : 1f,
                BitConverter.UInt32BitsToSingle(words[env]));
            Assert.Equal(mode is EnvironmentProfile.NoSun or EnvironmentProfile.NoEnvironment ? 0u : 1u, words[env + 6]);
            if (mode == EnvironmentProfile.OpenSky)
                Assert.All(words[sky..env], word => Assert.Equal(float.NegativeInfinity, BitConverter.UInt32BitsToSingle(word)));
            else Assert.Equal(full[sky..env], words[sky..env]);
        }
        Assert.Throws<InvalidOperationException>(() => Pack(EnvironmentProfile.OpenSky, 0));
        Assert.Equal(0u, full[env+4] >> 4);
        Assert.Equal(Pack(EnvironmentProfile.SunSkip), Pack(EnvironmentProfile.SunLit));
        Assert.Equal(1u, Pack(EnvironmentProfile.SunLit)[env+4] >> 4);
        Assert.Equal(2u, Pack(EnvironmentProfile.SunHard)[env+4] >> 4);
        Assert.Equal(3u, Pack(EnvironmentProfile.SunFilter)[env+4] >> 4);
        Assert.Throws<InvalidOperationException>(() => Pack(EnvironmentProfile.SunSkip, 0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(45)]
    [InlineData(180)]
    [InlineData(315)]
    public void SkyFollowsVisibleReceiversWithoutMovingSunOrRemovingCasters(int yaw)
    {
        var grid = new VulkanDdaGrid([
            new(new(-20,0,-12), new(-19,0,-12), new(-20,1,-12), 0),
            new(new(31,8,45), new(32,8,45), new(31,9,46), 0)]);
        var light = new SceneEnvironment(Vector3.One, new DirectionalLight(Vector3.UnitY, Vector3.One)).Resolve(null);
        var vp = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180) * Matrix4x4.CreateOrthographic(15, 10, .1f, 80);
        uint[] Pack(params RenderDrawRange[] draws) => VulkanDdaPixelLighting.Pack(grid, [], [], vp, Matrix4x4.Identity, 1,
            environment: light, directionalShadowCascades: 2, rayBounds: true, receivers: draws);
        var a = new RenderDrawRange { Bounds = new(new(7.5f,1.75f,20.5f), new(8,2,21)) };
        var b = new RenderDrawRange { Bounds = new(new(33,11,46), new(34,11.3f,46.6f)) };
        var original = Pack();
        var moved = Pack(a,b);
        Assert.Equal(moved, Pack(b,a,a));
        var sample = SkyProjectionSample.Read(moved, Matrix4x4.Identity);
        Assert.Equal(new SkyProjectionSample(21,7,34,0), sample);
        int h = (int)moved[9], first = h + DirectionalShadowLayout.SkyOffset + 1;
        Assert.Equal(original[..first], moved[..first]);
        Assert.Equal(original[(first+3)..], moved[(first+3)..]);
        Assert.Equal(DirectionalShadowLayout.DepthBytes(original,h), DirectionalShadowLayout.DepthBytes(moved,h));
    }

    [Fact]
    public void ReceiverFocusCanRecoverAnInvalidOpticalAxis()
    {
        var layout = new DirectionalShadowLayout(2,1024,default,default,default,default,10,Vector3.Zero);
        var casters = new RenderBounds(new(-127.5f,-50,-50),new(60,125.3f,10));
        var far = new RenderDrawRange { Bounds = new(new(20,-25,0),new(22,-23,2)) };
        Assert.Equal(new Vector3(0,-2,1),layout.CenterSkyOnReceivers([far],casters).SkyFocus);
        Assert.Equal(layout,layout.CenterSkyOnReceivers([],casters));
        var rejected = layout with { SkyFocus = null };
        Assert.Equal(rejected, rejected.CenterSkyOnReceivers([], casters));
        Assert.Equal(layout with { SkyFocus = new Vector3(0, -2, 1) },
            rejected.CenterSkyOnReceivers([far], casters));
    }

    [Theory]
    [InlineData(768, 1024, 896f)]
    [InlineData(-1024, -768, -896f)]
    [InlineData(-128, 128, 0f)]
    [InlineData(768, 1024.125f, null)]
    [InlineData(-1024.125f, -769, null)]
    [InlineData(800, 1024.125f, null)]
    [InlineData(-128, 128.125f, null)]
    [InlineData(-127.75f, 128.25f, null)] // Width 256, but no whole-unit center.
    public void SkyPlacementRequiresAnIntegralCenterInsideBothLimits(float lo, float hi, float? expected)
    {
        var box = new RenderBounds(new(lo, 0, 0), new(hi, 1, 1));
        var draw = new RenderDrawRange { Bounds = new(Vector3.Zero, Vector3.One) };
        var light = new SceneEnvironment(Vector3.One, new DirectionalLight(Vector3.UnitY, Vector3.One)).Resolve(null);
        var layout = DirectionalShadowLayout.Create(2, box, Matrix4x4.Identity, light)!.Value;
        var moved = layout.CenterSkyOnReceivers([draw], box);
        Assert.Equal(expected, moved.SkyFocus?.X);
        Assert.Equal(layout with { SkyFocus = moved.SkyFocus }, moved);
    }

    [Fact]
    public void SkyMapsRecoverOnThePackedPathWithoutEnablingDisabledProfiles()
    {
        var grid = new VulkanDdaGrid([
            new(new(-10,0,0), new(-9,0,0), new(-10,1,1), 0),
            new(new(124,0,0), new(125,0,0), new(124,1,1), 0)]);
        var light = new SceneEnvironment(Vector3.One, new DirectionalLight(Vector3.UnitY, Vector3.One)).Resolve(null);
        var draw = new RenderDrawRange { Bounds = new(new(123,0,0), new(125,1,1)) };
        var vp = Matrix4x4.CreateTranslation(-120, 0, 0) * Matrix4x4.CreateOrthographic(15, 10, .1f, 80);
        uint[] Pack(EnvironmentProfile profile, bool rayBounds, params RenderDrawRange[] draws) =>
            VulkanDdaPixelLighting.Pack(grid, [], [], vp, Matrix4x4.Identity, 1,
                environment: light, directionalShadowCascades: 2, profile: profile, rayBounds: rayBounds, receivers: draws);
        static uint Size(uint[] words) => words[words[9] + DirectionalShadowLayout.SkyOffset];
        var original = Pack(EnvironmentProfile.Full, true);
        Assert.Equal(0u, Size(original));
        Assert.Equal(0u, Size(Pack(EnvironmentProfile.SkyDda, true, draw)));
        Assert.Equal(0u, Size(Pack(EnvironmentProfile.Full, false, draw)));
        var recovered = Pack(EnvironmentProfile.Full, true, draw);
        Assert.Equal(DirectionalShadowLayout.SkySide, Size(recovered));
        Assert.Equal(118, SkyProjectionSample.Read(recovered, Matrix4x4.Identity).X);
        Assert.Equal(SunProjectionSample.Read(original), SunProjectionSample.Read(recovered));
    }

    [Fact]
    public void SkyCountersReduceShardsWithoutMergingDirectionsOrSummingPeaks()
    {
        var words = new uint[VulkanSkyCounters.Words];
        const int offset = 4 * 48 * 64;
        void Set(int field, uint value, int shard = 0) => words[offset + field * 64 + shard] = value;
        Set(0, 100); Set(1, 2); Set(5, 1); Set(8, 60); Set(8, 40, 63); Set(9, 12); Set(37, 1);
        Set(10, 9); Set(47, 2, 63); Set(11, 1); Set(12, 1); Set(13, 1); Set(14, 1);
        Set(15, 4); Set(16, 2); Set(17, 1); Set(18, 1); Set(46, 1, 63);
        Set(19, 1); Set(20, 1); Set(21, 1); Set(26, 1);
        Set(22, uint.MaxValue); Set(22, 7, 63); Set(33, uint.MaxValue); Set(33, 7, 63);
        var counters = VulkanSkyCounters.Decode(words);
        Assert.Equal(5, counters.Length);
        Assert.Equal("Up", counters[0].Direction);
        Assert.Equal(0, counters[0].References);
        var last = counters[4];
        Assert.Equal("-Z", last.Direction);
        Assert.Equal(16384, last.Tiles);
        Assert.Equal(60, last.Peak);
        Assert.Equal(12, last.ExcessReferences);
        Assert.Equal(1, last.PoolPagesDenied);
        Assert.Equal(0, last.PoolPagesUsed);
        Assert.Equal((long)uint.MaxValue + 7, last.OverflowTriangleTests);
        Assert.Equal(1, last.ListTriangleTests);
        Assert.Equal(1, last.HeightRejected);
        Assert.Equal(1, last.VertexLoads);
        Assert.Equal(0, counters[0].HeightRejected);
        Set(46, 1);
        Assert.Throws<InvalidDataException>(() => VulkanSkyCounters.Decode(words));
        Array.Clear(words);
        Assert.Equal(9, last.Rays);
        Assert.Equal(2, last.CanopyRays);
        Assert.Equal(0, VulkanSkyCounters.Decode(words)[4].Rays);
    }

    [Fact]
    public void PoolCountersRequireEveryOverflowToClaimOrMissOnePage()
    {
        var words = new uint[VulkanSkyCounters.Words];
        words[0] = 100;
        words[64] = words[5 * 64] = 2;
        words[9 * 64] = 4;
        words[36 * 64] = 1;
        Assert.Throws<InvalidDataException>(() => VulkanSkyCounters.Decode(words));
        words[37 * 64] = 1;
        var up = VulkanSkyCounters.Decode(words)[0];
        Assert.Equal(1, up.PoolPagesUsed);
        Assert.Equal(1, up.PoolPagesDenied);
        words[38 * 64] = 1;
        Assert.Throws<InvalidDataException>(() => VulkanSkyCounters.Decode(words));
    }

    [Fact]
    public void SplitCountsDistinguishPartialChildrenFromDeniedBlocks()
    {
        var words = new uint[VulkanSkyCounters.Words];
        void Set(int field, uint value) => words[field * 64] = value;
        Set(0, 204); Set(1, 2); Set(5, 2); Set(7, 2); Set(9, 108); Set(36, 2);
        Set(39, 1); Set(40, 1); Set(41, 1); Set(42, 3);
        Set(10, 2); Set(14, 1); Set(15, 70); Set(16, 50); Set(17, 7);
        Set(19, 1); Set(28, 1); Set(43, 1); Set(44, 7); Set(45, 1);
        var up = VulkanSkyCounters.Decode(words)[0];
        Assert.Equal(1, up.SplitBlocksDenied);
        Assert.Equal(3, up.OverfullChildren);
        Assert.Equal(7, up.SplitTriangleTests);
        Assert.Equal(1, up.SplitFallbackRays);
        Set(42, 5);
        Assert.Throws<InvalidDataException>(() => VulkanSkyCounters.Decode(words));
        Set(42, 3); Set(41, 2);
        Assert.Throws<InvalidDataException>(() => VulkanSkyCounters.Decode(words));
    }

    [Fact]
    public void SkyCountersRejectTruncatedWrappedOrInconsistentSamples()
    {
        Assert.Throws<InvalidDataException>(() => VulkanSkyCounters.Decode([]));
        var words = new uint[VulkanSkyCounters.Words];
        words[31 * 64 + 63] = 1;
        Assert.Throws<OverflowException>(() => VulkanSkyCounters.Decode(words));
        words[31 * 64 + 63] = 0;
        words[10 * 64] = 1;
        Assert.Throws<InvalidDataException>(() => VulkanSkyCounters.Decode(words));
        words[19 * 64] = 1;
        Assert.Throws<InvalidDataException>(() => VulkanSkyCounters.Decode(words));
    }

    [Fact]
    public void SunPacketRequiresOneProjectionAxisAndBoundedUpwardSlopes()
    {
        var local = new RenderBounds(-Vector3.One, Vector3.One);
        EnvironmentLighting Light(Vector3 direction, float radius = .018f) =>
            new SceneEnvironment(Vector3.One, new DirectionalLight(direction, Vector3.One, radius)).Resolve(null);
        var high = Light(new(.2f, 1, -.3f));
        bool Packet(EnvironmentLighting? light, int levels = 2, bool temporal = false,
            EnvironmentProfile profile = EnvironmentProfile.Full) =>
            VulkanDdaSnapshotLighting.UseSunPacket(light, local, levels, temporal, profile);

        Assert.True(Packet(high));
        Assert.True(Packet(Light(new(-.85f, .48f, -.32f))));
        Assert.True(Packet(Light(new(.85f, .48f, -.32f))));
        Assert.True(Packet(Light(new(.32f, .48f, -.85f))));
        Assert.False(Packet(Light(new(.85f, .48f, .85f))));
        Assert.False(Packet(Light(new(-.85f, .2f, -.32f))));
        Assert.False(Packet(Light(new(-.85f, .5f, -.32f), .09f)));
        Assert.True(Packet(Light(Vector3.UnitY, .13f), 1));
        Assert.True(Packet(high, profile: EnvironmentProfile.SkyDda));
        Assert.False(Packet(high, 0));
        Assert.False(Packet(high, temporal: true));
        Assert.False(Packet(high, profile: EnvironmentProfile.SunDda));
        Assert.False(Packet(high, profile: EnvironmentProfile.NoSun));
        Assert.False(Packet(high, profile: EnvironmentProfile.NoEnvironment));
        Assert.False(Packet(null));
        Assert.False(Packet(new SceneEnvironment(Vector3.One).Resolve(null)));
        Assert.False(Packet(Light(Vector3.UnitY, 0)));
        Assert.False(Packet(Light(Vector3.UnitY, .2f)));
        Assert.False(Packet(Light(-Vector3.UnitY)));
        Assert.False(Packet(Light(new(-.99f, 1, 0))));
        Assert.False(Packet(Light(new(0, 1, .9f), .13f)));
        Assert.False(VulkanDdaSnapshotLighting.UseSunPacket(high, new RenderBounds(new(1500), new(1501)),
            2, false, EnvironmentProfile.Full));
        Assert.False(VulkanDdaSnapshotLighting.UseSunPacket(high, new RenderBounds(new(-200), new(200)),
            2, false, EnvironmentProfile.Full));
    }

    [Theory]
    [InlineData(1, 1448)]
    [InlineData(2, 1024)]
    public void SkyBoundsFollowBothMapLayoutsWithAnExactFallback(int levels, int side)
    {
        var pipeline = new AetherRenderPipeline(new AetherRenderPipelineOptions()
            .UseDirectionalShadowMaps(levels).UseSkyLight(Vector3.One)
            .AddDirectionalLight(Vector3.UnitY, Vector3.One, .018f));
        uint[] Pack(EnvironmentProfile profile, float offset, bool direct = true)
        {
            var a = new Vector3(offset, -3, 0);
            var grid = new VulkanDdaGrid([new(a, a + Vector3.UnitX, a + Vector3.UnitZ, 0)]);
            return VulkanDdaPixelLighting.Pack(grid, [], [], Matrix4x4.CreateOrthographic(15, 10, .1f, 80),
                Matrix4x4.Identity, 1, environment: pipeline.Lighting!.Environment, directionalShadowCascades: levels,
                profile: profile, rayBounds: direct);
        }
        var active = Pack(EnvironmentProfile.Full, 0);
        var header = (int)active[9];
        var bytes = (ulong)levels * (ulong)side * (ulong)side * 4;
        Assert.Equal(512u, active[header + DirectionalShadowLayout.SkyOffset]);
        var oldBytes = bytes + 10ul * 1024 * 1024;
        var tiles = 5ul * 128 * 128;
        var capacityWord = header + DirectionalShadowLayout.TileCapacityOffset;
        Assert.Equal(48u, active[capacityWord]);
        var poolWord = header + DirectionalShadowLayout.PoolPagesOffset;
        Assert.Equal(8192u, active[poolWord]);
        var fixedBytes = oldBytes + tiles * 49 * sizeof(uint);
        var splitWord = header + DirectionalShadowLayout.SplitBlocksOffset;
        var poolBytes = fixedBytes + (tiles + 8192ul * 49) * sizeof(uint);
        var unsplit = Pack(EnvironmentProfile.SkyUnsplit, 0);
        Assert.Equal(unsplit, Pack(EnvironmentProfile.SkySparse, 0));
        Assert.Equal(unsplit, Pack(EnvironmentProfile.SkyUnsplitCounters, 0));
        Assert.Equal(0u, VulkanPrimitiveRenderer.SkyReadStage(EnvironmentProfile.Full));
        Assert.Equal(0u, VulkanPrimitiveRenderer.SkyReadStage(EnvironmentProfile.SkySparse));
        EnvironmentProfile[] stages = [EnvironmentProfile.SkyHeaders, EnvironmentProfile.SkyEntries,
            EnvironmentProfile.SkyVertices, EnvironmentProfile.SkyScan];
        for (int i = 0; i < stages.Length; i++)
        {
            Assert.Equal((uint)i + 1, VulkanPrimitiveRenderer.SkyReadStage(stages[i]));
            Assert.Equal(active, Pack(stages[i], 0));
        }
        Assert.Equal(active[..splitWord], unsplit[..splitWord]);
        Assert.Equal(0u, unsplit[splitWord]);
        Assert.Equal(poolBytes, DirectionalShadowLayout.DepthBytes(unsplit, header));
        Assert.Equal(1024u, active[splitWord]);
        Assert.Equal(poolBytes + 1024ul * 389 * sizeof(uint), DirectionalShadowLayout.DepthBytes(active, header));
        var oneBlock = Pack(EnvironmentProfile.SkySplitStress, 0);
        Assert.Equal(1u, oneBlock[splitWord]);
        Assert.Equal(poolBytes + 389ul * sizeof(uint), DirectionalShadowLayout.DepthBytes(oneBlock, header));
        var limited = Pack(EnvironmentProfile.SkyPoolStress, 0);
        Assert.Equal(1u, limited[poolWord]);
        Assert.Equal(fixedBytes + (tiles + 49) * sizeof(uint), DirectionalShadowLayout.DepthBytes(limited, header));
        var fixedList = Pack(EnvironmentProfile.SkyFixed, 0);
        Assert.Equal(0u, fixedList[poolWord]);
        Assert.Equal(fixedBytes, DirectionalShadowLayout.DepthBytes(fixedList, header));
        Assert.Equal(active[..poolWord], fixedList[..poolWord]);
        var gridOnly = Pack(EnvironmentProfile.SkyGrid, 0);
        Assert.Equal(0u, gridOnly[capacityWord]);
        Assert.Equal(active[..capacityWord], gridOnly[..capacityWord]);
        Assert.Equal(oldBytes, DirectionalShadowLayout.DepthBytes(gridOnly, header));
        foreach (var fallback in new[] { Pack(EnvironmentProfile.SkyDda, 0), Pack(EnvironmentProfile.Full, 0, false),
                     Pack(EnvironmentProfile.Full, 2000), Pack(EnvironmentProfile.Full, -200) })
        {
            Assert.Equal(0u, fallback[header + DirectionalShadowLayout.SkyOffset]);
            Assert.Equal(0u, fallback[capacityWord]);
            Assert.Equal(0u, fallback[poolWord]);
            Assert.Equal(0u, fallback[splitWord]);
            Assert.Equal(bytes, DirectionalShadowLayout.DepthBytes(fallback, header));
        }
        Assert.Equal(active[..(header + DirectionalShadowLayout.SkyOffset)],
            Pack(EnvironmentProfile.SkyDda, 0)[..(header + DirectionalShadowLayout.SkyOffset)]);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1448)]
    [InlineData(2, 1024)]
    public void DirectionalCoverageUsesWholeTexelOriginsAndAllCasters(int count, int size)
    {
        var options = new AetherRenderPipelineOptions().UseDirectionalShadowMaps(count)
            .AddDirectionalLight(Vector3.UnitY, Vector3.One, .018f);
        var pipeline = new AetherRenderPipeline(options);
        Assert.Equal(count, pipeline.DirectionalShadowCascades);
        var bounds = new RenderBounds(new(-10), new(10));
        var env = pipeline.Lighting!.Environment;
        var camera = Matrix4x4.CreateOrthographic(15, 10, .1f, 80);
        var projection = DirectionalShadowLayout.Create(count, bounds, camera, env);
        Assert.Null(DirectionalShadowLayout.Create(count, bounds, camera, null));
        Assert.Null(DirectionalShadowLayout.Create(count, bounds, Matrix4x4.CreatePerspective(1, 1, .1f, 10), env));
        Assert.Null(DirectionalShadowLayout.Create(count, bounds, default, env));
        if (count == 0) { Assert.Null(projection); return; }
        var plan = projection!.Value;
        Assert.Equal(size, plan.Size);
        Assert.Equal(0f, Vector3.Dot(plan.X, plan.Y));
        var grid = new VulkanDdaGrid([new(Vector3.Zero, Vector3.UnitX, Vector3.UnitY, 0)]);
        uint[] Pack(Matrix4x4 vp) => VulkanDdaPixelLighting.Pack(grid, [], [], vp, Matrix4x4.Identity, 1,
            environment: env, directionalShadowCascades: count);
        var words = Pack(camera);
        int h = (int)words[9];
        Assert.Equal(words.Length - DirectionalShadowLayout.WordCount, h);
        Assert.Equal((uint)count, words[h]);
        Assert.Equal((uint)size, words[h+1]);
        Assert.Equal(10u, words[11]-words[7]);
        if (count == 2) Assert.True(BitConverter.UInt32BitsToSingle(words[h+13]) < BitConverter.UInt32BitsToSingle(words[h+16]));
        var shifted = Pack(Matrix4x4.CreateTranslation(.0001f,0,0) * camera);
        Assert.Equal(words[h..], shifted[h..]);
        Assert.Equal(0, options.UseUnlit().DirectionalShadowCascades);
    }

    [Fact]
    public void ShadowMapsRequireSupportedCountsAndLighting()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AetherRenderPipelineOptions().UseDirectionalShadowMaps(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AetherRenderPipeline(new() { DirectionalShadowCascades = 3 }));
        Assert.Throws<InvalidOperationException>(() => new AetherRenderPipeline(new() { DirectionalShadowCascades = 1 }));
    }

    [Fact]
    public void ScreenPrecipitationSurvivesRoundingAtEveryOrbitHeading()
    {
        for (int angle = 0; angle < 360; angle++)
        {
            var camera = Matrix4x4.CreateFromYawPitchRoll(angle * MathF.PI / 180, -.61548f, 0)
                * Matrix4x4.CreateTranslation(33, 15.8f, 46);
            Assert.True(Matrix4x4.Invert(camera, out var view));
            var projection = view * Matrix4x4.CreateOrthographic(14.25f, 9.5f, .1f, 80);
            Assert.True(VulkanPrimitiveRenderer.SupportsPrecipitation(projection));
            projection.M44 = MathF.BitDecrement(1);
            Assert.True(VulkanPrimitiveRenderer.SupportsPrecipitation(projection));
            Assert.False(VulkanPrimitiveRenderer.SupportsPrecipitation(view *
                Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .1f, 80)));
        }
        Assert.False(VulkanPrimitiveRenderer.SupportsPrecipitation(Matrix4x4.Identity));
    }

    [Fact]
    public async Task VertexOverridesAreDetachedAndReachDepthAndLighting()
    {
        await using var f = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true });
        var patch = new MeshVertexOverrides([new(-.0625f, new(1, .5f, 1.25f)), new(.03125f, Vector3.One)]);
        Assert.Equal(0xc0a04080u, patch.Packed(0));
        Assert.Equal(-.0625f, patch.Offset(0));
        Assert.Equal(.03125f, patch.Offset(1));
        Assert.Equal(0, patch.Offset(2));
        Assert.Throws<ArgumentOutOfRangeException>(() => new MeshVertexOverrides([new(float.NaN, Vector3.One)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new MeshVertexOverrides(new VertexAdjustment[13]));
        f.World.AddComponent(f.First, patch);
        var capture = await f.CaptureAsync();
        f.World.SetComponent(f.First, default(MeshVertexOverrides));
        Assert.Equal(patch, capture.Vertices(capture.Draws[0]));
        Assert.Equal(patch, capture.GiGeometry[0].Vertices);
        Assert.Equal(0, capture.Vertices(capture.Draws[1]).Count);
    }

    [Fact]
    public async Task TransientMeshRemainsVisibleWithoutBlockingLight()
    {
        await using var f = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true });
        f.World.SetComponent(f.First, f.World.GetComponent<MeshRenderer>(f.First) with { ExcludeFromLightingGeometry = true });
        var snapshot = await f.CaptureAsync();
        Assert.Equal(new[] { f.First, f.Second }, snapshot.Draws.Select(draw => draw.Entity));
        Assert.Equal(f.Second, Assert.Single(snapshot.GiGeometry).Entity);
    }

    [Fact]
    public async Task PrecipitationIsOptionalValidatedAndCapturedWithTheScene()
    {
        await using var f = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true });
        var layer = new ScreenPrecipitation(new(3, 5), 8, 3, 0, true, 26)
            { Shelter = new(0, 0, 5, 6), Roof = 4, Wind = new(-.2f, .3f), Size = .75f };
        var sky = new SceneEnvironment(Vector3.One);
        Assert.Null(sky.Precipitation);
        f.World.AddComponent(f.Camera, sky with { Precipitation = layer });
        var first = await f.CaptureAsync();
        f.World.SetComponent(f.Camera, sky);
        Assert.Equal(layer, first.Environment?.Precipitation);
        foreach (var invalid in new[] { layer with { Roof = float.NaN }, layer with { InnerExtent = 8 },
            layer with { Wind = Vector2.One }, layer with { Wind = new(float.NaN, 0) },
            layer with { Size = float.NaN }, layer with { Size = 0 },
            layer with { Shelter = Vector4.One }, layer with { Center = new(float.PositiveInfinity, 0) } })
            Assert.Throws<ArgumentOutOfRangeException>(() => (sky with { Precipitation = invalid }).Validate());
    }

    [Fact]
    public async Task DynamicEnvironmentUsesTheCapturedTickAndFallsBackWhenRemoved()
    {
        await using var f = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true });
        var pipeline = new AetherRenderPipeline(new AetherRenderPipelineOptions().UseSkyLight(new(.1f, 0, 0))
            .UseFrustumCulling().UseDynamicEnvironment().UseToneMapping(1.5f));
        Assert.True(pipeline.FrustumCulling);
        Assert.True(pipeline.DynamicEnvironment);
        var lighting = new VulkanDdaSnapshotLighting(pipeline.Lighting!);
        var stamp = new GpuFrameStamp(new(f.Device.Identity.SessionId, 1, new('A', 64), new('B', 64), new('C', 64)), Version: 2);
        var environment = new SceneEnvironment(new(.25f, .4f, .6f), Third: new(-Vector3.UnitX, Vector3.One));
        f.World.AddComponent(f.Camera, environment);
        var first = await f.CaptureAsync();
        f.World.SetComponent(f.Camera, new SceneEnvironment(Vector3.Zero));
        Assert.Equal(environment, first.Environment);
        await Check(.25f, 1);
        f.Advance(1);
        await f.CaptureAsync(1);
        await Check(0, 0);
        f.World.RemoveComponent<SceneEnvironment>(f.Camera);
        f.Advance(2);
        await f.CaptureAsync(2);
        await Check(.1f, 0);

        async Task Check(float sky, uint count)
        {
            await using var recording = (await f.View.TakeLatestAsync())!;
            var words = lighting.Prepare(stamp, recording).Item1!.PixelWords!;
            var offset = (int)words[8];
            Assert.True(offset > 0);
            Assert.Equal(sky, BitConverter.UInt32BitsToSingle(words[offset]));
            Assert.Equal(1.5f, BitConverter.UInt32BitsToSingle(words[offset + 3]));
            Assert.Equal(1u, words[offset + 4]);
            Assert.Equal(0u, words[offset + 5]);
            Assert.Equal(count, words[offset + 6]);
        }
    }

    [Fact]
    public void TerrainProjectionCarriesNineLayersAndSubstrateWithoutFloatRounding()
    {
        var tile = new TerrainProjection([8, 1, 2, 3, 4, 5, 6, 7, 0], 8, .75f);
        Assert.Equal(new Vector3(0x43218, 0x80765, -.75f), tile.Payload);
        Assert.Equal(8, tile.Substrate);
        Assert.Equal(new[] { 8, 1, 2, 3, 4, 5, 6, 7, 0 }, Enumerable.Range(0, 9).Select(i => tile[i]));
        Assert.Throws<ArgumentException>(() => new TerrainProjection([0], 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TerrainProjection(new byte[9], 9));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TerrainProjection(new byte[9], 0, float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TerrainProjection([0,0,0,0,9,0,0,0,0], 0));
    }

    [Fact]
    public async Task SnapshotRejectsAmbiguousOrInvalidSceneLightAndCopiesPerDrawUv()
    {
        await using var f = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true });
        var renderer = f.World.GetComponent<MeshRenderer>(f.First);
        var uv = new TextureTransform(3, new(.5f, .25f));
        f.World.SetComponent(f.First, renderer with { TextureTransform = uv });
        var frame = await f.CaptureAsync();
        Assert.Equal(uv, frame.Draws[0].TextureTransform);
        Assert.Equal(default, frame.Draws[1].TextureTransform);
        f.Advance(1);
        f.World.SetComponent(f.First, renderer with { TextureTransform = uv, Terrain = new(new byte[9], 1) });
        await Assert.ThrowsAsync<RenderContentException>(() => f.CaptureAsync(1));
        f.World.SetComponent(f.First, renderer with { TextureTransform = new(4, Vector2.Zero) });
        await Assert.ThrowsAsync<RenderContentException>(() => f.CaptureAsync(1));
        f.World.SetComponent(f.First, renderer);
        f.World.AddComponent(f.First, new SceneEnvironment(Vector3.One, new(Vector3.Zero, Vector3.One)));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => f.CaptureAsync(1));
        f.World.SetComponent(f.First, new SceneEnvironment(Vector3.One));
        f.World.AddComponent(f.Second, new SceneEnvironment(Vector3.One));
        await Assert.ThrowsAsync<RenderResourceException>(() => f.CaptureAsync(1));
        Assert.Same(frame, f.View.Current);
    }

    [Fact]
    public async Task TwoDistantLightsAndSkyReachTheShaderWithoutPointLightsOrProbeUpdates()
    {
        await using var fixture = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true });
        var snapshot = await fixture.CaptureAsync();
        Assert.Empty(snapshot.GiLights);
        await using var recording = (await fixture.View.TakeLatestAsync())!;
        var stamp = new GpuFrameStamp(new(fixture.Device.Identity.SessionId, 1, new('A', 64), new('B', 64), new('C', 64)), Version: 2);
        var options = new AetherRenderPipelineOptions().UseSkyLight(new(.1f, .2f, .3f))
            .AddDirectionalLight(new(0, 3, 4), new(1, .7f, .3f), .04f)
            .AddDirectionalLight(-Vector3.UnitX, new(.2f, .4f, 1))
            .UseProbeGi().UseToneMapping(1.25f);
        var pipeline = new AetherRenderPipeline(options);
        options.DirectionalLights[0] = default;
        Assert.Equal(2, pipeline.DirectionalLightCount);
        var (graphics, frame) = new VulkanDdaSnapshotLighting(pipeline.Lighting!).Prepare(stamp, recording);
        Assert.Equal(0, frame.ActiveDirectLights);
        Assert.Equal(0, frame.ReservedRays);
        Assert.Equal(snapshot.Draws.Length, frame.PixelDraws);
        var words = graphics!.PixelWords!;
        var env = (int)words[8];
        Assert.True(env > words[11]);
        Assert.Equal(words.Length, env + 21);
        float F(int i) => BitConverter.UInt32BitsToSingle(words[env + i]);
        Assert.Equal(new Vector3(.1f, .2f, .3f), new(F(0), F(1), F(2)));
        Assert.Equal(1.25f, F(3));
        Assert.Equal(1u, words[env + 4]);
        Assert.Equal(0u, words[env + 5]);
        Assert.Equal(2u, words[env + 6]);
        Assert.Equal(.6f, F(8), 5);
        Assert.Equal(.8f, F(9), 5);
        Assert.Equal(MathF.Tan(.04f), F(13));
        Assert.Equal(-1f, F(14));
        Assert.Equal(0f, F(20));
    }

    [Fact]
    public void LightingSettingsValidateAndDetachBeforeRegistration()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => App.Build(c => c.UseAetherRenderPipeline(p =>
            p.AddDirectionalLight(Vector3.Zero, Vector3.One))));
        Assert.Throws<ArgumentOutOfRangeException>(() => App.Build(c => c.UseAetherRenderPipeline(p =>
            p.AddDirectionalLight(Vector3.UnitY, Vector3.One, float.NaN))));
        Assert.Throws<ArgumentOutOfRangeException>(() => App.Build(c => c.UseAetherRenderPipeline(p =>
            p.UseSkyLight(new(-1, 0, 0)))));
        Assert.Throws<ArgumentOutOfRangeException>(() => App.Build(c => c.UseAetherRenderPipeline(p =>
            p.UseToneMapping(float.PositiveInfinity))));
        Assert.Throws<ArgumentOutOfRangeException>(() => App.Build(c => c.UseAetherRenderPipeline(p =>
        {
            for (var i = 0; i < 5; i++) p.AddDirectionalLight(Vector3.UnitY, Vector3.One);
        })));
        var options = new AetherRenderPipelineOptions().UseSkyLight(Vector3.One)
            .AddDirectionalLight(Vector3.UnitY, Vector3.One).UseToneMapping().UseUnlit();
        Assert.Null(new AetherRenderPipeline(options).Lighting);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DirectLightingPacksSceneLampsAndOptionalHistoryWithoutProbeDispatch(bool history)
    {
        await using var fixture = await SnapshotFixture.CreateAsync(new() { CaptureGiGeometry = true });
        var lamp = fixture.World.CreateEntity();
        fixture.World.AddComponent(lamp, new PointLight(Vector3.One, 8) { ShadowRadius = .25f });
        fixture.World.AddComponent(lamp, new WorldTransform(Matrix4x4.CreateTranslation(1, 3, 2), 0));
        await fixture.CaptureAsync();
        await using var recording = (await fixture.View.TakeLatestAsync())!;
        var stamp = new GpuFrameStamp(new(fixture.Device.Identity.SessionId, 1, new('A', 64), new('B', 64), new('C', 64)), Version: 2);
        var pipeline = new AetherRenderPipeline(new AetherRenderPipelineOptions().UseDirectLighting().UseTemporalShadows(history));
        var lighting = new VulkanDdaSnapshotLighting(pipeline.Lighting!);
        var (graphics, frame) = lighting.Prepare(stamp, recording);
        Assert.Equal(0, frame.ReservedRays);
        Assert.Equal(0, frame.Probes);
        Assert.Equal(1, frame.ActiveDirectLights);
        Assert.Equal(history, graphics!.TemporalShadows);
        var words = graphics.PixelWords!;
        var config = (int)words[11];
        Assert.Equal(0u, words[10]);
        Assert.Equal(1u, words[config + 22]);
        Assert.Equal((uint)DdaLightingView.Direct, words[config + 24]);
        Assert.Equal(history, words[config + 25] != 0);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ForwardProfileIsFrozenAndSupersedesLegacySwitch(bool microsoft)
    {
        using var artifact = new LocalPlayerSessionTests.Artifact();
        var start = PlayerStart.FromSnapshot(artifact.Build, new("local", 7, []));
        AetherRenderPipelineOptions? captured = null;
        using var app = Builder(microsoft).Setup(context => context
            .UseAetherRenderPipeline(p => captured = p.UseDirectLighting().UseTemporalShadows())
            .UseAetherLocalRuntime(start, experimentalGlobalIllumination: true)).Build();
        captured!.UseProbeGi();
        var pipeline = app.Services.Resolve<AetherRenderPipeline>()!;
        Assert.True(pipeline.DirectLighting);
        Assert.True(pipeline.TemporalShadows);
        Assert.False(pipeline.ProbeGi);
        var lighting = app.Services.Resolve<PlayerSession>()!.PipelineLighting;
        Assert.Same(pipeline.Lighting, lighting);
        Assert.True(lighting!.DirectOnly);
        Assert.Equal(DdaLightingView.Direct, lighting.View);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConfiguredPipelineCanFollowRuntimeAndKeepsBoundQuality(bool microsoft)
    {
        using var artifact = new LocalPlayerSessionTests.Artifact();
        var start = PlayerStart.FromSnapshot(artifact.Build, new("local", 7, []));
        var profile = ConfigurationProfiles.Create(b =>
        {
            b.AddSchema(AetherRenderPipelineOptions.Schema);
            b.AddArguments("cli", ["--Aether:Rendering:ProbeRayBudget=2048", "--Aether:Rendering:DirectLighting=true",
                "--Aether:Rendering:DirectionalShadowCascades=2"]);
        });
        using var app = Builder(microsoft).Setup(context => context.UseLayeredConfiguration(profile)
            .UseAetherLocalRuntime(start)
            .UseConfiguredAetherRenderPipeline(p => p.UseProbeGi(ageLimitFrames: 72).UseTemporalShadows())).Build();
        var lighting = app.Services.Resolve<PlayerSession>()!.PipelineLighting!;
        Assert.False(lighting.DirectOnly);
        Assert.True(lighting.TemporalShadows);
        Assert.Equal(DdaLightingView.Combined, lighting.View);
        Assert.Equal(2048, lighting.ProbeRayBudget);
        Assert.Equal(2, lighting.DirectionalShadowCascades);
        Assert.Equal(72, lighting.ProbeAgeLimitFrames);
        Assert.Equal(2048, app.Configuration["Aether:Rendering:ProbeRayBudget"]);
    }

    [Fact]
    public void ExplicitUnlitPipelineCanDisableLegacyGi()
    {
        using var artifact = new LocalPlayerSessionTests.Artifact();
        var start = PlayerStart.FromSnapshot(artifact.Build, new("local", 7, []));
        using var app = App.Build(c => c.UseAetherLocalRuntime(start, true)
            .UseAetherRenderPipeline(p => p.UseDirectLighting().UseTemporalShadows().UseProbeGi().UseUnlit()));
        Assert.Null(app.Services.Resolve<PlayerSession>()!.PipelineLighting);
    }

    [Fact]
    public void InvalidStageDependenciesBudgetsAndDuplicateRegistrationAreRejected()
    {
        Assert.Throws<InvalidOperationException>(() => App.Build(c => c.UseAetherRenderPipeline(p => p.UseProbeGi())));
        Assert.Throws<InvalidOperationException>(() => App.Build(c => c.UseAetherRenderPipeline(p => p.UseTemporalShadows())));
        Assert.Throws<ArgumentOutOfRangeException>(() => App.Build(c =>
            c.UseAetherRenderPipeline(p => p.UseDirectLighting().UseProbeGi(575))));
        Assert.Throws<InvalidOperationException>(() => App.Build(c => c.UseAetherRenderPipeline(_ => { })
            .UseAetherRenderPipeline(p => p.UseDirectLighting())));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WithoutPipelineLegacyDefaultsStillApply(bool enabled)
    {
        using var artifact = new LocalPlayerSessionTests.Artifact();
        var start = PlayerStart.FromSnapshot(artifact.Build, new("local", 7, []));
        using var app = App.Build(c => c.UseAetherLocalRuntime(start, enabled));
        Assert.Same(enabled ? DdaSnapshotLightingOptions.PlayerDefaults : null,
            app.Services.Resolve<PlayerSession>()!.PipelineLighting);
    }

    private static IAppBuilder Builder(bool microsoft) => App.Builder(context => { if (microsoft) context.UseDI(); });
}
