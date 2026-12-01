namespace TrueMoon.Argentis;

/// <summary>A reversible scalar presentation value driven by its element's session on the UI thread.</summary>
public sealed class UiTransition
{
    private readonly ScalarTransition _curve = new();
    private readonly Invalidation _invalidation;
    private long _timestamp;
    internal Element Owner { get; }

    /// <summary>Creates a transition starting at zero. Select layout invalidation when the value affects geometry.</summary>
    public UiTransition(Element owner, Invalidation invalidation = Invalidation.Render)
    {
        ArgumentNullException.ThrowIfNull(owner);
        Owner = owner;
        _invalidation = invalidation;
    }

    /// <summary>Current value for layout or painting.</summary>
    public float Value => _curve.Value;
    /// <summary>Whether the value is still moving towards its target.</summary>
    public bool IsRunning => _curve.IsRunning;

    /// <summary>Starts or reverses the transition. Detached elements and reduced motion take the target immediately.</summary>
    public void MoveTo(float target, TimeSpan duration)
    {
        Owner.VerifyAccess();
        if (duration < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(duration));
        var clock = Owner.TransitionClock;
        var previous = Value;
        if (!_curve.Retarget(target, clock == null || Owner.Theme.ReduceMotion ? TimeSpan.Zero : duration)) return;
        if (clock != null)
        {
            if (IsRunning)
            {
                _timestamp = clock.Time.GetTimestamp();
                clock.Start(this);
            }
            else clock.Remove(this);
        }
        if (IsRunning || Value != previous) Owner.Invalidate(_invalidation);
    }

    internal void Advance(UiTransitionClock clock, long now)
    {
        var elapsed = clock.Time.GetElapsedTime(_timestamp, now);
        _timestamp = now;
        var changed = _curve.Advance(elapsed);
        if (!IsRunning) clock.Remove(this);
        if (changed) Owner.Invalidate(_invalidation);
    }

    // Older control APIs also accept an explicit elapsed interval. The session has
    // already sampled running transitions before dispatching its participant callbacks.
    internal void AdvanceFrame(TimeSpan elapsed)
    {
        if (Owner.TransitionClock?.DispatchingParticipant != true) AdvanceBy(elapsed);
    }

    internal void AdvanceBy(TimeSpan elapsed)
    {
        Owner.VerifyAccess();
        if (!_curve.Advance(elapsed)) return;
        if (Owner.TransitionClock is { } clock)
        {
            _timestamp = clock.Time.GetTimestamp();
            if (!IsRunning) clock.Remove(this);
        }
        Owner.Invalidate(_invalidation);
    }

    // Theme changes and detach already invalidate the subtree after committing its state.
    internal void Complete() => _curve.Complete();
}
