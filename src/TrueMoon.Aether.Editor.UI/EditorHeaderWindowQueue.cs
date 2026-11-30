using TrueMoon.Argentis.Menus;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Queues the header model's single pending refresh on the window session. The window
/// may acquire its session after the model is created, or reattach before a posted refresh runs.</summary>
internal sealed class EditorHeaderWindowQueue : IDisposable
{
    private readonly OverlayHost _window;
    private readonly object _gate = new();
    private Action<Action>? _post;
    private Action? _pending;
    private bool _disposed;

    internal EditorHeaderWindowQueue(OverlayHost window)
    {
        _window = window;
        Reconnect();
        window.AttachmentChanged += Reconnect;
    }

    internal void Post(Action refresh)
    {
        lock (_gate)
        {
            if (_disposed) return;
            _pending = refresh;
            try { _post?.Invoke(Flush); }
            catch { _pending = null; throw; }
        }
    }

    private void Reconnect()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _post = _window.IsAttached ? _window.CaptureAttachmentDispatcher() : null;
            if (_pending != null) _post?.Invoke(Flush);
        }
    }

    private void Flush()
    {
        Action? refresh;
        lock (_gate)
        {
            refresh = _pending;
            _pending = null;
        }
        refresh?.Invoke();
    }

    public void Dispose()
    {
        _window.AttachmentChanged -= Reconnect;
        lock (_gate)
        {
            _disposed = true;
            _pending = null;
            _post = null;
        }
    }
}
