using TrueMoon.Aether.Editor.Tooling.Diagnostics;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Runtime.Frames;
using TrueMoon.Aether.Runtime.Preview;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Tooling.Editing;
using TrueMoon.Aether.Tooling.Hosting;
using TrueMoon.Aether.Tooling.Projects;
using TrueMoon.Alloy.Runtime;

namespace TrueMoon.Aether.Editor.Tooling;

/// <summary>App-local editor coordination borrowing engine, project and presentation services.</summary>
/// <remarks>The UI parent owns each factory-created view. Present on its UI owner thread.
/// Stop drains document/preview/runtime commands; DI remains the sole owner of their services.</remarks>
public sealed class EditorSession : IStartable, IStoppable
{
    private readonly AetherEditorOptions _options;
    private readonly AetherHost _engine;
    private readonly EditorProjects _projects;
    private readonly EditorWorkspace _workspace;
    private readonly EditorCommands _commands;
    private readonly EditorDocumentCommands _documents;
    private readonly EditorViewModel _model;
    private readonly StatePublisher _state;
    private readonly RuntimeViewportBinding _viewport;
    private readonly EditorDiagnosticsViewModel? _diagnostics;
    private readonly EditorPresentationSource? _presentation;
    private readonly IFactory<IEditorViewportController, EditorViewportArguments>? _controllers;
    private long _nextDiagnosticsRefresh;
    private Task _meshPresentation = Task.CompletedTask;
    private bool _stopping;

