using TrueMoon.Argentis;
using TrueMoon.Argentis.Layout;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Editor island with a local shadow and horizontal reveal.</summary>
/// <param name="content">Unowned panel view or surface.</param>
/// <param name="fromRight">Slide in from the right rather than the left.</param>
public sealed class EditorIsland(Element content, bool fromRight = false)
    : RevealPanel(content, fromRight ? 8 : -8);
