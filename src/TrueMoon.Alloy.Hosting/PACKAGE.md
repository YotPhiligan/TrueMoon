# TrueMoon.Alloy.Hosting

Current delivery profile (CORE8, 2026-11-11): **net11.0 / .NET 11**, built with
SDK 11.0.100 and runtime-async=on. Use matching TrueMoon package versions.
Native UI acceptance is bounded to Windows x64; other OS/RID, AOT/trimming,
performance and release gates require separate evidence. Dated net10 results
below remain historical and do not define the current package target.

Controls use the square Dark/Light style by default. `Button.Tone` selects
Neutral/Accent/Positive/Danger; `HasError`, `TextBox.IsReadOnly`, inside borders
and keyboard focus share semantic theme tokens. `session.SetTheme(Theme.Light)`
preserves editor/selection/scroll state. Local properties override Style, then Theme.
For the built-in window frame, set `window.Appearance = new WindowAppearance
{ Decorated = false }` and `window.Chrome = new WindowChromeOptions { NativeDrag =
true }`. The host composes the title, window buttons and resize grip; normal windows
keep system decorations. `TitleBarFactory` overrides this composition;
`UseDefaultWindowFrame=false` leaves a caller-composed root untouched. Default close
uses the existing cancellable asynchronous close coordinator.

## Compose a view by interface or model

Register an application contract such as `ISummaryView : IView<ISummaryModel>`,
where `ISummaryModel : IViewModel`. The implementation is a normal
`View<ISummaryModel>` which implements `ISummaryView`.

```csharp
services
    .View<ISummaryView, SummaryView>(options => options
        .With<SummaryStyle>()
        .With<ISummaryModel, SummaryModel>())
    .ViewFor<ISummaryView, ISummaryModel>();
```

This publishes `IFactory<ISummaryView>` and `IFactory<ISummaryView, ISummaryModel>`,
not an `ISummaryView` service. `With<…, …>()` creates one App-owned default model
unless the model interface is already registered. `ViewFor` publishes the exact
model mapping; it takes a pre-registered explicit argument factory when present.
Supply an explicit no-argument factory with `ViewFactory<TView>(...)` when the
composition root selects constructor arguments itself.

Hosted sessions support `ui.View<ISummaryView>()` for a default child,
`ui.Content(summary)` for a specific borrowed model, and
`ui.BindContent(data => data.SelectedSummary)` for a replaceable slot. A View is
owned by its parent or session, not by the model. A child from `ui.View<TView>()`
fits into the layout directly; its `.Contract` exposes only the operations
declared by the application interface. Use `ui.View(factory, arguments)` for
exceptional per-window arguments and `UsePresentation<TView>(...)` for a root
contract.

For **one-time direct injection**, use `InjectView<TView>(instance)` and accept
the interface in the generated parent constructor. Compose it with
`ui.AdoptView(child)` in deferred `Content`. Neither container disposes the
borrowed registration; its owner transfers it once or disposes it if no parent
takes it. A failed parent constructor disposes the accepted instance. A child
must not be added to a tree inside the parent constructor.

## Concrete factories and plain data

For an ordinary view, register `.View<MyView>()` or `.View<MyView, MyStyle>()` and
call `UsePresentation<MyView>(configure)`. This resolves `IFactory<MyView>` on the
UI owner thread, not `MyView` as a service. The Argentis analyzer generates the
constructor calls. Ordinary dependencies, including interfaces, resolve by their
declared parameter type. A concrete `View` constructor parameter is created by
the registered `IFactory<TChild>` before the parent constructor runs; register
the child with `.View<TChild>()` or supply its factory explicitly. Unadopted
children are disposed if construction fails or the parent is disposed first.
Use an explicit factory parameter for lazy or repeated creation.

