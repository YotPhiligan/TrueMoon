using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Localization;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Resources;
using TrueMoon.Argentis.Styling;
using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Linq.Expressions;

namespace TrueMoon.Argentis.Views;

/// <summary>Fluent composition and contextual bindings for deferred view content.</summary>
public static class UiBuildExtensions
{
    private static UiControl<TControl, TData> BindLocalized<TControl, TData, TSource, TValue>(
        UiControl<TControl, TData> control, UiProperty<TValue> property, Expression<Func<TData, TSource>> selector,
        Func<TSource, TValue> convert, TValue fallback)
        where TControl : Element where TData : class, INotifyPropertyChanged
    {
        var element = control.Element;
        var context = control.Context;
        element.OwnBinding(property, () => new PropertyBinding<TData, TSource, TValue>(element, property, null, selector,
            convert: convert, context: context, fallback: () => fallback, refreshOnLanguageChange: true));
        return control;
    }

    /// <summary>Projects a notifying property of the current view model into a context for the control's subtree.</summary>
    /// <remarks>Declare one projection per owner. The returned context is read-only and follows the owner attachment.
    /// When input blocking is enabled, pending updates exclude the subtree from input without clearing its focus.</remarks>
    public static IDataContext<TSource> BindContext<TControl, TData, TSource>(this UiControl<TControl, TData> control,
        Expression<Func<TData, TSource?>> selector, bool blockInputUntilUpdated = false)
        where TControl : Element where TData : class, INotifyPropertyChanged where TSource : class
    {
        ArgumentNullException.ThrowIfNull(selector);
        if (selector.Body is not MemberExpression { Member: System.Reflection.PropertyInfo property, Expression: var receiver } ||
            receiver != selector.Parameters[0])
            throw new ArgumentException("Select a direct property of the data context, for example data => data.Details.", nameof(selector));

        var owner = control.Element;
        var parent = control.Context;
        var read = selector.Compile(preferInterpretation: true);
        ProjectedDataContext<TData, TSource> context = null!;
        owner.OwnBinding(ProjectedDataContext.BindingKey, () =>
            context = new(owner, parent, read, property.Name, blockInputUntilUpdated));
        return context;
    }

    /// <summary>Resets the scroll offset when the current model presents a different content key.</summary>
    /// <remarks>Select a direct notifying property. Equal keys preserve the offset across model replacement.
    /// A missing model retains the last key. The regular <see cref="Layout.ScrollViewer.Follow"/> policy still applies during layout.</remarks>
    public static UiControl<ScrollViewer, TData> WithScrollResetOnChange<TData, TKey>(this UiControl<ScrollViewer, TData> control,
        Expression<Func<TData, TKey>> key) where TData : class, INotifyPropertyChanged =>
        control.Bind(Layout.ScrollViewer.ScrollResetKeyProperty, key, static value => value);

    /// <summary>Declares a text editor with deferred focus and selection, Enter to commit and Escape to cancel.</summary>
    /// <remarks>A null edit key means idle. A rejected commit keeps focus. Focus loss and disposal cancel an active edit.
    /// Start the editor from a command with <see cref="ElementExtensions.TryBeginInlineEdit"/>.</remarks>
    public static UiControl<TextBox, TData> WithInlineEdit<TData>(this UiControl<TextBox, TData> control,
        Func<TData, object?> editKey, Func<TData, bool> commit, Action<TData> cancel, Func<Element?> returnFocus)
        where TData : class
    {
        ArgumentNullException.ThrowIfNull(editKey);
        ArgumentNullException.ThrowIfNull(commit);
        ArgumentNullException.ThrowIfNull(cancel);
        ArgumentNullException.ThrowIfNull(returnFocus);
        var editor = control.Element;
        var context = control.Context;
        if (context is not Element owner) throw new InvalidOperationException("Inline editing requires a view or window context.");
        editor.OwnBinding(InputHandlers.BeginInlineEdit,
            () => new InlineEdit<TData>(editor, owner, context, editKey, commit, cancel, returnFocus).Connect());
        return control;
    }

    private static readonly object TreeItemsBindingKey = new();

    /// <summary>Binds a tree to immutable item snapshots and optionally to its selected ID.</summary>
    /// <remarks>Select direct notifying model properties. Publish a new list for item changes.
    /// Items are applied before selection. An ID absent from the current snapshot displays no selection.
    /// If supplied, <paramref name="select"/> receives user and explicit control selections while attached.</remarks>
    public static UiControl<TreeView, TData> BindItems<TData, TItem>(this UiControl<TreeView, TData> control,
        Expression<Func<TData, IReadOnlyList<TItem>?>> items, Func<IReadOnlyList<TItem>, IEnumerable<TreeItem>> project,
        Expression<Func<TData, string?>>? selectedId = null, Action<TData, string?>? select = null)
        where TData : class, INotifyPropertyChanged =>
        control.BindItems(items, project, revealRetainedSelection: true, selectedId, select);

