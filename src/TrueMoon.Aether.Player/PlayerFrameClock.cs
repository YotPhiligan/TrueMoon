namespace TrueMoon.Aether.Player;

// Keep input and simulation on their original 60 Hz clock, even when the
// presentation budget is higher or a slow frame spans several fixed ticks.
internal sealed class PlayerFrameClock(long frequency)
{
    private long _start;
    private long _delivered;
    private bool _initialized;

    internal float Phase { get; private set; }

    internal int Begin(long now, bool reset)
    {
        if (!_initialized || reset)
        {
            Phase = 1;
            _initialized = true;
            _start = now;
            _delivered = 0;
            return 1;
        }
        long elapsed = (now - _start) * 60;
        long due = elapsed / frequency;
        Phase = (float)((elapsed % frequency) / (double)frequency);
        // After device stalls discard excess debt instead of replaying stale input.
        int steps = (int)Math.Min(4, due - _delivered);
        _delivered = due;
        return steps;
    }

}
