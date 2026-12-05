using System.ComponentModel;
using TrueMoon.Aether.Editor.UI.Documents;

namespace TrueMoon.Aether.Editor.Tooling.Documents;

/// <summary>Exposes the shared document service through DI while its concrete registration owns disposal.</summary>
internal sealed class EditorDocuments(EditorDocumentService service) : IEditorDocuments
{
    public event PropertyChangedEventHandler? PropertyChanged
    {
        add => service.PropertyChanged += value;
        remove => service.PropertyChanged -= value;
    }

    public bool SupportsPublishedBuilds => service.SupportsPublishedBuilds;
    public bool CanCancel => service.CanCancel;
    public bool IsAvailable(DocumentCommand command) => service.IsAvailable(command);
    public string GetWindowCaption(string baseTitle) => service.GetWindowCaption(baseTitle);
    public string GetWindowCaptionDescription(string baseTitle) => service.GetWindowCaptionDescription(baseTitle);
    public void Request(DocumentCommand command) => service.Request(command);
    public void Cancel() => service.Cancel();
    public bool TryCancelDecision() => service.TryCancelDecision();
    public bool DispatchShortcut(DocumentCommand command, bool promptForPath) => service.DispatchShortcut(command, promptForPath);
}
