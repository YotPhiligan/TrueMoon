namespace TrueMoon.Argentis.Input;

/// <summary>A key-down shortcut and its display modifiers.</summary>
/// <param name="Key">Key that triggers the shortcut.</param>
/// <param name="Control">Whether Control must be held.</param>
/// <param name="Shift">Whether Shift must be held.</param>
public readonly record struct UiKeyGesture(UiKey Key, bool Control = false, bool Shift = false)
{
    /// <summary>Checks a normalized key-down event for the same key and modifiers.</summary>
    public bool Matches(UiInput input) => Key != UiKey.None && input.Kind == InputKind.KeyDown &&
        input.Key == Key && input.Control == Control && input.Shift == Shift;

    /// <summary>Formats the shortcut using the display names of its key and modifiers.</summary>
    public override string ToString() => Key == UiKey.None ? "" : (Control ? "Ctrl+" : "") + (Shift ? "Shift+" : "") + Key;
}