Closed registrations choose the activating constructor at build time: the single longest
public constructor, or the one marked `[ViewConstructor]`. More than one longest without the
mark is ARG024 rather than a silent pick, and a marked constructor that is not public or is
duplicated fails with ARG020. The same build checks the registration graph of the
compilation: every concrete `View` constructor parameter needs its own `.View<TChild>()`
(ARG025), and every service parameter needs `Singleton<>()`, `Transient<>()` or
`Instance<>()` (ARG026). Missing registrations surface as compile errors instead of a
runtime exception at window creation.

Both overloads apply a DI-registered `IViewStyle<MyView>`
if present; the second registers a default singleton style if not already registered.
An error resolving the style fails creation before the view constructor runs.

Use `.ViewWithArgs<RowView, Item>()` to generate `IFactory<RowView, Item>`.
Pass `rows.Create` to `BindItems`; DI does not resolve the `Item` value.
Exactly one parameter of the selected longest public constructor must match
`Item` (`ARG021` otherwise). The other parameters and an optional DI-registered
`IViewStyle<RowView>` follow the ordinary activation rules.

For a custom control, register `IFactory<MyControl>` in DI and call
`options.UseControlFactory<MyControl>()` in `UseAlloy` or `UsePresentation`.
Use `UseControlFactory<MyControl, MyArguments>()` with
`IFactory<MyControl, MyArguments>` for `ui.Create<MyControl, MyArguments>(args)`.
These bindings take precedence for their exact keys in hosted sessions.
Other keys go to the existing application registry (or the stock registry).
The registry is not changed; DI owns the factories and the UI tree owns controls.

Without the analyzer, register `IFactory<MyView>` explicitly or use
`context.UsePresentation(resolver => new MyView(resolver.Resolve<MyModel>()), configure)`.
The window owns the returned root. Session/lifecycle facades borrow their target,
avoiding multiple provider-owned disposable aliases.
Renderer/window settings are snapshotted during registration. Return a fresh,
detached root; null/disposed/parented/attached roots fault startup without disposing
another owner's tree. Factory exceptions remain observable through Completion.

The root may be an Argentis `Window` / `Window<TData>`. Use the same
`UsePresentation<TWindow>` with an explicit `IFactory<TWindow>`.
The effective `Title` and `ClientSize` available before attachment take precedence
over `SilkUiWindowOptions.Title`/`Width`/`Height`, including the component defaults.
Set required startup values in the constructor or through factory arguments.
Hosting validates this initial size against `Chrome.MinimumSize`/`MaximumSize`
before native allocation. Deferred `Content(...)`, attach-time bindings, and
deferred view styles cannot supply or correct these initial values. Values already
effective before attach, including eager styles, still participate. Other native
and backend settings remain host configuration. Root factories must not depend
on a current graphics context. Fresh roots are disposed on failed startup;
foreign parented/attached/hosted roots remain untouched.

The host adds the existing frame once, connects component actions to its own
coordinator, and polls effective properties on the owner, including style/theme
changes. Native and default painted captions stay synchronized. Observed size/state
does not rewrite requested properties or rebuild the tree. Component Closing
callbacks precede host Closing callbacks in each attempt; a component veto stops
the user attempt before host handlers run. Shutdown still drains every callback.
The host disconnects the component before disposing the UI tree and native resources.
Only the original presentation root may be a `Window`, including when the host
wraps it in its own `WindowFrame`. Hosting rejects nested windows in the initial
tree and again after deferred contents (including title bar contents) are prepared,
before attachment and session publication. Ordinary View roots retain their
existing frame configuration and close handlers. Reopening requires a new root.

`UiRendererKind` exposes the selected built-in integration. Raster accepts RasterUiTarget
for external sessions; OpenGL/OpenGLUiTarget and Vulkan/VulkanUiTarget use matching
`UiWindowGraphicsApi` target/presenter pairs. Null window GraphicsApi infers the selected
renderer in UsePresentation; direct HostedUiWindow still defaults to Vulkan.
An explicit mismatch fails before registration/native allocation. Standalone custom
session factories must implement `IUiWindowSessionFactory` and declare compatible
graphics before window allocation; HostedUiSessionFactory does this for built-in
Skia GPU renderers. Custom external IUiSessionFactory remains supported.

