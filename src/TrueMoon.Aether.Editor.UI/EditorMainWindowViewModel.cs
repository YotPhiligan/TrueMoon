using System.ComponentModel;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Argentis.Bindings;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Presentation for the standalone editor window and its retained editor.</summary>
public interface IEditorMainWindowViewModel : IViewModel, IDisposable
{
    IEditorViewModel EditorModel { get; }
    string Caption { get; }
    string CaptionDescription { get; }
}

/// <summary>Formats the title and accessible description for one window from the shared document state.</summary>
public sealed class EditorMainWindowViewModel : ViewModel, IEditorMainWindowViewModel
{
    private readonly IEditorDocuments _documents;
    private readonly string _baseTitle;
    private bool _disposed;

    /// <summary>Borrow the editor and document services for this window's lifetime.</summary>
    public EditorMainWindowViewModel(IEditorViewModel editorModel, IEditorDocuments documents, string baseTitle)
    {
        ArgumentNullException.ThrowIfNull(editorModel);
        ArgumentNullException.ThrowIfNull(documents);
        if (baseTitle == null) throw new ArgumentOutOfRangeException(nameof(baseTitle));
        EditorModel = editorModel;
        _documents = documents;
        _baseTitle = baseTitle;
        _documents.PropertyChanged += DocumentsChanged;
    }

    public IEditorViewModel EditorModel { get; }
    public string Caption => _documents.GetWindowCaption(_baseTitle);
    public string CaptionDescription => _documents.GetWindowCaptionDescription(_baseTitle);

    private void DocumentsChanged(object? sender, PropertyChangedEventArgs change)
    {
        if (!_disposed) OnPropertyChanged(string.Empty);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _documents.PropertyChanged -= DocumentsChanged;
        ClearPropertyChangedSubscribers();
    }
}
