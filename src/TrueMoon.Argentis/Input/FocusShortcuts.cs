namespace TrueMoon.Argentis.Input;

internal static class FocusShortcuts
{
    private readonly record struct Binding(Func<IUiCommand?> Resolve, bool ConsumeWhenDisabled);

    private static readonly UiProperty<Dictionary<UiKeyGesture, Binding>?> Commands =
        new("FocusShortcuts", null);
    private static readonly UiProperty<Dictionary<UiKeyGesture, Binding>?> AfterInputCommands =
        new("FocusShortcutsAfterInput", null);

    internal static void Add(Element scope, UiKeyGesture gesture, Func<IUiCommand?> resolve, bool afterInput = false,
        bool consumeWhenDisabled = false)
    {
        if (gesture.Key == UiKey.None) throw new ArgumentException("A shortcut requires a key.", nameof(gesture));
        scope.VerifyAccess();
        var property = afterInput ? AfterInputCommands : Commands;
        var binding = new Binding(resolve, consumeWhenDisabled);
        if (scope.Get(property) is { } commands) commands.Add(gesture, binding);
        else scope.Set(property, new() { [gesture] = binding });
    }

    internal static bool TryExecute(Element scope, UiKeyGesture gesture, bool afterInput)
    {
        if (scope.Get(afterInput ? AfterInputCommands : Commands) is not { } commands ||
            !commands.TryGetValue(gesture, out var binding) ||
            binding.Resolve() is not { } command) return false;
        if (!command.CanExecute) return binding.ConsumeWhenDisabled;
        command.Execute();
        return true;
    }
}
