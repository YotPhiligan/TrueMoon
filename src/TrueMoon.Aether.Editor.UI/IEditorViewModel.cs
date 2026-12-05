using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Scenes;
using TrueMoon.Argentis.Input;

namespace TrueMoon.Aether.Editor.UI;

public interface IEditorViewModel : TrueMoon.Argentis.Bindings.IViewModel
{
    SceneSnapshot Scene { get; }
    IReadOnlyList<string> EntityIds { get; }
    int EntityCount { get; }
    string? SelectedId { get; }

    /// <summary>Shows entity properties only while there is a selected entity context.</summary>
    bool IsInspectorVisible { get; }

    string SelectedName { get; }
    string StatusText { get; }
    string ErrorText { get; }

    /// <summary>Typed runtime state for presentation without parsing the legacy status string.</summary>
    SessionState RuntimeState { get; }

    /// <summary>Latest runtime tick, used by details.</summary>
    ulong Tick { get; }

    /// <summary>Runtime child process identity, when running.</summary>
    int? ProcessId { get; }

    /// <summary>Whether an explicit project/game is selected.</summary>
    bool HasProject { get; }

    /// <summary>Whether presentation has an actual project-session owner rather than a legacy scene-only workspace.</summary>
    bool HasSourceContext { get; }

    IReadOnlyList<KeyValuePair<string, string>> Properties { get; }
    bool CanBuild { get; }
    bool CanStart { get; }
    bool CanPlay { get; }

    /// <summary>Gets whether the title-bar Run action can start or resume simulation.</summary>
    bool CanRun { get; }

    bool CanPause { get; }
    bool CanStep { get; }
    bool CanStop { get; }
    bool CanReplace { get; }
    bool CanCancel { get; }
    /// <summary>Gets the command bound by the standalone toolbar, or null when the action is unsupported.</summary>
    IUiCommand? GetToolbarCommand(EditorCommand command);
    /// <summary>Toggles the editor diagnostics console when diagnostics are configured.</summary>
    IUiCommand? ToggleDiagnosticsCommand => null;
    /// <summary>Undoes a scene edit from the editor workspace.</summary>
    IUiCommand? SceneUndoCommand => null;
    /// <summary>Redoes a scene edit from the editor workspace.</summary>
    IUiCommand? SceneRedoCommand => null;

    /// <summary>Creates a row command that selects the entity only while it belongs to the current scene.</summary>
    IUiCommand GetSelectEntityCommand(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return new DelegateUiCommand(() =>
        {
            if (EntityIds.Contains(id)) Select(id);
        });
    }

    void Select(string id);

    /// <summary>Ends entity inspection and discards the uncommitted selection draft.</summary>
    void ClearSelection();

    void Execute(EditorCommand command);

    /// <summary>Routes a document shortcut and reports whether the editor handled it.</summary>
    /// <param name="command">The document command matched by the window.</param>
    /// <param name="promptForPath">Whether document tools collect a path for commands that need one.</param>
    bool DispatchDocumentShortcut(DocumentCommand command, bool promptForPath) => false;

    /// <summary>Starts and plays a prepared runtime, or resumes it, with fresh admission checks.</summary>
    void RunSimulation();
}
