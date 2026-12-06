using System.Runtime.CompilerServices;
using TrueMoon.Aether.Editor.UI.Diagnostics;
using TrueMoon.Argentis.Input;
using TrueMoon.Diagnostics;

namespace TrueMoon.Aether.Editor.Tooling.Diagnostics;

public sealed partial class EditorDiagnosticsViewModel
{
    private readonly List<(DelegateUiCommand Command, bool Available)> _commands = [];

    /// <inheritdoc />
    public IUiCommand AdvanceModeCommand { get; }
    /// <inheritdoc />
    public IUiCommand AdvanceLevelCommand { get; }
    /// <inheritdoc />
    public IUiCommand ToggleFollowCommand { get; }
    /// <inheritdoc />
    public IUiCommand ToggleGroupingCommand { get; }
    /// <inheritdoc />
    public IUiCommand ClearCommand { get; }
    /// <inheritdoc />
    public IUiCommand RefreshDetailsCommand { get; }
    /// <inheritdoc />
    public IUiCommand CloseCommand { get; }
    /// <inheritdoc />
    public IUiCommand CancelExportCommand { get; }
    /// <inheritdoc />
    public IUiCommand OpenSourceCommand { get; }
    /// <inheritdoc />
    public IUiCommand ExportCommand { get; }

    private void AdvanceMode() => Mode = Mode == EditorDiagnosticMode.Compiler ? EditorDiagnosticMode.Structured : Mode + 1;

    private void AdvanceLevel() => MinimumLevel = MinimumLevel switch
    {
        null => DiagnosticLevel.Trace,
        DiagnosticLevel.Critical => null,
        var level => level + 1
    };

    private IUiCommand CreateCommand(Action execute, Func<bool>? available = null)
    {
        var command = new DelegateUiCommand(execute, () => !_disposed && (available?.Invoke() ?? true));
        _commands.Add((command, command.CanExecute));
        return command;
    }

    protected override void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName is nameof(CanClear) or nameof(CanRefreshDetails) or nameof(CanCancelExport) or
            nameof(CanOpenSource) or nameof(CanExport) or null or "")
            RefreshCommandAvailability();
    }

    private void RefreshCommandAvailability()
    {
        for (var index = 0; index < _commands.Count; index++)
        {
            var (command, previous) = _commands[index];
            var available = command.CanExecute;
            if (previous == available) continue;
            _commands[index] = (command, available);
            command.Refresh();
        }
    }
}
