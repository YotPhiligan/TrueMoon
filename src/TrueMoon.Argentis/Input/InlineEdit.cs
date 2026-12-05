using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;

namespace TrueMoon.Argentis.Input;

internal sealed class InlineEdit<TData>(TextBox editor, Element owner, IDataContext<TData> context,
    Func<TData, object?> editKey, Func<TData, bool> commit, Action<TData> cancel, Func<Element?> returnFocus) : IDisposable
    where TData : class
{
    internal InlineEdit<TData> Connect()
    {
        editor.Set(InputHandlers.BeginInlineEdit, Begin);
        editor.Set(InputHandlers.Routed, HandleInput);
        editor.Set(WindowShortcuts.PreferFocusedInput, true);
        editor.FocusChanged += FocusChanged;
        return this;
    }

    private bool Begin(IUiCommand command)
    {
        if (!editor.IsAttached || context.DataContext is not { } data || !command.CanExecute) return false;
        var attachment = editor.AttachmentVersion;
        command.Execute();
        if (attachment == editor.AttachmentVersion && ReferenceEquals(context.DataContext, data) && editKey(data) is { } key)
            DeferredFocusRequest.Request(owner, editor,
                () => ReferenceEquals(context.DataContext, data) && Equals(editKey(data), key), editor.SelectAll);
        return true;
    }

    private bool HandleInput(UiInput input, IInputContext inputContext)
    {
        if (input.Kind != InputKind.KeyDown || !editor.IsFocused ||
            context.DataContext is not { } data || editKey(data) == null) return false;

        switch (input.Key)
        {
            case UiKey.Enter:
                if (!commit(data)) return true;
                break;
            case UiKey.Escape:
                cancel(data);
                break;
            default:
                // The text box has already handled its own shortcuts.
                return input.Control;
        }
        if (ReferenceEquals(context.DataContext, data) && returnFocus() is { } target) inputContext.TryFocus(target);
        return true;
    }

    private void FocusChanged(Element element)
    {
        if (!element.IsFocused) CancelActive();
    }

    private void CancelActive()
    {
        if (context.DataContext is { } data && editKey(data) != null) cancel(data);
    }

    public void Dispose()
    {
        editor.FocusChanged -= FocusChanged;
        CancelActive();
    }
}
