using TrueMoon.Argentis.Input;

namespace TrueMoon.Aether.Editor.UI;

internal static class EditorGestures
{
    internal static UiKeyGesture ApplyDraft { get; } = new(UiKey.Enter, Control: true);
    internal static UiKeyGesture ApplyDraftWithShift { get; } = ApplyDraft with { Shift = true };
    internal static UiKeyGesture CloseDocument { get; } = new(UiKey.W, Control: true);
    internal static UiKeyGesture CloseDocumentWithShift { get; } = CloseDocument with { Shift = true };
    internal static UiKeyGesture RedoWithShiftY { get; } = Gestures.Redo with { Shift = true };

    internal static bool IsRedo(UiInput input) =>
        Gestures.Redo.Matches(input) || Gestures.RedoAlternate.Matches(input) || RedoWithShiftY.Matches(input);
}
