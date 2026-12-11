using TrueMoon.Argentis;
using TrueMoon.Argentis.Resources;
using TrueMoon.Argentis.Views;

namespace TrueMoon.Alloy.Runtime;

/// <summary>Creates UI sessions after their external graphics target becomes ready.</summary>
public interface IUiSessionFactory : IFactory<IUiSession, UiSessionCreation>
{
    /// <summary>Creates a direct host factory using a borrowed backend. Each created session is caller-owned.</summary>
    static IUiSessionFactory ForBackend(IRenderBackend backend)
    {
        ArgumentNullException.ThrowIfNull(backend);
        return new DirectFactory(backend, new(), null, null, null);
    }

    /// <summary>Creates a direct host factory whose sessions use the borrowed clock for UI timers and transitions.</summary>
    static IUiSessionFactory ForBackend(IRenderBackend backend, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(backend);
        ArgumentNullException.ThrowIfNull(timeProvider);
        return new DirectFactory(backend, new(), null, null, timeProvider);
    }

    /// <summary>Creates a direct host factory with explicit dispatch limits and optional session services.</summary>
    /// <remarks>The backend, control factories and clock are borrowed. Each session owns its presenters.</remarks>
    static IUiSessionFactory ForBackend(IRenderBackend backend, UiDispatchOptions dispatchOptions,
        IUiControlFactories? controlFactories = null, Action<UiPresenters>? configurePresenters = null,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(backend);
        ArgumentNullException.ThrowIfNull(dispatchOptions);
        dispatchOptions.Validate();
        return new DirectFactory(backend, dispatchOptions, controlFactories, configurePresenters, timeProvider);
    }

    /// <summary>Creates a direct host factory that shares an immutable resource catalog across its sessions.</summary>
    static IUiSessionFactory ForBackendWithResources(IRenderBackend backend, UiResourceCatalog resources,
        UiDispatchOptions? dispatchOptions = null, IUiControlFactories? controlFactories = null,
        Action<UiPresenters>? configurePresenters = null, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(backend);
        ArgumentNullException.ThrowIfNull(resources);
        dispatchOptions ??= new();
        dispatchOptions.Validate();
        return new DirectFactory(backend, dispatchOptions, controlFactories, configurePresenters, timeProvider, resources);
    }

    /// <summary>Attaches a root and a surface already created by the host.</summary>
    /// <remarks>The caller owns the returned session. Ownership of the root and surface transfers only on success.</remarks>
    static IUiSession Attach(Element root, IUiRenderSurface surface, UiViewport viewport, IUiClipboard? clipboard = null,
        UiDispatchOptions? dispatchOptions = null, TimeProvider? timeProvider = null,
        IUiControlFactories? controlFactories = null, Action<UiPresenters>? configurePresenters = null) =>
        new UiSession(root, surface, viewport, clipboard, dispatchOptions ?? new(), timeProvider, controlFactories, configurePresenters);

    /// <summary>Creates a caller-owned session. Root ownership transfers on success.</summary>
    IUiSession Create(Element root, UiRenderTarget target, UiViewport viewport, IUiClipboard? clipboard = null);

    IUiSession IFactory<IUiSession, UiSessionCreation>.Create(UiSessionCreation arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        return Create(arguments.Root, arguments.Target, arguments.Viewport, arguments.Clipboard);
    }

    private sealed class DirectFactory(IRenderBackend backend, UiDispatchOptions dispatchOptions,
        IUiControlFactories? controlFactories, Action<UiPresenters>? configurePresenters, TimeProvider? timeProvider,
        UiResourceCatalog? resources = null) : IUiSessionFactory
    {
        public IUiSession Create(Element root, UiRenderTarget target, UiViewport viewport, IUiClipboard? clipboard = null)
        {
            var surface = backend.CreateSurface(target, viewport);
            try { return new UiSession(root, surface, viewport, clipboard, dispatchOptions, timeProvider, controlFactories, configurePresenters, resources); }
            catch (Exception error) { UiCleanup.Complete(error, surface.Dispose); throw; }
        }
    }
}
