using System.Numerics;
using System.Diagnostics;
using System.Runtime.InteropServices;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Ecs.Rendering;
using TrueMoon.Aether.Runtime.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;
using static TrueMoon.Aether.Runtime.Gpu.Vulkan.VulkanDdaGrid;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

// Mask light controls keep raster order, cascade layout and the opaque GTAO input intact.
internal enum EnvironmentProfile { Full, NoSky, NoSun, NoEnvironment, OpenSky, SkyDda, SunDda, SkyGrid, SkyCounters, SkyFixed, SkyPoolStress, SkyUnsplit, SkySplitStress,
    SkySparse, SkyUnsplitCounters, SkyHeaders, SkyEntries, SkyVertices, SkyScan, SunSkip, SunLit, SunHard, SunFilter, MaskFront, MaskDepth, MaskBoth,
    MaskVisibility, MaskCount, MaskDepthCount, MaskVisibilityCount,
    MaskDepthFront, MaskDepthFast, MaskDepthFastCount, MaskDepthFrontCount, MaskDepthDark, MaskIdOff, MaskIdOn,
    MaskFastReference, MaskFastOpen, MaskFastSkyMap, MaskFastNoDda, MaskFastHard, MaskFastFilter,
    MaskFastNoGtao, MaskFastNoAir, MaskFastFlatUpper, MaskFastNoTransmission,
    MaskSunCount, MaskSunFocus, MaskSunFocusCount, MaskSunRays, MaskSunAdaptive, MaskSunAdaptiveCount, MaskSunFour, MaskSunSmooth, MaskSunBlend,
    MaskSunThin, MaskSunDirect,
    MaskPacketHeaders, MaskPacketBoxes, MaskPacketIndices, MaskPacketVertices, MaskPacketBounds, MaskPacketScan, MaskPacketLegacy, MaskSunCull, MaskSunCullCount, MaskSunStream, MaskSunResident,
    MaskSunUnified, MaskSunAddress, MaskSunPacked }
internal enum DdaPixelProbeLookup { Auto, FullScan, Cells }
internal enum DdaLightingView { Combined, Direct, Indirect, ShadowHistory }
internal sealed record DdaShadowReprojection(Matrix4x4 Previous, Matrix4x4 InversePrevious, RenderBounds[] Changed);

internal sealed record VulkanProbeLightingData(Vector3[]? MeshColors, uint[]? PixelWords = null, bool[]? PixelDraws = null,
    bool[]? FullScanPixelDraws = null, bool TemporalShadows = false, int GpuLightGroups = 0, bool SplitGpuTiming = false,
    int CompactLightGroups = 0, DdaLightListDiagnostic LightListDiagnostic = DdaLightListDiagnostic.None,
    bool ReuseCompactLightWord = false, bool RayBounds = false, bool SunPacket = false, VulkanDdaGrid? ResidentGrid = null);

internal static class VulkanDdaPixelLighting
{
    private const int ConfigWords = 35;
    private const int ProbeWords = 21;
    private const int LightWords = 8;

