using System.Numerics;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Aether.Runtime.Rendering.Resources;

namespace EngineSessionProbe;

internal static class MipSurfaceProof
{
    internal const int TextureSize = 64;
    internal const int NearDistance = 2;
    internal const int FarDistance = 10;
    internal const string Scene = "mip-sampler-surface";
    private const float Inner = .1f, Outer = 1.35f;

    internal static MeshDefinition CreateMesh() => new(
        [
            new(-Outer, .5f, 0), new(-Inner, .5f, 0), new(-Inner, -.5f, 0), new(-Outer, -.5f, 0),
            new(Inner, .5f, 0), new(Outer, .5f, 0), new(Outer, -.5f, 0), new(Inner, -.5f, 0)
        ],
        [new(0, 0), new(1, 0), new(1, 1), new(0, 1), new(0, 0), new(1, 0), new(1, 1), new(0, 1)],
        [0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7],
        [new(new Guid(1, 0, 0, new byte[8]), 0, 6), new(new Guid(2, 0, 0, new byte[8]), 6, 6)],
        new(new(-Outer, -.5f, 0), new(Outer, .5f, 0)));

    internal static BaseColorTextureDefinition CreateTexture()
    {
        var pixels = new byte[TextureSize * TextureSize * 4];
        for (var y = 0; y < TextureSize; y++)
        for (var x = 0; x < TextureSize; x++)
        {
            var offset = (y * TextureSize + x) * 4;
            pixels[offset + x % 2] = 255;
            pixels[offset + 3] = 255;
        }
        return new(TextureSize, TextureSize, pixels);
    }

    internal sealed record Strip(RenderTextureSampler Sampler, int Y, int FirstX, int LastX,
        int MinRed, int MaxRed, int MinGreen, int MaxGreen, int MixedPixels);

    internal sealed record Budget(long BaselineBytes, long BytesWithBothImages, long RejectedAtBytes, long RemainingAfterCleanup);

    internal static async Task<Budget> CheckBudgetAsync(RenderContentManifest baseline, RenderContentManifest mip,
        CancellationToken token)
    {
        var candidate = new RenderContentManifest(baseline.ProjectId, baseline.BuildId, baseline.Generation, mip.Entries);
        var identity = new RenderResourceIdentity(Guid.NewGuid(), Guid.NewGuid(), baseline.ProjectId, baseline.BuildId, baseline.Generation);
        var accepted = await MeasureAsync(new(), expectRejection: false);
        var limit = accepted.After - 1;
        var rejected = await MeasureAsync(new() { MaximumGeometryBytes = limit }, expectRejection: true);
        Require(rejected.Before == accepted.Before, "The baseline allocation changed between budget checks.");
        return new(accepted.Before, accepted.After, limit, rejected.Remaining);

        async Task<(long Before, long After, long Remaining)> MeasureAsync(RenderResourceOptions options, bool expectRejection)
        {
            VulkanRenderResourceBackend? backend = null;
            await using var host = new RenderResourceHost(new(),
                new TrueMoon.Factory<IRenderResourceBackend, RenderDeviceRequest>(request => backend = new(request)), options);
            using var baseScope = host.Content.Acquire(baseline);
            using var mipScope = host.Content.Acquire(candidate);
            await using var device = host.Create(new RenderDeviceRequest(identity, EnableValidation: true));
            await using var original = host.Create(new RenderPreparationRequest(device, baseScope, token));
            await original.Completion.WaitAsync(token);
            var before = device.AllocationBudget.Counts.GeometryBytes;
            var baseTextureBytes = backend!.Diagnostics.TextureDeviceBytesAllocated;
            await using var upgrade = host.Create(new RenderPreparationRequest(device, mipScope, token));
            try { await upgrade.Completion.WaitAsync(token); }
            catch (RenderResourceException error) when (expectRejection && error.Error == RenderResourceError.LimitExceeded) { }
            var live = device.AllocationBudget.Counts;
            var allocated = backend.Diagnostics;
            Require(live is { UploadStagingBytes: 0, CpuStagingBytes: 0 } && original.State == RenderPreparationState.Ready &&
                !device.Counts.AdmissionClosed && allocated.TextureUploads == 1, "The candidate affected the baseline or retained staging.");
            if (expectRejection)
                Require(upgrade.State == RenderPreparationState.Failed && live.GeometryBytes == before &&
                    allocated.TextureImagesCreated - allocated.TextureImagesReleased == 1 && allocated.TextureMipLevelsUploaded == 0,
                    "The mip image was admitted above the budget or its failed allocation was retained.");
            else
                Require(upgrade.State == RenderPreparationState.Ready && allocated.TextureImagesCreated == 2 &&
                    allocated.TextureMipLevelsUploaded == 7 && live.GeometryBytes > before &&
                    live.GeometryBytes - before == allocated.TextureDeviceBytesAllocated - baseTextureBytes,
                    "The live base image did not admit and account for a separate mip image.");

            await upgrade.DisposeAsync();
            await original.DisposeAsync();
            await device.DisposeAsync();
            var remaining = device.AllocationBudget.Counts;
            var cleaned = backend.Diagnostics;
            Require(remaining is { GeometryBytes: 0, UploadStagingBytes: 0, CpuStagingBytes: 0 } && cleaned.TextureDeviceBytesAllocated == cleaned.TextureDeviceBytesFreed &&
                cleaned.TextureImagesCreated == cleaned.TextureImagesReleased && cleaned.ValidationEnabled && cleaned.Errors == 0 && cleaned.Warnings == 0,
                "The preparation budget or Vulkan allocations remained after cleanup.");
            return (before, live.GeometryBytes, remaining.GeometryBytes);
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }
    }

