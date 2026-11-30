using Xunit;

namespace TrueMoon.Tests;

public sealed class DisposableActionTests
{
    [Fact]
    public void DisposeRunsActionOnlyOnce()
    {
        var calls = 0;
        var cleanup = new DisposableAction(() => calls++);

        Assert.Equal(0, calls);
        cleanup.Dispose();
        Assert.Equal(1, calls);
        cleanup.Dispose();
        Assert.Equal(1, calls);
    }

    [Fact]
    public void DisposeConsumesActionBeforeReentrantCallAndFailure()
    {
        var failure = new InvalidOperationException("Cleanup failed.");
        var calls = 0;
        DisposableAction? cleanup = null;
        cleanup = new DisposableAction(() =>
        {
            if (++calls == 1)
                cleanup!.Dispose();
            throw failure;
        });

        Assert.Same(failure, Assert.Throws<InvalidOperationException>(cleanup.Dispose));
        cleanup.Dispose();
        Assert.Equal(1, calls);
    }
}
