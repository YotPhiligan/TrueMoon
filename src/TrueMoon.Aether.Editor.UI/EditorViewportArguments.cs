namespace TrueMoon.Aether.Editor.UI;

/// <summary>Caller-owned view for a UI-thread controller factory product. The viewport owns the product after presentation binds it.</summary>
/// <param name="View">Live App-local editor tree.</param>
public sealed record EditorViewportArguments(IEditorView View);