    internal static Strip[] CheckPixels(byte[] rgba, int width, int height, float distance,
        IReadOnlyList<RenderTextureSampler> policies)
    {
        var projection = SamplerSurfaceProof.Projection(width, height, distance);
        var strips = new Strip[policies.Count];
        var y = height / 2;
        for (var column = 0; column < policies.Count; column++)
        {
            var minimum = column == 0 ? -Outer : Inner;
            var maximum = column == 0 ? -Inner : Outer;
            var first = ScreenX(minimum + .15f);
            var last = ScreenX(maximum - .15f);
            var minRed = 255; var maxRed = 0; var minGreen = 255; var maxGreen = 0; var mixed = 0;
            for (var x = first; x <= last; x++)
            {
                var pixel = rgba.AsSpan((y * width + x) * 4, 4);
                if (pixel[2] != 0 || pixel[3] != 255)
                    throw new InvalidDataException($"The strip at ({x},{y}) is outside the textured mesh.");
                minRed = Math.Min(minRed, pixel[0]);
                maxRed = Math.Max(maxRed, pixel[0]);
                minGreen = Math.Min(minGreen, pixel[1]);
                maxGreen = Math.Max(maxGreen, pixel[1]);
                if (Math.Abs(pixel[0] - 188) <= 2 && Math.Abs(pixel[1] - 188) <= 2) mixed++;
            }
            var sampler = policies[column];
            var expectMip = distance == FarDistance && sampler == RenderTextureSampler.LinearClampMip;
            if (last - first < 8 || (expectMip ? mixed != last - first + 1 : maxRed - minRed < 80 || maxGreen - minGreen < 80))
                throw new InvalidDataException($"{sampler} at distance {distance}: red {minRed}..{maxRed}, green {minGreen}..{maxGreen}, mixed={mixed}.");
            strips[column] = new(sampler, y, first, last, minRed, maxRed, minGreen, maxGreen, mixed);
        }
        return strips;

        int ScreenX(float x)
        {
            var clip = Vector4.Transform(new Vector4(x, 0, 0, 1), projection);
            return (int)((clip.X / clip.W + 1) * width / 2);
        }
    }
}
