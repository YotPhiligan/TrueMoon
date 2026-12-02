using TrueMoon.Argentis.Input;

namespace TrueMoon.Aether.Editor.UI.Documents;

internal static class EditorDocumentShortcuts
{
    internal static DocumentCommand? Find(UiInput input)
    {
        if (Gestures.Save.Matches(input)) return DocumentCommand.Save;
        if (Gestures.SaveAs.Matches(input)) return DocumentCommand.SaveAs;
        if (EditorGestures.CloseDocument.Matches(input with { Shift = false })) return DocumentCommand.Close;
        return null;
    }

    internal static bool Dispatch(DocumentCommand command, IEditorDocumentViewModel model, Action<DocumentCommand> execute)
    {
        if (!model.AwaitingDecision) execute(command);
        else if (command is DocumentCommand.Save or DocumentCommand.SaveAs) model.Choose(EditorDocumentCloseChoice.Save);
        return true;
    }
}
