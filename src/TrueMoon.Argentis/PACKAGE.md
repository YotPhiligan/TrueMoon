# TrueMoon.Argentis

Current delivery profile (CORE8, 2026-11-11): **net11.0 / .NET 11**, built with
SDK 11.0.100 and runtime-async=on. Use matching TrueMoon package versions.
Native UI acceptance is bounded to Windows x64; other OS/RID, AOT/trimming,
performance and release gates require separate evidence. Dated net10 results
below remain historical and do not define the current package target.

On `1.2612.2.21-alpha`, use `WithDismissal(dismiss)` on a visible inline
panel to handle Escape and pointer presses outside the panel. A modal dialog
handles Escape first. An outside press is consumed while the panel is active.
A contained modal keeps the panel open. Use the optional `isActive` and
`canDismiss` predicates when eligibility depends on the current model.

On `1.2612.2.20-alpha`, declare tree actions with
`.WithContextMenu((data, selectedId) => data.MenuActions(selectedId))`.
Right-click selects the visible row under the pointer before asking for
actions. Shift+F10 opens the menu for the selected row when the tree has focus.
The tree uses the outermost available overlay in its window and regains focus
on Escape. A change to selection, model or the optional `contextKey` dismisses
the menu and invalidates its old commands. A toolbar can open the same menu
with `tree.OpenContextMenu(input, button.Bounds)`.

On `1.2612.2.20-alpha`, declare tree actions with
`.WithContextMenu((data, selectedId) => data.MenuActions(selectedId))`.
Right-click selects the visible row under the pointer before asking for
actions. Shift+F10 opens the menu for the selected row when the tree has focus.
The tree uses the outermost available overlay in its window and regains focus
on Escape. A change to selection, model or the optional `contextKey` dismisses
the menu and invalidates its old commands. A toolbar can open the same menu
with `tree.OpenContextMenu(input, button.Bounds)`.

On `1.2612.2.19-alpha`, declare a modeless popup on a button with
`.WithPopup(data => CreateDetails(data), returnFallback: () => fallback)`.
Return a fresh unowned element for each opening. Declare preferred initial
targets on that element with `WithPopupFocus`. The current window's overlay
host owns the popup and repositions it with the trigger. Escape closes it and
restores focus, while Tab and Shift+Tab close it and continue navigation
from the trigger. If the trigger becomes unavailable within its attachment,
the fallback can receive focus. Detaching the trigger invalidates the opening
and releases the popup without restoring focus. If the popup implements the
same typed data context, it follows the button's model while open.

On a `StatusBar`, the runtime uses the bar as the vertical anchor, uses its
details action as the default fallback, and holds the backdrop while the popup
is open. The manual `IOverlayHost.Open` API remains available.

On `1.2612.2.16-alpha`, a popup belongs to the attachment in which it was opened.
The host dismisses it on the next pass if its owner moved to a new attachment.

On `1.2612.2.14-alpha`, use `windowElement.CreateRefreshQueue()` for presentation
refreshes that follow the window attachment. The returned `IUiRefreshQueue`
accepts `Post` from any thread, coalesces pending work, and runs it on the
attached owner thread. Pending work resumes after the next attachment. Create
and dispose the borrowed-window queue on the UI owner thread.

On `1.2612.2.13-alpha`, use `ui.MenuBar().BindGroups(data => data.MenuGroups)`
to select the overlay at attachment. Compose an `OverlayHost` in the window
layout. The nearest ancestor host wins. A menu in window chrome can also use
the host on the `WindowFrame.Content` single-child path. The detached menu
releases its old popup and selects its host again when it attaches.
`ui.MenuBar(overlays, groups)` still selects a specific layer. Custom controls
can borrow `IOverlayHost` with `OverlayHost.FindFor(owner)` while attached.

On `1.2612.2.13-alpha`, use `ui.MenuBar().BindGroups(data => data.MenuGroups)`
to select the overlay at attachment. Compose an `OverlayHost` in the window
layout. The nearest ancestor host wins. A menu in window chrome can also use
the host on the `WindowFrame.Content` single-child path. The detached menu
releases its old popup and selects its host again when it attaches.
`ui.MenuBar(overlays, groups)` still selects a specific layer. Custom controls
can borrow `IOverlayHost` with `OverlayHost.FindFor(owner)` while attached.

On `1.2612.2.12-alpha`, `OnWindowInput(preview, afterClosingMenus: selector)`
runs the preview first. When the preview declines input and the selector returns
an action, the session dismisses expanded or open menu bars in that window before
invoking the action. Popup dismissal uses the stored focus target. If focus was
on a heading of an expanded menu without a popup, it returns to the disclosure
button. Returning null from the selector leaves the menus and input unchanged.

On `1.2612.2.12-alpha`, `OnWindowInput(preview, afterClosingMenus: selector)`
runs the preview first. When the preview declines input and the selector returns
an action, the session dismisses expanded or open menu bars in that window before
invoking the action. Popup dismissal uses the stored focus target. If focus was
on a heading of an expanded menu without a popup, it returns to the disclosure
button. Returning null from the selector leaves the menus and input unchanged.

