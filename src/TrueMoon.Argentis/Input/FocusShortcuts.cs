namespace TrueMoon.Argentis.Input;

internal static class FocusShortcuts
{
    private static readonly UiProperty<Dictionary<UiKeyGesture, Func<IUiCommand?>>?> Commands =
        new("FocusShortcuts", null);
    private static readonly UiProperty<Dictionary<UiKeyGesture, Func<IUiCommand?>>?> AfterInputCommands =
        new("FocusShortcutsAfterInput", null);

    internal static void Add(Element scope, UiKeyGesture gesture, Func<IUiCommand?> resolve, bool afterInput = false)
    {
        if (gesture.Key == UiKey.None) throw new ArgumentException("A shortcut requires a key.", nameof(gesture));
        scope.VerifyAccess();
        var property = afterInput ? AfterInputCommands : Commands;
        if (scope.Get(property) is { } commands) commands.Add(gesture, resolve);
        else scope.Set(property, new() { [gesture] = resolve });
    }

    internal static bool TryExecute(Element scope, UiKeyGesture gesture, bool afterInput)
    {
        if (scope.Get(afterInput ? AfterInputCommands : Commands) is not { } commands ||
            !commands.TryGetValue(gesture, out var resolve) ||
            resolve() is not { CanExecute: true } command) return false;
        command.Execute();
        return true;
    }
}
