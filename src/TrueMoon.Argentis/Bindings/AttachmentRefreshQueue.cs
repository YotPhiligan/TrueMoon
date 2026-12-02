namespace TrueMoon.Argentis.Bindings;

internal sealed class AttachmentRefreshQueue : IUiRefreshQueue
{
    private readonly object _gate = new();
    private Element? _owner;
    private Action<Action>? _post;
    private Action? _pending;
    private bool _scheduled;

    internal AttachmentRefreshQueue(Element owner)
    {
        owner.VerifyAccess();
        _owner = owner;
        Reconnect();
        owner.AttachmentChanged += Reconnect;
    }

    public void Post(Action refresh)
    {
        ArgumentNullException.ThrowIfNull(refresh);
        lock (_gate)
        {
            if (_owner == null) return;
            var previous = _pending;
            _pending = refresh;
            try { Schedule(); }
            catch { _pending = previous; throw; }
        }
    }

    private void Reconnect()
    {
        lock (_gate)
        {
            if (_owner == null) return;
            _post = _owner.IsAttached ? _owner.CaptureAttachmentDispatcher() : null;
            _scheduled = false;
            Schedule();
        }
    }

    private void Schedule()
    {
        if (_post == null || _pending == null || _scheduled) return;
        _scheduled = true;
        try { _post(Flush); }
        catch { _scheduled = false; throw; }
    }

    private void Flush()
    {
        Action? refresh;
        lock (_gate)
        {
            _scheduled = false;
            refresh = _pending;
            _pending = null;
        }
        refresh?.Invoke();
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_owner is not { } owner) return;
            if (!owner.IsDisposed) owner.VerifyAccess();
            owner.AttachmentChanged -= Reconnect;
            _owner = null;
            _post = null;
            _pending = null;
            _scheduled = false;
        }
    }
}
