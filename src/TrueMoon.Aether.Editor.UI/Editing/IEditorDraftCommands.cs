using System.ComponentModel;

namespace TrueMoon.Aether.Editor.UI.Editing;

/// <summary>Commands and availability for the current scene draft and shared scene history.</summary>
public interface IEditorDraftCommands : INotifyPropertyChanged
{
    bool CanCancel { get; }
    bool CanUndo { get; }
    bool CanRedo { get; }
    void Apply();
    void Cancel();
    void Undo();
    void Redo();
}
