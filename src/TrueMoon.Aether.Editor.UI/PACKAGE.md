# TrueMoon.Aether.Editor.UI

The standard editor window registers `EditorUiResources.WindowLocalization`
for the menu disclosure button, File menu, and Save button. Hosts can use
`resources.UseLocalization(EditorUiResources.WindowLocalization)` or compose
their own catalog from `UiTextResources.Framework`, `EditorUiResources.Localization`
and their application's translations. `IUiSession.Language` selects the window
language. The standard catalog starts in Russian and includes English. An open File menu updates
its existing rows when the language changes. The editor's «Вид» menu offers
«Русский» and «English» for the current window.

`EditorView` no longer exposes `Header` or `IEditorView.SetHeader`. Window hosts
compose the header in `WindowTitleBar` and select document controls when creating
the editor. With `EditorViewOptions.CompactHeader` enabled, Ctrl+S asks for a path for a new document
and Ctrl+Shift+S asks for a path for the copy. The inline document panel uses its
current path input for both shortcuts. The active save dialog takes precedence.

Starting with `1.2612.4.31-alpha`, rebuild direct callers against
`EditorView(model, style, options)`. Set each panel source in `EditorViewOptions`.
Use `EditorPanelSource<TView>.Registered` to select the session's catalog
registration, or construct the source with an explicit `IFactory<TView>`.
The editor tree owns the panel products and creates them when preparing content.
Omit options to use the standalone toolbar, built-in explorer and status text.

Starting with `1.2612.4.37-alpha`, read the standalone toolbar and fallback
inspector hint from a semantic snapshot by `editor.toolbar` and
`editor.inspector.hint`. These IDs replace the generated `EditorView.Toolbar`
and `EditorView.InspectorHint` properties for presence and layout checks.

Read the diagnostic console from a semantic snapshot by `editor.diagnostics`.
Use `IEditorDiagnosticsViewModel` for its state and commands. The console is
composed through `EditorViewOptions.Diagnostics`.

Use semantic IDs to locate the composed editor panels after attachment.
The standard panel roots use `editor.document.tools`, `editor.transform`,
`editor.inspector`, `editor.status`, and `editor.hierarchy`. The two island
containers use `editor.hierarchy.island` and `editor.inspector.island`.
The inspector caption and error use `editor.inspector.selection` and
`editor.inspector.error`. The fallback property panel uses `editor.properties`.
Find a fallback explorer row with `UiSemanticId.Create("editor.scene.entity", id)`.
The overlay root uses `editor.overlays`. For manual popup operations, use
`OverlayHost.FindFor(owner)` from an attached control. The editor host still
receives the viewport through `IEditorView.Canvas`.

The built-in editor layout and row styles use internal generated role tokens.
The former public style-role getters on `EditorView` have been removed.

The inspector uses internal generated style tokens. Section, stack, row,
action, and metadata tokens are inferred from the composition. The other
formerly public tokens are declared with `[ViewRole<T>]` in `EditorInspectorViewStyle`
and keep their original element types. The inspector's public role getters
have been removed.

Independent Editor views, data, styles and presentation ports over Runtime and Alloy.Hosting.
This package has no Tooling/compiler/project dependency.

Applications can implement `IEditorHeaderViewModel` and pass their own model to
`EditorHeaderView` or provide it through the header model factory. Use
`EditorUiAction` to supply a button label, symbol, hint metadata and an
`IUiCommand`. The model also provides the apply command and handles cancellation
and document shortcuts.

An application implementing `IEditorInspectorViewModel` can construct
`InspectorProperty` and `TransformField` with initial effective values on the
UI owner thread. The constructors initialize a clean draft and accept field
editability and value provenance. Transform values use canonical units,
including radians for rotation.

On `1.2612.2.26-alpha`, rebuild callers of the removed `EditorInspectorView`
properties `Properties`, `Components` and `TransformEditors`. Read component
and field state from `IEditorInspectorViewModel`. Use the inspector semantic
targets for routed input and observations of the live UI.

On `1.2612.2.25-alpha`, rebuild callers of the removed `EditorInspectorView`
properties `DetailsButtons`, `AddButtons` and `RestoreButtons`. Use the
semantic targets `editor.inspector.component.<componentId>.details`,
`editor.inspector.add-component.<typeId>.<schemaVersion>` and
`editor.inspector.component.<componentId>.restore` for routed input.
Inspector field and Transform group reset targets use the `editor.inspector.reset`
and `editor.inspector.reset-group` prefixes.

