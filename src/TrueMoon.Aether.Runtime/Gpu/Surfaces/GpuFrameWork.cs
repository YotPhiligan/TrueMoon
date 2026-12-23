using System.Diagnostics;

namespace TrueMoon.Aether.Runtime.Gpu.Surfaces;

// One local Player ticket. Admission releases only the CPU snapshot reservation.
// Neither admission nor timing evidence authorizes recycling a GPU slot.
internal sealed class GpuFrameWork
{
    // Scenario timestamps must not opt manual ticks into the live motion sampler.
    internal bool ScenarioTiming { get; init; }
    internal long LightStart, LightEnd, CopyStart, CopyEnd, GlSignal, GlDone, PollTicks, RetireStart;
    internal int PollCalls, FenceTimeouts;
    internal readonly TaskCompletionSource Admitted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal Action<CancellationToken>? BeforeDispatch { get; init; }
    public float Phase { get; set; } = 1;
    public long InputSample { get; set; }
    public ulong AppliedTick { get; set; }
    public int Buttons { get; set; }
    public float Yaw { get; set; }
    public float[]? Pose { get; internal set; }
    internal bool TraceMotion { get; init; }
    public ulong FrameId { get; internal set; }
    public long Begin { get; } = Stopwatch.GetTimestamp();
    public long Capture { get; internal set; }
    public long Captured { get; internal set; }
    public long Drained { get; internal set; }
    public long Dispatch { get; internal set; }
    public long Record { get; internal set; }
    internal Vulkan.VulkanRecording? Recording { get; init; }
    public long Recorded { get; internal set; }
    public long SubmitStart { get; internal set; }
    public int SubmitThread { get; internal set; }
    public int SecondaryBuffers { get; internal set; }
    public long RecordingOverlap { get; internal set; }
    public long Submitted { get; internal set; }
    public long Fence { get; internal set; }
    public long UiPost { get; internal set; }
    public long UiStart { get; internal set; }
    public long Copied { get; internal set; }
    public long Retired { get; internal set; }
}
