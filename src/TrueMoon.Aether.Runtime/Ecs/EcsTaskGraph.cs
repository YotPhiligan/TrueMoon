using System.Collections.Immutable;
using TrueMoon.Aether.Ecs;

namespace TrueMoon.Aether.Runtime.Ecs;

/// <summary>Reasons for an ordered edge inside the frozen task graph.</summary>
[Flags]
public enum EcsDependency
{
    /// <summary>Explicit Before constraint.</summary>
    Before = 1,
    /// <summary>Explicit After constraint.</summary>
    After = 2,
    /// <summary>Reader consumes the last writer's result.</summary>
    ReadAfterWrite = 4,
    /// <summary>Writer follows all outstanding readers.</summary>
    WriteAfterRead = 8,
    /// <summary>Writers are serialized.</summary>
    WriteAfterWrite = 16
}

/// <summary>Edge from a preceding execution index, with all contributing constraints.</summary>
public readonly record struct EcsTaskEdge(int From, EcsDependency Reason);

/// <summary>Immutable task descriptor. Earlier phases have an implicit full playback barrier.</summary>
public sealed record EcsTaskNode(string Id, EcsPhase Phase, int Registration, int Level,
    ImmutableArray<string> Reads, ImmutableArray<string> Writes, ImmutableArray<EcsTaskEdge> Dependencies);

/// <summary>Stable execution order shared by ECS systems and owner-thread game tasks.</summary>
public sealed class EcsTaskGraph
{
    internal EcsTaskGraph(ImmutableArray<EcsTaskNode> nodes) => Nodes = nodes;

    /// <summary>Tasks in execution order. Levels describe dependencies, not permission to access World concurrently.</summary>
    public ImmutableArray<EcsTaskNode> Nodes { get; }

    /// <summary>Freezes descriptions before execution. Same-phase hazards follow the explicit stable topological order.</summary>
    /// <param name="tasks">Up to 1024 declarations in registration order.</param>
    /// <returns>Validated graph with no references to component types or task instances.</returns>
    public static EcsTaskGraph Compile(params ReadOnlySpan<EcsSystemDescription> tasks)
    {
        if (tasks.Length > 1024) throw new ArgumentOutOfRangeException(nameof(tasks));
        var plans = new SystemPlan[tasks.Length];
        for (var i = 0; i < tasks.Length; i++)
            plans[i] = tasks[i]?.Snapshot() ?? throw new ArgumentException("Task cannot be null.", nameof(tasks));
        return SystemGraph.Compile(plans);
    }
}
