namespace TrueMoon.Argentis.Input;

internal static class WindowShortcuts
{
    internal static readonly UiProperty<bool> PreferFocusedInput = new("PreferFocusedInput", false);

    private static readonly UiProperty<Dictionary<UiKeyGesture, Shortcut>?> Shortcuts =
        new("WindowShortcuts", null, Invalidation.Tree);

    internal static void Add(Element owner, UiKeyGesture gesture, Func<Func<bool>?> selectAction, bool closeMenus)
    {
        if (gesture.Key == UiKey.None) throw new ArgumentException("A shortcut requires a key.", nameof(gesture));
        owner.VerifyAccess();
        var shortcut = new Shortcut(selectAction, closeMenus);
        if (owner.Get(Shortcuts) is { } shortcuts) shortcuts.Add(gesture, shortcut);
        else owner.Set(Shortcuts, new() { [gesture] = shortcut });
    }

    internal static bool HasBindings(Element owner) => owner.Get(Shortcuts) != null;

    internal static bool TryExecute(Element owner, UiInput input, IInputContext context)
    {
        if (input.Kind != InputKind.KeyDown || owner.Get(Shortcuts) is not { } shortcuts ||
            !shortcuts.TryGetValue(new(input.Key, input.Control, input.Shift), out var shortcut) ||
            shortcut.SelectAction() is not { } execute)
            return false;

        if (shortcut.CloseMenus) context.CloseMenus();
        return execute();
    }

    private sealed record Shortcut(Func<Func<bool>?> SelectAction, bool CloseMenus);
}
