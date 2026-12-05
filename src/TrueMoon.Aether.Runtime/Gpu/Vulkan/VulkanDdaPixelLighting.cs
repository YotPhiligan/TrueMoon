using System.Numerics;
using System.Diagnostics;
using System.Runtime.InteropServices;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Rendering.Snapshots;
using static TrueMoon.Aether.Runtime.Gpu.Vulkan.VulkanDdaGrid;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal enum DdaPixelProbeLookup { Auto, FullScan, Cells }
internal enum DdaLightingView { Combined, Direct, Indirect, ShadowHistory }
internal sealed record DdaShadowReprojection(Matrix4x4 Previous, Matrix4x4 InversePrevious, RenderBounds[] Changed);

internal sealed record VulkanProbeLightingData(Vector3[]? MeshColors, uint[]? PixelWords = null, bool[]? PixelDraws = null,
    bool[]? FullScanPixelDraws = null, bool TemporalShadows = false, int GpuLightGroups = 0, bool SplitGpuTiming = false,
    int CompactLightGroups = 0, DdaLightListDiagnostic LightListDiagnostic = DdaLightListDiagnostic.None,
    bool ReuseCompactLightWord = false);

internal static class VulkanDdaPixelLighting
{
    private const int ConfigWords = 29;
    private const int ProbeWords = 21;
    private const int LightWords = 8;

    internal static uint[] Pack(VulkanDdaGrid grid, ReadOnlySpan<Vector3> positions, ReadOnlySpan<DdaProbeIrradiance> light,
        Matrix4x4 viewProjection, Matrix4x4 camera, float radius, VulkanDdaProbeNeighborhood? neighborhood = null,
        ReadOnlySpan<DdaPointLight> directLights = default, DdaLightingView view = DdaLightingView.Combined, uint shadowHistory = 0,
        DdaShadowReprojection? reprojection = null, float lightRange = 0, VulkanDdaLightTiles? tiles = null,
        Action<double>? observeTileBuild = null, VulkanDdaGpuLightGrid? gpuGrid = null)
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
        var words = grid.PackGeometry(probePayload + lightPayload + historyPayload + (tiles?.WordCount ?? 0) +
            (gpuGrid?.GetWordCount(directLights.Length) ?? 0), out var config);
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
