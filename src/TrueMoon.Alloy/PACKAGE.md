# TrueMoon.Alloy

Current delivery profile (CORE8, 2026-11-11): **net11.0 / .NET 11**, built with
SDK 11.0.100 and runtime-async=on. Use matching TrueMoon package versions.
Native UI acceptance is bounded to Windows x64; other OS/RID, AOT/trimming,
performance and release gates require separate evidence. Dated net10 results
below remain historical and do not define the current package target.

Retained UI sessions, bounded dispatch, frame scheduling and rendering contracts
for Argentis element trees. Requires .NET 11. Alpha API.

```xml
<PackageReference Include="TrueMoon.Alloy" Version="YOUR_VERSION" />
```

Alloy depends on `TrueMoon.Argentis` and provider-neutral `TrueMoon.Contracts`.
`IUiSessionFactory.Create` returns the caller-owned `IUiSession` and also supports
`IFactory<IUiSession, UiSessionCreation>`. Direct hosts can create a factory with
`IUiSessionFactory.ForBackend(backend)`. The host borrows the backend and disposes
each session on its owner thread. A successful session owns its root and surface.
Pass a borrowed `TimeProvider` to `IUiSessionFactory.ForBackend(backend, timeProvider)`
to drive session timers and transitions. The default clock is `TimeProvider.System`.
Rebuild consumers and update custom factory return types when upgrading to this API.
It does not select a graphics backend or
create a native window. Choose `TrueMoon.Alloy.Rendering.Skia` for rendering,
`TrueMoon.Alloy.Platform.Silk` for the supported native window integration, or
`TrueMoon.Alloy.Hosting` to compose these with a TrueMoon App.

`TrueMoon.Alloy.Runtime` owns the stock painter catalog for all backends. Custom
controls do not reference it. Register application drawing with
`UiPresenters.Register<TControl>(paint)` or `Register<TControl,TState>(capture, factory)`.
Use the same registration method with `configurePresenters` for a session, with
`UiPresenters.Create` for standalone drawing, or `ConfigurePresenters` for Hosting.
Factories can be shared; the registry owns the instances it creates and releases
them with its session. Keep a registry across repeated standalone draws.

Sessions, tree mutation, surface operations and cleanup retain owner-thread and
frame-lease requirements. Posted work is bounded; scheduling/diagnostics do not
promise a particular GPU frame rate or release hardware acceptance. External
graphics resources remain owned by the application that supplied them.

`UiSession.ViewportChanged` reports the committed framebuffer size and DPI scale
on the owner thread after a successful changed resize, before the next layout.
Equal values and failed resizes do not notify. Unsubscribe view observers on
detach if the session can outlive the view.

On the session owner thread, `IInputContext.FocusedElement` returns the current
eligible keyboard focus target, or `null`. Use `TryFocus(element)` to restore
focus: an unavailable target returns `false` without moving existing focus.
`Focus(element)` still throws for an unavailable target. Custom `IInputContext`
implementations must supply both new members; rebuild Argentis/Alloy consumers
together.

Source, API contracts and current limits:
[TrueMoon repository](https://github.com/YotPhiligan/TrueMoon).