On `1.2612.2.24-alpha`, `EditorInspectorView.GenericEditors` has been removed.
Rebuild callers of that property and address inspector input through semantic
targets. Existing field and Transform IDs keep their format. Oversized field
addresses use a deterministic hash so every supported schema key fits.

On `1.2612.2.21-alpha`, compact document tools declare `WithDismissal`.
The session routes Escape and outside pointer presses. The unsaved-changes
dialog owns its cancellation action and focus. Rebuild consumers that used
`EditorDocumentView` as a window input observer.

On `1.2612.2.21-alpha`, compact document tools declare `WithDismissal`.
The session routes Escape and outside pointer presses. The unsaved-changes
dialog owns its cancellation action and focus. Rebuild consumers that used
`EditorDocumentView` as a window input observer.

On `1.2612.2.20-alpha`, `EditorHierarchyView` declares its commands with
`WithContextMenu` on the tree. Rebuild consumers that used the hierarchy as
an `IUiFrameParticipant`. The toolbar button and tree gestures open the same
menu through Argentis.

On `1.2612.2.20-alpha`, `EditorHierarchyView` declares its commands with
`WithContextMenu` on the tree. Rebuild consumers that used the hierarchy as
an `IUiFrameParticipant`. The toolbar button and tree gestures open the same
menu through Argentis.

On `1.2612.2.19-alpha`, status details and Edit Preview use the Argentis
modeless popup declaration. Custom status popup factories can declare initial
focus on the returned view with `WithPopupFocus`. Rebuild consumers that used
`EditorStatusBarView` as a frame participant or window input observer. The
overlay host now owns dismissal, cleanup and fallback focus on overflow.

On `1.2612.2.17-alpha`, rebuild consumers of the removed `EditorHeaderView`
properties `RunCommand`, `RuntimeCommands` and `DocumentCommands`. Read commands
through the current `IEditorHeaderViewModel` or activate the named button or
menu item when exercising the UI.

On `1.2612.2.16-alpha`, construct the status bar with its model, style and
popup factory. Rebuild consumers of `EditorStatusBarArguments` and update their
`EditorView` status bar factory to `IFactory<IEditorStatusBarView>`. Place the
status bar under an overlay host in the window tree. Each popup uses the
host found from its trigger at activation.

On `1.2612.2.15-alpha`, construct the header with `new EditorHeaderView(model)`.
Rebuild callers of the removed `EditorHeaderView(model, overlays)` overload.
Place the header in the window tree and let Argentis select its overlay layer
when the menu attaches.

On `1.2612.2.14-alpha`, `EditorHeaderArguments(Window, Title, RequestClose)`
takes a borrowed `Element` that remains in the window when the header is removed.
Rebuild callers of the previous constructor. Pass the title bar or another
stable window element. The factory uses its attachment to dispatch model
notifications and always creates a header with contextual overlay selection.

On `1.2612.2.12-alpha`, `IEditorHeaderView.CloseMenu()` has been removed.
Rebuild consumers of that interface member. Use the window input declaration
with `afterClosingMenus` when a shortcut should dismiss menus before executing.
Use `MenuBar.CloseMenu()` when explicitly closing a particular menu control.

On `1.2612.2.12-alpha`, `IEditorHeaderView.CloseMenu()` has been removed.
Rebuild consumers of that interface member. Use the window input declaration
with `afterClosingMenus` when a shortcut should dismiss menus before executing.
Use `MenuBar.CloseMenu()` when explicitly closing a particular menu control.

On `1.2612.2.11-alpha`, the editor window routes document shortcuts through
`IEditorViewModel.DispatchDocumentShortcut`. Implement this member when a
custom editor model supplies document tools and needs window-wide shortcuts.
The default implementation leaves the input unhandled for models such as the
runtime-only editor.

