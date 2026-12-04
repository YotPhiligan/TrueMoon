using TrueMoon.Argentis.Input;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Stable toolbar commands over the model's existing execution and availability.</summary>
internal sealed class EditorToolbarCommands
{
    private readonly Dictionary<EditorCommand, Entry> _entries = new();

    internal EditorToolbarCommands(Func<EditorCommand, bool> isAvailable, Action<EditorCommand> execute)
    {
        foreach (var command in Enum.GetValues<EditorCommand>())
        {
            var action = new DelegateUiCommand(() => execute(command), () => isAvailable(command));
            _entries.Add(command, new Entry(action));
        }
    }

    internal IUiCommand? Get(EditorCommand command) => _entries.GetValueOrDefault(command)?.Command;

    internal void Refresh()
    {
        foreach (var entry in _entries.Values)
        {
            var available = entry.Command.CanExecute;
            if (entry.Available == available) continue;
            entry.Available = available;
            entry.Command.Refresh();
        }
    }

    private sealed class Entry(DelegateUiCommand command)
    {
        internal DelegateUiCommand Command { get; } = command;
        internal bool Available { get; set; } = command.CanExecute;
    }
}
