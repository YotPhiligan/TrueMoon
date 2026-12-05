using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI.Hierarchy;

/// <summary>Parent-owned hierarchy UI over borrowed App presentation and style.</summary>
public sealed partial class EditorHierarchyView : View<IEditorHierarchyViewModel>, IEditorHierarchyView
{
    private static readonly UiProperty<string?> RenameIdProperty = new("RenameId", null, Invalidation.Layout);
    /// <summary>Current scene caption.</summary>
    public Text Caption => this.CaptionPart;
    /// <summary>Gets the popup host owned by the prepared hierarchy.</summary>
    public IOverlayHost Overlays => Child as IOverlayHost ?? throw new InvalidOperationException("Hierarchy content is not prepared.");

    /// <summary>Declares the hierarchy for its first attachment. Model and style remain App-owned.</summary>
    public EditorHierarchyView(IEditorHierarchyViewModel model, IViewStyle<EditorHierarchyView> style)
        : this(model)
    {
        ArgumentNullException.ThrowIfNull(style);
        ViewCreation.Prepare(this, style);
    }

    /// <summary>Creates and prepares a parent-owned hierarchy view on the UI owner thread.</summary>
    public static EditorHierarchyView Create(IEditorHierarchyViewModel model, IViewStyle<EditorHierarchyView> style) => new(model, style);

    internal EditorHierarchyView(IEditorHierarchyViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        SemanticId = "editor.hierarchy";
        Content(model, ui =>
        {
            var layout = ui.Create<HierarchyLayout>().Element;
            var overlays = ui.OverlayHost(layout.Named<Element>("Layout"));
            layout.WithChildren(
                ui.HStack(
                    ui.Text("ОБОЗРЕВАТЕЛЬ").Named("Title").Fill(),
                    ui.Button("В корень").Named("RootButton").SemanticId("editor.hierarchy.move-to-root").WithCommand(data => data.EntityCommands["root"]))
                    .Configure(header => header.Spacing = 4),
                ui.Text().Named("CaptionPart").SemanticId("editor.hierarchy.caption")
                    .BindText(static data => data.Caption)
                    .Bind(UiProperties.AccessibleName, static data => data.Caption, fallback: ""),
                ui.HStack(
                    CreateActionIcon(ui, UiSymbol.Add, "Создать объект · Insert", "create")
                        .Named("CreateButton").WithCommand(data => data.EntityCommands["create.empty"]),
                    CreateActionIcon(ui, UiSymbol.Cube, "Создать куб", "create-cube")
                        .Named("CubeButton").WithCommand(data => data.EntityCommands["create.cube"]),
                    CreateActionIcon(ui, UiSymbol.Restore, "Дублировать ветвь · Ctrl+D", "duplicate")
                        .Named("DuplicateButton").WithCommand(data => data.EntityCommands["duplicate"]),
                    CreateActionIcon(ui, UiSymbol.Delete, "Удалить ветвь с потомками · Delete", "delete")
                        .Named("DeleteButton").WithCommand(data => data.EntityCommands["delete"]),
                    CreateActionIcon(ui, UiSymbol.More, "Действия объекта · Shift+F10", "context")
                        .Named("ContextButton").OnActivated((button, input) => this.Tree.OpenContextMenu(input, button.Bounds)))
                    .Named("Actions"),
                ui.HStack(
                    ui.TextBox()
                        .Named("Search")
                        .BindValueTwoWay(data => data.SearchText)
                        .SemanticId("editor.hierarchy.search")
                        .AccessibleName("Поиск по имени или ID · Enter следующее совпадение")
                        .MinWidth(0)
                        .OnInput(HandleSearchInput),
                    ui.Button("Найти").Named("FindButton").SemanticId("editor.hierarchy.find").WithCommand(data => data.EntityCommands["find"]))
                    .Named("SearchRow"),
                ui.Text().Named("Hint").BindText(data => data.Hint),
                ui.RichTextEditor(new() { IsReadOnly = true, WordWrap = true }).Named("Error")
                    .Bind(RichTextEditor.TextProperty, data => data.ErrorText)
                    .Bind(UiProperties.Visible, data => data.HasError, fallback: false),
                ui.ScrollViewer().Named("Scroll").Fill().Content(RenameOverlay(
                    WithTreeShortcuts(ui.TreeView()
                        .Named("Tree")
                        .SemanticId("editor.hierarchy.tree")
                        .AccessibleName("Обозреватель сущностей")
                        .ReorderEnabled(true)
                        .Bind(TreeView.MoveEnabledProperty, data => data.CanMove, fallback: false)
                        .BindItems(static data => data.Items, ProjectTreeItems,
                            selectedId: static data => data.SelectedId, select: static (data, id) => data.Select(id))
                        .WithMoveRevision(static data => data.SnapshotVersion)
                        .WithContextMenu(MenuActions, data => (data.SelectedId, data.SnapshotVersion, data.CanMove))
                        .OnMoveRequested(Move)
                        .OnPlacementRequested(Place)
                        .OnInput(HandleTreeInput)).Element,
                    ui.TextBox()
                        .Named("NameEditor")
                        .WithInlineEdit(static data => data.RenameId, static data => data.CommitRename(),
                            static data => data.CancelRename(), () => this.Tree)
                        .BindValueTwoWay(data => data.RenameText)
                        .SemanticId("editor.hierarchy.name")
                        .AccessibleName("Имя сущности")
                        .MinWidth(0)
                        .Bind(UiProperties.Visible, data => data.IsRenaming, fallback: false)
                        .Bind(UiProperties.HasError, data => data.HasRenameError)
                        .Bind(UiProperties.ErrorMessage, data => data.RenameError)
                        .Bind(RenameIdProperty, data => data.RenameId).Element)));

            return overlays;

            UiControl<AnchoredOverlay, IEditorHierarchyViewModel> RenameOverlay(TreeView tree, TextBox editor)
            {
                Rect? Anchor() => editor.Get(RenameIdProperty) is { } id ? tree.GetItemLabelBounds(id) : null;
                return ui.Create<AnchoredOverlay>(
                    UiArgument.Named("content", tree),
                    UiArgument.Named("overlay", editor),
                    UiArgument.Named("anchor", (Func<Rect?>)Anchor));
            }
        });
    }

    private void Move(TreeMove move) => DataContext?.Move(move.Id, move.ParentId);
    private void Place(TreePlacement move) => DataContext?.Place(move.Id, move.ParentId, move.AnchorId,
        move.Position == TreeDropPosition.Before ? EditorEntityPlacement.Before : EditorEntityPlacement.After);
    private static IEnumerable<TreeItem> ProjectTreeItems(IReadOnlyList<HierarchyItem> items)
    {
        var childCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var item in items)
            if (item.ParentId is { } parent) childCounts[parent] = childCounts.GetValueOrDefault(parent) + 1;
        return items.Select(item => new TreeItem(item.Id, item.ParentId, item.Name, item.Kind switch
        {
            HierarchyItemKind.Renderable => UiSymbol.Cube,
            HierarchyItemKind.Interactive => UiSymbol.Interaction,
            _ => UiSymbol.Entity
        }) { Detail = childCounts.TryGetValue(item.Id, out var count) ? new TreeRowDetail(count) : null });
    }

    private sealed class HierarchyLayout : VStack
    {
        protected override Size MeasureCore(Size available, ITextLayoutService text)
        {
            var desired = base.MeasureCore(available, text);
            return new(Math.Min(240, available.Width), desired.Height);
        }
    }
}