Themes and new controls use `FontDefaults.Family` (`Segoe UI Variable Text`) at
weight400. `FontDefaults.FallbackFamily` is `Segoe UI`; rendering providers resolve
availability. `FontWeight(600)` selects semibold, and `FontItalic` requests italic
when the family supplies it. Element/style/view-style/theme overrides retain their
usual priority. A renderer configured with an explicit file catalog continues to
use that catalog. Color-theme changes can preserve FontFamily/FontSize/FontWeight/
FontItalic while replacing the palette.

A view can call `RequestFocusAfterLayout(editor, onFocused: static field => field.SelectAll())`
after starting an edit. The session applies queued bindings and layout before focusing the target.
An optional `when` predicate can check that the same item is still being edited. Replacing the
view's data context, detaching the owner or target, transferring focus, or losing window focus
cancels the request. Each tree keeps only the most recent request.

`ScrollViewer.ScrollToEnd()` requests a one-shot scroll on the next arrangement,
using the new content extent and the viewport inside padding. Use
`CancelScrollToEnd()` to drop the request without moving the current offset.
Setting `Offset` explicitly also supersedes the pending request.

Set or bind `ScrollViewer.Follow` to `ScrollFollow.Start` or `ScrollFollow.End`
to follow that edge when the content extent or the panel's inner height changes.
A manual offset is usable between those changes. Set `ScrollFollow.None` (the
default) to keep the current offset, clamped to the available range. Following
an edge runs during layout and does not request frames while the panel is idle.

`VirtualizingStack` inside a `ScrollViewer` realizes only the rows the viewport can show plus
`Buffer` on each side; rows outside the window are not children, so they cost no construction,
measure, arrange or memory. The container still reports the full extent: a realized row keeps the
height it was measured with, a row never realized is assumed to have the average of the measured
ones (`EstimatedRowHeight` before any row has been measured). Bind it with
`BindVirtualizedItems(items, factory, keySelector, rebind)` over any `IReadOnlyList`; with `rebind`
a row that leaves the window is pooled and re-bound to another item, without it rows are created
and disposed on every scroll step. Without a `ScrollViewer` ancestor nothing defines a window, so
every row is realized; rows cannot use `StackBase.Fill`.

`ConditionalContent<TState>` keeps one subtree that follows a typed state. `State` (and `StateProperty`
for a binding) accepts the state; the factory builds the branch or returns null to leave the slot empty.
A state equal to the installed one keeps the branch, so focus, drafts and selection survive a no-change
sync; call `Refresh()` to re-read the source while the state stays equal. The replaced branch is disposed
by the slot — callers must not call `SetContent` on it — and rebuilds are queued on the dispatcher of the
current attachment, so a refresh queued before detach never applies after reattach. Measured with UIA4.5:
a repeated equal request costs 0 µs and 24 bytes instead of a full branch rebuild
(`docs/alloy/PERFORMANCE_BASELINE.md#uia45-conditional-slot-2026-11-27`).

Application-facing Views can implement their own `IView<TModel>` interface.
`IViewModel` extends `INotifyPropertyChanged`; `ViewModel` implements it.
`View<TData>` still accepts ordinary data. With an Alloy Hosting catalog,
`ui.View<TView>()` creates a child by interface, `ui.Content(model)` uses the
exact declared model contract, and `ui.BindContent(data => data.Selected)`
follows selection and context changes. The slot retains the child for the same
model reference, releases it for null, and reports factory or attachment
failure without replacing sibling content. The View tree never owns the model.

`NumberBox.AdjustmentEnabled` opts into Up/Down stepping and pointer dragging on
its prefix or geometric marker. Configure NumericKind, Step and inclusive bounds;
invalid/nonfinite/overflow values are rejected without coercion or clamping.
Integer arithmetic and finite integer bounds retain exact Int64 precision. Shift
multiplies the step by10, Control divides by10 (integer minimum1); drag snapshots
modifiers and uses4logical pixels per step. Text editing still accepts partial drafts.
CanAdjust is a borrowed admission callback; IsGestureCurrent fences an active
gesture's application identity. Release retains the draft, CancelGesture restores
its exact initial string, and external/context changes interrupt without rollback.
GestureStarted/GestureEnded report capture lifecycle; no outcome commits application
data. Capture is released before terminal callbacks, including callback failures.
Dispose clears callbacks and ends owned interaction; it never owns the data model.


`PropertyEditorRow` composes a retained label, value editor and optional accessory.
Its preferred value width can be capped or fill available space; narrow layouts
move the label above the editor. `ShowEmpty` presents an explicit absent value
without clearing/replacing the owned editor. Null/validation/commit semantics stay
with the consumer. `RichTextEditor.MinimumContentHeight` and `MaximumContentHeight`
bound automatic content measurement separately from explicit Height/MinHeight;
defaults preserve the existing available-space behavior. `CheckBox.IsReadOnly`
retains focus but suppresses toggle/Click activation. Its actual indicator uses
the shared state outline and semantic palette; OnEditorAccent colors its check.


