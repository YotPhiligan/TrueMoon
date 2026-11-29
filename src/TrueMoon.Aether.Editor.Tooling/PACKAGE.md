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

Concrete project/document/inspector/hierarchy/status/diagnostic ViewModels implement
UI-owned presentation ports without exposing Tooling types to Views. App owns models
and command/session services once; Views borrow them and own their subscriptions,
child controls and factory-created viewport controllers. Embedded hosts own View/UI,
call `EditorSession.Present` after presentation and drain before context release.
Selection/camera/draft/history ownership and stale-generation fences remain in adapters.

`UseAetherEditorDiagnostics` retains one App-owned concrete model and an
overrideable `IFactory<IEditorDiagnosticsView>`. The factory hands the model
and registered style to a parent-owned console without a second DI lifetime
registration for the presentation interface.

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