Asynchronous close: `RequestCloseAsync(token)` joins a cancellable user attempt and
returns true only after successful cleanup, false on veto. `Closing` handlers
(`Func<UiCloseReason, Task<bool>>`) start sequentially on the owner and may save/drain
asynchronously; marshal UI work after await. Native close uses the same path.
`Close`, `StopAsync` and App Stop ignore vetoes while awaiting every handler;
errors fault `Completion` after cleanup and never set `IsClosed`. `IsCloseRequested`
describes pending work, `CloseError` retains handler errors including native ones.
Caller cancellation affects only its wait. Do not await window/dispatcher shutdown
from a Closing handler or block the owner. The legacy constructor `closed` callback
runs after a cleanup attempt including failure; use Completion for success.

Frame scheduling: `SilkUiWindowOptions.FrameMode` defaults to `UiFrameMode.Automatic`
(on-demand without FramePresented observers, compatibility polling with observers).
Choose `OnDemand` or `Continuous` explicitly; `FramesPerSecond` is1–240/default60.
`HostedUiWindow.FramePresented` supplies a borrowed `IUiSession` on the owner
thread. The window disposes it when closing. External hosts resolve
`IUiSessionFactory` or `IFactory<IUiSession, UiSessionCreation>` and dispose
their own sessions. Update explicitly typed frame handlers to accept the interface.

`UseSessionClock(timeProvider)` on Alloy options supplies a borrowed clock for UI
timers and transitions in each session. The native window keeps its own frame pacing.

### Icons and images from Resources

Declare `UiIconKey` and `UiImageKey` values from `TrueMoon.Argentis.Resources`.
Register them at application setup with `options.UseResources(resources => ...)`,
using `AddIcon` for a `UiSymbol` alias or a monochrome `VectorIcon.FromPath(...)`,
and `AddImage` for encoded bytes. For a direct host, build the same catalog with
`UiResourceCatalog.Create` and pass it to `IUiSessionFactory.ForBackendWithResources`.
`UiResourceKeys.TrueMoon` is available in both hosts by default.

Use `ui.Icon(iconKey)` and `ui.Image(imageKey).Width(32).Height(32)` in View.
An unresolved icon displays `UiSymbol.Warning` by default. An unresolved image
can try a second image key or display a border inside its declared area. The
session resolves keys on attachment and owns decoded images until close. Multiple
windows can share the immutable catalog and decode their own images. Hosts can
read `IUiSession.ResourceIssues` on the owner thread to see the resolution
reason once per kind and key.

```csharp
options.UseResources(resources => resources
    .AddImage(logoKey, logo1x)
    .AddImageVariant(logoKey, logo2x, scale: 2)
    .AddImageVariant(logoKey, darkLogo2x, scale: 2, themeId: Theme.Dark.Id));
```

`AddImage` registers a theme-neutral variant at scale 1. `AddImageVariant`
accepts a positive finite scale and an optional case-sensitive theme ID.
Argentis tries variants for the current theme first, followed by theme-neutral
variants. In each group it tries the smallest scale at or above the viewport
scale first. It then tries smaller scales in descending order if no adequate
variant can be decoded. If the key has no usable variant, Argentis tries the
optional fallback key and then draws the placeholder.

An attached image follows scale and theme changes. A variant's natural size is
its pixel size divided by its registered scale, so a 64-pixel image at scale 2
has the same natural size as a 32-pixel image at scale 1. A window reuses each
decoded variant until close, including variants it has switched away from.

Use the current view model's image key with `BindImageKey`.

```csharp
ui.Image().BindImageKey(static data => data.PreviewKey, fallback: placeholderKey);
```

