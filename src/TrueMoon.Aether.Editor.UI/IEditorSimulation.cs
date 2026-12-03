namespace TrueMoon.Aether.Editor.UI;

/// <summary>Shared runtime commands and their last published availability.</summary>
public interface IEditorSimulation
{
    /// <summary>Raised after a changed availability snapshot is published.</summary>
    event Action? AvailabilityChanged;

    /// <summary>Reads published command availability for presentation.</summary>
    bool IsAvailable(EditorCommand command);

    /// <summary>Publishes current availability on the presentation owner thread.</summary>
    void RefreshAvailability();

    /// <summary>Executes a runtime command if still allowed.</summary>
    void Execute(EditorCommand command);

    /// <summary>Starts and plays, or resumes a paused simulation, if still allowed.</summary>
    void RunSimulation();
}
