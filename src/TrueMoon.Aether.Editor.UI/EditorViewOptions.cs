using TrueMoon.Aether.Editor.UI.Diagnostics;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Editor.UI.Hierarchy;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Composition options for the editor. Each configured panel declares its own source.</summary>
public sealed class EditorViewOptions
{
    /// <summary>Uses overlay chrome and requests a document path from window shortcuts when needed.</summary>
    public bool CompactHeader { get; init; }

    /// <summary>Source of the optional document tools.</summary>
    public EditorPanelSource<IEditorDocumentView>? Documents { get; init; }

    /// <summary>Source of the hierarchy. Defaults to the built-in scene explorer.</summary>
    public EditorPanelSource<IEditorHierarchyView>? Hierarchy { get; init; }

    /// <summary>Source of the optional schema-driven inspector.</summary>
    public EditorPanelSource<IEditorInspectorView>? Inspector { get; init; }

    /// <summary>Source of the optional transform form when no schema-driven inspector is configured.</summary>
    public EditorPanelSource<IEditorTransformView>? Transform { get; init; }

    /// <summary>Source of the compact status bar. Defaults to the built-in status text.</summary>
    public EditorPanelSource<IEditorStatusBarView>? StatusBar { get; init; }

    /// <summary>Source of the optional diagnostics console.</summary>
    public EditorPanelSource<IEditorDiagnosticsView>? Diagnostics { get; init; }
}
