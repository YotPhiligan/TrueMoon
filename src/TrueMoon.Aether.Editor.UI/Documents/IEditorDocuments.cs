using System.ComponentModel;

namespace TrueMoon.Aether.Editor.UI.Documents;

/// <summary>Shared document commands and caption state used by an editor window.</summary>
public interface IEditorDocuments : INotifyPropertyChanged
{
    bool SupportsPublishedBuilds { get; }
    bool CanCancel { get; }
    bool IsAvailable(DocumentCommand command);
    string GetWindowCaption(string baseTitle);
    string GetWindowCaptionDescription(string baseTitle);
    void Request(DocumentCommand command);
    void Cancel();
    bool TryCancelDecision();
    bool DispatchShortcut(DocumentCommand command, bool promptForPath);
}
