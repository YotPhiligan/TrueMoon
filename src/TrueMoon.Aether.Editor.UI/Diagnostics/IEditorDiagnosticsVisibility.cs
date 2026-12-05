using System.ComponentModel;

namespace TrueMoon.Aether.Editor.UI.Diagnostics;

/// <summary>App-wide visibility of the editor diagnostics console. Update on the UI owner thread.</summary>
public interface IEditorDiagnosticsVisibility : INotifyPropertyChanged
{
    bool IsOpen { get; set; }
    void Toggle();
}
