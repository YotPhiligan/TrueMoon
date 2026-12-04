using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Windows;

namespace TrueMoon.Argentis.Menus;

/// <summary>One pointer hint per session. Only the timer's wake signal crosses the owner thread.</summary>
internal sealed class PointerTooltip(Element root, TimeProvider clock, Action wake, Action invalidate)
{
    private Element? _target;
    private object? _context;
    private Rect _anchor, _placementArea;
    private float _x, _y;
    private long _entered;
    private TimeSpan _delay;
    private Alarm? _alarm;
    // Keep window chrome above the client layer, including its backdrop and frame border.
    internal static Element Layer(Element root) => root is WindowFrame frame ? frame.Content : root;
    private readonly Element _layer = Layer(root);
    internal OverlayHost[] Overlays { private get; set; } = [];

    internal bool NeedsUpdate => _target != null && _layer.PointerHintVisual == null &&
        (_alarm?.Fired == true || clock.GetElapsedTime(_entered) >= _delay);

    private Element? Hit()
    {
        var target = OverlayHost.TooltipIn(root, _x, _y);
        if (target != null)
            foreach (var overlay in Overlays)
                if (overlay.IsAttached && overlay.IsVisible && overlay.HandlesTooltip(target)) return null;
        return target;
    }

    internal void Move(float x, float y)
    {
        _x = x;
        _y = y;
        var target = Hit();
        if (target == _target && Equals(target?.TooltipContext, _context)) return;
        Cancel();
        if (target == null) return;
        _target = target;
        _context = target.TooltipContext;
        _anchor = target.Bounds;
        _delay = target.Theme.TooltipDelay;
        _entered = clock.GetTimestamp();
        if (_delay == TimeSpan.Zero) wake();
        else _alarm = new Alarm(clock, wake, _delay);
    }

    // Revalidate against committed layout, including changes under a stationary pointer.
    internal bool Update(Size available, ITextLayoutService text)
    {
        if (_target is not { } target) return false;
        if (target != Hit() || target.Bounds != _anchor || !Equals(target.TooltipContext, _context))
        {
            var wasVisible = _layer.PointerHintVisual != null;
            Reset();
            return wasVisible;
        }

        var message = target.EffectiveTooltip;
        var area = root is WindowFrame ? WindowFrame.GetContentSafeArea(_layer, _layer.Bounds) :
            new Rect(0, 0, available.Width, available.Height);
        if (_layer.PointerHintVisual is Border { Child: Text label } existing && label.Value == message &&
            ReferenceEquals(existing.Theme, target.Theme) && _placementArea == area) return false;
        var remaining = _delay - clock.GetElapsedTime(_entered);
        if (remaining > TimeSpan.Zero)
        {
            if (_alarm?.Fired == true) _alarm.Arm(remaining);
            return false;
        }
        _alarm?.Dispose();
        _alarm = null;
        var hint = _layer.PointerHintVisual as Border ?? new Border { Padding = new(7), CornerRadius = 4, BorderWidth = 1 };
        if (hint.Child is Text content) content.Value = message;
        else hint.SetContent(new Text(message) { Wrap = true, MaxWidth = 560, LineSpacing = 2 });
        hint.ApplyTheme(target.Theme);
        hint.Backdrop = target.Theme.MenuBackdrop;
        hint.Background = hint.Backdrop == null ? target.Theme.Surface : Color.Transparent;
        hint.Shadow = target.Theme.MenuShadow;
        hint.Measure(new(area.Width, area.Height), text);
        hint.Arrange(OverlayHost.PlacePopup(area, _anchor, hint.DesiredSize));
        _placementArea = area;
        _layer.PointerHintVisual = hint;
        return true;
    }

    internal void Detaching(Element element)
    {
        if (element == _target) Cancel();
    }

    internal void Cancel()
    {
        var wasVisible = _layer.PointerHintVisual != null;
        Reset();
        if (wasVisible) invalidate();
    }

    private void Reset()
    {
        _target = null;
        _context = null;
        _alarm?.Dispose();
        _alarm = null;
        if (_layer.PointerHintVisual is not { } visual) return;
        _layer.PointerHintVisual = null;
        visual.Dispose();
    }

    private sealed class Alarm : IDisposable
    {
        private readonly ITimer _timer;
        private volatile bool _fired;
        internal bool Fired => _fired;

        internal Alarm(TimeProvider clock, Action wake, TimeSpan delay)
        {
            _timer = clock.CreateTimer(_ => { _fired = true; wake(); }, null,
                Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            Arm(delay);
        }

        internal void Arm(TimeSpan remaining)
        {
            _fired = false;
            // System timers accept at most uint.MaxValue - 1 milliseconds.
            var milliseconds = Math.Clamp(Math.Ceiling(remaining.TotalMilliseconds), 1, uint.MaxValue - 1d);
            _timer.Change(TimeSpan.FromMilliseconds(milliseconds), Timeout.InfiniteTimeSpan);
        }

        public void Dispose() => _timer.Dispose();
    }
}
