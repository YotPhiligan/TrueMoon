using System.ComponentModel;
using System.Runtime.CompilerServices;
using TrueMoon.Argentis.Bindings;

namespace TrueMoon.Argentis.Editors;

internal static class TextHistoryReset
{
    internal static readonly UiProperty<object?> KeyProperty = new("HistoryResetKey", null, affects: 0);

    internal static TEditor Bind<TEditor, TData, TKey>(TEditor editor, IDataContext<TData> context,
        Func<TData, TKey> key, string[] dependencies)
        where TEditor : Element where TData : class, INotifyPropertyChanged
    {
        ArgumentNullException.ThrowIfNull(key);
        return editor.BindComputed(KeyProperty, context,
            data => data == null ? null : new ResetKey(data, key(data)), dependencies);
    }

    private sealed record ResetKey(object Source, object? Key)
    {
        public bool Equals(ResetKey? other) =>
            other != null && ReferenceEquals(Source, other.Source) && Equals(Key, other.Key);

        public override int GetHashCode() => HashCode.Combine(RuntimeHelpers.GetHashCode(Source), Key);
    }
}
