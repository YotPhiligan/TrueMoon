using System.ComponentModel;
using TrueMoon.Aether.Tooling.Preview;

namespace TrueMoon.Aether.Editor.Tooling.Editing;

/// <summary>Editor commands and presentation state for the committed-scene preview.</summary>
public interface IEditorEditPreview : INotifyPropertyChanged
{
    EditorPreviewState PreviewState { get; }
    string PreviewText { get; }
    bool CanPreview { get; }
    bool CanStopPreview { get; }
    void ShowPreview();
    Task StopPreviewAsync();
}
