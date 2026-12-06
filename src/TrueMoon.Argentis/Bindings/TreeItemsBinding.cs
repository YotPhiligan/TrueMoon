using System.ComponentModel;
using System.Linq.Expressions;
using System.Reflection;

namespace TrueMoon.Argentis.Bindings;

internal sealed class TreeItemsBinding<TData, TItem> : IDisposable where TData : class, INotifyPropertyChanged
{
    private readonly TreeView _tree;
    private readonly IDataContext<TData> _context;
    private readonly Func<TData, IReadOnlyList<TItem>?> _items;
    private readonly Func<IReadOnlyList<TItem>, IEnumerable<TreeItem>> _project;
    private readonly Func<TData, string?>? _selectedId;
    private readonly Action<TData, string?>? _select;
    private readonly bool _revealRetainedSelection;
    private readonly Func<TData, bool>? _refreshItemsWhen;
    private readonly AttachmentDataContext<TData> _observation;
    private IReadOnlyList<TItem>? _presentedItems;
    private bool _initialized;
    private bool _presenting;

    internal TreeItemsBinding(TreeView tree, IDataContext<TData> context, Expression<Func<TData, IReadOnlyList<TItem>?>> items,
        Func<IReadOnlyList<TItem>, IEnumerable<TreeItem>> project, Expression<Func<TData, string?>>? selectedId,
        Action<TData, string?>? select, bool revealRetainedSelection, Expression<Func<TData, bool>>? refreshItemsWhen)
    {
        _tree = tree;
        _context = context;
        _items = items.Compile(preferInterpretation: true);
        _project = project;
        _selectedId = selectedId?.Compile(preferInterpretation: true);
        _select = select;
        _revealRetainedSelection = revealRetainedSelection;
        _refreshItemsWhen = refreshItemsWhen?.Compile(preferInterpretation: true);
        var itemsName = PropertyName(items);
        var selectionName = selectedId == null ? null : PropertyName(selectedId);
        var refreshName = refreshItemsWhen == null ? null : PropertyName(refreshItemsWhen);

        if (!tree.IsAttached) Present();
        _observation = new(tree, context, (source, isCurrent) => new AttachmentPropertyObserver(tree, source, (_, change) =>
        {
            if (string.IsNullOrEmpty(change.PropertyName) || change.PropertyName == itemsName ||
                change.PropertyName == selectionName || change.PropertyName == refreshName)
                Present();
        }, null, isCurrent: isCurrent), _ =>
        {
            tree.CancelMove();
            Present(reconnecting: true);
        });
        if (select != null)
        {
            tree.SelectionChanged += SelectionChanged;
            tree.SynchronizeContextMenuSelection = SynchronizeContextMenuSelection;
        }
    }

    private void Present(bool reconnecting = false)
    {
        var data = _context.DataContext;
        var items = data == null ? null : _items(data);
        var refreshItems = reconnecting || data == null || _refreshItemsWhen?.Invoke(data) != false;
        var itemsChanged = !_initialized || refreshItems && !ReferenceEquals(_presentedItems, items);
        var wasPresenting = _presenting;
        _presenting = true;
        try
        {
            if (itemsChanged)
            {
                _tree.SetItems(items == null ? [] : _project(items));
                if (!ReferenceEquals(_context.DataContext, data)) return;
                _presentedItems = items;
                _initialized = true;
            }
            if (_selectedId == null) return;
            var id = data == null ? null : _selectedId(data);
            var available = id != null && _tree.ContainsItem(id) ? id : null;
            if (_tree.SelectedId != available || _revealRetainedSelection && (reconnecting || itemsChanged))
                _tree.Select(available);
        }
        finally { _presenting = wasPresenting; }
    }

    private void SelectionChanged(string? id)
    {
        if (!_presenting && _tree.IsAttached && _context.DataContext is { } data) _select?.Invoke(data, id);
    }

    private bool SynchronizeContextMenuSelection()
    {
        if (_presenting || _context.DataContext is not { } data) return false;
        var id = _tree.SelectedId;
        if (_selectedId!(data) == id) return true;

        _select!(data, id);
        return ReferenceEquals(_context.DataContext, data) && _tree.SelectedId == id && _selectedId(data) == id;
    }

    public void Dispose()
    {
        _tree.SelectionChanged -= SelectionChanged;
        if (_select != null) _tree.SynchronizeContextMenuSelection = null;
        _observation.Dispose();
    }

    private static string PropertyName<TValue>(Expression<Func<TData, TValue>> selector)
    {
        Expression body = selector.Body;
        while (body is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked, Method: null } conversion)
            body = conversion.Operand;
        return body is MemberExpression { Member: PropertyInfo property, Expression: var receiver } && receiver == selector.Parameters[0]
            ? property.Name
            : throw new ArgumentException("Select a direct property of the tree data context.", nameof(selector));
    }
}
