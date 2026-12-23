namespace TrueMoon.Aether.Runtime.Ecs;

/// <summary>Finite graph and phase command limits, copied before activation.</summary>
public sealed class EcsSchedulerOptions
{
    /// <summary>Gets or sets the system count limit. Default128, allowed1..1024; empty graphs are valid.</summary>
    public int MaximumSystems { get; set; } = 128;
    /// <summary>Gets or sets commands per phase. Default4096, allowed1..1048576.</summary>
    public int MaximumCommandsPerPhase { get; set; } = 4096;
    /// <summary>Borrowed App executor for detached systems. Null runs the same ranges directly.</summary>
    public Execution.AetherWorkers? Workers { get; set; }
    /// <summary>Target rows per range. At most 64 contiguous ranges per system.</summary>
    public int RangeSize { get; set; } = 1024;
    internal EcsSchedulerOptions Snapshot()
    {
        var copy = (EcsSchedulerOptions)MemberwiseClone();
        if (copy.MaximumSystems is < 1 or > 1024) throw new ArgumentOutOfRangeException(nameof(MaximumSystems));
        if (copy.MaximumCommandsPerPhase is < 1 or > 1048576) throw new ArgumentOutOfRangeException(nameof(MaximumCommandsPerPhase));
        if (copy.RangeSize is < 1 or > 1048576) throw new ArgumentOutOfRangeException(nameof(RangeSize));
        return copy;
    }
}