Compact numeric authoring uses `NumberBox.Editor` (a retained TextBox holding a
string draft) and `NumberBox.Prefix`. `Vector3Editor` owns three NumberBoxes in
equal columns, moving its shared Label above them when space is limited; optional
diagnostics can be appended to FirstCell/SecondCell/ThirdCell. Neither control
parses or commits engine values. The consumer supplies validation and transactions.
`ColorRole` selects a themed editor/axis accent and is inherited by composite
parts. `IsModified` indicates a pending edit; `HasError`, focus, hover and enabled
state select themed outlines. Explicit BorderColor overrides retain their usual
priority; error/edit markers and the independent focus ring remain visible.
Theme carries dark/light Number/Text/Boolean/Reference and AxisX/Y/Z tokens plus
Modified/BorderHover. Replacing a palette or style preserves existing editor state.


Backend-independent retained UI controls, property bindings, layout and input
contracts for TrueMoon Alloy. Requires .NET 11. Alpha API.

```xml
<PackageReference Include="TrueMoon.Argentis" Version="YOUR_VERSION" />
```

The package attaches the matching Argentis source generator at compile time for
both direct and transitive package references. It generates named parts, style
roles and Hosting view factories. Remove any manual `Analyzer` reference; the
package already selects one matching copy. The analyzer is not a runtime dependency.
Set `<EnableArgentisGenerator>false</EnableArgentisGenerator>` to opt out in
projects that do not use generated APIs. Source projects using `ProjectReference`
instead of NuGet still attach the generator as a project analyzer.

`NamedOptional("Part")` generates a nullable property for a part that is not
present in every composition. `Named("Part")` still requires the named part.

Named parts come from every recognized content declaration: an inline `Content(...)` tree in a
constructor, `DeclareContent(...)`, an owner method that returns the content in one step,
`SetContent(...)` inside `OnContentPrepared`, and the `factory` callback of
`ConditionalContent<TState>`. The generator recognizes explicit construction and target-typed
`new(...)`, along with the `BuildSubtree` callback in those content locations. A branch part
named with `NamedOptional` is optional by composition, so its generated property is nullable;
`Named` inside a branch stays required. A `Content`-shaped call the generator cannot read is
reported as ARG022 instead of silently yielding no parts. A part whose type derives from `View`
gets a generated typed property too; within that child subtree the child view's own scope keeps
name lookup. Reading a generated part through `GetRequiredPart`/`TryGetPart` warns as ARG023 —
screens use the generated properties.

Within a typed view, use the protected `BuildSubtree(ui => ...)` to compose a dynamic branch
with the current session factories and the view's data context. Call it during initial content
preparation or while attached. The callback has its own build context. The caller transfers the
returned detached tree to its container, such as `ConditionalContent<TState>`.

**Migrating view content (`1.2611.27.12-alpha`, breaking).** `View` no longer derives from
`ContentControl`. It declares its own single content slot — `Child`, `Children`, `SetContent` — with the same
ownership rules as other content hosts (validation preserves the tree, the detached subtree stays caller
owned). Consequences for existing code: `element is ContentControl host` no longer matches a view, the fluent
`Content(element)` extension for content hosts does not apply to a view (declare `Content(...)` in the
constructor, or call `SetContent(...)`), and `ContentControl`-typed fields or parameters cannot hold a view.
`ContentControl` itself, `Border`, `ScrollViewer`, `SplitView` and `ConditionalContent` are unchanged. The
part index, duplicate-name check and scoped style now live on the view itself; the view keeps its single
content declaration, and the separate per-view scope object is gone (32 bytes less per view node).

Use `ui.Adopt(control)` inside deferred `Content(...)` when a host needs a
specific control before attachment. The control must be live, detached and
unparented; the build takes ownership and applies the same tree and rollback
rules as `ui.Create(...)`. In a derived View, register early controls with
`OwnDraft(control)` first. The View disposes untransferred drafts; only its own
build can adopt those drafts.

Argentis defines element trees and controls, including the rich-text document/
editing model. Controls own their input and layout, not their painters. Argentis
does not depend on a DI provider, renderer, native window or App bootstrap.
A visual application also needs a compatible Alloy renderer and host; `TrueMoon.Alloy.Hosting` provides
optional App/window integration.

**Migrating custom drawing (`1.2611.25.7-alpha`, breaking).** Remove the
`Presentation` override, its descriptor and any painter factory from the element.
Move drawing to an external presenter or static drawing operation. Register it in
the application that renders the tree, not in the element constructor.
Structural nodes require no registration. Subclasses inherit the nearest *stock*
painting, never a user registration for their parent. Declare
`p.Require<MyControl>()` in the application catalog if a missing exact registration
must raise an error instead. Presenters read prepared geometry; do not retain a
node, traverse its children, or change input
state. `IAfterChildrenPresenter<T>` adds an optional overlay phase.

Pass `configurePresenters: p => ...` to `IUiSessionFactory.ForBackend` with explicit dispatch options;
use `p.RegisterIconButton(factory)` for the standard icon and
`p.Register<MyControl, MyState>(capture, factory)` for your control. The registry
creates the presenter on first use and disposes it with the session. The independent
`AlloyPackageConsumer` presenter screen exercises both registrations with raster
pixel and routed input checks.

