using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace TrueMoon.Aether.Player;

/// <summary>Source of the live Player frame budget. Simulation stays at 60 Hz.</summary>
public enum PlayerFrameRateMode
{
    /// <summary>Use TargetFramesPerSecond, with zero retaining the original half-rate loop.</summary>
    Configured,
    /// <summary>Follow the current window monitor refresh, falling back to 60 Hz.</summary>
    Monitor,
    /// <summary>Remove software pacing and request a zero swap interval.</summary>
    Unlimited
}

// Only the production worker waits. Keep deadlines in Stopwatch ticks so a
// slightly late wake-up does not add a whole timer quantum to every frame.
internal sealed partial class PlayerFramePacer : IDisposable
{
    private readonly TimerHandle? _timer;
    private long _next;
    private int _rate;

    internal PlayerFramePacer()
    {
        if (!OperatingSystem.IsWindows()) return;
        // CREATE_WAITABLE_TIMER_HIGH_RESOLUTION, SYNCHRONIZE | TIMER_MODIFY_STATE
        var handle = CreateWaitableTimerExW(0, 0, 2, 0x100002);
        if (handle.IsInvalid) handle.Dispose();
        else _timer = new TimerHandle(handle);
    }

    internal static int Resolve(PlayerOptions options, int? refresh) => options.FrameRateMode switch
    {
        PlayerFrameRateMode.Unlimited => 0,
        PlayerFrameRateMode.Monitor => refresh is >= 15 and <= 2000 ? refresh.Value : 60,
        _ => options.TargetFramesPerSecond
    };

    internal void Update(int rate, bool reset)
    {
        if (reset || rate != _rate) _next = 0;
        _rate = rate;
    }

    // Sample the input late, while the preceding frame is still rendering.
    // Budget the final half of a period (at most 4 ms) for tick and capture.
    internal void Prepare(CancellationToken token, bool late = false)
    {
        if (_rate == 0 || _next == 0) return;
        WaitUntil(_next - Math.Min(Stopwatch.Frequency / (late ? 500 : 250), Stopwatch.Frequency / (2 * _rate)), token);
    }

    internal void Wait(CancellationToken token)
    {
        if (_rate == 0) return;
        var period = (long)Math.Round((double)Stopwatch.Frequency / _rate);
        var now = WaitUntil(_next, token);
        // Re-anchor after stalls instead of emitting a burst of overdue frames.
        _next = (_next == 0 || now - _next > period / 4 ? now : _next) + period;
    }

    private long WaitUntil(long deadline, CancellationToken token)
    {
        long now = Stopwatch.GetTimestamp();
        while (now < deadline)
        {
            token.ThrowIfCancellationRequested();
            long ticks = Math.Max(1L, Stopwatch.GetElapsedTime(now, deadline).Ticks);
            long due = -ticks;
            if (_timer != null && SetWaitableTimer(_timer.SafeWaitHandle, in due, 0, 0, 0, 0) != 0)
                _timer.WaitOne(120);
            else
                token.WaitHandle.WaitOne((int)Math.Ceiling(ticks / (double)TimeSpan.TicksPerMillisecond));
            now = Stopwatch.GetTimestamp();
        }
        token.ThrowIfCancellationRequested();
        return now;
    }

    public void Dispose() => _timer?.Dispose();

    private sealed class TimerHandle : WaitHandle
    {
        internal TimerHandle(SafeWaitHandle handle) => SafeWaitHandle = handle;
    }

    [LibraryImport("kernel32.dll")]
    private static partial SafeWaitHandle CreateWaitableTimerExW(nint attributes, nint name, uint flags, uint access);

    [LibraryImport("kernel32.dll")]
    private static partial int SetWaitableTimer(SafeWaitHandle timer, in long dueTime, int period, nint routine, nint state, int resume);
}
