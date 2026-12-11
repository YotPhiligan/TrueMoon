using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using Xunit;

namespace TrueMoon.Alloy.Tests;

public sealed class PointerTooltipTests
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void LeaveOrDetachCancelsPendingAndVisibleHint(bool leave, bool visible)
    {
        var clock = new Clock();
        var surface = new Surface();
        var root = new Panel();
        var button = new Button { Tooltip = "Save changes", Width = 90, HorizontalAlignment = LayoutAlignment.Start };
        root.Add(button);
        using var session = IUiSessionFactory.Attach(root, surface, new(200, 80), null, new(), clock,
            configurePresenters: presenters => presenters.Register<Text>((label, _) => surface.Labels.Add(label.Value)));
        session.Update();
        session.Focus(button);
        session.HandleInput(new(InputKind.PointerMove, 10, 10));
        session.Update();
        var delay = button.Theme.TooltipDelay;
        clock.Advance(delay - TimeSpan.FromTicks(1));
        session.HandleInput(new(InputKind.PointerMove, 11, 12));
        Assert.False(session.NeedsUpdate);
        Assert.False(session.Update());
        Assert.Empty(surface.Labels);
        if (visible)
        {
            var wakes = 0;
            session.SetUpdateSignal(() => wakes++);
            clock.Advance(TimeSpan.FromTicks(1));
            Assert.Equal(1, wakes);
            Assert.True(session.NeedsUpdate);
            Assert.True(session.Update());
            Assert.Equal(["Save changes"], surface.Labels);
            Assert.Same(button, session.FocusedElement);
        }
        if (leave) session.HandleInput(new(InputKind.PointerMove, 150, 10));
        else root.Items.Remove(button);
        Assert.False(clock.HasTimers);
        session.Update();
        Assert.Empty(surface.Labels);
        if (!leave) { root.Add(button); session.Update(); }
        clock.Advance(delay);
        Assert.False(session.NeedsUpdate);
        Assert.False(session.Update());
        Assert.Empty(surface.Labels);
    }

    [Fact]
    public void VisibleTooltipUsesDisabledExplanationWhenParentIsDisabled()
    {
        var target = new Button { Tooltip = "Save", DisabledTooltip = "A document must be open" };
        var root = new Panel();
        root.Add(target);
        var surface = new Surface();
        using var session = IUiSessionFactory.Attach(root, surface, new(200, 80), null, new(), new Clock(),
            configurePresenters: presenters => presenters.Register<Text>((label, _) => surface.Labels.Add(label.Value)));
        session.SetTheme(root.Theme with { TooltipDelay = TimeSpan.Zero });
        session.Update();
        session.HandleInput(new(InputKind.PointerMove, 20, 20));
        session.Update();
        Assert.Equal(["Save"], surface.Labels);
        root.IsEnabled = false;
        session.Update();
        Assert.Equal(["A document must be open"], surface.Labels);
        root.IsEnabled = true;
        session.Update();
        Assert.Equal(["Save"], surface.Labels);
    }

    [Fact]
    public void ClosingSessionCancelsPendingWake()
    {
        var clock = new Clock();
        var button = new Button { Tooltip = "Save" };
        using var session = IUiSessionFactory.Attach(button, new Surface(), new(200, 80), null, new(), clock);
        session.Update();
        session.HandleInput(new(InputKind.PointerMove, 20, 20));
        Assert.True(clock.HasTimers);
        session.Dispose();
        Assert.False(clock.HasTimers);
        clock.Advance(button.Theme.TooltipDelay);
        Assert.True(button.IsDisposed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ChangingInheritedTooltipContextRequiresFreshHover(bool visible)
    {
        var clock = new Clock();
        var surface = new Surface();
        var root = new Panel { TooltipContext = "first" };
        var button = new Button { Tooltip = "Edit selection" };
        root.Add(button);
        using var session = IUiSessionFactory.Attach(root, surface, new(200, 80), null, new(), clock,
            configurePresenters: presenters => presenters.Register<Text>((label, _) => surface.Labels.Add(label.Value)));
        session.Update();
        var delay = button.Theme.TooltipDelay;
        var hover = new UiInput(InputKind.PointerMove, 20, 20);
        session.HandleInput(hover);
        clock.Advance(visible ? delay : delay / 2);
        session.Update();
        if (visible) Assert.Equal(["Edit selection"], surface.Labels);
        else Assert.Empty(surface.Labels);

        root.TooltipContext = "second";
        session.Update();
        Assert.False(clock.HasTimers);
        Assert.Empty(surface.Labels);
        clock.Advance(delay);
        Assert.False(session.NeedsUpdate);
        session.HandleInput(hover);
        clock.Advance(delay);
        session.Update();
        Assert.Equal(["Edit selection"], surface.Labels);
    }

    [Fact]
    public void OpeningMenuSupersedesHintWithoutAnotherPointerMove()
    {
        var target = new Button { Tooltip = "Save" };
        var root = new OverlayHost(target);
        var surface = new Surface();
        using var session = IUiSessionFactory.Attach(root, surface, new(200, 80), null, new(), new Clock(),
            configurePresenters: presenters => presenters.Register<Text>((label, _) => surface.Labels.Add(label.Value)));
        session.SetTheme(root.Theme with { TooltipDelay = TimeSpan.Zero });
        session.Update();
        session.HandleInput(new(InputKind.PointerMove, 20, 20));
        session.Update();
        Assert.Equal(["Save"], surface.Labels);
        root.Open(target, new Text("File commands"), target.Bounds, session);
        session.Update();
        Assert.Equal(["File commands"], surface.Labels);
    }

    private sealed class Clock : TimeProvider
    {
        private long _ticks;
        private readonly List<Timer> _timers = [];
        internal bool HasTimers => _timers.Count != 0;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => _ticks;
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new Timer(this, callback, state);
            _timers.Add(timer);
            timer.Change(dueTime, period);
            return timer;
        }
        internal void Advance(TimeSpan by)
        {
            _ticks += by.Ticks;
            foreach (var timer in _timers.ToArray()) timer.FireIfDue();
        }

        private sealed class Timer(Clock clock, TimerCallback callback, object? state) : ITimer
        {
            private long? _due;
            public bool Change(TimeSpan delay, TimeSpan period)
            {
                Assert.Equal(Timeout.InfiniteTimeSpan, period);
                _due = delay == Timeout.InfiniteTimeSpan ? null : clock._ticks + delay.Ticks;
                return true;
            }
            internal void FireIfDue()
            {
                if (_due <= clock._ticks) { _due = null; callback(state); }
            }
            public void Dispose() => clock._timers.Remove(this);
            public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
        }
    }

    private sealed class Surface : IUiRenderSurface
    {
        internal List<string> Labels { get; } = [];
        public ITextLayoutService TextLayout { get; } = new FixedTextLayout();
        public void VerifyAvailable() { }
        public void Resize(UiViewport viewport) { }
        public void Render(Element root, UiViewport viewport, UiPresenters? presenters = null)
        {
            Labels.Clear();
            UiTreeRenderer.Draw(root, new RecordingDrawingContext(), presenters);
        }
        public void Dispose() { }
    }
}
