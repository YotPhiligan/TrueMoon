using System.ComponentModel;

namespace TrueMoon.Argentis.Bindings;

internal static class ProjectedDataContext
{
    internal static readonly object BindingKey = new();
}

internal sealed class ProjectedDataContext<TParent, TSource> : IDataContext<TSource>, IDisposable
    where TParent : class, INotifyPropertyChanged where TSource : class
{
    private readonly Element _owner;
    private readonly DataContextState<TSource> _state = new();
    private readonly AttachmentDataContext<TParent> _parentConnection;
    private readonly bool _blockInput;
    private Subscription? _subscription;
    private long _presentation;
    private bool _presenting;

    internal ProjectedDataContext(Element owner, IDataContext<TParent> parent, Func<TParent, TSource?> read,
        string property, bool blockInput)
    {
        _owner = owner;
        _blockInput = blockInput;
        _parentConnection = new AttachmentDataContext<TParent>(owner, parent,
            (source, current) => _subscription = new(source, property, owner, () =>
            {
                if (current()) Present(read(source));
            }),
            connected =>
            {
                if (!connected) _subscription = null;
                Present(parent.DataContext is { } source ? read(source) : null);
            });
        owner.AttachmentChanged += ClearOnDetach;
        if (blockInput) owner.PendingContextInput = () => _presenting || _subscription?.BlocksInput == true;
    }

    public TSource? DataContext
    {
        get => _state.Value;
        set => throw new NotSupportedException("A projected data context follows its source property.");
    }

    public event Action? DataContextChanged { add => _state.Changed += value; remove => _state.Changed -= value; }

    private void Present(TSource? value)
    {
        if (ReferenceEquals(_state.Value, value)) return;
        if (!_blockInput || !_owner.IsAttached)
        {
            _state.Set(_owner, value);
            return;
        }

        var presentation = ++_presentation;
        _presenting = true;
        try
        {
            _state.Set(_owner, value);
            // Subscribers queue list reconciliation and presentation before this release.
            _owner.Dispatch(() => EndPresentation(presentation));
        }
        catch
        {
            EndPresentation(presentation);
            throw;
        }
    }

    private void EndPresentation(long presentation)
    {
        if (presentation == _presentation) _presenting = false;
    }

    private void ClearOnDetach()
    {
        if (_owner.IsAttached) return;
        _subscription = null;
        _presenting = false;
        _state.Set(_owner, null);
    }

    public void Dispose()
    {
        _owner.AttachmentChanged -= ClearOnDetach;
        if (_blockInput) _owner.PendingContextInput = null;
        try { _parentConnection.Dispose(); }
        finally { ClearOnDetach(); }
    }

    private sealed class Subscription : IDisposable
    {
        private readonly TParent _source;
        private readonly string _property;
        private readonly ItemsBindingConnection _update;

        internal Subscription(TParent source, string property, Element owner, Action refresh)
        {
            _source = source;
            _property = property;
            _update = new(owner, null, refresh, blockInputUntilUpdated: true);
            try { source.PropertyChanged += Changed; }
            catch { Dispose(); throw; }
        }

        internal bool BlocksInput => _update.BlocksInput;

        private void Changed(object? sender, PropertyChangedEventArgs args)
        {
            if (string.IsNullOrEmpty(args.PropertyName) || args.PropertyName == _property) _update.Request();
        }

        public void Dispose()
        {
            _update.Dispose();
            _source.PropertyChanged -= Changed;
        }
    }
}
