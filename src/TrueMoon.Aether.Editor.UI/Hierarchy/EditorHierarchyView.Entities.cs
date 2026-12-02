using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI.Hierarchy;

public sealed partial class EditorHierarchyView
{
    /// <summary>Semantic role for compact hierarchy action icons.</summary>
    public static ViewStyleRole<IconButton> ActionRole { get; } = new("HierarchyAction");
    /// <summary>Shared commands used by action icons, shortcuts and context-menu adapters.</summary>
    public IReadOnlyDictionary<string, DelegateUiCommand> EntityCommands => DataContext?.EntityCommands ??
        System.Collections.ObjectModel.ReadOnlyDictionary<string, DelegateUiCommand>.Empty;
    private MenuAction[] MenuActions(IEditorHierarchyViewModel model, string? selectedId)
    {
        if (model.SelectedId != selectedId) model.Select(selectedId);
        var commands = model.EntityCommands;
        var rename = commands["rename"];
        return
        [
            new("create.empty", "Создать объект", commands["create.empty"], UiSymbol.Add, "Insert"),
            new("create.cube", "Создать куб", commands["create.cube"], UiSymbol.Cube),
            new("create.child", "Создать дочерний объект", commands["create.child"], UiSymbol.Add, "Ctrl+Insert"),
            new("create.childCube", "Создать дочерний куб", commands["create.childCube"], UiSymbol.Cube),
            new("rename", "Переименовать", new DelegateUiCommand(() =>
            {
                rename.Execute();
                RequestRenameFocus(model);
            }, () => rename.CanExecute), null, "F2"),
            new("duplicate", "Дублировать ветвь", commands["duplicate"], UiSymbol.Restore, "Ctrl+D"),
            new("delete", "Удалить ветвь", commands["delete"], UiSymbol.Delete, "Delete"),
            new("root", "Перенести в корень", commands["root"])
        ];
    }

    private static UiControl<IconButton, IEditorHierarchyViewModel> CreateActionIcon(
        IUiBuildContext<IEditorHierarchyViewModel> ui, UiSymbol symbol, string label, string idSuffix)
    {
        var icon = ui.IconButton(symbol, label);
        icon.Element.WithRole(ActionRole);
        icon.Element.Clear(UiProperties.Width);
        icon.Element.Clear(UiProperties.Height);
        return icon.SemanticId("editor.hierarchy." + idSuffix);
    }

    private void RequestRenameFocus(IEditorHierarchyViewModel model)
    {
        if (model.RenameId is { } id && model.IsRenaming)
            RequestFocusAfterLayout(this.NameEditor, () => model.IsRenaming && model.RenameId == id,
                static editor => editor.SelectAll());
    }
    private bool HandleEntityInput(UiInput input, IInputContext context)
    {
        if (DataContext is not { } model) return false;
        var tree = this.Tree;
        if (input.Kind != InputKind.KeyDown) return false;
        var search = this.Search;
        if (search.IsFocused)
        {
            if (input.Key == UiKey.Enter) { model.EntityCommands["find"].Execute(); return true; }
            if (input.Key == UiKey.Escape) { model.SearchText = ""; context.Focus(tree); return true; }
        }
        if (!tree.IsFocused) return false;
        if (input.Control && input.Key == UiKey.F) { context.Focus(search); return true; }
        if (input.Control && input.Key == UiKey.D) { model.EntityCommands["duplicate"].Execute(); return true; }
        if (input.Key == UiKey.Delete) { model.EntityCommands["delete"].Execute(); return true; }
        if (input.Key == UiKey.Insert) { model.EntityCommands[input.Control ? "create.child" : "create.empty"].Execute(); return true; }
        return false;
    }
}
