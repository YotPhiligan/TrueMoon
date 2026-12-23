using Xunit;

namespace TrueMoon.Aether.Player.Tests;

public sealed class PlayerFrameClockTests
{
    [Fact]
    public void ScenarioTimingIsOptInAndDoesNotChangeLiveOptions()
    {
        var options = new PlayerOptions { ManualTicks = true, InterpolateMotion = false, OverlapFrames = true };
        Assert.False(options.Snapshot().ProfileFramePath);
        options.ProfileFramePath = true;
        var copy = options.Snapshot();
        Assert.True(copy.ProfileFramePath);
        Assert.True(copy.ManualTicks);
        Assert.True(copy.OverlapFrames);
        Assert.False(copy.InterpolateMotion);
        var frame = new PlayerScenarioFrameTiming(1, 2, 3, 0, 0, false, 1440, 960);
        Assert.DoesNotContain("\"Path\"", System.Text.Json.JsonSerializer.Serialize(frame));
    }

    [Fact]
    public void HalfTickDoesNotAdvanceSimulationAndResizeClearsTheFraction()
    {
        var clock = new PlayerFrameClock(1200);
        Assert.Equal(1, clock.Begin(100, true));
        Assert.Equal(1, clock.Begin(120, false));
        Assert.Equal(0f, clock.Phase);
        Assert.Equal(0, clock.Begin(130, false));
        Assert.Equal(.5f, clock.Phase);
        Assert.Equal(1, clock.Begin(145, false));
        Assert.Equal(.25f, clock.Phase);
        Assert.Equal(1, clock.Begin(153, true));
        Assert.Equal(1f, clock.Phase);
    }

    [Theory]
    [InlineData(null, 60)]
    [InlineData(0, 60)]
    [InlineData(60, 60)]
    [InlineData(120, 120)]
    [InlineData(165, 165)]
    [InlineData(360, 360)]
    public void MonitorFollowsDesktopAndExplicitModesOverrideIt(int? refresh, int expected)
    {
        var settings = new PlayerOptions { FrameRateMode = PlayerFrameRateMode.Monitor,
            TargetFramesPerSecond = 90, OverlapFrames = false }.Snapshot();
        Assert.False(settings.OverlapFrames);
        Assert.Equal(expected, PlayerFramePacer.Resolve(settings, refresh));
        settings.FrameRateMode = PlayerFrameRateMode.Unlimited;
        Assert.Equal(0, PlayerFramePacer.Resolve(settings, refresh));
        settings.FrameRateMode = PlayerFrameRateMode.Configured;
        Assert.Equal(90, PlayerFramePacer.Resolve(settings, refresh));
        settings.FrameRateMode = (PlayerFrameRateMode)999;
        Assert.Throws<ArgumentOutOfRangeException>(() => settings.Snapshot());
    }

    [Fact]
    public void CancellationStopsPacingBeforeDispatch()
    {
        using var pacer = new PlayerFramePacer();
        pacer.Update(60, true);
        pacer.Wait(default);
        Assert.Throws<OperationCanceledException>(() => pacer.Wait(new CancellationToken(true)));
    }

    [Theory]
    [InlineData(60)]
    [InlineData(120)]
    [InlineData(144)]
    [InlineData(240)]
    public void SimulationAdvancesSixtyTicksPerSecond(int rate)
    {
        var clock = new PlayerFrameClock(7200);
        Assert.Equal(1, clock.Begin(0, true));
        int ticks = 0;
        for (int i = 1; i <= rate; ++i) ticks += clock.Begin(i * 7200 / rate, false);
        Assert.Equal(60, ticks);
    }

    [Fact]
    public void StallsHaveBoundedCatchUpAndNoDebtAfterResize()
    {
        var clock = new PlayerFrameClock(1200);
        clock.Begin(0, true);
        Assert.Equal(4, clock.Begin(3000, false));
        Assert.Equal(0, clock.Begin(3010, false));
        Assert.Equal(1, clock.Begin(3020, false));
        Assert.Equal(1, clock.Begin(6000, true));
        Assert.Equal(0, clock.Begin(6010, false));
    }

    [Fact]
    public void FrameRateIsCopiedAndValidated()
    {
        Assert.Equal(0, new PlayerOptions().Snapshot().TargetFramesPerSecond);
        Assert.Equal(120, new PlayerOptions { TargetFramesPerSecond = 120 }.Snapshot().TargetFramesPerSecond);
        Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerOptions { TargetFramesPerSecond = 59 }.Snapshot());
        Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerOptions { TargetFramesPerSecond = 241 }.Snapshot());
    }
}
