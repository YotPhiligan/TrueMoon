namespace TrueMoon.Argentis.Input;

internal static class InputHandlers
{
    internal static readonly UiProperty<Func<UiInput, IInputContext, bool>?> Routed = new("RoutedInput", null, Invalidation.Tree);
    internal static readonly UiProperty<Func<string?>?> ClipboardCopy = new("ClipboardCopy", null);
    internal static readonly UiProperty<WindowInputHandler?> Window = new("WindowInput", null, Invalidation.Tree);
    internal static readonly UiProperty<Dismissal?> Dismissal = new("Dismissal", null, Invalidation.Tree);
    internal static readonly UiProperty<InputBlock?> Block = new("InputBlock", null, Invalidation.Tree);
    internal static readonly UiProperty<Func<IUiCommand, bool>?> BeginInlineEdit = new("BeginInlineEdit", null);
}

internal sealed record WindowInputHandler(Func<UiInput, IInputContext, bool> Handle, int? Priority);

internal sealed record Dismissal(Action Dismiss, Func<bool>? IsActive, Func<bool>? CanDismiss);
internal sealed record InputBlock(Element Target, bool WhileDismissalIsActive);
