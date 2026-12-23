using TrueMoon.Configuration;

namespace TrueMoon.Aether.Runtime.Execution;

/// <summary>Inline preserves direct calls. The other modes share the same admission and dispatch policy.</summary>
public enum WorkerBackend
{
    /// <summary>No worker threads.</summary>
    Inline,
    /// <summary>App-owned background threads.</summary>
    Dedicated,
    /// <summary>Bounded work pumps on the process-wide .NET pool.</summary>
    ThreadPool
}

/// <summary>Service classes for synchronous, isolated CPU jobs.</summary>
public enum WorkPriority
{
    /// <summary>Data for the current view.</summary>
    Frame,
    /// <summary>Mandatory simulation work.</summary>
    Tick,
    /// <summary>Streaming, persistence and deferred work.</summary>
    Background
}

/// <summary>Startup-only execution settings. No process-wide ThreadPool limits are changed.</summary>
public sealed class AetherWorkerOptions
{
    /// <summary>Direct calls unless explicitly enabled.</summary>
    public WorkerBackend Backend { get; set; }
    /// <summary>Worker ceiling. Zero chooses at most four after reserving the world, window and submission owners.</summary>
    public int WorkerCount { get; set; }
    /// <summary>Total logical CPU budget, including the three owners. Zero uses the available processors.</summary>
    public int CpuBudget { get; set; }
    /// <summary>Pending items per priority, excluding running work.</summary>
    public int Capacity { get; set; } = 128;
    /// <summary>Minimum transforms per block. Below two blocks use the direct path.</summary>
    public int TransformGrain { get; set; } = 512;

    /// <summary>Render rows per task. Zero keeps frame preparation and resource decoding on the caller.</summary>
    public int FrameGrain { get; set; }

    /// <summary>Record two independent Vulkan secondary command buffers on the frame workers.</summary>
    public bool ParallelRecording { get; set; }
    /// <summary>Route local Player queue submissions through the surface's single submission thread.</summary>
    public bool DedicatedSubmission { get; set; }

    internal AetherWorkerOptions Snapshot()
    {
        if (!Enum.IsDefined(Backend)) throw new ArgumentOutOfRangeException(nameof(Backend));
        if (WorkerCount is < 0 or > 64) throw new ArgumentOutOfRangeException(nameof(WorkerCount));
        if (CpuBudget is < 0 or > 4096) throw new ArgumentOutOfRangeException(nameof(CpuBudget));
        if (Capacity is < 1 or > 65536) throw new ArgumentOutOfRangeException(nameof(Capacity));
        if (FrameGrain is < 0 or > 4096) throw new ArgumentOutOfRangeException(nameof(FrameGrain));
        if (TransformGrain is < 1 or > 1048576) throw new ArgumentOutOfRangeException(nameof(TransformGrain));
        return (AetherWorkerOptions)MemberwiseClone();
    }

    /// <summary>Register with the shared layered configuration profile before using configured workers.</summary>
    public static IConfigurationSchema<AetherWorkerOptions> Schema { get; } =
        ConfigurationSchemaDefinitions.Create("Aether:Workers", () => new AetherWorkerOptions(),
            options => options.Snapshot(), options => { _ = options.Snapshot(); }, fields =>
            {
                fields.Field(nameof(Backend), o => o.Backend, (o, v) => o.Backend = v);
                fields.Field(nameof(WorkerCount), o => o.WorkerCount, (o, v) => o.WorkerCount = v);
                fields.Field(nameof(CpuBudget), o => o.CpuBudget, (o, v) => o.CpuBudget = v);
                fields.Field(nameof(Capacity), o => o.Capacity, (o, v) => o.Capacity = v);
                fields.Field(nameof(ParallelRecording), o => o.ParallelRecording, (o, v) => o.ParallelRecording = v);
                fields.Field(nameof(DedicatedSubmission), o => o.DedicatedSubmission, (o, v) => o.DedicatedSubmission = v);
                fields.Field(nameof(FrameGrain), o => o.FrameGrain, (o, v) => o.FrameGrain = v);
                fields.Field(nameof(TransformGrain), o => o.TransformGrain, (o, v) => o.TransformGrain = v);
            });
}
