using System.Collections;
using System.ComponentModel;
using System.Linq.Expressions;
using System.Reflection;

namespace TrueMoon.Argentis.Bindings;

internal sealed class ContextItemsSource<TData, TItem> : IReadOnlyList<TItem>
    where TData : class, INotifyPropertyChanged
{
    private readonly IDataContext<TData> _context;
    private readonly Func<TData, IReadOnlyList<TItem>?> _read;
    private readonly string _propertyName;

    private ContextItemsSource(IDataContext<TData> context, Func<TData, IReadOnlyList<TItem>?> read, string propertyName)
    {
        _context = context;
        _read = read;
        _propertyName = propertyName;
    }

    internal static ContextItemsSource<TData, TItem> Create<TSource>(IDataContext<TData> context,
        Expression<Func<TData, TSource>> selector, Func<TSource, IReadOnlyList<TItem>?> convert)
    {
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(convert);
        Expression body = selector.Body;
        while (body is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked, Method: null } conversion)
            body = conversion.Operand;
        if (body is not MemberExpression { Member: PropertyInfo property, Expression: var receiver } || receiver != selector.Parameters[0])
            throw new ArgumentException("Select a direct list property of the data context, for example data => data.Items.", nameof(selector));
        var read = selector.Compile(preferInterpretation: true);
        return new(context, data => convert(read(data)), property.Name);
    }

    internal IDisposable Observe(Element element, Action refresh) =>
        new AttachmentDataContext<TData>(element, _context,
            (source, _) => new Subscription(source, _propertyName, refresh), _ => refresh());

    // The collection binding reads the source on the UI thread after coalescing change notifications.
    private IReadOnlyList<TItem> Items => _context.DataContext is { } data ? _read(data) ?? [] : [];
    public int Count => Items.Count;
    public TItem this[int index] => Items[index];
    public IEnumerator<TItem> GetEnumerator() => Items.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    private sealed class Subscription : IDisposable
    {
        private readonly TData _source;
        private readonly string _propertyName;
        private readonly Action _refresh;
        private int _active = 1;

        internal Subscription(TData source, string propertyName, Action refresh)
        {
            _source = source;
            _propertyName = propertyName;
            _refresh = refresh;
            try { source.PropertyChanged += Changed; }
            catch { Dispose(); throw; }
        }

        private void Changed(object? sender, PropertyChangedEventArgs change)
        {
            if (Volatile.Read(ref _active) != 0 &&
                (string.IsNullOrEmpty(change.PropertyName) || change.PropertyName == _propertyName))
                _refresh();
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _active, 0) != 0)
                _source.PropertyChanged -= Changed;
        }
    }
}
