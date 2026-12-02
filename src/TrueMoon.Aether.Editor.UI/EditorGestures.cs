using TrueMoon.Argentis.Input;

namespace TrueMoon.Aether.Editor.UI;

internal static class EditorGestures
{
    internal static UiKeyGesture ApplyDraft { get; } = new(UiKey.Enter, Control: true);
    internal static UiKeyGesture ApplyDraftWithShift { get; } = ApplyDraft with { Shift = true };
    internal static UiKeyGesture CloseDocument { get; } = new(UiKey.W, Control: true);
    internal static UiKeyGesture RedoWithShiftY { get; } = Gestures.Redo with { Shift = true };
}