For hosted sessions pass the same registration method to `options.ConfigurePresenters`.
For a DI-backed presenter, register `IFactory<IElementPresenter<MyState>>` with the
app and call `options.UsePresenterFactory<MyControl, MyState>(capture)`. The factory
is resolved at composition, not while drawing a node. Duplicate exact registrations
are rejected.

`Window` / `Window<TData>` are standalone root components with the same content,
bindings and scoped styles as View. Construction allocates no native resources.
The typed form implements `IView<TData>` and borrows its data; it derives from
`Window`, so window factories and styles can share the non-generic root contract.

```csharp
using TrueMoon.Argentis;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis.Windows;

public sealed class SettingsWindow : Window<SettingsViewModel>
{
    public SettingsWindow(SettingsViewModel data, IViewStyle<SettingsWindow> style)
    {
        this.WithTitle("Settings").WithClientSize(800, 600);
        Content(data, ui => ui.TextBox().BindValueTwoWay(model => model.Name).Element);
        this.WithViewStyle(style);
    }
}
```

`TitleProperty` and `ClientSizeProperty` support normal bindings/style precedence.
Requested client dimensions are whole logical pixels in [1,32768]; device/platform
limits may be narrower. Inherited Width/Height affect content layout only.
`State`, `IsActive` and `ActualClientSize` are observed host state; native resize
does not overwrite the requested size. `HostStateChanged` runs on the UI owner.
`Minimize`, `Maximize`, `Restore` and `RequestCloseAsync` require a connected host.
`Closing` callbacks may veto Application/Native close; Shutdown drains all callbacks
and ignores vetoes. Cancellation cancels a caller's wait, not an accepted close.

Use Hosting's `UsePresentation<SettingsWindow>` with an injected
`IFactory<SettingsWindow>`. The window owns the returned component/content, while
data/style/controller remain borrowed. A Window must be the presentation root.
Custom hosts use `AttachHost(IWindowController)` and its exclusive
`WindowHostConnection` on the UI owner, publish observations, snapshot callbacks
for their close coordinator and disconnect before tree disposal. No automatic
Show/modal/multi-window service or native resource ownership is implied.

When importing both Argentis and Silk windowing, qualify the native static
factory as `Silk.NET.Windowing.Window.Create(...)` to distinguish the two types.

Author screens as `View<TData>` with Fluent composition and explicit bindings.
Data may be a plain model; observable presentation models derive from `ViewModel`,
which derives from `Bindable` and reuses its `INotifyPropertyChanged` implementation.
Use `Bindable` directly for observable data that is not a view model. Both classes
live in `TrueMoon.Argentis` and keep state/actions independent of controls and themes.

```csharp
using TrueMoon.Argentis;

public sealed class SettingsViewModel : ViewModel
{
    private string _name = "";
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }
}
```

`SetProperty` uses the default equality comparer, returns whether the field changed,
and raises `PropertyChanged` after committing a new value. `CallerMemberName` supplies
the property name; pass it explicitly when updating from a helper or refresh method.
Use `OnPropertyChanged(nameof(ComputedProperty))` for dependent properties; null or
empty names notify all properties. Observer exceptions propagate after the update.
Notifications are synchronous on the caller's thread; models retain their existing
synchronization and lifetime policy. A disposable model can release current observers
with `ClearPropertyChangedSubscribers()` after its own cleanup. `ViewModel` adds no
automatic dependency ownership. Bindings still accept any `INotifyPropertyChanged`.

A binding may project the selected source value instead of assigning it directly. The one-way
overloads take `Func<TSourceValue, TValue>`; the two-way overloads take
`ITwoWayValueConverter<TSourceValue, TValue>`, whose `Convert` builds the UI value and whose
`TryConvertBack(value, out sourceValue, out error)` accepts the UI value back.

For a one-way Fluent binding, pass an explicit `fallback` to replace the
displayed value while the attached view's data context is null. For example,
`.Bind(Text.ValueProperty, data => data.Caption, fallback: "")` clears the
caption. Projected bindings also accept a fallback, including an explicit
null for nullable properties. Omitting the fallback retains the last value.

For a one-way Fluent binding, pass an explicit `fallback` to replace the
displayed value while the attached view's data context is null. For example,
`.Bind(Text.ValueProperty, data => data.Caption, fallback: "")` clears the
caption. Projected bindings also accept a fallback, including an explicit
null for nullable properties. Omitting the fallback retains the last value.

```csharp
using TrueMoon.Argentis;
using TrueMoon.Argentis.Bindings;

public sealed class TemperatureSetting : Bindable
{
    private double _celsius = 20;
    public double Celsius { get => _celsius; set => SetProperty(ref _celsius, value); }
}

label.Bind(Text.ValueProperty, setting, x => x.Celsius, c => $"{c:0.#} °C");
editor.BindTwoWay(TextBox.ValueProperty, setting, x => x.Celsius, new CelsiusText());
```

