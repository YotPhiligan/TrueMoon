using TrueMoon.Argentis.Input;

namespace TrueMoon.Aether.Editor.UI.Documents;

internal static class EditorDocumentShortcuts
{
    internal static DocumentCommand? Find(UiInput input)
    {
        if (Gestures.Save.Matches(input)) return DocumentCommand.Save;
        if (Gestures.SaveAs.Matches(input)) return DocumentCommand.SaveAs;
        if (EditorGestures.CloseDocument.Matches(input) || EditorGestures.CloseDocumentWithShift.Matches(input))
            return DocumentCommand.Close;
        return null;
    }

    internal static bool Dispatch(IEditorDocumentViewModel model, DocumentCommand command, bool promptForPath) =>
        Dispatch(command, model.AwaitingDecision, () => model.Choose(EditorDocumentCloseChoice.Save),
            promptForPath && command != DocumentCommand.Close ? model.Request : model.Execute);

    internal static bool Dispatch(DocumentCommand command, bool awaitingDecision, Action saveDecision, Action<DocumentCommand> execute)
    {
        if (!awaitingDecision) execute(command);
        else if (command is DocumentCommand.Save or DocumentCommand.SaveAs) saveDecision();
        return true;
    }
}
