namespace TrueMoon.Aether.Runtime.Ecs;

/// <summary>Opt-in system with read-only owner capture and deferred phase playback.</summary>
public abstract class EcsSnapshotSystem : IEcsSystem
{
    private protected EcsSnapshotSystem() { }
    internal abstract int Prepare(World world, ulong tick, TimeSpan delta);
    internal abstract void Run(int start, int count, CancellationToken token);
    internal abstract void Merge(EcsCommandWriter writer);
    internal abstract void Release();
    void IEcsSystem.Execute(EcsSystemContext context) => throw new InvalidOperationException("Requires snapshot scheduling.");
    /// <inheritdoc />
    public virtual void Stop() { }
    /// <inheritdoc />
    public virtual void Dispose() { }
}

/// <summary>One command slot per stable input row. Only Compute may run concurrently.</summary>
/// <typeparam name="TInput">Detached value row, stable until all ranges join.</typeparam>
/// <typeparam name="TCommand">Pure result, possibly a compound command or a no-op.</typeparam>
public abstract class EcsSnapshotSystem<TInput, TCommand> : EcsSnapshotSystem
    where TInput : unmanaged where TCommand : unmanaged
{
    private ReadOnlyMemory<TInput> _input;
    private TCommand[] _output = [];

    /// <summary>Read declared components on the owner in a canonical order. Never return borrowed World storage.</summary>
    protected abstract ReadOnlyMemory<TInput> Capture(World world, ulong tick, TimeSpan delta);
    /// <summary>Fill the matching range. No World, mutable shared state, ambient randomness or side effects.</summary>
    protected abstract void Compute(ReadOnlySpan<TInput> input, Span<TCommand> output, int first, CancellationToken token);
    /// <summary>Record commands on the owner in input order. Component changes become visible after phase playback.</summary>
    protected abstract void Record(EcsCommandWriter writer, ReadOnlySpan<TCommand> commands);

    internal sealed override int Prepare(World world, ulong tick, TimeSpan delta)
    {
        _input = Capture(world, tick, delta);
        if (_output.Length < _input.Length) _output = new TCommand[_input.Length];
        else _output.AsSpan(0, _input.Length).Clear();
        return _input.Length;
    }

    internal sealed override void Run(int start, int count, CancellationToken token) =>
        Compute(_input.Span.Slice(start, count), _output.AsSpan(start, count), start, token);
    internal sealed override void Merge(EcsCommandWriter writer) => Record(writer, _output.AsSpan(0, _input.Length));
    internal sealed override void Release() => _input = default;
}
