using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Views;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;

namespace TrueMoon.Alloy.Hosting;

/// <summary>App-scoped registry of sessions. Stop on their owner thread after returning all GPU leases.</summary>
public sealed class HostedUiSessionFactory : IUiWindowSessionFactory, IStoppable, IDisposable
{
    private readonly IRenderBackend _backend;
    private readonly IUiControlFactories? _controlFactories;
    private readonly Action<UiPresenters>? _configurePresenters;
    private readonly HashSet<IUiSession> _sessions = [];
    private readonly object _gate = new();
    private bool _stopRequested, _disposing;
    private int _creating;
    /// <summary>Number of sessions still owned by this registry; safe to inspect from any thread.</summary>
    public int ActiveSessionCount { get { lock (_gate) return _sessions.Count; } }
    /// <summary>Built-in renderer compatibility, or Custom when the backend owns its target contract.</summary>
    public UiRendererKind Renderer { get; }
    internal TimeProvider? SessionClock { get; init; }
    /// <summary>Creates a session factory without allocating graphics resources. Each session owns the presenters created from its registrations.</summary>
    public HostedUiSessionFactory(IRenderBackend backend, IUiControlFactories? controlFactories = null,
        Action<UiPresenters>? configurePresenters = null)
    {
        _configurePresenters = configurePresenters;
        _backend = backend ?? throw new ArgumentNullException(nameof(backend));
        _controlFactories = controlFactories;
        Renderer = UiRendererCompatibility.Identify(backend);
    }
    /// <inheritdoc />
    public bool SupportsWindowGraphics(UiWindowGraphicsApi graphicsApi) => UiRendererCompatibility.SupportsWindow(Renderer, graphicsApi);
    /// <inheritdoc />
    public IUiSession Create(Element root, UiRenderTarget target, UiViewport viewport, IUiClipboard? clipboard = null) =>
        Create(root, target, viewport, clipboard, SessionClock);

    /// <summary>Creates a hosted session driven by an explicit frame clock.</summary>
    /// <param name="root">Unowned root; ownership transfers only after successful attachment.</param>
    /// <param name="target">Host's render target.</param>
    /// <param name="viewport">Initial framebuffer size and scale.</param>
    /// <param name="clipboard">Borrowed clipboard, if available.</param>
    /// <param name="timeProvider">Borrowed frame clock; null uses the system clock.</param>
    /// <returns>The hosted session on the caller's UI thread.</returns>
    public IUiSession Create(Element root, UiRenderTarget target, UiViewport viewport, IUiClipboard? clipboard, TimeProvider? timeProvider)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopRequested, this);
            _creating++;
            try
            {
                var surface = _backend.CreateSurface(target, viewport);
                IUiSession session;
                try
                {
                    session = new UiSession(root, surface, viewport, clipboard, new UiDispatchOptions(), timeProvider, _controlFactories, _configurePresenters);
                }
                catch (Exception error) { UiCleanup.Complete(error, surface.Dispose); throw; }
                session.Disposed += Removed;
                _sessions.Add(session);
                return session;
            }
            finally { _creating--; }
        }
    }
    private void Removed(IUiSession session) { lock (_gate) _sessions.Remove(session); }
    /// <summary>Requests shutdown and disposes sessions on their owner thread.</summary>
    /// <remarks>New sessions remain rejected after shutdown is requested. If a guard prevents
    /// disposal, return borrowed frames/leave Update and retry StopAsync or Dispose on the owner.
    /// Each attempt reports its errors and retains sessions that have not completed disposal.</remarks>
    /// <param name="cancellationToken">Does not interrupt synchronous owner-thread cleanup.</param>
    /// <returns>A completed task after cleanup succeeds; failures are thrown synchronously.</returns>
    public Task StopAsync(CancellationToken cancellationToken = default) { Dispose(); return Task.CompletedTask; }
    /// <inheritdoc />
    /// <remarks>Failed attempts remain retryable. Reentrant cleanup calls return to the outer attempt.
    /// Shutdown from a session-construction callback is rejected before accepting the request.</remarks>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_creating != 0) throw new InvalidOperationException("Cannot stop the registry during session creation.");
            _stopRequested = true;
            if (_disposing) return; // The outer owner-thread attempt continues its snapshot.
            _disposing = true;
            try
            {
                var sessions = _sessions.ToArray();
                // Validate before changing any session. Never destroy a borrowed/in-flight
                // frame or dispose a session on a foreign thread; failures remain retryable.
                foreach (var session in sessions) { session.VerifyAccess(); session.Rendering.VerifyAvailable(); }
                UiCleanup.Complete(null, sessions.Select(session => (Action)session.Dispose).ToArray());
            }
            finally { _disposing = false; }
        }
    }
}