For `1.2611.29.5-alpha`, rebuild consumers of the document, diagnostics,
hierarchy and status bar model interfaces. Document and hierarchy refresh
belongs to the presentation owner. The Tooling editor session supplies the
active viewport for diagnostic snapshots and exports, including while the
console is closed. Standalone hosts can supply their own value snapshot via
`EditorDiagnosticsViewModel.ObservePresentation`.
Custom hierarchy models supply stable `EntityCommands` for buttons, menus and
shortcuts. Custom status bar models supply a stable `CancelCommand`. Models
notify command subscribers when availability changes.

Use `IAppConfigurationContext.UseAetherEditorUi(PlayerStart, Action<RuntimeOptions>)`
in the consumer App. Prepared artifact/scene and matching runtime identity are explicit.
The module registers one borrowed-runtime session, model, style and `IFactory<IEditorView>`.
Optional `UseAetherEditorUiWindow(fonts)` provides the standard Windows/OpenGL host.
`UseConfiguredAetherEditorUi` binds the exact `RuntimeConfigurationSchemas.Engine`;
`UseConfiguredAetherEditorUiWindow` binds `EditorUiConfigurationSchemas.Window`
(`Editor:RuntimeWindow`) from explicitly registered schemas/sources.

Start/Play/Pause/Step/Stop/Cancel, actual GPU viewport and read-only captured-scene
inspection are available. No source build, project/document IO or game load happens
at registration/idle startup. Build/Replace and authoring panels are unavailable.
The game owns its runtime camera; inspection is not a live World edit API.

Create views through the App factory on the UI owner thread. Parent owns View/controller;
View borrows models/ports. Embedded hosts call `RuntimeEditorSession.Present` only after
actual presentation, and drain Stop before releasing their rendering context. One live
Runtime View presents each App. RuntimeEngine stays App-owned. Mesh Playing retains its
actual render-view fence; stale tickets are not acknowledged.

For full project/document/build/drafts/history/preview capabilities, add the optional
`TrueMoon.Aether.Editor.Tooling` package. Previous `TrueMoon.Aether.Editor` imports/package
require migration and a coherent rebuild; no binary forwarding facade is provided.

In `1.2611.25.9-alpha` the hierarchy panel exposes its layout, overlay host,
action buttons, hint, diagnostic and scroll viewer as generated C# extension
properties. Rebuild consumers and import `TrueMoon.Aether.Editor.UI.Hierarchy`.
The property names are unchanged in source; they are no longer instance getters
for reflection or previously compiled binaries. Read parts after the first
attachment and before disposal; retain a control reference before disposing the
view if you need to inspect its disposal.

In `1.2611.26.5-alpha`, `EditorDocumentView` exposes its retained controls as
generated extension properties. Import `TrueMoon.Aether.Editor.UI.Documents`
and rebuild consumers; these are not CLR instance getters. Look up parts on the
UI owner thread after attachment, and retain a reference for disposal checks.
`ConfirmPath`, `CancelPath` and `DismissTools` exist only in compact mode.
`ScenesRoot` and `Choices` are styling roles, not public parts.
`Commands` was removed: compact actions live in the File menu; standalone
command buttons use semantic IDs such as `editor.document.command.Save`.
The constructor still borrows its model and style and accepts `compactHeader`.
Style failures occur during attachment; the caller disposes an unpublished view.

In `1.2611.26.6-alpha`, `EditorTransformView` builds its form on first attachment.
Rebuild consumers and import `TrueMoon.Aether.Editor.UI.Editing` for the generated
action and status parts. Read `Fields` and named parts only after attachment,
on the UI owner thread. `PreviewActions`, `ShowPreview`, `StopPreview` and
`PreviewStatus` exist only when the form hosts inline preview; use `TryGetPart`
when the mode is not known. `Form`, `Actions` and `History` are no longer public
parts. The public field, label and input style tokens remain unchanged; the
unused `ErrorRole` was removed. A field validation error is rendered by the
input itself. Style failures now surface at attachment.

In `1.2611.26.7-alpha`, `EditorStatusPopupView` prepares its content when an
overlay attaches it. Rebuild consumers for the generated extension parts and
resolve them on the session owner thread while the popup is live. `Body`,
`PreviewActions` and `PreviewDetails` are no longer public parts. A failed
style surfaces at attachment; the popup owner disposes the unpublished root.