The same control resolves each new key against the attached window's theme and
scale. An empty key, an empty data context or a key with no usable variant uses
the fallback key when supplied. After reattachment, the binding reads the current
data context before resolving the image.

### Window localization

Load the application translations with
`UiLocalizationCatalog.FromJson("en", ("en", englishJson), ("ru", russianJson))`
from `TrueMoon.Argentis.Localization`. Register the catalog with
`options.UseResources(resources => resources.UseLocalization(catalog))`.
Direct hosts pass equivalent definitions through
`IUiSessionFactory.ForBackendWithResources`.

The default catalog culture is the initial window language. Use
`ui.Button(MyText.Save).Tooltip(MyText.SaveHint)` for static keys,
`ui.Text().BindText(MyText.DocumentCount, data => data.DocumentCount)` for a plural
message, and `ui.Button("Русский").WithLanguage("ru-RU")` to change the language
in the current window. Hosts can also select a culture through `session.Language`.
The runtime updates localized properties before the next layout and keeps the
existing controls and data context.

To keep a language choice across windows and launches, register
`UiLanguageSettings.Schema` and an application-owned writable JSON source in
the configuration profile, then call `UseUiLanguagePreference`.

```csharp
context.UseConfiguration(ConfigurationProfiles.Create(profile =>
{
    profile.AddSchema(UiLanguageSettings.Schema);
    profile.AddJsonFile("user-settings", settingsPath, optional: true);
}));
context.UseUiLanguagePreference("user-settings");
```

Provide an absolute `settingsPath` with an existing parent directory. Hosting
borrows the registered preference. A direct host passes the same
`IUiLanguagePreference` through `UiResourceBuilder.UseLanguagePreference` when
building the resources for its session factory. A preference explicitly supplied
with resources also takes precedence in Hosting.

Choosing a language commits `Alloy:Language` to the JSON source before updating that
window. New windows start with the saved language. Open windows keep the
language they already have until a selection is made in them. When the setting
is missing or its culture name is invalid, the window uses the catalog's default.

A catalog is a JSON object with case-sensitive message keys and literal strings.
Use a `template` object for a named message. Each translation can order the same
names differently. For example, an English catalog can contain
`"document.open": { "template": "Open {document} in {workspace}." }`, while a
Russian catalog can use `"В {workspace} откройте документ {document}."`.

```csharp
ui.Text().BindMessage(new UiTextKey("document.open"), static data => data.Name,
    static name => new Dictionary<string, object?> { ["document"] = name, ["workspace"] = "Aether" });
```

In a named template, `{{` and `}}` display literal braces. The catalog reports the
key, culture and problem if it encounters an invalid template or different names
in a translation. The binding reports a missing argument with its name.

Plural messages contain `one` and `other` for English and `one`, `few`,
`many` and `other` for Russian. In a plural template, `{0}` is the quantity.
The lookup visits the selected culture and its parents, then the default catalog.
The resolved message's language selects the plural form. The window culture
formats the number. If the key is absent throughout the chain, the control shows
`⟦key⟧` and the session reports the key through `Language.CaptureMissingKeys()`.

To share framework and application translations, pass the composed catalog to
`UseLocalization`.

```csharp
var catalog = UiLocalizationCatalog.Compose("en",
    ("Argentis", UiTextResources.Framework),
    ("MyApplication", applicationCatalog));
options.UseResources(resources => resources.UseLocalization(catalog));
```

Composition takes its default culture from the first argument. A conflict over
the same culture and key identifies both sources during configuration. A key
can have translations in different sources for different cultures, with the
same message kind throughout. `WithDisclosureAccessibleName(UiTextResources.MenuDisclosure)`
uses the framework text for a menu's disclosure button.

### Frame scheduling and diagnostics

