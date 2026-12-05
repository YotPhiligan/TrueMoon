# TrueMoon.Aether.Editor.Tooling

Optional full Editor workflow over `TrueMoon.Aether.Tooling` and `TrueMoon.Aether.Editor.UI`.
Headless Tooling and Runtime + UI consumers do not need this package.

Call `UseAetherEditor` / `UseConfiguredAetherEditor` from the consumer App using
`TrueMoon.Aether.Editor.Tooling`; Views/styles and presentation data are in
`TrueMoon.Aether.Editor.UI` and its semantic subnamespaces. The optional standard
window uses `UseAetherEditorWindow` / `UseConfiguredAetherEditorWindow`.
Existing typed options, exact schema instances/keys, factory overrides and
open/edit/save/build/play/stop/Save-Discard-Cancel behavior are retained.

The standard `IFactory<IEditorMainWindow, EditorMainWindowArguments>` and the
header callback still receive their existing arguments. Before attachment, use
`EditorMainWindow.EditorView`, not `Window.Child`, to reach the editor and
its overlay host. The window adopts that same editor at attachment; wrapper
style failures now surface during attachment instead of factory creation.

From `1.2612.3.16-alpha`, the standalone window owns an
`IEditorMainWindowViewModel`. The standard window factory resolves
`IEditorDocuments` and uses it to create the model for the window caption and
accessible description. Direct window constructors take this model, and the
retained `EditorView` still uses the model's `EditorModel`.

Concrete project/document/inspector/hierarchy/status/diagnostic ViewModels implement
UI-owned presentation ports without exposing Tooling types to Views. The App owns
models and command/session services. Views borrow them and own their subscriptions
and child controls. Embedded hosts own View/UI, call `EditorSession.Present` after
presentation and drain before context release. On first presentation,
`EditorSession` creates the viewport controller through DI and transfers ownership
to that viewport. Disposing the viewport releases its controller.
Selection/camera/draft/history ownership and stale-generation fences remain in adapters.

From `1.2612.3.5-alpha`, `UseAetherEditor` supplies one `EditorDocumentService`
for path prompts, pending save decisions and document commands. The document
view model reads and edits that shared state. Header factories pass the service
through `IEditorDocuments`, and status bar factories pass it directly as the
document service. Custom Tooling compositions register the shared service before
`UseAetherEditorHeader` or `UseAetherEditorStatusBar`.
Direct status bar callers use
`EditorStatusBarViewModel(workspace, simulation, documentService, inspector)`.

From `1.2612.3.6-alpha`, `UseAetherEditorEditing` registers the shared
`EditorSceneEditing` service. It owns the active draft and invokes document
history and committed-scene preview. The inspector model borrows the service,
and the status bar constructor takes `IEditorEditPreview` as its last argument.
For standalone composition, create one `EditorSceneEditing` and pass it to the
status bar and to `new EditorInspectorViewModel(editing)`. The caller owns the
service. The existing inspector constructors still create a standalone owner.

From `1.2612.3.7-alpha`, `UseAetherEditorHierarchy` takes `EditorWorkspace`,
`EditorDocumentCommands` and `EditorSceneEditing`. Tree and viewport selection
update the workspace, which notifies the hierarchy and scene editing service.
For standalone composition, pass the same editing service to
`EditorHierarchyViewModel(workspace, commands, editing)` and the inspector.
The older hierarchy constructor also accepts an inspector model and borrows
its editing service.

From `1.2612.3.10-alpha`, `EditorSession.Present` publishes project, document
and runtime state on the UI owner. The root model projects the published state,
and the hierarchy observes selection, draft and document admission changes.
Direct callers of `EditorViewModel.Refresh` use the same publication path.

From `1.2612.3.12-alpha`, `EditorViewportController` takes the shared
`EditorSceneEditing` service as its fifth constructor argument. The App factory
passes the same editing service used by the inspector. Direct camera and picking
consumers can pass `null` for this argument.

From `1.2612.3.4-alpha`, `UseAetherEditorStatusBar` takes its workspace state
from the shared `EditorWorkspace` and routes runtime cancellation through
`IEditorSimulation`. Applications using `UseAetherEditor` receive both services
from its standard registration.

`UseAetherEditorDiagnostics` retains one App-owned concrete model and an
overrideable `IFactory<IEditorDiagnosticsView>`. The factory hands the model
and registered style to a parent-owned console without a second DI lifetime
registration for the presentation interface.

From `1.2612.3.14-alpha`, this registration also provides the shared
`IEditorDiagnosticsVisibility` service. The header model takes this service
for its diagnostics menu item. The editor toolbar binds to
`IEditorViewModel.ToggleDiagnosticsCommand`. When constructing an `EditorView`
with a diagnostics console, pass its view factory. The console model observes
the same visibility service and uses it to close the panel.

For imported models, register `UseAetherModelSourceCapture()` before Editor. Attach
the selected generations and their exact frozen render payload to the open document
with `SceneDocumentSession.SelectModelImportsAsync`. The status popup shows source
freshness per selected model. Building from the document checks each source before
compilation. The published build chooser opens the immutable artifact as before.
Register `UseAetherModelImport()` before Editor and attach `SceneModelReimportSettings`
to each selection that should offer a reimport button. It carries the existing
ledger, trusted worker deployment, scratch directory and project publisher. The
document command replaces that model's frozen resources once publication succeeds.
With `UseAetherSceneModelSelectionPersistence()` registered before Editor, opening
a scene restores its saved model selection and source statuses. Projects choose
whether to reconnect the reimport action through the trusted settings factory.
With `UseAetherProjectModelCatalog()` enabled, the status panel offers **Project
models**. Its checkboxes update the resource selection for the active scene.
Models come from the authoring pipeline's project registrations.

The default document factory adds project catalogs for Material, Texture and
Mesh. Texture source capture requires Windows x64 and a trusted project-relative
opaque PNG. Creating or replacing named Mesh geometry requires a published
model from `UseAetherProjectModelCatalog()`. Reopening and building detached
assets do not need their live source files. A custom document factory is not
replaced and does not implicitly get these editing panels.

The standard GPU Edit Preview resolves committed mesh/material/texture assets
without Build or Game.Logic. This uses Windows x64 Vulkan production and
OpenGL presentation and requires a matching runtime host with
`UseAetherSurfaceRendering`. A distinct preview transfer is negotiated for mesh
content; the primitive Preview and game `LoadScene`/`SceneWorld` paths are unchanged.

This replaces the previous `TrueMoon.Aether.Editor` package. Update PackageReferences
and namespaces and rebuild matching hosts/games/artifacts/captures together. No facade
or type forwarding is supplied; scene/project/frame/checkpoint formats stay
unchanged. Mod loading/hot replacement is a later architecture stage.
