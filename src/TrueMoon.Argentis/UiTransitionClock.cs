namespace TrueMoon.Argentis;

internal sealed class UiTransitionClock(TimeProvider time)
{
    // Invalidation can detach or retarget another element. Each walk sees a stable list.
    private UiTransition[] _active = [];
    internal TimeProvider Time { get; } = time;
    internal bool DispatchingParticipant { get; set; }
    internal bool NeedsFrame => Array.Exists(_active, Visible);

    private static bool Visible(UiTransition transition)
    {
        for (var node = transition.Owner; node != null; node = node.Parent)
            if (!node.IsVisible) return false;
        return true;
    }

    internal void Start(UiTransition transition)
    {
        if (Array.IndexOf(_active, transition) < 0) _active = [.. _active, transition];
    }

    internal void Remove(UiTransition transition)
    {
        var index = Array.IndexOf(_active, transition);
        if (index >= 0) _active = [.. _active.AsSpan(0, index), .. _active.AsSpan(index + 1)];
    }

    internal void Advance()
    {
        foreach (var transition in _active)
            if (transition.IsRunning && transition.Owner.TransitionClock == this && Visible(transition))
                transition.Advance(this, Time.GetTimestamp());
    }

    internal void Complete(Element owner, TreeChange change)
    {
        foreach (var transition in _active)
            if (transition.Owner == owner)
            {
                Remove(transition);
                transition.Complete(change);
            }
    }
}
