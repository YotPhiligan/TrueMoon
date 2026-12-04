namespace TrueMoon.Argentis.Input;

/// <summary>Standard key gestures for editing and document commands.</summary>
public static class Gestures
{
    /// <summary>Ctrl+Z.</summary>
    public static UiKeyGesture Undo { get; } = new(UiKey.Z, Control: true);
    /// <summary>Ctrl+Y.</summary>
    public static UiKeyGesture Redo { get; } = new(UiKey.Y, Control: true);
    /// <summary>Ctrl+Shift+Z.</summary>
    public static UiKeyGesture RedoAlternate { get; } = new(UiKey.Z, Control: true, Shift: true);
    /// <summary>Ctrl+X.</summary>
    public static UiKeyGesture Cut { get; } = new(UiKey.X, Control: true);
    /// <summary>Ctrl+C.</summary>
    public static UiKeyGesture Copy { get; } = new(UiKey.C, Control: true);
    /// <summary>Ctrl+V.</summary>
    public static UiKeyGesture Paste { get; } = new(UiKey.V, Control: true);
    /// <summary>Ctrl+A.</summary>
    public static UiKeyGesture SelectAll { get; } = new(UiKey.A, Control: true);
    /// <summary>Ctrl+S.</summary>
    public static UiKeyGesture Save { get; } = new(UiKey.S, Control: true);
    /// <summary>Ctrl+Shift+S.</summary>
    public static UiKeyGesture SaveAs { get; } = new(UiKey.S, Control: true, Shift: true);

    internal static bool IsTextHistory(UiKeyGesture gesture) =>
        gesture == Undo || gesture == RedoAlternate || (gesture with { Shift = false }) == Redo;
}
