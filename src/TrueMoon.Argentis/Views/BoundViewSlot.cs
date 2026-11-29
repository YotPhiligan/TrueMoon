using System.ComponentModel;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;

namespace TrueMoon.Argentis.Views;

internal sealed class BoundViewSlot<TData, TModel> : ContentControl, IUiTreeParticipant
    where TData : class, INotifyPropertyChanged where TModel : class, IViewModel
{
    private readonly IDataContext<TData> _context;
    private readonly Func<TData, TModel?> _read;
    private readonly string _propertyName;
    private TModel? _applied;
    private bool _hasApplied, _pending;

    internal BoundViewSlot(IDataContext<TData> context, Expression<Func<TData, TModel?>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        Expression body = selector.Body;
        while (body is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked, Method: null } conversion)
            body = conversion.Operand;
        if (body is not MemberExpression { Member: PropertyInfo property, Expression: var receiver } || receiver != selector.Parameters[0])
            throw new ArgumentException("Select a direct instance property of the data context, for example data => data.SelectedDetails.", nameof(selector));
        _propertyName = property.Name;
        _read = selector.Compile(preferInterpretation: true);
        _context = context;
        AttachmentChanged += OnAttachmentChanged;
        this.ObservePropertyChanged(context, OnSourceChanged, Schedule);
    }

    private void OnAttachmentChanged()
    {
        if (!IsAttached) _pending = false;
    }

    private void OnSourceChanged(object? sender, PropertyChangedEventArgs change)
    {
        if (string.IsNullOrEmpty(change.PropertyName) || change.PropertyName == _propertyName) Schedule();
    }

    private void Schedule()
    {
        if (_pending) return;
        _pending = true;
        Invalidate(Invalidation.Render);
    }

    bool IUiFrameParticipant.NeedsFrame => _pending;

    void IUiFrameParticipant.AdvanceFrame(TimeSpan elapsed, IInputContext input)
    {
        // This is outside the attach notification/tree guard and has the current session input context.
        _pending = false;
        var previous = Child;
        var restoreFocus = previous != null && IsWithin(previous, input.FocusedElement);
        View? draft = null;
        Exception? failure = null;
        var readSelection = false;
        try
        {
            using (TreeChange.Acquire(this))
            {
                var model = _context.DataContext is { } source ? _read(source) : null;
                readSelection = true;
                if (_hasApplied && ReferenceEquals(model, _applied)) return;
                _applied = model;
                _hasApplied = true;
                if (model != null) draft = CreateView(model);
            }
            SetContent(draft);
        }
        catch (Exception error)
        {
            if (!readSelection) _hasApplied = false;
            failure = error;
            var unavailable = new UnavailablePanel();
            try { SetContent(unavailable); }
            catch (Exception fallbackFailure)
            {
                failure = new AggregateException(error, fallbackFailure);
                DisposeRemoved(unavailable, ref failure);
            }
        }

        DisposeRemoved(previous, ref failure);
        if (!ReferenceEquals(previous, draft)) DisposeRemoved(draft, ref failure);
        if (failure != null)
            Trace.TraceError("View slot for '{0}': {1}", typeof(TModel), failure);
        if (restoreFocus && input.FocusedElement == null && !FocusFirst(Child, input)) FocusOutside(input);
    }

    private View CreateView(TModel model)
    {
        var catalog = AttachedControlFactories as IUiViewCatalog
            ?? throw new InvalidOperationException($"View composition for '{typeof(TModel)}' requires an application view catalog on the UI session.");
        var view = ViewCreation.RequireView(catalog.CreateContent(model));
        if (view is not { Parent: null, IsAttached: false, IsDisposed: false, DependencyOwnership: null } || IsWithin(view, this))
            throw new InvalidOperationException($"The View factory for '{typeof(TModel)}' must return a live, unowned child view.");
        return view;
    }

    private static bool IsWithin(Element root, Element? candidate)
    {
        for (var node = candidate; node != null; node = node.Parent)
            if (ReferenceEquals(node, root)) return true;
        return false;
    }

    private static void DisposeRemoved(Element? child, ref Exception? failure)
    {
        if (child is not { Parent: null, IsAttached: false, IsDisposed: false }) return;
        try { child.Dispose(); }
        catch (Exception cleanup) { failure = failure is null ? cleanup : new AggregateException(failure, cleanup); }
    }

    private void FocusOutside(IInputContext input)
    {
        for (Element branch = this; branch.Parent is { } parent; branch = parent)
        {
            var children = parent.Children;
            var index = 0;
            while (index < children.Count && !ReferenceEquals(children[index], branch)) index++;
            for (var i = index + 1; i < children.Count; i++) if (FocusFirst(children[i], input)) return;
            for (var i = index - 1; i >= 0; i--) if (FocusFirst(children[i], input)) return;
            if (parent.Focusable && input.TryFocus(parent)) return;
        }
    }

    private static bool FocusFirst(Element? node, IInputContext input)
    {
        if (node is not { IsAttached: true, IsVisible: true, IsEnabled: true, IsInputBlocked: false }) return false;
        if (node.Focusable && input.TryFocus(node)) return true;
        var children = node.Children;
        for (var i = 0; i < children.Count; i++) if (FocusFirst(children[i], input)) return true;
        return false;
    }

    private sealed class UnavailablePanel() : Text("Не удалось отобразить панель")
    {
        public override bool Focusable => true;
    }
}
