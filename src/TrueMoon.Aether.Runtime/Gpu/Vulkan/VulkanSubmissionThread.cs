using System.Diagnostics;
using System.Runtime.ExceptionServices;
using Silk.NET.Vulkan;
using TrueMoon.Aether.Runtime.Execution;
using TrueMoon.Aether.Runtime.Gpu.Surfaces;
using Semaphore = Silk.NET.Vulkan.Semaphore;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

// Only value handles cross the thread boundary. Native pointers live on the submitting stack.
internal readonly record struct VulkanSubmission(Vk Api, Queue Queue, CommandBuffer Command, Fence Fence,
    Semaphore Signal = default, Semaphore Wait = default, GpuFrameWork? Timing = null, VulkanWork? Statistics = null)
{
    internal Result Submit(VulkanSubmissionThread? owner)
        => owner == null ? Execute(false) : owner.Send(this);

    internal unsafe Result Execute(bool dedicated)
    {
        var command = Command;
        var ready = Signal;
        var wait = Wait;
        var stage = PipelineStageFlags.AllCommandsBit;
        var submit = new SubmitInfo
        {
            SType = StructureType.SubmitInfo,
            CommandBufferCount = 1, PCommandBuffers = &command,
            SignalSemaphoreCount = ready.Handle == 0 ? 0u : 1u,
            PSignalSemaphores = ready.Handle == 0 ? null : &ready,
            WaitSemaphoreCount = wait.Handle == 0 ? 0u : 1u,
            PWaitSemaphores = wait.Handle == 0 ? null : &wait,
            PWaitDstStageMask = wait.Handle == 0 ? null : &stage
        };
        if (Timing != null)
        {
            Timing.SubmitThread = Environment.CurrentManagedThreadId;
            Timing.SubmitStart = Stopwatch.GetTimestamp();
        }
        var result = Api.QueueSubmit(Queue, 1, in submit, Fence);
        if (result == Result.Success)
            Statistics?.Submitted(dedicated, wait.Handle != 0, ready.Handle == 0 && wait.Handle == 0);
        return result;
    }
}

// One synchronous handoff per device. The caller retains NativeGate and all leases
// until vkQueueSubmit returns. Admission and fence/GL retirement remain separate.
internal sealed class VulkanSubmissionThread : IDisposable
{
    private readonly Lock _gate = new();
    private readonly AutoResetEvent _ready = new(false);
    private readonly AutoResetEvent _complete = new(false);
    private readonly Thread _thread;
    private readonly Func<VulkanSubmission, Result> _execute;
    private VulkanSubmission _packet;
    private Result _result;
    private ExceptionDispatchInfo? _error;
    private volatile bool _stopping;

    internal VulkanSubmissionThread(Func<VulkanSubmission, Result>? execute = null)
    {
        _execute = execute ?? (static packet => packet.Execute(true));
        _thread = new Thread(Run) { IsBackground = true, Name = "Aether Vulkan submit" };
        try { _thread.Start(); }
        catch { _ready.Dispose(); _complete.Dispose(); throw; }
    }

    internal Result Send(VulkanSubmission packet)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopping, this);
            if (_result == Result.ErrorDeviceLost) return _result;
            _packet = packet;
            _error = null;
            _ready.Set();
            _complete.WaitOne();
            _error?.Throw();
            return _result;
        }
    }

    private void Run()
    {
        while (true)
        {
            _ready.WaitOne();
            if (_stopping) return;
            try { _result = _execute(_packet); }
            catch (Exception error) { _error = ExceptionDispatchInfo.Capture(error); }
            finally { _packet = default; _complete.Set(); }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_stopping) return;
            _stopping = true;
            _ready.Set();
            _thread.Join();
            _ready.Dispose();
            _complete.Dispose();
        }
    }
}
