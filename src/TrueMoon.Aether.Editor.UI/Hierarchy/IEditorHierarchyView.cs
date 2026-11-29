using TrueMoon.Argentis;
using TrueMoon.Argentis.Views;

namespace TrueMoon.Aether.Editor.UI.Hierarchy;

/// <summary>The scene hierarchy panel embedded by the editor.</summary>
public interface IEditorHierarchyView : IView<IEditorHierarchyViewModel>
{
    /// <summary>The live scene caption in the prepared hierarchy.</summary>
    Text Caption { get; }

    /// <summary>Whether the inline rename editor currently owns keyboard focus.</summary>
    bool IsInlineRenameFocused { get; }
}
