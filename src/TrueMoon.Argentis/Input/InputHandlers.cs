namespace TrueMoon.Argentis.Input;

internal static class InputHandlers
{
    internal static readonly UiProperty<Func<UiInput, IInputContext, bool>?> Routed = new("RoutedInput", null, Invalidation.Tree);
    internal static readonly UiProperty<Func<UiInput, IInputContext, bool>?> Window = new("WindowInput", null, Invalidation.Tree);
}