    internal EditorSession(AetherEditorOptions options, AetherHost engine, EditorProjects projects,
        EditorWorkspace workspace, EditorCommands commands, EditorDocumentCommands documents,
        EditorViewModel model, StatePublisher state, RuntimeViewportBinding viewport, EditorDiagnosticsViewModel? diagnostics = null,
        IFactory<IEditorViewportController, EditorViewportArguments>? controllers = null,
        EditorPresentationSource? presentation = null)
    {
        _options = options; _engine = engine; _projects = projects; _workspace = workspace;
        _commands = commands; _documents = documents; _model = model; _state = state; _viewport = viewport;
        _diagnostics = diagnostics;
        _presentation = presentation;
        _controllers = controllers;
    }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_options.ProjectPath == null) return;
        try
        {
            if (!_documents.Execute(DocumentCommand.OpenProject, _options.ProjectPath))
                throw new InvalidOperationException("Project startup was not admitted.");
            using var cancellation = cancellationToken.Register(_documents.Cancel);
            await _documents.Pending.ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (_documents.Read().Error is { } error) throw error;
            if (_projects.Active == null) throw new OperationCanceledException(cancellationToken);
            if (_options.InitialScenePath is {} scenePath)
            {
                if (!_documents.Execute(DocumentCommand.Open, scenePath))
                    throw new InvalidOperationException("Initial scene startup was not admitted.");
                await _documents.Pending.ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                if (_documents.Read().Error is { } sceneError) throw sceneError;
                if (_documents.Read().Document?.Content == null)
                    throw new InvalidOperationException("The initial scene did not open.");
            }
        }
        catch (Exception failure)
        {
            try { await _documents.StopAsync().ConfigureAwait(false); }
            catch (Exception cleanup) { throw new AggregateException("Editor startup and cleanup failed.", failure, cleanup); }
            throw;
        }
    }

    /// <summary>Updates a borrowed editor view after presentation, including frame acknowledgement and document focus.</summary>
    /// <param name="ui">The parent-owned UI session.</param>
    /// <param name="view">A live view created by this App's editor factory.</param>
    public void Present(IUiSession ui, IEditorView view)
    {
        ArgumentNullException.ThrowIfNull(ui); ArgumentNullException.ThrowIfNull(view);
        if (view is not TrueMoon.Argentis.Views.View visual) throw new ArgumentException("Expected an Argentis View.", nameof(view));
        visual.VerifyAccess();
        if (!ReferenceEquals(view.DataContext, _model)) throw new ArgumentException("View belongs to another editor App.", nameof(view));
        var viewport = view.Canvas;
        var controller = _controllers is { } factory ? GetOrCreateViewportController(view, factory) : viewport.Controller;
        controller?.ObserveGeometry(ui);
        var active = controller?.IsActive != false;
        if (active)
        {
            _presentation?.Present(ui);
            _viewport.Observe(ui, view);
        }
        _state.Publish(() => _engine.Supervisor.Status, () => _engine.Editor.Status, _commands.Error ?? _engine.Frames.TransportError);
        if (active && viewport.CurrentDraw is {} draw)
        {
            var (frame, image, clip, revision) = draw;
            if (frame.Metadata.PreviewView is { } stamp)
            {
                if (controller is not EditorViewportController previewController || previewController.MatchesPreview(stamp))
                    _engine.Preview.Presented(frame, new(image.X, image.Y, image.Width, image.Height),
                        new(clip.X, clip.Y, clip.Width, clip.Height), revision);
            }
            else if (!_engine.Preview.Presented(frame))
            {
                if (frame.Metadata.RenderView != null)
                {
                    // Keep at most one acknowledged RPC; later UI frames retry the latest ticket.
                    if (!_stopping && _meshPresentation.IsCompleted) _meshPresentation = PresentMeshAsync(frame);
                }
                else _engine.Frames.Presented(frame);
            }
        }
        var now = System.Diagnostics.Stopwatch.GetTimestamp();
        if (_diagnostics != null && now >= _nextDiagnosticsRefresh)
        {
            _diagnostics.Refresh();
            _nextDiagnosticsRefresh = now + (long)(_diagnostics.RefreshInterval.TotalSeconds * System.Diagnostics.Stopwatch.Frequency);
        }
        viewport.EmptyText = _projects.Active?.Documents?.Read().Content == null
            ? "Соберите проект и запустите сцену" : "Откройте Edit Preview в строке состояния";
        controller?.TranslationPresentationChanged();
    }

    internal static IEditorViewportController GetOrCreateViewportController(IEditorView view,
        IFactory<IEditorViewportController, EditorViewportArguments> factory)
    {
        var viewport = view.Canvas;
        viewport.VerifyAccess();
        if (viewport.Controller is { } existing) return existing;
        var controller = factory.Create(new(view))
            ?? throw new InvalidOperationException("Viewport controller factory returned null.");
        var lifetime = new DisposableAction(() =>
        {
            try { controller.Dispose(); }
            finally { viewport.DetachController(controller); }
        });
        try
        {
            viewport.AttachController(controller);
            viewport.Own(lifetime);
        }
        catch (Exception failure)
        {
            try { lifetime.Dispose(); }
            catch (Exception cleanup) { throw new AggregateException("Viewport controller attachment and cleanup failed.", failure, cleanup); }
            throw;
        }
        return controller;
    }

    /// <summary>Reads an actual receipt admitted by the current runtime/camera and this view's drawn layout. Does not acknowledge another frame.</summary>
    /// <param name="view">Live App-local view on its UI owner.</param><returns>Ready semantic receipt, or null while pending/stale/hidden/foreign.</returns>
    public PreviewPresentedView? ReadPresentedView(IEditorView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (view is not TrueMoon.Argentis.Views.View visual) throw new ArgumentException("Expected an Argentis View.", nameof(view));
        visual.VerifyAccess();
        var controller = view.Canvas.Controller;
        if (!ReferenceEquals(view.DataContext,_model) || visual.IsDisposed || controller?.IsActive==false) return null;
        var receipt = _engine.Preview.PresentedView;
        return receipt != null && _engine.Preview.IsCurrent(receipt) &&
            (controller is EditorViewportController previewController ? previewController.MatchesPreview(receipt.State.Context) :
                controller == null || receipt.State.Context.ViewId == controller.ViewId &&
                receipt.State.Context.DocumentEpoch == _workspace.DocumentEpoch && receipt.State.Context.ContentId == _workspace.ContentToken) &&
            view.Canvas.DrawnFrame?.Metadata.PreviewView == receipt.State.Stamp &&
            ReferenceEquals(view.Canvas.DrawnFrame?.Presentation,receipt.Frame.Presentation) &&
            view.Canvas.MatchesPresentedLayout(receipt.ImageBounds,receipt.ClipBounds,receipt.LayoutRevision) ? receipt : null;
    }

    /// <summary>Applies Save/Discard/Cancel policy before the parent closes its editor UI.</summary>
    /// <returns>False for a user veto or recoverable save/cleanup failure.</returns>
    public Task<bool> RequestCloseAsync() => _documents.RequestExitAsync();

    /// <inheritdoc />
    /// <remarks>Terminal App shutdown drains work and discards remaining unsaved state. Call RequestCloseAsync first for user close.</remarks>
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        _stopping = true;
        _presentation?.Stop();
        await _documents.StopAsync().ConfigureAwait(false);
        await _meshPresentation.ConfigureAwait(false);
    }
    private async Task PresentMeshAsync(ViewportFrame frame)
    {
        try { await _engine.Frames.PresentedAsync(frame).ConfigureAwait(false); }
        catch (Exception error)
        { await _engine.Supervisor.ReportFrameFaultAsync(frame.Presentation.Surface.Identity, "MeshPresentation", error).ConfigureAwait(false); }
    }

    /// <summary>Publishes the shared state on the UI owner. Directly constructed models use the same path.</summary>
    internal sealed class StatePublisher
    {
        private readonly EditorWorkspace _workspace;
        private readonly EditorDocumentService? _documents;
        private readonly EditorDocumentCommands? _documentCommands;
        private readonly EditorSceneEditing? _editing;
        private readonly EditorScenePlayback? _playback;
        private readonly IEditorSimulation _simulation;
        private int _owner;

        internal StatePublisher(EditorWorkspace workspace, EditorDocumentService? documents, EditorDocumentCommands? documentCommands,
            EditorSceneEditing? editing, EditorScenePlayback? playback, IEditorSimulation simulation)
        {
            _workspace = workspace;
            _documents = documents;
            _documentCommands = documentCommands;
            _editing = editing;
            _playback = playback;
            _simulation = simulation;
            editing?.FollowSelection(workspace);
        }

        internal event Action? Published;

        internal void Publish(Func<SessionStatus> runtime, Func<GameEditorStatus> editor, Exception? commandError)
        {
            ArgumentNullException.ThrowIfNull(runtime);
            ArgumentNullException.ThrowIfNull(editor);
            VerifyOwner();
            _documents?.Refresh();
            if (_documents?.ProjectSwitchEnabled == true) _workspace.SetProject(_documents.Project);
            if (_documents != null)
            {
                var document = _documents.Document;
                _workspace.SetDocument(document?.Content, document?.OpeningId ?? Guid.Empty);
            }
            VerifyOwner();

            _editing?.Refresh(_workspace.SelectedId);
            var runtimeStatus = runtime();
            var editorStatus = editor();
            var usesPlayback = EditorSimulation.UsesScenePlayback(_playback, _documents);
            _workspace.Refresh(runtimeStatus, editorStatus, usesPlayback ? _playback!.Error ?? commandError : commandError,
                usesPlayback ? _documents?.RuntimeOperation ?? GameEditorOperation.Idle : GameEditorOperation.Idle);
            _simulation.RefreshAvailability();
            Published?.Invoke();
            _documentCommands?.PublishSceneEditAdmission();
        }

        private void VerifyOwner()
        {
            if (_workspace.Project == null && _owner == 0) return;
            var thread = Environment.CurrentManagedThreadId;
            if (Interlocked.CompareExchange(ref _owner, thread, 0) is var owner && owner != 0 && owner != thread)
                throw new InvalidOperationException("Editor presentation must be refreshed on its owner thread.");
        }
    }
}