A rejected back conversion keeps the user's draft in the control, never writes the source and
reports the reason through `UiProperties.HasError` and `UiProperties.ErrorMessage`. Ownership of that
error state is recorded per binding, so it survives a reconnect or a context replacement: recovery
restores exactly the error state the element had before the failure, and a message a consumer wrote
while the failure was visible is left to its owner. A throwing `Convert` leaves the UI value unchanged
and surfaces the exception through the owning update.
The selector stays a direct public readable/writable property —
for a two-way binding, of exactly the converter's source type and without an `init`-only setter.

Separate appearance into `IViewStyle<TView>.Configure(IViewStyleBuilder<TView>)`.
Declare `Root()`, `Part(view => view.Header)` or `Role(sharedTypedRole)` rules, then
apply/replace/remove them with `view.WithViewStyle(style)` / `WithViewStyle(null)`.
Rules expose typed `Set(UiProperty<T>, value)` and theme-dependent values, along
with helpers for spacing, text and colors. `element.WithRole(role)` preserves its
concrete type and styles later-added controls within the same view boundary.

In an inline `Content(...)` tree, use `ui.Text("0").WithRole(CounterViewRoles.Count)`
in `CounterView` and `styles.Role(CounterViewRoles.Count)` in its style. The
experimental inference generates an internal `ViewStyleRole<Text>` token from the
receiver type, without an attribute or string lookup. Repeat uses must infer the
same control type.

For roles used only outside inline content, declare `[ViewRole<Text>("Count")]`
on a top-level, non-generic `partial` class implementing `IViewStyle<TView>`.
Use the generated token (`CounterStyle.Count`) in the tree and `styles.Role(Count)`
inside the style. Dynamic controls can reuse either token, and matching is always
by token identity. Manual `ViewStyleRole<TElement>` tokens need no analyzer.

Precedence is local/binding, direct element Style, view style, Theme, default.
Later matching rules override earlier ones. Nested views have their own boundary,
including their root. Part selectors require live controls already in the owning
view; dynamic collections use shared `ViewStyleRole<TElement>` identity tokens.
Theme/style changes preserve the existing tree and input state; invalid values
leave the previous theme/layer in place. Builders become immutable after Configure.
Use pure theme callbacks and stateless style declarations; they must not retain
view instances or run application actions. Explicit DataContext rebinding remains
the author's responsibility. View creation/factories and model lifetimes belong
to the host; a view borrows its injected model/style and owns its controls/bindings.

`Named("Part")` in inline `Content(...)` infers the declared control type.
It supports non-generic nested controls accessible from the generated
extension class. A part whose type is only assembly-accessible generates
an `internal` property; existing public control types remain public on
public views. Use a public factory return type for a public part contract.

Custom single-line text controls can call `Text.FitSingleLine` from
`ArrangeCore`. It uses the selected font, keeps a complete UTF-16 surrogate
pair, and returns just the ellipsis when it fits but no prefix does.

For standard single-line text, use `ui.Text(value).Ellipsis().CenterTextVertically()`.
`Ellipsis()` fits the drawn string to the arranged content width while
preserving `Value`. `CenterTextVertically()` uses the selected font's ink
metrics for a fixed sample, giving strings in the same font a stable baseline.
Either option can be enabled on its own. Wrapped labels keep their line layout.

Use `ui.Text(value).Wrap().LineSpacing(2)` for a label that measures and paints
the same line breaks. Wrapping is opt-in, preserves empty lines and breaks at
Unicode text element boundaries. Width limits such as `MaxWidth` are applied
before wrapping. A single text element wider than the available space remains
whole. Custom presenters can read `WrappedLines` and `WrappedLineHeight` from
the last measure pass. The styled `ITextLayoutService.Measure(ReadOnlySpan<char>, …)`
overload forwards to the existing string overload by default. Skia measures the
range directly.

Declare a pointer hint with `ui.Button("Save").Tooltip("Save the document name")`.
The session samples `Theme.TooltipDelay` on entry, wakes the host at the deadline
and draws the hint above the content. Keyboard focus stays with the current
editor. Leaving the control or detaching it cancels both pending and visible
hints. A menu takes priority. `Tooltip` is independent of `AccessibleName`.
Set `DisabledTooltip` to explain why an action is unavailable. The displayed
text follows the control's effective enabled state, including its ancestors.
Bind `UiProperties.TooltipContext` on a container when its retained controls
describe a changing selection. A different value cancels a pending or visible
hint in that subtree. The next hover starts the theme delay again.
`TooltipText` remains an obsolete alias of `Tooltip` for existing consumers.
An explicit `OverlayHost.RegisterTooltips` registration overrides the stock
hint within its scope.

On a dialog container, declare `.WithDialogFocus(() => cancelButton, cancelAction)`
and bind its visibility to the model. The session focuses the initial control when
the dialog opens, cycles Tab and Shift+Tab through eligible descendants, and sends
Escape to the declared action. When the dialog closes, the previous control regains
focus if available. An optional third argument selects a fallback. A later explicit
focus change takes precedence. For a modeless path prompt, `.WithFocusOnShow(() => pathInput)`
focuses the available field and preserves normal keyboard routing.

