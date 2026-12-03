using System.Collections.Immutable;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Editing;

namespace TrueMoon.Aether.Editor.Tooling;

/// <summary>Admits runtime commands against the current workspace and authoring state.</summary>
internal sealed class EditorSimulation : IEditorSimulation
{
    private static readonly EditorCommand[] Commands = Enum.GetValues<EditorCommand>();
    private ImmutableHashSet<EditorCommand> _available = ImmutableHashSet<EditorCommand>.Empty;
    private readonly EditorWorkspace _workspace;
    private readonly EditorCommands _commands;
    private readonly EditorDocumentService? _documents;
    private readonly IEditorDraftCommands? _draft;
    private readonly EditorScenePlayback? _playback;

    internal EditorSimulation(EditorWorkspace workspace, EditorCommands commands, EditorDocumentService? documents,
        IEditorDraftCommands? draft, EditorScenePlayback? playback)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(commands);
        _workspace = workspace;
        _commands = commands;
        _documents = documents;
        _draft = draft;
        _playback = playback;
        RefreshAvailability();
    }

    public event Action? AvailabilityChanged;

    public bool IsAvailable(EditorCommand command) => Volatile.Read(ref _available).Contains(command);

    public void RefreshAvailability()
    {
        var previous = Volatile.Read(ref _available);
        var available = previous;
        var usePlayback = UsesScenePlayback(_playback, _documents);
        foreach (var command in Commands)
            available = CanExecute(command, usePlayback) ? available.Add(command) : available.Remove(command);
        if (ReferenceEquals(previous, available)) return;
        Volatile.Write(ref _available, available);
        AvailabilityChanged?.Invoke();
    }

    public void Execute(EditorCommand command)
    {
        var usePlayback = UsesScenePlayback(_playback, _documents);
        if (!CanExecute(command, usePlayback)) return;
        if (usePlayback) _playback!.Execute(command);
        else _commands.Execute(command);
    }

    public void RunSimulation()
    {
        if (UsesScenePlayback(_playback, _documents))
        {
            if (CanExecute(EditorCommand.Start, true) || CanExecute(EditorCommand.Play, true)) _playback!.RunSimulation();
            return;
        }

        if (!RuntimeAllowed) return;
        var start = _workspace.CanExecute(EditorCommand.Start);
        if (start || _workspace.CanExecute(EditorCommand.Play)) _commands.RunSimulation(start);
    }

    internal static bool UsesScenePlayback(EditorScenePlayback? playback, EditorDocumentService? documents) =>
        playback != null && (documents?.Document?.Content != null || playback.OwnsRuntime || !playback.Pending.IsCompleted);

    private bool RuntimeAllowed => _documents?.BlocksRuntime != true &&
        (_documents?.ProjectSwitchEnabled != true || ReferenceEquals(_workspace.Project, _documents.Project));

    private bool CanExecute(EditorCommand command, bool usePlayback)
    {
        if (!usePlayback) return RuntimeAllowed && _workspace.CanExecute(command);
        if (command is EditorCommand.Stop or EditorCommand.Cancel) return _playback!.CanExecute(command);
        return _documents?.IsPathPromptOpen != true && _draft?.CanCancel != true &&
            _playback!.Matches(_workspace.Project, _documents?.Document?.Content?.Document) && _playback.CanExecute(command);
    }
}