    /// <summary>Binds items and selection with control over revealing an already selected row after an update.</summary>
    /// <param name="control">The tree being configured.</param>
    /// <param name="items">A direct model property providing immutable snapshots.</param>
    /// <param name="project">Projects each snapshot to tree items.</param>
    /// <param name="revealRetainedSelection">Whether to reveal the same selected row after refresh or context replacement.</param>
    /// <param name="selectedId">An optional direct model property for the selected ID.</param>
    /// <param name="select">An optional callback for selections made in the tree.</param>
    /// <param name="refreshItemsWhen">An optional model property controlling snapshot updates within the current context.</param>
    public static UiControl<TreeView, TData> BindItems<TData, TItem>(this UiControl<TreeView, TData> control,
        Expression<Func<TData, IReadOnlyList<TItem>?>> items, Func<IReadOnlyList<TItem>, IEnumerable<TreeItem>> project,
        bool revealRetainedSelection, Expression<Func<TData, string?>>? selectedId = null, Action<TData, string?>? select = null,
        Expression<Func<TData, bool>>? refreshItemsWhen = null)
        where TData : class, INotifyPropertyChanged
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(project);
        if (select != null) ArgumentNullException.ThrowIfNull(selectedId);
        var tree = control.Element;
        var context = control.Context;
        tree.OwnBinding(TreeItemsBindingKey, () => new TreeItemsBinding<TData, TItem>(
            tree, context, items, project, selectedId, select, revealRetainedSelection, refreshItemsWhen));
        return control;
    }

    /// <summary>Cancels a tree's pending move when the revision of the current data context changes.</summary>
    /// <remarks>The revision can change independently of the item snapshot. A move begun at an old revision
    /// cannot complete, including before queued property notifications are applied.</remarks>
    public static UiControl<TreeView, TData> WithMoveRevision<TData>(this UiControl<TreeView, TData> control,
        Func<TData, long> revision) where TData : class, INotifyPropertyChanged
    {
        ArgumentNullException.ThrowIfNull(revision);
        var tree = control.Element;
        var context = control.Context;
        tree.MoveRevision = () => context.DataContext is { } data ? revision(data) : null;
        tree.ObservePropertyChanged(context, (_, _) => tree.CancelOutdatedMove(), tree.CancelMove);
        return control;
    }

    /// <summary>Declares a tree menu for right-click and Shift+F10 using the current data context.</summary>
    /// <remarks>The menu closes when the selection, model or optional context key changes.</remarks>
    public static UiControl<TreeView, TData> WithContextMenu<TData>(this UiControl<TreeView, TData> control,
        Func<TData, string?, IEnumerable<MenuAction>> actions, Func<TData, object?>? contextKey = null)
        where TData : class, INotifyPropertyChanged
    {
        ArgumentNullException.ThrowIfNull(actions);
        var tree = control.Element;
        var source = control.Context;
        tree.ContextMenu = () =>
        {
            if (source.DataContext is not { } data) return null;
            var items = actions(data, tree.SelectedId);
            var key = contextKey?.Invoke(data);
            return (items, () => ReferenceEquals(source.DataContext, data) && Equals(key, contextKey?.Invoke(data)));
        };
        tree.ObservePropertyChanged(source, (_, _) => tree.InvalidateContextMenu(), tree.InvalidateContextMenu);
        return control;
    }

    /// <summary>Opens a tree's declared context menu for its current selection at this button.</summary>
    /// <remarks>The target is resolved on activation and must belong to the same attached tree.
    /// The tree owns the menu and receives focus when the menu is dismissed with Escape.</remarks>
    public static UiControl<TControl, TData> WithContextMenuTrigger<TControl, TData>(this UiControl<TControl, TData> control,
        Func<TreeView?> target) where TControl : Button
    {
        ArgumentNullException.ThrowIfNull(target);
        control.Element.Activated += (button, input) =>
        {
            if (button.IsAttached && target() is { IsAttached: true } tree && ReferenceEquals(button.TreeRoot, tree.TreeRoot))
                tree.OpenContextMenu(input, button.Bounds);
        };
        return control;
    }

    /// <summary>Toggles fresh modeless content at this button in the current window's overlay host.</summary>
    /// <remarks>Escape restores the trigger. Tab closes the popup and continues navigation.
    /// An unavailable trigger can return focus to the fallback. A popup implementing the same
    /// typed data context follows the button's model while open.</remarks>
    public static UiControl<TControl, TData> WithPopup<TControl, TData>(this UiControl<TControl, TData> control,
        Func<TData, Element?> create, Func<Element?>? returnFallback = null)
        where TControl : Button where TData : class
    {
        ArgumentNullException.ThrowIfNull(create);
        var trigger = control.Element;
        var source = control.Context;
        trigger.Activated += (_, input) =>
        {
            if (source.DataContext is { } data && Menus.OverlayHost.FindAttached(trigger) is { } host)
                host.TogglePopup(trigger, () => create(data), SynchronizeModel, input, returnFallback);
        };
        trigger.Own(new AttachmentDataContext<TData>(trigger, source, static (_, _) => null, _ =>
        {
            if (Menus.OverlayHost.FindAttached(trigger)?.GetManagedPopup(trigger) is { } popup)
                SynchronizeModel(popup);
        }));
        return control;

        void SynchronizeModel(Element popup)
        {
            if (popup is IDataContext<TData> context) context.DataContext = source.DataContext;
        }
    }

    /// <summary>Places an overlay over a tree item's label using a key from the current data context.</summary>
    /// <remarks>Select a direct notifying property. The tree and overlay become children of the layout.
    /// A null, missing or collapsed item key leaves the overlay unarranged and unavailable for input.</remarks>
    public static UiControl<AnchoredOverlay, TData> TreeLabelOverlay<TData>(this IUiBuildContext<TData> ui,
        TreeView tree, Element overlay, Expression<Func<TData, string?>> itemId) where TData : class, INotifyPropertyChanged
    {
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(overlay);
        var anchor = ui.Adopt(new TreeLabelAnchor(tree))
            .Bind(TreeLabelAnchor.ItemIdProperty, itemId, fallback: null)
            .Content(overlay).Element;
        return ui.Create<AnchoredOverlay>(UiArgument.Named("content", tree), UiArgument.Named("overlay", anchor),
            UiArgument.Named("anchor", (Func<Rect?>)anchor.LabelBounds));
    }

    /// <summary>Shows an owned branch when the arranged width of its container reaches the minimum.
    /// If hiding the branch removes keyboard focus, the supplied fallback receives focus.</summary>
    public static UiControl<ContentControl, TData> WhenWidthAtLeast<TData>(this IUiBuildContext<TData> ui,
        Element container, float minimumWidth, Func<Element> content, Func<Element?>? focusFallback = null)
    {
        ArgumentNullException.ThrowIfNull(container);
        ArgumentNullException.ThrowIfNull(content);
        if (!float.IsFinite(minimumWidth) || minimumWidth < 0) throw new ArgumentOutOfRangeException(nameof(minimumWidth));
        return ui.Adopt<ContentControl>(new WidthConditionalContent(container, minimumWidth, content, focusFallback));
    }

    extension<TData>(IUiBuildContext<TData> ui)
    {
        /// <summary>Creates a text label through the registered factory.</summary>
        public UiControl<Text, TData> Text(string text = "") => ui.Create<Text>().Value(text);

        /// <summary>Creates a label whose text follows the language of its attached window.</summary>
        public UiControl<Text, TData> Text(UiTextKey key) => ui.Create<Text>().LocalizedValue(key);

        /// <summary>Creates a text button.</summary>
        public UiControl<Button, TData> Button(string text = "") => ui.Create<Button>().Value(text);

        /// <summary>Creates a button whose label follows the language of its attached window.</summary>
        public UiControl<Button, TData> Button(UiTextKey key) => ui.Create<Button>().LocalizedValue(key);

        /// <summary>Creates a checkbox with the supplied label.</summary>
        public UiControl<CheckBox, TData> CheckBox(string text = "") => ui.Create<CheckBox>().Value(text);

        /// <summary>Creates a single-line editor.</summary>
        public UiControl<TextBox, TData> TextBox() => ui.Create<TextBox>();

        /// <summary>Creates and populates a horizontal stack through the registered factory.</summary>
        public UiControl<HStack, TData> HStack(params Element[] children) => ui.Create<HStack>().WithChildren(children);

        /// <summary>Creates and populates a vertical stack.</summary>
        public UiControl<VStack, TData> VStack(params Element[] children) => ui.Create<VStack>().WithChildren(children);

        /// <summary>Creates and populates a panel.</summary>
        public UiControl<Panel, TData> Panel(params Element[] children) => ui.Create<Panel>().WithChildren(children);

        /// <summary>Creates a grid; declare its tracks with <c>WithRows</c> and <c>WithColumns</c>, then place cells.</summary>
        public UiControl<Grid, TData> Grid() => ui.Create<Grid>();

        /// <summary>Creates an independent scope for shared grid tracks.</summary>
        public UiControl<SharedSizeScope, TData> SharedSizeScope(Element child) => ui.Create<SharedSizeScope>().Content(child);

        /// <summary>Creates a bordered content container.</summary>
        public UiControl<Border, TData> Border(Element? child = null) => ui.Create<Border>().Content(child);

        /// <summary>Creates a scrolling content container.</summary>
        public UiControl<ScrollViewer, TData> ScrollViewer(Element? child = null) => ui.Create<ScrollViewer>().Content(child);

        /// <summary>Creates a tree control.</summary>
        public UiControl<TreeView, TData> TreeView() => ui.Create<TreeView>();

        /// <summary>Creates a rich-text editor, using the typed factory when options are supplied.</summary>
        public UiControl<RichTextEditor, TData> RichTextEditor(RichTextEditorOptions? options = null) => options is null
            ? ui.Create<RichTextEditor>() : ui.Create<RichTextEditor, RichTextEditorOptions>(options);

        /// <summary>Creates an overlay host owning its normal content.</summary>
        public UiControl<OverlayHost, TData> OverlayHost(Element child) => ui.Create<OverlayHost, Element>(child);

        /// <summary>Creates a menu bar that finds its overlay host in the attached window.</summary>
        public UiControl<MenuBar, TData> MenuBar() => ui.Create<MenuBar>();

        /// <summary>Creates a menu bar with initial groups and contextual overlay routing.</summary>
        public UiControl<MenuBar, TData> MenuBar(IEnumerable<MenuGroup> groups) => ui.Create<MenuBar, IEnumerable<MenuGroup>>(groups);

        /// <summary>Creates a menu bar through the session's registered factory.</summary>
        public UiControl<MenuBar, TData> MenuBar(IOverlayHost overlays, IEnumerable<MenuGroup> groups) =>
            ui.Create<MenuBar, MenuBarArguments>(new(overlays, groups));

        /// <summary>Creates a passive icon for a built-in symbol.</summary>
        public UiControl<Icon, TData> Icon(UiSymbol symbol) => ui.Create<Icon, UiSymbol>(symbol);

        /// <summary>Creates a passive icon that resolves a catalog key when attached.</summary>
        public UiControl<Icon, TData> Icon(UiIconKey key, UiSymbol fallback = UiSymbol.Warning) =>
            ui.Create<Icon>(UiArgument.Named("key", key), UiArgument.Named("fallback", fallback));

        /// <summary>Creates an image for a caller-owned source or a Fluent resource binding.</summary>
        public UiControl<Image, TData> Image() => ui.Create<Image>();

        /// <summary>Creates an image that resolves catalog keys when attached.</summary>
        public UiControl<Image, TData> Image(UiImageKey key, UiImageKey? fallback = null) =>
            ui.Create<Image>(UiArgument.Named("key", key), UiArgument.Named("fallback", fallback));

        /// <summary>Creates an icon button with the supplied semantic name.</summary>
        public UiControl<IconButton, TData> IconButton(UiSymbol symbol, string name) =>
            ui.Create<IconButton, (UiSymbol Symbol, string Name)>((symbol, name));
    }

    extension<TData>(UiControl<Image, TData> image) where TData : class, INotifyPropertyChanged
    {
        /// <summary>Binds the catalog key to a property of the current view model.</summary>
        /// <remarks>A missing context, empty key or unavailable resource uses the optional fallback key.</remarks>
        public UiControl<Image, TData> BindImageKey(Expression<Func<TData, UiImageKey?>> selector, UiImageKey? fallback = null)
        {
            image.Element.BindKey(image.Context, selector, fallback);
            return image;
        }
    }

    extension<TData>(UiControl<MenuBar, TData> menu)
    {
        /// <summary>Localizes the disclosure button's accessible name in its attached window.</summary>
        public UiControl<MenuBar, TData> WithDisclosureAccessibleName(UiTextKey key)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key.Name, nameof(key));
            var button = menu.Element.MoreButton;
            LocalizedPropertyBinding.BindLabel(button, UiProperties.AccessibleName, key, button.AccessibleName);
            return menu;
        }

        /// <summary>Keeps the containing overlay title bar active while this menu is expanded or open.</summary>
        public UiControl<MenuBar, TData> WithTitleBarActivity() =>
            menu.SetValue(global::TrueMoon.Argentis.Menus.MenuBar.TitleBarActivityProperty, true);

        /// <summary>Updates the retained menu from snapshots published by a borrowed notifying model.</summary>
        public UiControl<MenuBar, TData> BindGroups<TSource>(TSource source, Func<TSource, IReadOnlyList<MenuGroup>> selector)
            where TSource : class, INotifyPropertyChanged
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(selector);
            var bar = menu.Element;
            IReadOnlyList<MenuGroup>? applied = null;
            bar.ObserveState(() =>
            {
                var snapshot = selector(source);
                if (ReferenceEquals(snapshot, applied)) return;
                bar.SetGroups(snapshot);
                applied = snapshot;
            }, UiSynchronization.AfterTreeChange, source);
            return menu;
        }
    }

    extension<TData>(IUiBuildContext<TData> ui) where TData : class, INotifyPropertyChanged
    {
        /// <summary>Composes a slot for the model selected from the parent's live data context.</summary>
        /// <typeparam name="TModel">The registered model contract.</typeparam>
        /// <param name="selector">A direct model property; null clears the slot.</param>
        /// <returns>A retained slot that owns and replaces only its current child.</returns>
        /// <remarks>The exact model instance is borrowed. Re-selecting it leaves the child and its focus intact.
        /// Activation failures replace only this slot with a message and are written to UI trace diagnostics.</remarks>
        public UiControl<ContentControl, TData> BindContent<TModel>(Expression<Func<TData, TModel?>> selector)
            where TModel : class, IViewModel
        {
            var context = ui.DataContext ?? throw new InvalidOperationException("BindContent requires typed view content.");
            return ui.Adopt<ContentControl>(new BoundViewSlot<TData, TModel>(context, selector));
        }
    }

    extension<TData>(UiControl<MenuBar, TData> menu) where TData : class, INotifyPropertyChanged
    {
        /// <summary>Binds menu snapshots to the current data context. A null context clears the groups.</summary>
        public UiControl<MenuBar, TData> BindGroups(Func<TData, IReadOnlyList<MenuGroup>> selector)
        {
            ArgumentNullException.ThrowIfNull(selector);
            var context = menu.Context;
            var bar = menu.Element;
            var presented = context.DataContext;
            IReadOnlyList<MenuGroup>? applied = null;

            bar.GroupsAreCurrent = () => ReferenceEquals(presented, context.DataContext);
            if (!bar.IsAttached) Synchronize();
            bar.ObservePropertyChanged(context, (_, _) => Synchronize(), Synchronize, UiSynchronization.AfterTreeChange);
            return menu;

            void Synchronize()
            {
                var source = context.DataContext;
                var snapshot = source is null ? Array.Empty<MenuGroup>() : selector(source);
                if (!ReferenceEquals(presented, source)) bar.CloseMenu();
                else if (ReferenceEquals(snapshot, applied)) return;
                bar.SetGroups(snapshot);
                presented = source;
                applied = snapshot;
            }
        }
    }

    extension<TControl, TData>(UiControl<TControl, TData> control) where TControl : Element
    {
        /// <summary>Names the underlying layout element in its owning view.</summary>
        public UiControl<TControl, TData> Named(string name)
        {
            control.Element.Named(name);
            return control;
        }

        /// <summary>Names a part that may be absent from some compositions of the view.</summary>
        public UiControl<TControl, TData> NamedOptional(string name)
        {
            control.Element.NamedOptional(name);
            return control;
        }

        /// <summary>Configures the underlying control and continues its typed chain.</summary>
        public UiControl<TControl, TData> Configure(Action<TControl> configure)
        {
            control.Element.Configure(configure);
            return control;
        }

        /// <summary>Sets a typed UI property.</summary>
        public UiControl<TControl, TData> SetValue<TValue>(UiProperty<TValue> property, TValue value)
        {
            control.Element.Set(property, value);
            return control;
        }

        /// <summary>Sets the pointer hint independently of the accessible name.</summary>
        public UiControl<TControl, TData> Tooltip(string value) => control.SetValue(UiProperties.Tooltip, value);

        /// <summary>Sets a pointer hint that follows the language of the attached window.</summary>
        public UiControl<TControl, TData> Tooltip(UiTextKey key)
        {
            LocalizedPropertyBinding.Bind(control.Element, UiProperties.Tooltip, key);
            return control;
        }

        /// <summary>Sets an accessible name that follows the language of the attached window.</summary>
        public UiControl<TControl, TData> AccessibleName(UiTextKey key)
        {
            LocalizedPropertyBinding.Bind(control.Element, UiProperties.AccessibleName, key);
            return control;
        }

        /// <summary>Handles input that reaches this element and was declined by its built-in handler.</summary>
        /// <remarks>Return true to consume the event. A subsequent declaration replaces the handler.</remarks>
        public UiControl<TControl, TData> OnInput(Func<UiInput, IInputContext, bool> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);
            return control.SetValue(InputHandlers.Routed, handler);
        }

        /// <summary>While this element has focus, gives its key input precedence over window shortcuts.</summary>
        /// <remarks>Unhandled keys can still invoke window shortcuts. Window preview and dialog handling keep their priority.</remarks>
        public UiControl<TControl, TData> PreferFocusedInput() =>
            control.SetValue(WindowShortcuts.PreferFocusedInput, true);

        /// <summary>Handles input for the attached window, including when it has no focused element.</summary>
        /// <remarks>Runs during preview after the session handles modal Tab and Escape.
        /// Return true to consume input. Focus loss and pointer leave always complete their cleanup.
        /// A subsequent declaration replaces the handler.</remarks>
        public UiControl<TControl, TData> OnWindowInput(Func<UiInput, IInputContext, bool> handler)
        {
            control.Element.OnWindowInput(handler);
            return control;
        }

        /// <summary>Runs a matching window action after dismissing the window's menus.</summary>
        public UiControl<TControl, TData> OnWindowInput(Func<UiInput, Func<bool>?> afterClosingMenus) =>
            control.OnWindowInput(static (_, _) => false, afterClosingMenus);

        /// <summary>Runs a matching window action after dismissing the window's menus.</summary>
        /// <param name="preview">The input preview. A handled event bypasses the action selector.</param>
        /// <param name="afterClosingMenus">Selects the deferred action, or null to leave the menus and input alone.</param>
        public UiControl<TControl, TData> OnWindowInput(Func<UiInput, IInputContext, bool> preview,
            Func<UiInput, Func<bool>?> afterClosingMenus)
        {
            ArgumentNullException.ThrowIfNull(preview);
            ArgumentNullException.ThrowIfNull(afterClosingMenus);
            return control.OnWindowInput((input, context) =>
            {
                if (preview(input, context)) return true;
                if (afterClosingMenus(input) is not { } execute) return false;
                context.CloseMenus();
                return execute();
            });
        }

        /// <summary>Executes an available command on key-down when this element or a descendant has focus.
        /// Declare each gesture once per scope. The nearest available binding takes precedence.</summary>
        public UiControl<TControl, TData> WithFocusShortcut(UiKeyGesture gesture, IUiCommand command)
        {
            ArgumentNullException.ThrowIfNull(command);
            FocusShortcuts.Add(control.Element, gesture, () => command);
            return control;
        }

        /// <summary>Executes an available command in this focus scope after unhandled local key-down routing.</summary>
        /// <remarks>The nearest available binding wins. Text editors keep history gestures within their own scope.</remarks>
        public UiControl<TControl, TData> WithFocusShortcutAfterInput(UiKeyGesture gesture, IUiCommand command) =>
            control.WithFocusShortcutAfterInput(gesture, command, consumeWhenDisabled: false);

        /// <summary>Executes a focus-scoped command after local input, optionally consuming its key while disabled.</summary>
        public UiControl<TControl, TData> WithFocusShortcutAfterInput(UiKeyGesture gesture, IUiCommand command,
            bool consumeWhenDisabled)
        {
            ArgumentNullException.ThrowIfNull(command);
            FocusShortcuts.Add(control.Element, gesture, () => command, afterInput: true, consumeWhenDisabled: consumeWhenDisabled);
            return control;
        }

        /// <summary>While this dialog is visible, focus its initial control, cycle Tab within it and invoke cancel on Escape.
        /// When it closes, restore the previous control or the optional fallback if it is still available.</summary>
        public UiControl<TControl, TData> WithDialogFocus(Func<Element?> initialFocus, Action cancel, Func<Element?>? returnFallback = null)
        {
            ArgumentNullException.ThrowIfNull(initialFocus);
            ArgumentNullException.ThrowIfNull(cancel);
            return control.SetValue(DialogFocus.Property, new DialogFocus(initialFocus, cancel, returnFallback));
        }

        /// <summary>Focus a modeless prompt's target while the prompt and target are available.
        /// Hiding the prompt restores its invoker. Tab and Escape keep their ordinary routing.</summary>
        public UiControl<TControl, TData> WithFocusOnShow(Func<Element?> initialFocus)
        {
            ArgumentNullException.ThrowIfNull(initialFocus);
            return control.SetValue(DialogFocus.Property, new DialogFocus(initialFocus, null, null));
        }

        /// <summary>Keeps keyboard focus on the same unique semantic ID after a tree update.
        /// If that target is unavailable or the optional data identity changes, focus moves to the fallback.</summary>
        public UiControl<TControl, TData> WithFocusRecovery(Func<Element?> fallback, Func<object?>? contextKey = null)
        {
            ArgumentNullException.ThrowIfNull(fallback);
            return control.SetValue(TreeFocus.Property, new TreeFocus(fallback, contextKey));
        }

        /// <inheritdoc cref="Tooltip(string)"/>
        [Obsolete("Use Tooltip instead.")]
        public UiControl<TControl, TData> TooltipText(string value) => control.Tooltip(value);

        /// <summary>Sets the background.</summary>
        public UiControl<TControl, TData> Background(Color color) => control.SetValue(UiProperties.Background, color);

        /// <summary>Blocks input to a separate subtree while this layer is visible or its interactive popup is open.</summary>
        public UiControl<TControl, TData> WithInputBlock(Element target, bool whileDismissalIsActive = false)
        {
            control.Element.WithInputBlock(target, whileDismissalIsActive);
            return control;
        }

        /// <summary>Sets the automation target ID.</summary>
        public UiControl<TControl, TData> SemanticId(string id)
        {
            control.Element.SemanticId = id;
            return control;
        }

        /// <summary>Shares a stack's remaining space.</summary>
        public UiControl<TControl, TData> Fill(bool enabled = true) => control.SetValue(StackBase.FillProperty, enabled);

        /// <summary>Sets the explicit width.</summary>
        public UiControl<TControl, TData> Width(float width)
        {
            control.Element.Width = width;
            return control;
        }

        /// <summary>Sets the explicit height.</summary>
        public UiControl<TControl, TData> Height(float height)
        {
            control.Element.Height = height;
            return control;
        }

        /// <summary>Sets uniform padding.</summary>
        public UiControl<TControl, TData> Padding(float padding)
        {
            control.Element.Padding(padding);
            return control;
        }

        /// <summary>Sets the local font weight.</summary>
        public UiControl<TControl, TData> FontWeight(int weight)
        {
            control.Element.FontWeight(weight);
            return control;
        }

        /// <summary>Sets local italic rendering.</summary>
        public UiControl<TControl, TData> FontItalic(bool italic = true)
        {
            control.Element.FontItalic(italic);
            return control;
        }

        /// <summary>Sets a local backdrop material.</summary>
        public UiControl<TControl, TData> WithBackdrop(BackdropMaterial? material)
        {
            control.Element.WithBackdrop(material);
            return control;
        }

        /// <summary>Binds to an explicit stable model.</summary>
        public UiControl<TControl, TData> Bind<TSource, TValue>(UiProperty<TValue> property, TSource source,
            Expression<Func<TSource, TValue>> selector) where TSource : class, INotifyPropertyChanged
        {
            control.Element.Bind(property, source, selector);
            return control;
        }

        /// <summary>Binds to an explicit replaceable context.</summary>
        public UiControl<TControl, TData> Bind<TSource, TValue>(UiProperty<TValue> property, IDataContext<TSource> context,
            Expression<Func<TSource, TValue>> selector) where TSource : class, INotifyPropertyChanged
        {
            control.Element.Bind(property, context, selector);
            return control;
        }

        /// <summary>Binds bidirectionally to an explicit stable model.</summary>
        public UiControl<TControl, TData> BindTwoWay<TSource, TValue>(UiProperty<TValue> property, TSource source,
            Expression<Func<TSource, TValue>> selector) where TSource : class, INotifyPropertyChanged
        {
            control.Element.BindTwoWay(property, source, selector);
            return control;
        }

        /// <summary>Binds bidirectionally to an explicit replaceable context.</summary>
        public UiControl<TControl, TData> BindTwoWay<TSource, TValue>(UiProperty<TValue> property, IDataContext<TSource> context,
            Expression<Func<TSource, TValue>> selector) where TSource : class, INotifyPropertyChanged
        {
            control.Element.BindTwoWay(property, context, selector);
            return control;
        }

        /// <summary>Binds to an explicit stable model through a value converter.</summary>
        public UiControl<TControl, TData> Bind<TSource, TSourceValue, TValue>(UiProperty<TValue> property, TSource source,
            Expression<Func<TSource, TSourceValue>> selector, Func<TSourceValue, TValue> convert)
            where TSource : class, INotifyPropertyChanged
        {
            control.Element.Bind(property, source, selector, convert);
            return control;
        }

        /// <summary>Binds bidirectionally to an explicit stable model through a value converter.</summary>
        public UiControl<TControl, TData> BindTwoWay<TSource, TSourceValue, TValue>(UiProperty<TValue> property, TSource source,
            Expression<Func<TSource, TSourceValue>> selector, ITwoWayValueConverter<TSourceValue, TValue> converter)
            where TSource : class, INotifyPropertyChanged
        {
            control.Element.BindTwoWay(property, source, selector, converter);
            return control;
        }
    }

    extension<TControl, TData>(UiControl<TControl, TData> control)
        where TControl : Element where TData : class, INotifyPropertyChanged
    {
        /// <summary>Binds to the view's current context.</summary>
        public UiControl<TControl, TData> Bind<TValue>(UiProperty<TValue> property, Expression<Func<TData, TValue>> selector) =>
            control.Bind(property, control.Context, selector);

        /// <summary>Binds a required string to an optional translation key and a literal supplied by the current model.</summary>
        public UiControl<TControl, TData> BindLocalizedText<TSource>(UiProperty<string> property,
            Expression<Func<TData, TSource>> selector, Func<TSource, (UiTextKey? Key, string Fallback)> selectText)
        {
            ArgumentNullException.ThrowIfNull(selectText);
            return BindLocalized(control, property, selector, source =>
            {
                var (key, fallback) = selectText(source);
                return key is { } text ? control.Element.AttachedLanguage?.Resolve(text, null, fallback) ?? fallback : fallback;
            }, "");
        }

        /// <summary>Binds an optional string to an optional translation key and a literal supplied by the current model.</summary>
        public UiControl<TControl, TData> BindOptionalLocalizedText<TSource>(UiProperty<string?> property,
            Expression<Func<TData, TSource>> selector, Func<TSource, (UiTextKey? Key, string? Fallback)> selectText)
        {
            ArgumentNullException.ThrowIfNull(selectText);
            return BindLocalized(control, property, selector, source =>
            {
                var (key, fallback) = selectText(source);
                return key is { } text ? control.Element.AttachedLanguage?.Resolve(text, null, fallback) ?? fallback : fallback;
            }, fallback: null);
        }

        /// <summary>Binds to the current context and applies a fallback while attached with a null context.</summary>
        public UiControl<TControl, TData> Bind<TValue>(UiProperty<TValue> property, Expression<Func<TData, TValue>> selector,
            TValue fallback)
        {
            ElementExtensions.BindContext(control.Element, property, control.Context, selector, twoWay: false,
                fallback: () => fallback);
            return control;
        }

        /// <summary>Binds a computed value to the current context and the listed property notifications.</summary>
        public UiControl<TControl, TData> BindComputed<TValue>(UiProperty<TValue> property, Func<TData?, TValue> select,
            params string[] dependencies)
        {
            control.Element.BindComputed(property, control.Context, select, dependencies);
            return control;
        }

        /// <summary>Binds bidirectionally to the view's current context.</summary>
        public UiControl<TControl, TData> BindTwoWay<TValue>(UiProperty<TValue> property, Expression<Func<TData, TValue>> selector) =>
            control.BindTwoWay(property, control.Context, selector);

        /// <summary>Binds a projected value from the view's current context.</summary>
        public UiControl<TControl, TData> Bind<TSourceValue, TValue>(UiProperty<TValue> property,
            Expression<Func<TData, TSourceValue>> selector, Func<TSourceValue, TValue> convert)
        {
            control.Element.Bind(property, control.Context, selector, convert);
            return control;
        }

        /// <summary>Binds a projected value and applies a fallback while attached with a null context.</summary>
        public UiControl<TControl, TData> Bind<TSourceValue, TValue>(UiProperty<TValue> property,
            Expression<Func<TData, TSourceValue>> selector, Func<TSourceValue, TValue> convert, TValue fallback)
        {
            ArgumentNullException.ThrowIfNull(convert);
            ElementExtensions.BindContext(control.Element, property, control.Context, selector, twoWay: false,
                convert, fallback: () => fallback);
            return control;
        }

        /// <summary>Binds bidirectionally through a value converter over the view's current context.</summary>
        public UiControl<TControl, TData> BindTwoWay<TSourceValue, TValue>(UiProperty<TValue> property,
            Expression<Func<TData, TSourceValue>> selector, ITwoWayValueConverter<TSourceValue, TValue> converter)
        {
            control.Element.BindTwoWay(property, control.Context, selector, converter);
            return control;
        }

        /// <summary>Observes notifications from the current context for the control's attachment lifetime.</summary>
        public UiControl<TControl, TData> ObservePropertyChanged(PropertyChangedEventHandler handler, Action? synchronize = null)
        {
            control.Element.ObservePropertyChanged(control.Context, handler, synchronize);
            return control;
        }

        /// <summary>Observes the current context with an explicit initial synchronization timing.</summary>
        public UiControl<TControl, TData> ObservePropertyChanged(PropertyChangedEventHandler handler, Action? synchronize,
            UiSynchronization timing)
        {
            control.Element.ObservePropertyChanged(control.Context, handler, synchronize, timing);
            return control;
        }
    }

    extension<TControl, TData>(UiControl<TControl, TData> control) where TControl : Text
    {
        /// <summary>Shortens the drawn single line with an ellipsis when it exceeds the padded bounds.</summary>
        public UiControl<TControl, TData> Ellipsis(bool value = true) =>
            control.SetValue(global::TrueMoon.Argentis.Text.EllipsisProperty, value);

        /// <summary>Centers the drawn single line vertically with a stable baseline.</summary>
        public UiControl<TControl, TData> CenterTextVertically(bool value = true) =>
            control.SetValue(global::TrueMoon.Argentis.Text.CenterTextVerticallyProperty, value);

        /// <summary>Enables or disables wrapping at Unicode text element boundaries.</summary>
        public UiControl<TControl, TData> Wrap(bool value = true) =>
            control.SetValue(global::TrueMoon.Argentis.Text.WrapProperty, value);

        /// <summary>Sets the extra spacing per wrapped line.</summary>
        public UiControl<TControl, TData> LineSpacing(float value) =>
            control.SetValue(global::TrueMoon.Argentis.Text.LineSpacingProperty, value);

        /// <summary>Sets a text value.</summary>
        public UiControl<TControl, TData> Value(string value)
        {
            control.Element.Value = value;
            return control;
        }

        /// <summary>Sets text that follows the language of the attached window.</summary>
        public UiControl<TControl, TData> LocalizedValue(UiTextKey key)
        {
            LocalizedPropertyBinding.Bind(control.Element, global::TrueMoon.Argentis.Text.ValueProperty, key);
            return control;
        }
    }

    extension<TControl, TData>(UiControl<TControl, TData> control)
        where TControl : Text where TData : class, INotifyPropertyChanged
    {
        /// <summary>Binds text from the view's current context.</summary>
        public UiControl<TControl, TData> BindText(Expression<Func<TData, string>> selector) =>
            control.Bind(global::TrueMoon.Argentis.Text.ValueProperty, selector);

        /// <summary>Displays a named message using arguments projected from a property of the current view model.</summary>
        public UiControl<TControl, TData> BindMessage<TSource>(UiTextKey key, Expression<Func<TData, TSource>> selector,
            Func<TSource, IReadOnlyDictionary<string, object?>> arguments)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key.Name, nameof(key));
            ArgumentNullException.ThrowIfNull(arguments);
            return BindLocalized(control, global::TrueMoon.Argentis.Text.ValueProperty, selector,
                value => control.Element.AttachedLanguage?.Resolve(key, count: null, arguments: arguments(value)) ??
                    UiLanguage.Placeholder(key), "");
        }

        /// <summary>Displays a localized plural message using a quantity from the current view model.</summary>
        public UiControl<TControl, TData> BindText(UiTextKey key, Expression<Func<TData, decimal>> quantity)
        {
            LocalizedPropertyBinding.Bind(control.Element, global::TrueMoon.Argentis.Text.ValueProperty, key, plural: true);
            return control.Bind(LocalizedPropertyBinding.Quantity, quantity,
                static value => (LocalizedPropertyBinding.Count?)new LocalizedPropertyBinding.Count(value, value.Scale), fallback: null);
        }

        /// <summary>Binds text built by a converter from a property of the view's current context.</summary>
        public UiControl<TControl, TData> BindText<TSourceValue>(Expression<Func<TData, TSourceValue>> selector,
            Func<TSourceValue, string> convert) =>
            control.Bind(global::TrueMoon.Argentis.Text.ValueProperty, selector, convert);

        /// <summary>Binds text built by a converter and displays a fallback while the context is null.</summary>
        public UiControl<TControl, TData> BindText<TSourceValue>(Expression<Func<TData, TSourceValue>> selector,
            Func<TSourceValue, string> convert, string fallback) =>
            control.Bind(global::TrueMoon.Argentis.Text.ValueProperty, selector, convert, fallback);
    }

    extension<TControl, TData>(UiControl<TControl, TData> control) where TControl : ElementList
    {
        /// <summary>Adds a batch of child elements in paint order.</summary>
        /// <remarks>Validates every child before adopting any. Attachment notifications run after the entire batch is adopted.</remarks>
        /// <param name="children">The unowned children to add.</param>
        /// <returns>The same control with its data context.</returns>
        /// <seealso cref="ElementExtensions.WithChildren{T}(T, Element[])"/>
        public UiControl<TControl, TData> WithChildren(params Element[] children)
        {
            control.Element.WithChildren(children);
            return control;
        }

        /// <summary>Binds children to an observable collection.</summary>
        public UiControl<TControl, TData> BindItems<TItem>(ObservableCollection<TItem> items, Func<TItem, Element> factory)
            where TItem : class
        {
            control.Element.BindItems(items, factory);
            return control;
        }

        /// <summary>Binds children to a read-only observable collection.</summary>
        public UiControl<TControl, TData> BindItems<TItem>(ReadOnlyObservableCollection<TItem> items, Func<TItem, Element> factory)
            where TItem : class
        {
            control.Element.BindItems(items, factory);
            return control;
        }

        /// <summary>Binds children to a stable key of every item; a list that does not notify synchronizes through <c>RefreshItems</c>.</summary>
        public UiControl<TControl, TData> BindItems<TItem, TKey>(IReadOnlyList<TItem> items, Func<TItem, Element> factory,
            Func<TItem, TKey> keySelector, Action<Element, TItem>? rebind = null)
            where TItem : class where TKey : notnull
        {
            control.Element.BindItems(items, factory, keySelector, rebind);
            return control;
        }

        /// <summary>Binds keyed children to a list property of an explicit, replaceable data context.</summary>
        /// <remarks>The source must notify when its list changes. The binding releases its subscriptions on detach.</remarks>
        public UiControl<TControl, TData> BindItems<TSource, TItem, TKey>(IDataContext<TSource> context,
            Expression<Func<TSource, IReadOnlyList<TItem>?>> selector, Func<TItem, Element> factory,
            Func<TItem, TKey> keySelector, bool blockInputUntilUpdated = false, Action<Element, TItem>? rebind = null)
            where TSource : class, INotifyPropertyChanged where TItem : class where TKey : notnull
        {
            ArgumentNullException.ThrowIfNull(context);
            new UiControl<TControl, TSource>(control.Element, context)
                .BindItems(selector, factory, keySelector, blockInputUntilUpdated, rebind);
            return control;
        }
    }

    extension<TControl, TData>(UiControl<TControl, TData> control)
        where TControl : ElementList where TData : class, INotifyPropertyChanged
    {
        /// <summary>Binds keyed children to a list property of the current data context.</summary>
        /// <remarks>The source must notify when the property or its items change. A null context or list is empty.</remarks>
        public UiControl<TControl, TData> BindItems<TItem, TKey>(Expression<Func<TData, IReadOnlyList<TItem>?>> selector,
            Func<TItem, Element> factory, Func<TItem, TKey> keySelector, Action<Element, TItem>? rebind = null)
            where TItem : class where TKey : notnull =>
            control.BindItems(selector, static items => items, factory, keySelector, rebind);

        /// <summary>Binds keyed children and optionally blocks the list's input while its presented items are out of date.</summary>
        /// <remarks>A retained row keeps focus. Detaching the list ends the block and the next attachment reads the current source.</remarks>
        public UiControl<TControl, TData> BindItems<TItem, TKey>(Expression<Func<TData, IReadOnlyList<TItem>?>> selector,
            Func<TItem, Element> factory, Func<TItem, TKey> keySelector, bool blockInputUntilUpdated,
            Action<Element, TItem>? rebind = null)
            where TItem : class where TKey : notnull =>
            control.BindItems(selector, static items => items, factory, keySelector, blockInputUntilUpdated, rebind);

        /// <summary>Binds keyed children to items projected from a property of the current data context.</summary>
        /// <remarks>The source must notify when the property or its items change. A null context or projected list is empty.</remarks>
        public UiControl<TControl, TData> BindItems<TSource, TItem, TKey>(Expression<Func<TData, TSource>> selector,
            Func<TSource, IReadOnlyList<TItem>?> convert, Func<TItem, Element> factory,
            Func<TItem, TKey> keySelector, Action<Element, TItem>? rebind = null)
            where TItem : class where TKey : notnull =>
            control.BindItems(selector, convert, factory, keySelector, false, rebind);

        /// <summary>Binds projected keyed children and optionally blocks the list's input until the projection is presented.</summary>
        public UiControl<TControl, TData> BindItems<TSource, TItem, TKey>(Expression<Func<TData, TSource>> selector,
            Func<TSource, IReadOnlyList<TItem>?> convert, Func<TItem, Element> factory,
            Func<TItem, TKey> keySelector, bool blockInputUntilUpdated, Action<Element, TItem>? rebind = null)
            where TItem : class where TKey : notnull
        {
            ArgumentNullException.ThrowIfNull(factory);
            ArgumentNullException.ThrowIfNull(keySelector);
            var source = ContextItemsSource<TData, TItem>.Create(control.Context, selector, convert);
            var element = control.Element;
            var binding = new CollectionBinding<TItem, TKey>(element, source, null, factory, keySelector, null, rebind,
                blockInputUntilUpdated);
            IDisposable? observation = null;
            try
            {
                observation = source.Observe(element, binding.Refresh);
                element.Own(binding);
                element.Own(observation);
            }
            catch
            {
                try { observation?.Dispose(); }
                finally { binding.Dispose(); }
                throw;
            }
            return control;
        }
    }

    extension<TData>(UiControl<Grid, TData> grid)
    {
        /// <summary>Replaces the row definitions from a specification such as <c>"Auto, 1*, 96"</c>.</summary>
        public UiControl<Grid, TData> WithRows(string specification)
        {
            grid.Element.SetRows(specification);
            return grid;
        }

        /// <summary>Replaces the column definitions from a specification such as <c>"Auto, 1*, 96"</c>.</summary>
        public UiControl<Grid, TData> WithColumns(string specification)
        {
            grid.Element.SetColumns(specification);
            return grid;
        }

        /// <summary>Replaces the row definitions with typed lengths.</summary>
        public UiControl<Grid, TData> WithRows(GridLength[] lengths)
        {
            grid.Element.SetRows(lengths);
            return grid;
        }

        /// <summary>Replaces the column definitions with typed lengths.</summary>
        public UiControl<Grid, TData> WithColumns(GridLength[] lengths)
        {
            grid.Element.SetColumns(lengths);
            return grid;
        }

        /// <summary>Sets the distance between rows in logical pixels.</summary>
        public UiControl<Grid, TData> RowSpacing(float spacing) => grid.SetValue(global::TrueMoon.Argentis.Layout.Grid.RowSpacingProperty, spacing);

        /// <summary>Sets the distance between columns in logical pixels.</summary>
        public UiControl<Grid, TData> ColumnSpacing(float spacing) => grid.SetValue(global::TrueMoon.Argentis.Layout.Grid.ColumnSpacingProperty, spacing);

        /// <summary>Places a child in one cell. The placement is validated before the child enters the tree.</summary>
        public UiControl<Grid, TData> Cell(int row, int column, Element child)
        {
            grid.Element.Cell(row, column, child);
            return grid;
        }

        /// <summary>Places a child over a span of cells. The placement is validated before the child enters the tree.</summary>
        public UiControl<Grid, TData> Cell(int row, int column, int rowSpan, int columnSpan, Element child)
        {
            grid.Element.Cell(row, column, rowSpan, columnSpan, child);
            return grid;
        }
    }

    extension<TControl, TData>(UiControl<TControl, TData> control) where TControl : VirtualizingStack
    {
        /// <summary>Binds a window of rows to stable keys; rows outside the scroll viewport do not exist.</summary>
        public UiControl<TControl, TData> BindVirtualizedItems<TItem, TKey>(IReadOnlyList<TItem> items,
            Func<TItem, Element> factory, Func<TItem, TKey> keySelector, Action<Element, TItem>? rebind = null)
            where TItem : class where TKey : notnull
        {
            control.Element.BindVirtualizedItems(items, factory, keySelector, rebind);
            return control;
        }
    }

    extension<TControl, TData>(UiControl<TControl, TData> control) where TControl : ContentControl
    {
        /// <summary>Adopts the supplied content.</summary>
        public UiControl<TControl, TData> Content(Element? child)
        {
            control.Element.SetContent(child);
            return control;
        }
    }

    extension<TControl, TData>(UiControl<TControl, TData> control)
        where TControl : RevealPanel where TData : class, INotifyPropertyChanged
    {
        /// <summary>Binds the reveal state, using the initial context before attachment and closing for a missing context.</summary>
        public UiControl<TControl, TData> BindIsOpen(Expression<Func<TData, bool>> selector)
        {
            ElementExtensions.BindContext(control.Element, RevealPanel.IsOpenProperty, control.Context, selector,
                twoWay: false, fallback: static () => false, initializeDetached: true);
            return control;
        }
    }

    extension<TControl, TData>(UiControl<TControl, TData> control) where TControl : Button
    {
        /// <summary>Registers a click handler for the control's lifetime.</summary>
        public UiControl<TControl, TData> OnClick(Action action)
        {
            control.Element.OnClick(action);
            return control;
        }

        /// <summary>Connects a stable command.</summary>
        public UiControl<TControl, TData> WithCommand(IUiCommand command)
        {
            control.Element.WithCommand(command);
            return control;
        }

        /// <summary>Switches between light and dark in the session containing this button.</summary>
        public UiControl<TControl, TData> WithThemeToggle() =>
            control.WithCommand(new ThemeToggleCommand(control.Element));

        /// <summary>Selects a language for the attached window by activating the button or pressing its optional window shortcut.</summary>
        public UiControl<TControl, TData> WithLanguage(string cultureName, UiKeyGesture? shortcut = null)
        {
            var culture = UiLocalizationCatalog.GetCulture(cultureName);
            var command = new SelectLanguageCommand(control.Element, culture.Name);
            control.WithCommand(command);
            if (shortcut is { } gesture)
                WindowShortcuts.Add(control.Element, gesture, command.AsShortcut, closeMenus: false);
            return control;
        }

        /// <summary>Connects a command selected from an explicit context.</summary>
        public UiControl<TControl, TData> WithCommand<TSource>(IDataContext<TSource> context, Func<TSource, IUiCommand?> selector)
            where TSource : class
        {
            control.Element.WithCommand(context, selector);
            return control;
        }
    }

    extension<TControl, TData>(UiControl<TControl, TData> control) where TControl : Element where TData : class
    {
        /// <summary>Copies text from the current data context on Ctrl+C while this control has keyboard focus.</summary>
        /// <remarks>Built-in input and <c>OnInput</c> take precedence. A null model or text leaves the key unhandled.</remarks>
        public UiControl<TControl, TData> WithClipboardCopy(Func<TData, string?> selectText)
        {
            ArgumentNullException.ThrowIfNull(selectText);
            var context = control.Context;
            return control.SetValue(InputHandlers.ClipboardCopy, () => context.DataContext is { } data ? selectText(data) : null);
        }

        /// <summary>Handles routed input with the current data context, which may be null.</summary>
        public UiControl<TControl, TData> OnInput(Func<UiInput, IInputContext, TData?, bool> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);
            var context = control.Context;
            return control.OnInput((input, services) => handler(input, services, context.DataContext));
        }

        /// <summary>Handles window input with the current data context, which may be null.</summary>
        public UiControl<TControl, TData> OnWindowInput(Func<UiInput, IInputContext, TData?, bool> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);
            var context = control.Context;
            return control.OnWindowInput((input, services) => handler(input, services, context.DataContext));
        }

        /// <summary>Declares a key-down shortcut for the attached window, even without keyboard focus.</summary>
        /// <remarks>Declare each gesture once per element. A null action leaves menus and routing alone.
        /// A selected action runs after the requested menu dismissal and reports whether it consumed the key.</remarks>
        public UiControl<TControl, TData> WithWindowShortcut(UiKeyGesture gesture, Func<TData, Func<bool>?> selectAction,
            bool closeMenus = false)
        {
            ArgumentNullException.ThrowIfNull(selectAction);
            var context = control.Context;
            WindowShortcuts.Add(control.Element, gesture, () => context.DataContext is { } data ? selectAction(data) : null,
                closeMenus);
            return control;
        }

        /// <summary>Resolves a focus-scoped shortcut from the current view model on each matching key-down.</summary>
        public UiControl<TControl, TData> WithFocusShortcut(UiKeyGesture gesture, Func<TData, IUiCommand?> selector)
        {
            ArgumentNullException.ThrowIfNull(selector);
            var context = control.Context;
            FocusShortcuts.Add(control.Element, gesture, () => context.DataContext is { } data ? selector(data) : null);
            return control;
        }

        /// <summary>Resolves a focus-scoped command from the current view model after unhandled local key-down routing.</summary>
        public UiControl<TControl, TData> WithFocusShortcutAfterInput(UiKeyGesture gesture, Func<TData, IUiCommand?> selector) =>
            control.WithFocusShortcutAfterInput(gesture, selector, consumeWhenDisabled: false);

        /// <summary>Resolves the current command after local input, optionally consuming its key while disabled.</summary>
        /// <remarks>A missing model or command leaves the gesture available to other focus scopes.</remarks>
        public UiControl<TControl, TData> WithFocusShortcutAfterInput(UiKeyGesture gesture, Func<TData, IUiCommand?> selector,
            bool consumeWhenDisabled)
        {
            ArgumentNullException.ThrowIfNull(selector);
            var context = control.Context;
            FocusShortcuts.Add(control.Element, gesture, () => context.DataContext is { } data ? selector(data) : null,
                afterInput: true, consumeWhenDisabled: consumeWhenDisabled);
            return control;
        }
    }

    extension<TControl, TData>(UiControl<TControl, TData> control) where TControl : Button where TData : class
    {
        /// <summary>Connects a command selected from the view's current context.</summary>
        public UiControl<TControl, TData> WithCommand(Func<TData, IUiCommand?> selector)
        {
            control.Element.WithCommand(control.Context, selector);
            return control;
        }
    }

    /// <summary>Adds a typed styling role while retaining the build context.</summary>
    public static UiControl<TControl, TData> WithRole<TControl, TData, TElement>(
        this UiControl<TControl, TData> control, ViewStyleRole<TElement> role)
        where TControl : TElement where TElement : Element
    {
        control.Element.WithRole(role);
        return control;
    }
}
