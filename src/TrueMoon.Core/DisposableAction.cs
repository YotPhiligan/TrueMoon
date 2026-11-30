namespace TrueMoon;

/// <summary>Runs a cleanup action once when disposed.</summary>
/// <param name="action">The action to run on the thread that first disposes this instance.</param>
public sealed class DisposableAction(Action action) : IDisposable
{
    private Action? _action = action ?? throw new ArgumentNullException(nameof(action));

    /// <summary>Runs the cleanup action. Subsequent calls have no effect, even if the action throws.</summary>
    public void Dispose() => Interlocked.Exchange(ref _action, null)?.Invoke();
}
