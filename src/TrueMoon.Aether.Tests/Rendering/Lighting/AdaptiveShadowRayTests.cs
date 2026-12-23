using System.Numerics;
using Silk.NET.Vulkan;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Aether.Tests.Rendering.Resources;
using Xunit;
using Xunit.Abstractions;

namespace TrueMoon.Aether.Tests.Rendering.Lighting;

public sealed class AdaptiveShadowRayTests(ITestOutputHelper output)
{
    // Same 8-point disc for all policies. The first pair can miss a thin occluder.
    private const int Width = 32, Height = 16, Pixels = Width * Height;
    private static readonly int[] Order = [0, 4, 2, 6, 1, 5, 3, 7];

    [VulkanDdaFact]
    public async Task RefineMixedAndNeighbouringReceiversAgainstEightRays()
    {
        bool validation = Environment.GetEnvironmentVariable("TRUEMOON_AETHER_TEST_VULKAN_DDA_VALIDATION") == "1";
        var backend = new VulkanRenderResourceBackend(
            ResourceTestFixture.Request(ResourceTestFixture.Content()) with { EnableValidation = validation }, QueueFlags.ComputeBit);
        await using (backend)
        {
            foreach (var shift in new[] { 0f, .07f, .19f })
            {
                var boxes = new List<GiTriangle>();
                GiRayCorpus.AddBox(boxes, new(-1.6f + shift, 2, -.8f), new(-.55f + shift, 2.2f, .7f), 1);
                GiRayCorpus.AddBox(boxes, new(.17f, 1.8f, -.3f + shift), new(1.7f, 2, -.24f + shift), 1);
                GiRayCorpus.AddBox(boxes, new(.45f, 1.1f, .3f), new(.54f, 1.3f, .9f), 1);
                var grid = new VulkanDdaGrid(boxes.Select(t => new DdaTriangle(t.A, t.B, t.C, t.Material)).ToArray());
                var all = Enumerable.Range(0, Pixels).ToArray();
                var reference = Trace(all, 0, 8);
                var fixedFour = Trace(all, 0, 4);
                foreach (bool alternate in new[] { false, true })
                    CheckPolicy(alternate);

                void CheckPolicy(bool alternate)
                {
                    var initial = Trace(all, 0, 2, alternate);
                    var refine = all.Where(NeedsRefinement).ToArray();
                    var result = initial.Select(h => h * 4).ToArray();
                    var extra = Trace(refine, 2, 6, alternate);
                    for (int i = 0; i < refine.Length; i++)
                        result[refine[i]] = initial[refine[i]] + extra[i];

                    int rays = Pixels * 2 + refine.Length * 6;
                    int error = Error(result, 1);
                    int worst = all.Max(i => Math.Abs(reference[i] - result[i]));
                    output.WriteLine(FormattableString.Invariant(
                        $"shift={shift:F2} alternate={alternate} rays={rays}/{Pixels * 8} refined={refine.Length} error2={Error(initial,4)} error4={Error(fixedFour,2)} adaptive={error} worst={worst}/8"));
                    Assert.InRange(rays, 2 * Pixels + 6, 8 * Pixels - 6);
                    Assert.True(error < Error(initial, 4));
                    if (alternate)
                    {
                        Assert.InRange(worst, 0, 1);
                        Assert.InRange(error, 0, Error(fixedFour, 2));
                    }
                    Assert.All(refine, i => Assert.Equal(reference[i], result[i]));

                    int Error(int[] values, int scale) => all.Sum(i => Math.Abs(reference[i] - scale * values[i]));
                    bool NeedsRefinement(int i) =>
                        initial[i] == 1 ||
                        (i % Width > 0 && initial[i - 1] != initial[i]) ||
                        (i % Width < Width - 1 && initial[i + 1] != initial[i]) ||
                        (i >= Width && initial[i - Width] != initial[i]) ||
                        (i < Pixels - Width && initial[i + Width] != initial[i]);
                }

                int[] Trace(int[] pixels, int start, int count, bool alternate = false)
                {
                    var rays = new DdaRay[pixels.Length * count];
                    for (int j = 0; j < pixels.Length; j++)
                    {
                        var origin = new Vector3((pixels[j] % Width - 15.5f) / 8, 0, (pixels[j] / Width - 7.5f) / 8);
                        for (int k = 0; k < count; k++)
                        {
                            // Rotate both batches together, keeping the same set of eight directions.
                            bool rotate = alternate && ((pixels[j] % Width + pixels[j] / Width) & 1) != 0;
                            float a = ((Order[start + k] + (rotate ? 2 : 0)) % 8) * MathF.PI / 4;
                            rays[j * count + k] = new(new(origin, new(.06f * MathF.Cos(a), 1, .06f * MathF.Sin(a)), 5), .001);
                        }
                    }
                    var hits = VulkanDdaRayTracer.TraceBatches(backend, grid, rays);
                    var occluded = new int[pixels.Length];
                    for (int k = 0; k < hits.Length; k++)
                        if (hits[k].HasValue) occluded[k / count]++;
                    return occluded;
                }
            }
        }
        var stats = backend.Diagnostics;
        Assert.Equal(validation, stats.ValidationEnabled);
        Assert.Equal(0, stats.Errors);
        Assert.Equal(0, stats.Warnings);
        Assert.Equal(stats.BuffersCreated, stats.BuffersReleased);
        Assert.Equal(stats.DevicesCreated, stats.DevicesReleased);
        output.WriteLine($"Device={stats.DeviceName} validation={stats.ValidationEnabled}");
    }
}
