using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI.Hierarchy;

public sealed partial class EditorHierarchyView
{
    private OverlayHost? _contextHost;
    private Func<bool>? _contextIsCurrent;
    private bool _pendingContext;
    /// <summary>Semantic role for compact hierarchy action icons.</summary>
    public static ViewStyleRole<IconButton> ActionRole { get; } = new("HierarchyAction");
    /// <summary>Shared commands used by action icons, shortcuts and context-menu adapters.</summary>
    public IReadOnlyDictionary<string, DelegateUiCommand> EntityCommands => DataContext?.EntityCommands ??
        System.Collections.ObjectModel.ReadOnlyDictionary<string, DelegateUiCommand>.Empty;
    /// <inheritdoc />
    public bool NeedsFrame => _pendingContext;
    private static MenuAction[] MenuActions(IReadOnlyDictionary<string, DelegateUiCommand> commands) =>
        [
            new("create.empty", "Создать объект", commands["create.empty"], UiSymbol.Add, "Insert"),
            new("create.cube", "Создать куб", commands["create.cube"], UiSymbol.Cube),
            new("create.child", "Создать дочерний объект", commands["create.child"], UiSymbol.Add, "Ctrl+Insert"),
            new("create.childCube", "Создать дочерний куб", commands["create.childCube"], UiSymbol.Cube),
            new("rename", "Переименовать", commands["rename"], null, "F2"),
            new("duplicate", "Дублировать ветвь", commands["duplicate"], UiSymbol.Restore, "Ctrl+D"),
            new("delete", "Удалить ветвь", commands["delete"], UiSymbol.Delete, "Delete"),
            new("root", "Перенести в корень", commands["root"])
        ];

    private static UiControl<IconButton, IEditorHierarchyViewModel> CreateActionIcon(
        IUiBuildContext<IEditorHierarchyViewModel> ui, UiSymbol symbol, string label, string idSuffix)
    {
        var icon = ui.IconButton(symbol, label);
        icon.Element.WithRole(ActionRole);
        icon.Element.Clear(UiProperties.Width);
        icon.Element.Clear(UiProperties.Height);
        return icon.SemanticId("editor.hierarchy." + idSuffix);
    }

    private void RequestContext()
    {
        _pendingContext = true;
        Invalidate();
    }

    /// <inheritdoc />
    public void AdvanceFrame(TimeSpan elapsed, IInputContext context)
    {
        if (_pendingContext) { _pendingContext = false; OpenContext(context, this.ContextButton.Bounds); }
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
        if (input.Kind == InputKind.PointerDown && input.Button == 1 && this.Scroll.ChildClipBounds.Contains(input.X, input.Y) && tree.Bounds.Contains(input.X, input.Y))
        {
            var item = tree.VisibleItems.FirstOrDefault(item => tree.GetItemBounds(item.Id)?.Contains(input.X, input.Y) == true);
            context.Focus(tree); model.Select(item?.Id); tree.Select(model.SelectedId);
            OpenContext(context, new(input.X, input.Y, 0, 0)); return true;
        }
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
        if (input.Shift && input.Key == UiKey.F10) { OpenContext(context, tree.GetItemBounds(model.SelectedId ?? "") ?? tree.Bounds); return true; }
        return false;
    }
    private void OpenContext(IInputContext context, Rect anchor)
    {
        CloseContext();
        if (DataContext is not { } model) return;
        var host = this.Overlays;
        for (var parent = Parent; parent != null; parent = parent.Parent) if (parent is OverlayHost outer) host = outer;
        var contextVersion = _contextVersion;
        var version = model.SnapshotVersion; var selection = model.SelectedId; var canMove = model.CanMove;
        bool Current() => contextVersion == _contextVersion && version == model.SnapshotVersion &&
            selection == model.SelectedId && canMove == model.CanMove;
        var actions = MenuActions(model.EntityCommands).Select(action => action with
        {
            Command = new DelegateUiCommand(() =>
            {
                action.Command.Execute();
                if (action.Id == "rename") RequestRenameFocus(model);
            }, () => Current() && action.Command.CanExecute)
        });
        var popup = new MenuPopup(actions, () => host.Close());
        try
        {
            host.Open(this, popup, anchor, context, this.Tree);
            _contextHost = host;
            _contextIsCurrent = Current;
            popup.FocusFirst(context);
        }
        catch { if (popup.Parent == null && !popup.IsDisposed) popup.Dispose(); throw; }
    }
    private void CloseContext()
    {
        var host = _contextHost; _contextHost = null;
        _contextIsCurrent = null;
        if (host is { IsDisposed: false, IsAttached: true } && ReferenceEquals(host.PopupOwner, this)) host.Close(false);
    }
    private void RequestContextClose()
    {
        var host = _contextHost; var popup = host?.Popup;
        if (host == null || popup == null || !ReferenceEquals(host.PopupOwner, this) || _contextIsCurrent?.Invoke() == true) return;
        Dispatch(() => { if (ReferenceEquals(_contextHost, host) && ReferenceEquals(host.Popup, popup)) CloseContext(); });
    }
}