In `1.2611.26.8-alpha`, `EditorStatusBarView` also prepares content at attachment.
Rebuild consumers for its generated extension parts and resolve them on the
session owner thread after attach. `EditorView.Status` follows this rule when
backed by the compact status bar. No control registration is needed to host the
status bar's internal layout and controls.

In `1.2611.26.9-alpha`, status text, availability, colors and actions all use
the status model supplied to the factory. Assigning a different `DataContext`
does not retarget the bar or its popup.

In `1.2611.26.10-alpha`, `EditorHeaderView` prepares its tree and style
at attachment. `Menu`, `BrandIcon`, `Caption` and the action buttons are
generated extension properties with the same names and types. Rebuild
consumers, import `TrueMoon.Aether.Editor.UI`, and resolve these parts after
attachment on the UI owner thread. They are no longer instance getters for
reflection or binary callers. Command objects, the window-specific factory
arguments and their ownership are unchanged.

In `1.2611.26.11-alpha`, the header uses `ObserveState` for its borrowed
models. The header and inspector share delayed hover validation. A pending
hint waits for a resize to update layout before it can open.

In `1.2611.28.16-alpha`, the header's `DataContext` is its window-specific
`EditorHeaderViewModel`. It supplies the menu groups, shared commands, caption
and accessible description. The standard Tooling registration constructs a
fresh model per window through `IFactory<IEditorHeaderViewModel, EditorHeaderModelArguments>`.
Rebuild applications that consumed the former `View<IEditorViewModel>` base
and use the header model for commands and caption data.

From `1.2611.29.4-alpha`, the window header model observes the runtime, document
and inspector sources for its lifetime. To use the model without a header,
pass `new EditorHeaderModelArguments(title, requestClose) { Post = uiSession.Post }`
to its factory and dispose the returned model on the UI owner thread. Hosts with
their own UI synchronization context can use the two-argument form on that thread.
Several notifications before the queue runs produce one caption and command refresh.
The standard window header owns its factory-created model. A header constructed
with an existing `IEditorHeaderViewModel` borrows it.

From `1.2612.3.2-alpha`, construct `EditorHeaderViewModel` with an
`IEditorSimulation` as its first argument. The standard Tooling composition
supplies the App's shared service. Standalone header factories supply their own
implementation of that contract and refresh its published availability on the
presentation owner thread. Rebuild direct callers against the new constructor.

From `1.2612.3.5-alpha`, the second argument of `EditorHeaderViewModel` is
`IEditorDocuments`. Hosted headers borrow the App's shared document service for
captions, command availability and save shortcuts. Direct factories supply the
same document interaction used by their document tools.

From `1.2612.3.6-alpha`, the third argument of `EditorHeaderViewModel` is
`IEditorDraftCommands`. It supplies the current scene's draft, Undo and Redo
actions. The standard Tooling factory supplies the service shared with the
inspector and status bar. Direct callers rebuild against the new constructor.

For a caller-owned model, apply the style with
`ViewCreation.Prepare(new EditorHeaderView(model), style)`.
For an owned model and notification queue, use the Tooling registration or
`EditorHeaderViewFactory` with a typed model factory and a style. Each header
owns the model returned by that factory and its window notification queue.

From `1.2611.30.2-alpha`, the header reads its caption, menu, buttons, shortcuts
and theme requests from the current `DataContext`. Replace it on the UI thread.
The header updates the existing menu bar and reuses headings by ID. An open
popup closes when the replacement snapshot is applied, and its commands are
blocked as soon as the context changes. A null context clears the menu and
caption and disables the action buttons and shortcuts. The header borrows
replacement models. The factory-created model and queue are disposed with the
header. View subscriptions are released on detach and disposal.

From `1.2612.2.3-alpha`, `EditorView` handles window document shortcuts through
`OnWindowInput`.
`DispatchDocumentShortcut` has been removed from `EditorHeaderView` and
`IEditorHeaderView`. Rebuild consumers of the former method and send keyboard
input through `IUiSession.HandleInput`.

From `1.2612.2.6-alpha`, the editor header declares menu activity with
`.WithTitleBarActivity()`. The `WindowTitleBar` uses that declaration to keep
the overlay backdrop revealed while the popup takes focus.

From `1.2612.2.6-alpha`, the editor header declares menu activity with
`.WithTitleBarActivity()`. The `WindowTitleBar` uses that declaration to keep
the overlay backdrop revealed while the popup takes focus.

