namespace TrueMoon.Aether.Editor.UI.Documents;

/// <summary>Routes document shortcuts through the shared document interaction state.</summary>
internal sealed class EditorDocumentShortcutService(IEditorDocumentViewModel documents)
{
    internal bool Dispatch(DocumentCommand command, bool promptForPath) => Dispatch(documents, command, promptForPath);

    internal static bool Dispatch(IEditorDocumentViewModel documents, DocumentCommand command, bool promptForPath) =>
        EditorDocumentShortcuts.Dispatch(command, documents, code =>
        {
            if (promptForPath && code != DocumentCommand.Close) documents.Request(code);
            else documents.Execute(code);
        });
}
