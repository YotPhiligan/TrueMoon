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
            new("rename", "Переименовать", new DelegateUiCommand(() => this.NameEditor.TryBeginInlineEdit(rename),
                () => rename.CanExecute), null, "F2"),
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

    private bool HandleSearchInput(UiInput input, IInputContext context, IEditorHierarchyViewModel? model)
    {
        if (input.Kind != InputKind.KeyDown || !this.Search.IsFocused || model == null) return false;
        switch (input.Key)
        {
            case UiKey.Enter:
                model.EntityCommands["find"].Execute();
                return true;
            case UiKey.Escape:
                model.SearchText = "";
                context.Focus(this.Tree);
                return true;
            default:
                return false;
        }
    }

    private bool HandleTreeInput(UiInput input, IInputContext context, IEditorHierarchyViewModel? model)
    {
        if (input.Kind != InputKind.KeyDown || !this.Tree.IsFocused) return false;
        switch (input.Key)
        {
            case UiKey.F when input.Control && model != null:
                context.Focus(this.Search);
                return true;
            case UiKey.F2:
                if (model != null) this.NameEditor.TryBeginInlineEdit(model.EntityCommands["rename"]);
                return true;
            case UiKey.Escape:
                model?.Select(null);
                return true;
            default:
                return false;
        }
    }

    private UiControl<TreeView, IEditorHierarchyViewModel> WithTreeShortcuts(UiControl<TreeView, IEditorHierarchyViewModel> tree)
    {
        Bind(UiKey.D, true, "duplicate");
        Bind(UiKey.Delete, false, "delete");
        Bind(UiKey.Delete, true, "delete");
        Bind(UiKey.Insert, false, "create.empty");
        Bind(UiKey.Insert, true, "create.child");
        return tree;

        void Bind(UiKey key, bool control, string commandId)
        {
            // The tree owns these keys even when the corresponding scene action is unavailable.
            var dispatch = new DelegateUiCommand(() => DataContext?.EntityCommands[commandId].Execute(), () => DataContext != null);
            tree.WithFocusShortcutAfterInput(new(key, Control: control), dispatch)
                .WithFocusShortcutAfterInput(new(key, Control: control, Shift: true), dispatch);
        }
    }
}