On a retained container of editable rows, declare `.WithFocusRecovery(() => addButton)`
and give each focusable field a stable `SemanticId`. After a tree update the session
restores keyboard focus to the field with that ID in the same scope, even when the
control was recreated. Removing the field transfers focus to the available fallback.
Pass a second selector such as `() => selectedAssetId` when the same field can edit
different records. A change of record selects the fallback. Detaching the scope or
losing window focus cancels recovery.

`UiKeyGesture` matches normalized key-down input by key, Control and Shift
and formats the same declaration for display.

Declare `.WithFocusShortcut(new(UiKey.S, Control: true), data => data.Save)`
on the container that owns the shortcut. A fixed `IUiCommand` also works.
After input preview, the session checks the focused element and its ancestors up
to the active modal boundary. The nearest available command handles the key-down
before the focused control. Each scope may declare multiple distinct gestures.

Use `ui.OverlayHost(content)` to compose the popup layer. `ui.MenuBar()` resolves
its host from the attached tree. For explicit routing, `ui.MenuBar(overlays, groups)`
accepts `IOverlayHost` and uses the session's `IFactory<MenuBar, MenuBarArguments>`.
It copies the ordered groups and borrows the host in the same tree. Rebuild callers
of the explicit overload against the interface signature.

`ui.Icon(UiSymbol.Stop)` creates a passive icon. The stock presenter centers
the glyph in the padded bounds and fits it to the available space.
Set `Icon.IconSizeProperty` for the preferred glyph size and use the standard
layout properties for the enclosing area.

`ui.Icon(UiSymbol.Stop)` creates a passive icon. The stock presenter centers
the glyph in the padded bounds and fits it to the available space.
Set `Icon.IconSizeProperty` for the preferred glyph size and use the standard
layout properties for the enclosing area.

On a menu in custom title bar content, `.WithTitleBarActivity()` keeps the
overlay title bar revealed while the menu is expanded or its popup is open.
The backdrop can collapse after the menu closes and both pointer and focus
leave the title bar.

On a menu in custom title bar content, `.WithTitleBarActivity()` keeps the
overlay title bar revealed while the menu is expanded or its popup is open.
The backdrop can collapse after the menu closes and both pointer and focus
leave the title bar.

Use `.BindGroups(model, data => data.MenuGroups)` for a model that publishes
a new read-only snapshot and raises `PropertyChanged`. The binding applies
the latest snapshot on the UI owner thread. `MenuBar.SetGroups` retains
headings by ID. Changing the active group closes its popup and restores focus
to the menu button. Changes in other groups preserve the open popup and focus.

From `1.2611.30.2-alpha`, use `.BindGroups(data => data.MenuGroups)` within typed
view content to follow the current notifying `DataContext`. Replacing the
context closes the open popup when the new snapshot is applied and restores
focus to the menu button if it is enabled. Commands from the previous popup
cannot run after replacement. A null context or an empty group snapshot leaves
the menu button disabled.

`TrueMoon.Argentis.Input.Gestures` provides standard `UiKeyGesture` values
for editing and saving. Use the same gesture for shortcut registration and
menu labels, for example `.WithFocusShortcut(Gestures.Undo, data => data.Undo)`.
`Gestures.Redo` is Ctrl+Y and `Gestures.RedoAlternate` is Ctrl+Shift+Z.

`TrueMoon.Argentis.Input.Gestures` provides standard `UiKeyGesture` values
for editing and saving. Use the same gesture for shortcut registration and
menu labels, for example `.WithFocusShortcut(Gestures.Undo, data => data.Undo)`.
`Gestures.Redo` is Ctrl+Y and `Gestures.RedoAlternate` is Ctrl+Shift+Z.

Declare `.OnInput((input, context, data) => ...)` on a control to handle events
that reach it through routed input. The control's built-in handler gets the
event first, and `true` stops further routing. For an explicit key gesture,
use `WithFocusShortcut`, which runs before ordinary routing.

Declare `.OnWindowInput((input, context, data) => ...)` for preview input from
the containing session, including keyboard input with no focused control. The
handler runs while the element is attached, visible and enabled for input. The
session handles modal Tab and Escape first and completes cleanup on focus loss
or pointer leave. Typed handlers read the current data context, which may be
null. Both declarations also accept a two-argument handler for controls that
do not use a model.

Declare `.OnInput((input, context, data) => ...)` on a control to handle events
that reach it through routed input. The control's built-in handler gets the
event first, and `true` stops further routing. For an explicit key gesture,
use `WithFocusShortcut`, which runs before ordinary routing.

Declare `.OnWindowInput((input, context, data) => ...)` for preview input from
the containing session, including keyboard input with no focused control. The
handler runs while the element is attached, visible and enabled for input. The
session handles modal Tab and Escape first and completes cleanup on focus loss
or pointer leave. Typed handlers read the current data context, which may be
null. Both declarations also accept a two-argument handler for controls that
do not use a model.

Use `MenuAction.ToggleTheme("view.theme", "Switch theme")` for the standard
light/dark action. The attached menu row supplies the session's theme manager.
The declaration can be shared across windows. Activate it through a menu row
to select the session and perform normal popup dismissal and focus return.

