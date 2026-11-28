using TrueMoon.Argentis.Input;

namespace TrueMoon.Aether.Editor.UI.Documents;

internal static class EditorDocumentShortcuts
{
    internal static readonly UiKeyGesture Save = new(UiKey.S, Control: true);
    internal static readonly UiKeyGesture SaveAs = new(UiKey.S, Control: true, Shift: true);
    internal static readonly UiKeyGesture Close = new(UiKey.W, Control: true);

    internal static DocumentCommand? Find(UiInput input)
    {
        if (Save.Matches(input)) return DocumentCommand.Save;
        if (SaveAs.Matches(input)) return DocumentCommand.SaveAs;
        if (Close.Matches(input with { Shift = false })) return DocumentCommand.Close;
        return null;
    }

    internal static bool Dispatch(DocumentCommand command, IEditorDocumentViewModel model, Action<DocumentCommand> execute)
    {
        if (!model.AwaitingDecision) execute(command);
        else if (command is DocumentCommand.Save or DocumentCommand.SaveAs) model.Choose(EditorDocumentCloseChoice.Save);
        return true;
    }
}
