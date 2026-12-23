using Silk.NET.Vulkan;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using Xunit;

namespace TrueMoon.Aether.Tests.Execution;

public sealed class VulkanSubmissionTests
{
    [Fact]
    public async Task SingleOwnerDrainsRacingSendersAndRejectsLateCalls()
    {
        var ids = new List<int>();
        using var owner = new VulkanSubmissionThread(_ =>
        {
            ids.Add(Environment.CurrentManagedThreadId);
            return Result.Success;
        });
        var calls = Enumerable.Range(0, 64).Select(_ => Task.Run(() => owner.Send(default)));
        Assert.All(await Task.WhenAll(calls), result => Assert.Equal(Result.Success, result));
        Assert.Equal(64, ids.Count);
        Assert.NotEqual(Environment.CurrentManagedThreadId, Assert.Single(ids.Distinct()));
        owner.Dispose();
        Assert.Throws<ObjectDisposedException>(() => owner.Send(default));
    }

    [Fact]
    public void DeviceLossStopsFurtherNativeSubmissionsAndStillAllowsShutdown()
    {
        int calls = 0;
        using var owner = new VulkanSubmissionThread(_ => ++calls == 1
            ? throw new IOException("injected driver failure") : Result.ErrorDeviceLost);
        Assert.Throws<IOException>(() => owner.Send(default));
        Assert.Equal(Result.ErrorDeviceLost, owner.Send(default));
        Assert.Equal(Result.ErrorDeviceLost, owner.Send(default));
        Assert.Equal(2, calls);
    }
}