Use `MenuAction.ToggleTheme("view.theme", "Switch theme")` for the standard
light/dark action. The attached menu row supplies the session's theme manager.
The declaration can be shared across windows. Activate it through a menu row
to select the session and perform normal popup dismissal and focus return.

Use `MenuAction.ToggleTheme("view.theme", "Switch theme")` for the standard
light/dark action. The attached menu row supplies the session's theme manager.
The declaration can be shared across windows. Activate it through a menu row
to select the session and perform normal popup dismissal and focus return.

`TreeView.SetItems(source, describe)` projects typed data into immutable
`TreeItem` rows. An optional `TreeRowDetail` supplies a nonnegative count
that the stock presenter draws in its own trailing slot when it fits.
Selection, expansion, reordering and label bounds use the stable row ID.
Snapshots no longer have a fixed item-count limit. The control retains the
whole snapshot and measures expanded rows, so a very large expanded tree
still needs a caller-appropriate workload budget.

Use `this.ObserveState(refresh, model, otherModel)` to read the latest state of
stable borrowed models. It synchronizes on each attachment and merges bursts
into one pending owner-thread callback per subscription. Work from an ended
attachment is dropped. Use `ObservePropertyChanged` when each notification matters.
When initial synchronization mutates children, pass `UiSynchronization.AfterTreeChange`
(`TrueMoon.Argentis.Bindings`) to queue it for the current attachment. The default
is still inline. Queued synchronization does not run for a replaced context.

`DeferredTreeSync<TRequest>` owns one deferred structural pass for an owner element. `Request(request)`
ignores a value equal to `none`, otherwise folds requests through `combine`; the first one posts a single
run through the owner's attachment dispatcher, so the pass runs at the session's queue drain.
`BlocksInput(subtrees)` declares the subtrees that `BlockInput()` blocks. `BlockInput()` applies blocking
immediately, before any request. The pass releases the block in `finally`, but only when its callback did not
open and arm a newer window; a rejected dispatch (queue capacity, closed session) rolls the window back and
releases the block too, so a screen never keeps input blocked for a pass that will not run. Any attachment
change closes the window, drops the queued work and releases the block; a detached owner synchronizes inline,
which is what lets a view present its first context during content preparation. The callback runs outside a
tree change, so structural edits there are allowed.

`WindowTitleBar.SetHeader` validates a candidate before replacing the old
tree. Attachment observers see the committed header; observer failures
propagate without rolling back the replacement. A detached old header is
caller-owned.

`DelayedHoverHint` shares delay and target validation between controls.
Defer placement while `IInputContext.HasPendingLayout` is true, then
compare against the current hit and ancestor clips. Keep content, styling
and overlay ownership in the calling view.

For implementation details local to a view, use `ui.Create(factory)` or
`ui.Create(factory, arguments)` with a typed `IFactory`. The builder borrows
the factory, tracks the returned draft and applies the same rollback and
ownership checks as for session factories. The session registry is unchanged.

Use `.OnActivated((button, input) => ...)` when a routed button action needs
to open a popup or move focus. The input context is borrowed for that call;
do not retain it. Ordinary `Click`/`.OnClick(...)` and commands require no
input context. Subclasses overriding `Button.Activate()` must now override
`Activate(IInputContext context)` and forward the context if calling the base.

Tree mutation and resource ownership follow the UI owner thread. Rich-text
shaping/painting is provided by the rendering adapter; the control model alone
does not supply IME, accessibility or complete Unicode/emoji platform support.

Both `WithChildren(...)` overloads, on an element or a contextual control, add children
as one batch in paint order. If validation rejects a child, none of the batch is adopted.
Attachment observers run after all children are adopted. If an observer throws,
the error propagates after notification without undoing the adoption.