`HostedUiWindow.RequestFrame()` and `IUiSession.RequestFrame()` coalesce dynamic
redraw requests without command capacity. Native expose may present cached pixels;
minimized/zero-sized windows retain redraw until resume. Live windows still poll
OS events with a bounded wait. `NeedsRender` guards output freshness independently
of pending commands/future requests included in `NeedsUpdate`.

Optional App integration for Alloy/Argentis UI: standalone OpenGL/Vulkan windows or sessions in an external host. Current native delivery supports **Windows x64 and .NET 11**. This is an alpha API; preparation of local packages does not establish release readiness.

Diagnostics are opt-in: use `session.EnableDiagnostics()` for direct/external sessions,
or `UseSilkWindow(w => w.EnableDiagnostics = true)` for standalone windows.
`HostedUiWindow.Diagnostics` remains available after cleanup. Its thread-safe
`Snapshot` contains session/window IDs, lifetime/viewport, queue outcomes and separate
Update/measure/arrange/render/present CPU timing aggregates. Storage is fixed, with no
frame history. Update includes nested phases; presentation acceptance is not GPU
completion. External hosts can report output through `RecordPresentation`.

For an application using the Microsoft DI adapter, reference these packages at the same version:

```xml
<PackageReference Include="TrueMoon.Alloy.Hosting" Version="YOUR_VERSION" />
<PackageReference Include="TrueMoon" Version="YOUR_VERSION" />
<PackageReference Include="TrueMoon.Extensions.DependencyInjection" Version="YOUR_VERSION" />
```

Argentis, Alloy, Rendering.Skia and Platform.Silk arrive transitively. The custom Skia DLL is delivered automatically to `truemoon-native/win-x64/libSkiaSharp.dll` in build and publish output; manual copying or a machine-wide Skia installation is unnecessary.

```csharp
using TrueMoon;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Argentis.Views;
using TrueMoon.Extensions.DependencyInjection;

await App.Builder(options => options.UseDI()).RunAsync(app =>
{
    app.Services(services => services.View<MainView>());
    app.UsePresentation<MainView>(options => options
        .UseSkiaOpenGL()
        .UseSilkWindow(window => window.Title = "My Alloy application"));
});

public sealed class MainView : View
{
    public MainView() => Content(ui => ui.VStack(
        ui.Text("Hello from Alloy"),
        ui.Button("Action").OnClick(() => Console.WriteLine("Clicked"))).Padding(16));
}
```

Select `UseSkiaVulkan()` instead of `UseSkiaOpenGL()` before building the App to use Vulkan. Raster sessions use `UseAlloy(options => options.UseSkiaRaster().UseExternalHost())`, a `RasterUiTarget` and an application-owned frame loop.

Cobalt is the default provider; omit `UseDI()` to use it with the same `.View<…>()`
registration. Both providers get the Argentis analyzer automatically through the
transitive `TrueMoon.Argentis` package. No separate assembly or package reference
is needed. To opt out, set `<EnableArgentisGenerator>false</EnableArgentisGenerator>`
and use an explicit `IFactory<TView>` or root callback instead of `.View<…>()`.

For reproducible font selection, load your licensed font files with `SkiaFontCatalog.Load(defaultFamily, files)` from `TrueMoon.Alloy.Rendering.Skia` and pass the catalog to `UseSkiaRaster(fonts)`, `UseSkiaOpenGL(fonts)` or `UseSkiaVulkan(fonts)`. Deliver those files and their license as application content with `CopyToOutputDirectory` and `CopyToPublishDirectory`. Loading validates fonts through native Skia before App startup; the renderer package does not bundle demo fonts. Unregistered font families use the catalog's default face without system font lookup.