From `1.2611.30.3-alpha`, the editor shell, document panel, standalone Transform
form, status bar and status popup use their current `DataContext` for display
and actions. Change it on the UI owner thread. `EditorMainWindow` forwards its
context to the owned `EditorView`. The status bar passes its current model to
new and open status popups. Popup rows retain their identity by key and suspend
their actions until the replacement snapshot is applied. The Transform form
keeps its action controls and replaces the field subtree when the field list
changes. Replacement models are borrowed and each panel with a separate model
has its own context.

From `1.2611.30.4-alpha`, the standalone Transform form reuses field editors by
key across `DataContext` changes. A retained field immediately shows the new
model's draft and sends edits to that model. Focus stays on the retained editor
while it is enabled. The next tree update moves retained rows and creates or
disposes rows for keys that were added or removed.

From `1.2611.30.5-alpha`, the dynamic inspector retains compatible editors by
component ID and property key across `DataContext` changes. A retained editor
reads the new draft and disconnects its previous property subscriptions before
the queued tree update. An available retained editor keeps focus. Numeric
gestures finish in the previous model before the bindings switch. A field with
an incompatible editor type, nullability or numeric configuration gets a new
editor.

From `1.2611.30.6-alpha`, the inspector's Materials, Textures and Meshes panels
switch field bindings to their current models before the queued tree update.
The same field keeps focus when the selected asset ID matches. If the asset ID
changes, focus moves to the panel header when it is available. Each replacement
disconnects old subscriptions and starts the retained editor with the new
model's draft and a fresh local editing history.

From `1.2611.30.7-alpha`, the Materials, Textures and Meshes catalog lists retain
rows by asset ID across `DataContext` changes. An available retained row keeps
its button and focus through reordering. Selection uses the current catalog
model, and rows for missing IDs are disposed.

In `1.2611.29.1-alpha`, resolve editor factories by interface. An embedded host
passes the created `IEditorView` to `RuntimeEditorSession.Present`; the factory
product is an Argentis View that the host owns. The window can read Canvas and
Overlays before the view attaches. Code inspecting implementation-specific UI
parts can cast the product to `EditorView` when using the default registration.

In `1.2611.26.12-alpha`, `EditorView` builds its layout and configured panels on
first attachment. Only `Canvas`, `Overlays` and `DataContext` are prepared for
host use before attach; the title bar still borrows that same overlay host.
Read nested views, `Commands`, `Entities`, and generated parts on the UI owner
thread after attachment. Rebuild consumers that used the former CLR getters
and import `TrueMoon.Aether.Editor.UI`. `EntityList` is absent with the
hierarchical explorer; `InspectorHint` and `PropertiesPanel` are absent with
the schema-driven inspector. Use `TryGetPart` if the mode is not known.
Factory-product and style errors surface at attachment, which rolls back the
prepared tree. If ownership has not transferred, the caller disposes the root.

In `1.2611.26.13-alpha`, compact `EditorView` no longer creates a standalone
toolbar. `Toolbar` is nullable and `Commands` lists standalone buttons only.
Use `EditorHeaderView.RuntimeCommands` for availability in compact mode and
the visible heading/menu actions for input. Mode-specific `EditorView` parts
such as `EntityList` and `PropertiesPanel` now return null when absent.

In `1.2611.26.14-alpha`, `EditorMainWindow.EditorView`, the initial caption,
and the requested client size still exist before native hosting. The window
owns the early editor draft and adopts it into `Child` on first attachment.
The wrapper style is applied at that point, not when the window factory
returns. Caption updates observe the borrowed document model only while
attached and are coalesced on the current UI session.

In `1.2611.26.16-alpha`, `EditorDiagnosticsView` creates its private console layout
through the Fluent build context, with no intermediate `ContentControl`. Direct
callers of `EditorDiagnosticsView.Create(model, style)` must rebuild and use
`new EditorDiagnosticsView(model, style)`. Models and styles remain borrowed;
part and command contracts are unchanged.

In `1.2611.26.17-alpha`, the diagnostics console updates presentation metadata
on session resize even while following is paused. Structured follow-to-end uses
the next layout instead of requesting an extra frame. The export path takes the
space left by the source and export buttons, rather than a fixed width.