Source, supported scope and ownership documentation:
[TrueMoon repository](https://github.com/YotPhiligan/TrueMoon).

TextBox keeps the full measured font line height. For compact fixed heights, effective
vertical padding gives way to the line while preserving the top/bottom ratio; the
vertical clip stays inside the border rather than inside padding. Horizontal padding
and validation-badge exclusion remain in effect. Natural height still includes the
configured padding. A field physically shorter than its font remains bounded by its
outer rectangle; text is not scaled down.

Set `TextBox.UndoLimit` to a positive number (up to 1000) to retain local text edits
and their selections. The focused field handles Ctrl+Z, Ctrl+Y and Ctrl+Shift+Z
even when its history is empty or the field is read-only. The default of zero
leaves these shortcuts available to its parent. A change to the value from a binding
or detachment clears the history. Call `ClearHistory()` when reusing the field for
a different document that can have the same text.

Set `TextBox.UseShapedText = true` to share a single shaped line between drawing,
line height, caret placement and hit testing. A renderer that implements rich
text layout and drawing supplies shaping and the configured font fallback. The
plain-text path is the default and also serves renderers without rich text layout.

Validation presentation: bind HasError and ErrorMessage on TextBox/RichTextEditor
or NumberBox. A solid Theme.Error square at the right edge spans the field height;
Theme.OnError supplies the contrasting centered symbol. Narrow fields clip the badge.
ValidationIconBounds denotes the whole colored tooltip target. Text/caret/selection
and the focus ring stop before it; rich auto-height wrapping includes its width.
NumberBox.Editor inherits parent validation after local/element/view style overrides.
The existing explicit NumberBox.Editor validation bindings also remain supported.
With an OverlayHost in the tree, hover for500ms shows the exact
message in a wrapped/scrollable tooltip without changing focus/selection. Model
validation, draft storage and commit policy stay with the consumer.

Element.Shadow accepts immutable BoxShadow(sigma,offsetX,offsetY,color); local null
disables it. MenuPopup uses Theme.MenuShadow, while semantic panel View styles can
set UiProperties.Shadow from Theme.PanelShadow. Layout-only containers stay plain.
Shadows change painting only, outside own bounds inside ancestor clips, including
subtree opacity. Legacy contexts without IShadowDrawingContext omit the effect.

## Resizable panes

`SplitView` owns two retained pane hosts and a focusable divider. Horizontal
places panes left/right; Vertical places them above/below. Nest splits for
navigation, workspace, inspector and timeline layouts.

```csharp
var split = new SplitView(navigation, workspace) { FirstPaneSize = 220 };
split.FirstPane.MinWidth = 140;
split.FirstPane.MaxWidth = 400;
split.SecondPane.MinWidth = 240;
split.Divider.AccessibleName = "Navigation width";
```

FirstPaneSize is a preferred logical size (NaN = half); bind it with
FirstPaneSizeProperty when the application owns persistence. Host resize clamps
ActualFirstPaneSize without overwriting the preference. Axis Min/Max on the pane
hosts constrain allocation; insufficient space compresses minima proportionally,
while finite maxima leave trailing space. Content must be distinct and unowned;
SetContent transfers detached old content to the caller without disposal.

Primary drag captures the divider; release completes the UI preference. Escape,
focus/capture loss, hide/disable/detach/dispose or geometry changes cancel.
External preference updates interrupt without rollback. Tab, axis arrows, Shift
for tenfold steps and Home/End work without a pointer. Theme and resize retain
children, drafts and selection; there are no timers, file IO or idle redraw.
Collapse, docking, cursor shapes and OS accessibility are outside v1. Style
Divider.Background/Foreground with local properties or a typed View style;
colors default to semantic theme states.

## Grid layout (UIA4.12 stage A)

`Grid` places children on rows and columns: `Layout/Grid.cs`, `Layout/GridTrack.cs` and
`Layout/GridLength.cs`. It emits cell rectangles only — `Margin`, `Padding`, `Min`/`Max`,
`Width`/`Height` and alignment stay in `Element.Measure`/`Arrange`.

Track lengths are `GridLength.Auto`, `GridLength.Star(share)` or `GridLength.Pixel(extent)`, or a
specification such as `SetColumns("Auto, 1*, 96")`. Tracks carry `Minimum` and `Maximum`, and an
invalid length, share, bound or specification fails before the tree changes. Placement uses the
attached properties `Grid.RowProperty`, `Grid.ColumnProperty`, `Grid.RowSpanProperty`,
`Grid.ColumnSpanProperty`, `Grid.RowSpacingProperty` and `Grid.ColumnSpacingProperty`; the fluent
`.Cell(row, column, child)` and `.Cell(row, column, rowSpan, columnSpan, child)` write the same
attached values, so a style, a binding or a later rewrite addresses the same placement. Changing the
placement of an attached child moves it without rebuilding the grid.

Resolution runs columns first, then rows: `Auto` takes the largest single-cell request and then grows
for a span, `Pixel` keeps its extent, and `Star` shares what the other tracks leave, proportionally to
its share and inside its bounds. There is no iterate-to-convergence loop — a third measure pass covers
only cells that span rows or sit in a starred row. A `Star` track on an open-ended axis (the scroll
axis of `ScrollViewer`) stays at its track minimum, so scrolling content declares `Auto` tracks. When
one axis is too small, starred tracks fall back to their minimum first and `Auto`/`Pixel` tracks do not
shrink: content overflows the grid instead of being clipped. Overlapping cells are allowed and paint in
child order, like `Panel`.

`GridTrack.SharedSizeGroup` opts an `Auto` track into a case-sensitive group in the nearest
`SharedSizeScope`. Use `ui.SharedSizeScope(child)` for a Fluent subtree. Each group uses the
largest natural extent in the scope, with one bounded repeat measure when sizes disagree.
Nested scopes are independent. Group names stay on one axis per scope. Missing scopes, mixed axes
and conflicting track bounds are reported during layout. Group choices require Auto tracks.
The grouped pass freezes natural group sizes for both axes before remeasuring. In a wrapping row,
a shared column may change its natural height during that repeat, while the shared row keeps the
agreed size. Prefer small independently measured forms for shared groups. Large or virtualized
forms can use explicit track widths to keep their layout to one pass. The 512-cell comparison is
in [PERFORMANCE_BASELINE](../docs/alloy/PERFORMANCE_BASELINE.md#uia412d-shared-size-2026-11-28).
