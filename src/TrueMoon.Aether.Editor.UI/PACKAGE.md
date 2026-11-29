# TrueMoon.Aether.Editor.UI

Independent Editor views, data, styles and presentation ports over Runtime and Alloy.Hosting.
This package has no Tooling/compiler/project dependency.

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
and use the header model for commands and caption data. The direct constructors
and command accessors remain available. The menu and command identities belong
to the model supplied at header creation.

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