    internal static uint[] Pack(VulkanDdaGrid grid, ReadOnlySpan<Vector3> positions, ReadOnlySpan<DdaProbeIrradiance> light,
        Matrix4x4 viewProjection, Matrix4x4 camera, float radius, VulkanDdaProbeNeighborhood? neighborhood = null,
        ReadOnlySpan<DdaPointLight> directLights = default, DdaLightingView view = DdaLightingView.Combined, uint shadowHistory = 0,
        DdaShadowReprojection? reprojection = null, float lightRange = 0, VulkanDdaLightTiles? tiles = null,
        Action<double>? observeTileBuild = null, VulkanDdaGpuLightGrid? gpuGrid = null,
        EnvironmentLighting? environment = null, CameraCutaway? cutaway = null, int directionalShadowCascades = 0,
        EnvironmentProfile profile = EnvironmentProfile.Full, bool rayBounds = false,
        ReadOnlySpan<RenderDrawRange> receivers = default, DdaStageTimings? stages = null, bool skipShortGroups = false)
    {
        if (positions.Length != light.Length) throw new ArgumentException("Supply one irradiance value per position.", nameof(light));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(directLights.Length, RenderPointLight.MaximumBenchmarkLights);
        if (shadowHistory != 0)
            ArgumentOutOfRangeException.ThrowIfGreaterThan(directLights.Length, RenderPointLight.MaximumActiveLights);
        if (tiles != null)
            ArgumentOutOfRangeException.ThrowIfGreaterThan(directLights.Length, 32);
        ReadOnlySpan<uint> neighbors = neighborhood == null ? [] : neighborhood.Words;
        var probePayload = ConfigWords + ProbeWords * positions.Length;
        var lightPayload = neighbors.Length + directLights.Length * LightWords;
        var historyPayload = reprojection == null ? 0 : 33 + 6 * reprojection.Changed.Length;
        var environmentWords = environment == null ? 0 : 7 + 7 * environment.Sources.Length;
        var volume = environment?.Volume;
        var shadows = DirectionalShadowLayout.Create(directionalShadowCascades, grid.GeometryBounds, viewProjection, environment);
        bool screen = shadows.HasValue && volume is { ScreenSpace: true, Contact: > 0 };
        var shafts = volume is { Density: > 0 } ? volume.Value.Shafts : null;
        if (shafts.HasValue) environmentWords += 3;
        // Bits 4..5 isolate surface shadow sampling without changing the map layout.
        uint sunStage = profile switch
        {
            EnvironmentProfile.SunSkip or EnvironmentProfile.SunLit => 1,
            EnvironmentProfile.SunHard => 2,
            EnvironmentProfile.SunFilter => 3,
            _ => 0
        };
        if (profile.FastLight() || profile.SunCounters() || profile.FocusedSun())
        {
            if (!screen || !rayBounds || positions.Length != 0 || !directLights.IsEmpty ||
                environment is not { Sources.Length: 1 } || environment.Sky == Vector3.Zero ||
                environment.Sources[0].AngularRadius <= 0 || volume is not { Density: > 0 } ||
                view != DdaLightingView.Direct || shadowHistory != 0)
                throw new InvalidOperationException("Mask light controls require direct sky, one soft sun, screen GTAO, scattering and no other lights or probes.");
        }
        if (sunStage != 0 && (!shadows.HasValue || volume is { Density: > 0 }))
            throw new InvalidOperationException("Sun stage controls require directional maps without scattering.");
        if (profile == EnvironmentProfile.MaskFastHard) sunStage = 2;
        if (profile == EnvironmentProfile.MaskFastFilter) sunStage = 3;
        if (volume.HasValue) environmentWords += screen ? 15 : 12;
        if (shadows.HasValue) environmentWords += DirectionalShadowLayout.WordCount;
        int skyWords = shadows.HasValue && environment!.Sky != Vector3.Zero ? grid.SkyWords : 0;
        if (profile == EnvironmentProfile.OpenSky && skyWords == 0)
            throw new InvalidOperationException("The open sky control requires a skyline and directional maps.");
        var words = grid.PackGeometry(skyWords + environmentWords + probePayload + lightPayload + historyPayload + (tiles?.WordCount ?? 0) +
            (gpuGrid?.GetWordCount(directLights.Length) ?? 0), out var config, pixelRays: rayBounds, stages: stages, skipShortGroups: skipShortGroups,
            packetCull: profile.PacketCull(), resident: profile.Resident(), cellAddress: profile.CellAddresses());
        // Header word 8 is the compute ray offset. Pixel buffers have no compute rays.
        if (environment != null)
        {
            var tail = words.Length - environmentWords;
            var skylineStart = tail - skyWords;
            // Keep the GTAO depth descriptor immediately before the box when both effects are used.
            if (shafts is { } air)
            {
                WriteVector(words, tail, new(air.Intensity, air.HeightFalloff, air.ShadowWeight));
                tail += 3;
            }
            if (screen) tail += 3; // Slot-specific width, height and depth offset filled during upload.
            // New data precedes the environment. Keep the sky and source offsets stable.
            if (volume is { } box)
            {
                WriteVector(words, tail, box.Center);
                WriteVector(words, tail + 3, box.Extent);
                WriteVector(words, tail + 6, box.Albedo);
                words[tail + 9] = BitConverter.SingleToUInt32Bits(profile == EnvironmentProfile.MaskFastNoAir ? 0f : box.Density);
                words[tail + 10] = BitConverter.SingleToUInt32Bits(profile == EnvironmentProfile.MaskFastNoGtao ? 0f : box.Contact);
                words[tail + 11] = BitConverter.SingleToUInt32Bits(box.Radius);
                tail += 12;
            }
            words[8] = (uint)tail;
            if (shadows is { } layoutData)
            {
                if (profile.FocusedSun())
                    layoutData = layoutData.CenterSunOnReceivers(receivers, viewProjection);
                bool maps = skyWords > 0 && rayBounds && profile != EnvironmentProfile.SkyDda;
                if (maps && grid.GeometryBounds is { } casters)
                    layoutData = layoutData.CenterSkyOnReceivers(receivers, casters);
                layoutData.Write(words, skyBounds: maps,
                    skyTiles: profile != EnvironmentProfile.SkyGrid, poolPages: profile switch
                    {
                        EnvironmentProfile.SkyFixed => 0u,
                        EnvironmentProfile.SkyPoolStress => 1u,
                        _ => DirectionalShadowLayout.PoolPages
                    }, splitBlocks: profile switch
                    {
                        EnvironmentProfile.SkyPoolStress or EnvironmentProfile.SkyUnsplit or
                            EnvironmentProfile.SkySparse or EnvironmentProfile.SkyUnsplitCounters => 0u,
                        EnvironmentProfile.SkySplitStress => 1u,
                        _ => DirectionalShadowLayout.SplitBlocks
                    });
            }
            if (skyWords > 0)
            {
                words[words[9] + 17] = (uint)(skylineStart);
                var skyline = MemoryMarshal.Cast<uint, float>(words.AsSpan(skylineStart, skyWords));
                stages?.Begin();
                int reused = grid.WriteSkyline(skyline, reproject: stages?.ReprojectSkyline == true);
                stages?.WroteSkyline(reused);
                if (profile == EnvironmentProfile.OpenSky) skyline.Fill(float.NegativeInfinity);
            }
            WriteVector(words, tail, profile is EnvironmentProfile.NoSky or EnvironmentProfile.NoEnvironment
                ? Vector3.Zero : environment.Sky);
            words[tail + 3] = BitConverter.SingleToUInt32Bits(environment.Exposure);
            words[tail + 4] = (environment.ToneMapping ? 1u : 0u) | (volume.HasValue ? 2u : 0u) |
                (screen ? 4u : 0u) | (shafts.HasValue ? 8u : 0u) | (sunStage << 4) | profile.FastLightBits() |
                (profile == EnvironmentProfile.MaskSunRays ? 1u << 11 : 0u);
            words[tail + 5] = environment.RetainBase ? 1u : 0u;
            words[tail + 6] = profile is EnvironmentProfile.NoSun or EnvironmentProfile.NoEnvironment
                ? 0u : (uint)environment.Sources.Length;
            foreach (var source in environment.Sources)
            {
                tail += 7;
                WriteVector(words, tail, source.TowardLight);
                WriteVector(words, tail + 3, source.LinearRgb);
                words[tail + 6] = BitConverter.SingleToUInt32Bits(MathF.Tan(source.AngularRadius));
            }
        }
        words[10] = (uint)positions.Length;
        words[11] = (uint)config;
        // The row-vector matrix is read as columns by the GLSL column-vector multiply.
        MemoryMarshal.Cast<Matrix4x4, uint>(MemoryMarshal.CreateReadOnlySpan(ref viewProjection, 1)).CopyTo(words.AsSpan(config, 16));
        var perspective = viewProjection.M14 != 0 || viewProjection.M24 != 0 || viewProjection.M34 != 0;
        WriteVector(words, config + 16, perspective ? camera.Translation : new(camera.M31, camera.M32, camera.M33));
        words[config + 19] = perspective ? 1u : 0u;
        words[config + 20] = BitConverter.SingleToUInt32Bits(radius);
        words[config + 22] = (uint)directLights.Length;
        var lightOffset = config + probePayload + neighbors.Length;
        words[config + 23] = (uint)lightOffset;
        words[config + 24] = (uint)view;
        words[config + 25] = shadowHistory;
        if (cutaway is { } target)
        {
            WriteVector(words, config + 29, target.Center);
            words[config + 32] = BitConverter.SingleToUInt32Bits(target.HalfLength);
            words[config + 33] = BitConverter.SingleToUInt32Bits(target.Radius);
            words[config + 34] = BitConverter.SingleToUInt32Bits(target.SpatialFeather ? -target.Feather : target.Feather);
        }
        if (tiles is { } layout)
        {
            var begin = Stopwatch.GetTimestamp();
            var tileOffset = config + probePayload + lightPayload + historyPayload;
            words[config + 27] = (uint)tileOffset;
            layout.Pack(words.AsSpan(tileOffset, layout.WordCount), viewProjection, directLights, lightRange);
            observeTileBuild?.Invoke(Stopwatch.GetElapsedTime(begin).TotalMilliseconds);
        }
        if (gpuGrid is { } gpuLayout)
        {
            var offset = config + probePayload + lightPayload + historyPayload + (tiles?.WordCount ?? 0);
            words[config + 28] = (uint)offset;
            gpuLayout.PackHeader(words.AsSpan(offset), directLights.Length);
        }
        if (reprojection != null)
        {
            var historyOffset = config + probePayload + lightPayload;
            words[config + 26] = (uint)historyOffset;
            WriteMatrix(reprojection.Previous, words.AsSpan(historyOffset, 16));
            WriteMatrix(reprojection.InversePrevious, words.AsSpan(historyOffset + 16, 16));
            words[historyOffset + 32] = (uint)reprojection.Changed.Length;
            var boundsOffset = historyOffset + 33;
            foreach (var bounds in reprojection.Changed)
            {
                WriteVector(words, boundsOffset, bounds.Minimum);
                WriteVector(words, boundsOffset + 3, bounds.Maximum);
                boundsOffset += 6;
            }
        }
        if (!neighbors.IsEmpty)
        {
            words[config + 21] = (uint)(config + probePayload);
            neighbors.CopyTo(words.AsSpan(config + probePayload));
        }
        for (var index = 0; index < directLights.Length; index++)
        {
            var offset = lightOffset + index * LightWords;
            WriteVector(words, offset, directLights[index].Position);
            WriteVector(words, offset + 3, directLights[index].LinearIntensity);
            words[offset + 6] = BitConverter.SingleToUInt32Bits(directLights[index].ShadowRadius);
            var influence = lightRange > 0 ? lightRange : directLights[index].InfluenceRadius;
            words[offset + 7] = BitConverter.SingleToUInt32Bits(influence * influence);
        }
        for (var index = 0; index < positions.Length; index++)
        {
            var value = light[index];
            var offset = config + ConfigWords + index * ProbeWords;
            WriteVector(words, offset, positions[index]);
            WriteVector(words, offset + 3, value.PositiveX);
            WriteVector(words, offset + 6, value.NegativeX);
            WriteVector(words, offset + 9, value.PositiveY);
            WriteVector(words, offset + 12, value.NegativeY);
            WriteVector(words, offset + 15, value.PositiveZ);
            WriteVector(words, offset + 18, value.NegativeZ);
        }
        return words;
    }

    private static void WriteMatrix(Matrix4x4 matrix, Span<uint> words) =>
        MemoryMarshal.Cast<Matrix4x4, uint>(MemoryMarshal.CreateReadOnlySpan(ref matrix, 1)).CopyTo(words);
}
