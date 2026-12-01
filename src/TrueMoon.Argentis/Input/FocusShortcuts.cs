namespace TrueMoon.Argentis.Input;

internal static class FocusShortcuts
{
    private static readonly UiProperty<Dictionary<UiKeyGesture, Func<IUiCommand?>>?> Commands =
        new("FocusShortcuts", null);

    internal static void Add(Element scope, UiKeyGesture gesture, Func<IUiCommand?> resolve)
    {
        if (gesture.Key == UiKey.None) throw new ArgumentException("A shortcut requires a key.", nameof(gesture));
        scope.VerifyAccess();
        if (scope.Get(Commands) is { } commands) commands.Add(gesture, resolve);
        else scope.Set(Commands, new() { [gesture] = resolve });
    }

    internal static bool TryExecute(Element scope, UiKeyGesture gesture)
    {
        if (scope.Get(Commands) is not { } commands || !commands.TryGetValue(gesture, out var resolve) ||
            resolve() is not { CanExecute: true } command) return false;
        command.Execute();
        return true;
    }
}