For installed fonts, `SkiaFontCatalog.FromSystemFonts(["Segoe UI Variable Text", "Segoe UI"], fileCatalog)`
configures requested-family → ordered system families → file catalog selection through
the same `UseSkia*` overloads. Omit the final file catalog to use the system default
when all names are missing. Set `Theme.FontWeight`/`Element.FontWeight` or view-style
`FontWeight(600)` for semibold; `FontItalic` selects italic. The choice is shared by
layout and drawing. Default themes/controls use Segoe UI Variable Text; parameterless
Skia backends use SystemDefault with Segoe UI fallback. File-only catalogs remain
explicit. System-font metrics depend on the machine and optical sizing is not automatic.

For an existing control outside a deferred view factory, `new TextBox().BindTwoWay(TextBox.ValueProperty, model, state => state.Name)` binds an `INotifyPropertyChanged` model to an editor. Import `TrueMoon.Argentis.Editors` for `TextBox` and `TrueMoon.Argentis` for `BindTwoWay`. Keep durable state in the model and create a fresh UI tree when recreating a session.

`new RichTextEditor(new RichTextEditorOptions { WordWrap = true, UndoLimit = 100 })`
provides multiline text, immutable `RichTextDocument`/`RichTextRun` styling,
selection, plain-text clipboard, undo/redo and read-only options. Bind
`RichTextEditor.DocumentProperty` for rich content or `TextProperty` for LF plain text.
Use `Select(start, length)` and `ApplyStyle(new RichTextStyle { Bold = true })` for
formatting; indices are UTF-16 grapheme boundaries. Topten.RichTextKit arrives
transitively through Rendering.Skia. A toolbar is ordinary application composition.

App configuration/Build do not create windows or graphics contexts. Standalone windows share a process owner thread; the dispatcher handles window creation, input, rendering and teardown. Use `HostedUiWindow.Post(...)` to change its session from another thread and `Close()`/App stop for shutdown. Do not operate on its UI tree or GPU context directly from a worker thread. Hosted window completion follows session/native cleanup.

External-host sessions remain on the caller's owner/render thread. Dispose them there before stopping App from another thread. Sessions own their tree and rendering resources; external GPU devices and the host frame loop remain application-owned. Dispose raster snapshots explicitly. Vulkan texture leases must be returned with their actual final image layout before resize/disposal; GPU queue access is sequential.

**Breaking change in `1.2611.25.15-alpha`:** rename `UsePresentationFactory<TView>`
to `UsePresentation<TView>`. The generic overload no longer resolves the view as
a service. Register `.View<TView>()` or `IFactory<TView>`, or use the explicit root callback.

**Breaking change in `1.2611.25.13-alpha`:** `TrueMoon.Alloy.Hosting.Compatibility`
and its no-options `UsePresentation<TView>()` are removed without type forwarders.
Remove the Compatibility import. Register `.View<TView>()` or `IFactory<TView>`
and call `UsePresentation<TView>(o => o.UseSkiaOpenGL().UseSilkWindow())`. The root
must be an Argentis `Element`. Use `HostedUiWindow` for the App-owned window and
register custom drawing through `ConfigurePresenters` or `UsePresenterFactory`, not `VisualTree`
or `IContentPresenter`. Use `UseAlloy` for an external host. Rebuild consumers with
matching Argentis and Alloy packages.

Known limit: the current tested NVIDIA ICD retains GDI resources across repeated Vulkan window creation. A successful package smoke does not close K7, prove physical DPI/device-loss behavior, or establish full alpha acceptance. Linux/macOS, ARM64, single-file, trimming, NativeAOT and self-contained deployment are not covered by this package smoke.

## Unified standalone window settings

Add `WindowConfigurationSchema.Default` (`Alloy:Window`) to the App profile and call
`UseConfiguredPresentation(rootFactory, options => options.UseSkiaVulkan(), configure)`.
Only scalar window/graphics/frame settings bind from sources; renderer factories,
fonts, appearance hooks and view creation stay explicit. All fields are startup-only.
Build/binding does not start a window or a GPU context. `WindowConfigurationSchema.Create`
provides application-specific defaults and pure validation, as used by Editor.
