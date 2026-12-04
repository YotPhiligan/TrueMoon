using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Editor.UI.Hierarchy;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;

namespace AetherGuiConsumer;

// Use the prepared tree for identity and lifetime checks, including controls that are hidden.
internal static class EditorShellProbe
{
    internal static EditorDocumentView? FindDocuments(this Element root) =>
        Find<EditorDocumentView>(root, "editor.document.tools");

    internal static EditorTransformView? FindTransform(this Element root) =>
        Find<EditorTransformView>(root, "editor.transform");

    internal static EditorInspectorView? FindInspector(this Element root) =>
        Find<EditorInspectorView>(root, "editor.inspector");

    internal static EditorStatusBarView? FindStatusBar(this Element root) =>
        Find<EditorStatusBarView>(root, "editor.status");

    internal static EditorHierarchyView? FindHierarchy(this Element root) =>
        Find<EditorHierarchyView>(root, "editor.hierarchy");

    internal static ContentControl? FindPropertiesPanel(this Element root) =>
        Find<ContentControl>(root, "editor.properties");

    internal static EditorIsland FindHierarchyIsland(this Element root) =>
        Require<EditorIsland>(root, "editor.hierarchy.island");

    internal static EditorIsland FindInspectorIsland(this Element root) =>
        Require<EditorIsland>(root, "editor.inspector.island");

    internal static Text FindSelectionLabel(this Element root) =>
        Require<Text>(root, "editor.inspector.selection");

    internal static Text FindErrorLabel(this Element root) =>
        Require<Text>(root, "editor.inspector.error");

    internal static EditorViewport FindViewport(this Element root) =>
        Require<EditorViewport>(root, "editor.viewport.canvas");

    internal static IOverlayHost FindOverlays(this Element root) => Require<OverlayHost>(root, "editor.overlays");

    internal static T? Find<T>(Element root, string id) where T : Element =>
        Tree(root).SingleOrDefault(element => element.SemanticId == id) as T;

    private static T Require<T>(Element root, string id) where T : Element =>
        Find<T>(root, id) ?? throw new InvalidOperationException($"Editor target '{id}' is missing or is not a {typeof(T).Name}.");

    private static IEnumerable<Element> Tree(Element root)
    {
        yield return root;
        foreach (var child in root.Children)
            foreach (var element in Tree(child))
                yield return element;
    }
}
