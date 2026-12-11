using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis;
using TrueMoon.Alloy.Runtime.Semantics;

namespace TrueMoon.Alloy.Runtime;

/// <summary>Owns one retained UI tree and render surface. Post, InvokeAsync and RequestFrame accept calls from any thread.</summary>
public sealed partial class UiSession : IUiSession
{
    private static long _nextId;
    private volatile UiDiagnostics? _diagnostics;
    private readonly int _thread = Environment.CurrentManagedThreadId;
    private readonly UiDispatcher _posted;
    private readonly IUiClipboard? _clipboard;
    private readonly UiPresenters _presenters;
    private Element? _focus, _capture, _hover;
    private readonly TimeProvider _time;
    private readonly UiTransitionClock _transitions;
    private readonly PointerTooltip _tooltip;
    private long _lastTime;
    private bool _participantsDirty = true;
    private IUiFrameParticipant[] _participants = [];
    private Element[] _windowInputOwners = [];
    private List<(OverlayHost Host, Element Popup)>? _detachedPopups;
    private const Invalidation Geometry = Invalidation.Layout | Invalidation.Tree;
    private Invalidation _dirty = Invalidation.Tree | Invalidation.Layout | Invalidation.Render;
    private volatile bool _disposed;
    private bool _updating, _layingOut, _disposing, _reportingFailure;
    private long _treeGeneration = 1, _layoutGeneration;
    private volatile UiRenderingException? _renderingFailure;
    /// <summary>Stable identity within this process; independent of diagnostics being enabled.</summary>
    public long Id { get; } = Interlocked.Increment(ref _nextId);
    /// <summary>Optional fixed-storage diagnostics. Null until explicitly enabled; retained after disposal.</summary>
    public UiDiagnostics? Diagnostics => _diagnostics;
    /// <summary>Enables observation from now on, including the current queue backlog. Repeated calls return the first collector.</summary>
    /// <param name="windowId">Optional positive host window identity; captured only on the first call.</param>
    /// <returns>The collector, whose snapshots remain readable on any thread after disposal.</returns>
    public UiDiagnostics EnableDiagnostics(long? windowId = null)
    {
        VerifyAccess();
        if (windowId is <= 0) throw new ArgumentOutOfRangeException(nameof(windowId));
        if (_diagnostics != null) return _diagnostics;
        var diagnostics = new UiDiagnostics(Id, windowId);
        SetDiagnosticState(diagnostics);
        _posted.EnableDiagnostics(diagnostics); _diagnostics = diagnostics;
        return diagnostics;
    }
    private void SetDiagnosticState(UiDiagnostics? diagnostics) => diagnostics?.State(
        _disposed ? UiSessionState.Disposed : _disposing ? UiSessionState.Disposing : IsFaulted ? UiSessionState.Faulted : Viewport.IsEmpty ? UiSessionState.Suspended : UiSessionState.Active,
        Viewport, _renderingFailure?.Kind);
    /// <summary>The tree owned and disposed by this session.</summary>
    public Element Root { get; }
    /// <inheritdoc />
    public IUiThemeManager Themes { get; }
    /// <summary>The surface owned by this session; backend extensions can acquire its output.</summary>
    public IUiRenderSurface Rendering { get; }
    /// <summary>Current framebuffer size and DPI scale.</summary>
    public UiViewport Viewport { get; private set; }
    /// <summary>Whether a frame/layout update is needed.</summary>
    public bool NeedsUpdate
    {
        get
        {
            if (_dirty != 0 || _posted.HasPending || _tooltip.NeedsUpdate || _transitions.NeedsFrame) return true;
            foreach (var participant in _participants) if (CanAdvance(participant)) return true;
            return false;
        }
    }
    /// <summary>Whether the tree/viewport has unapplied visual invalidation. Queued commands and requests
    /// for future frames leave the last completed output usable until they are applied by Update.</summary>
    public bool NeedsRender => _dirty != 0;
    bool IInputContext.HasPendingLayout => Viewport.IsEmpty || (_dirty & Geometry) != 0;
    /// <summary>Immutable dispatch limits selected when this session was created.</summary>
    public UiDispatchOptions DispatchOptions { get; }
    /// <summary>Whether the session has released its resources.</summary>
    public bool IsDisposed => _disposed;
    /// <summary>The first terminal rendering failure, retained after disposal.</summary>
    public UiRenderingException? RenderingFailure => _renderingFailure;
    /// <summary>Whether the host must explicitly recreate this session.</summary>
    public bool IsFaulted => _renderingFailure != null;
    /// <summary>Raised after disposal; hosting removes the session from its registry.</summary>
    public event Action<IUiSession>? Disposed;
    /// <summary>Raised on the owner thread after a changed viewport has been applied, before its next layout.</summary>
    /// <remarks>Equal viewports and failed surface resizes do not notify. Handler errors propagate after the resize commits.</remarks>
    public event Action<UiViewport>? ViewportChanged;
    /// <summary>Reports operational clipboard failures during routed input on the owner thread. Handler errors propagate.</summary>
    public event Action<UiClipboardException>? ClipboardFailed;
    /// <summary>Reports the first terminal graphics failure on the owner thread. Dispose after the failing operation unwinds.</summary>
    public event Action<UiRenderingException>? RenderingFailed;

    /// <summary>Attaches an unattached root. Ownership transfers only when construction succeeds.</summary>
    public UiSession(Element root, IUiRenderSurface rendering, UiViewport viewport, IUiClipboard? clipboard = null)
        : this(root, rendering, viewport, clipboard, new UiDispatchOptions()) { }

    /// <summary>Attaches an unattached root with explicit dispatch limits. Ownership transfers only on success.</summary>
    public UiSession(Element root, IUiRenderSurface rendering, UiViewport viewport, IUiClipboard? clipboard, UiDispatchOptions dispatchOptions)
        : this(root, rendering, viewport, clipboard, dispatchOptions, null) { }

    /// <summary>Attaches an unattached root with explicit dispatch limits, frame clock and optional control factories.</summary>
    public UiSession(Element root, IUiRenderSurface rendering, UiViewport viewport, IUiClipboard? clipboard, UiDispatchOptions dispatchOptions,
        TimeProvider? timeProvider, IUiControlFactories? controlFactories = null, Action<UiPresenters>? configurePresenters = null)
    {
        ArgumentNullException.ThrowIfNull(root); ArgumentNullException.ThrowIfNull(rendering); viewport.Validate();
        ArgumentNullException.ThrowIfNull(dispatchOptions); dispatchOptions.Validate();
        DispatchOptions = dispatchOptions; _posted = new UiDispatcher(dispatchOptions);
        if (root.Parent != null || root.IsAttached || root.IsDisposed) throw new ArgumentException("Root is already owned or disposed.", nameof(root));
        Root = root; Rendering = rendering; Viewport = viewport; _clipboard = clipboard;
        Themes = new UiThemeManager(this);
        _time = timeProvider ?? TimeProvider.System; _lastTime = _time.GetTimestamp();
        _transitions = new(_time);
        _tooltip = new(root, _time, _posted.SignalUpdate, () => Invalidated(Invalidation.Render));
        _presenters = UiPresenters.Create(configurePresenters);
        try
        {
            Root.Attach(VerifyAccess, Post, ElementDetaching, controlFactories ?? new UiControlFactories(), Themes, _transitions);
            Root.Invalidated += Invalidated;
        }
        catch (Exception error) { UiCleanup.Complete(error, Root.Detach, _presenters.Dispose); throw; }
    }
    /// <summary>Creates a session directly without App/DI. The session owns its root and created surface.</summary>
    public static UiSession Create(Element root, IRenderBackend backend, UiRenderTarget target, UiViewport viewport, IUiClipboard? clipboard = null)
        => Create(root, backend, target, viewport, clipboard, new UiDispatchOptions());

    /// <summary>Creates a directly owned session with explicit dispatch limits, without App/DI.</summary>
    public static UiSession Create(Element root, IRenderBackend backend, UiRenderTarget target, UiViewport viewport, IUiClipboard? clipboard,
        UiDispatchOptions dispatchOptions, IUiControlFactories? controlFactories = null, Action<UiPresenters>? configurePresenters = null)
        => Create(root, backend, target, viewport, clipboard, dispatchOptions, controlFactories, configurePresenters, null);

    internal static UiSession Create(Element root, IRenderBackend backend, UiRenderTarget target, UiViewport viewport, IUiClipboard? clipboard,
        UiDispatchOptions dispatchOptions, IUiControlFactories? controlFactories, Action<UiPresenters>? configurePresenters, TimeProvider? clock)
    {
        ArgumentNullException.ThrowIfNull(backend);
        ArgumentNullException.ThrowIfNull(dispatchOptions); dispatchOptions.Validate();
        var surface = backend.CreateSurface(target, viewport);
        try { return new UiSession(root, surface, viewport, clipboard, dispatchOptions, clock, controlFactories, configurePresenters); }
        catch (Exception error) { UiCleanup.Complete(error, surface.Dispose); throw; }
    }
    /// <summary>Queues synchronous work in FIFO order. Capacity/lifetime errors throw immediately;
    /// callback errors propagate from Update. Remaining commands wait for a later Update when its budget is exhausted.</summary>
    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action); _posted.Post(action);
    }
    /// <summary>Coalesces a render request without consuming command capacity. Safe on any thread;
    /// the next Update redraws dynamic content even when the tree has not changed. A suspended
    /// session retains invalidation until it has a nonempty viewport. Closed/faulted sessions reject requests.</summary>
    public void RequestFrame() => _posted.RequestFrame();
    /// <inheritdoc />
    public void SetUpdateSignal(Action? signal) => _posted.SetUpdateSignal(signal);
    /// <summary>Runs a synchronous callback immediately on the owner, or queues it from another thread.
    /// The returned task observes completion, rejection and callback errors. Cancellation removes pending
    /// work but cannot interrupt a started callback. Owner execution bypasses the queue and its budget.
    /// Await from workers; blocking the owner on work previously queued by a worker is unsupported.
    /// Async callbacks and marshaling of task continuations are not provided.</summary>
    public Task InvokeAsync(Action action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        try { return _posted.InvokeAsync(action, cancellationToken, Environment.CurrentManagedThreadId == _thread); }
        catch (UiRenderingException error)
        {
            try { ReportRenderingFailure(error); }
            catch (Exception reportingError) { return Task.FromException(reportingError); }
            return Task.FromException(error);
        }
    }
    /// <summary>Checks thread affinity and session lifetime, including during fault cleanup.</summary>
    public void VerifyAccess()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Environment.CurrentManagedThreadId != _thread) throw new InvalidOperationException("UI session access requires its owner thread.");
    }
    /// <summary>Checks thread/lifetime and terminal failure before rendering, export or input.</summary>
    public void VerifyRendering() { VerifyAccess(); ThrowIfFaulted(); }
    private void ThrowIfFaulted()
    {
        if (_renderingFailure is { } failure)
            throw new InvalidOperationException("UI rendering has failed. Dispose this session and explicitly create a new tree/session from the model.", failure);
    }
    /// <summary>Reports a confirmed terminal host/backend failure outside Update, such as presentation. Does not dispose borrowed frames.</summary>
    /// <param name="failure">The terminal failure; the first error remains authoritative.</param>
    /// <returns>True for the first report. Notification/cancellation errors aggregate with that failure.</returns>
    public bool ReportRenderingFailure(UiRenderingException failure)
    {
        VerifyAccess(); ArgumentNullException.ThrowIfNull(failure);
        if (_renderingFailure != null) return false;
        _renderingFailure = failure; _reportingFailure = true;
        SetDiagnosticState(_diagnostics);
        try
        {
            _posted.Close(failure);
            var errors = new List<Exception>();
            try { CancelInput(); } catch (Exception error) { errors.Add(error); }
            finally { _focus = null; _capture = null; _hover = null; }
            var handlers = RenderingFailed;
            if (handlers != null) foreach (Action<UiRenderingException> handler in handlers.GetInvocationList())
                try { handler(failure); } catch (Exception error) { errors.Add(error); }
            if (errors.Count != 0) throw new AggregateException("Rendering failure reporting failed.", new Exception[] { failure }.Concat(errors));
            return true;
        }
        finally { _reportingFailure = false; }
    }
    private void Invalidated(Invalidation reason)
    {
        VerifyAccess();
        if ((reason & Invalidation.Tree) != 0) { _participantsDirty = true; _treeGeneration++; }
        _dirty |= reason | Invalidation.Render;
        _posted.SignalUpdate();
    }

    /// <summary>Copies the current UI tree on its owner thread after a completed layout.</summary>
    /// <param name="maximumNodes">Maximum number of nodes to copy, from 1 to 4096.</param>
    /// <param name="includeAccessibleNames">Opt in to exporting accessible labels from a trusted tree.</param>
    /// <returns>A detached snapshot. Input values, error messages and display text are excluded.</returns>
    /// <exception cref="InvalidOperationException">Layout is pending or the snapshot contains duplicate target IDs.</exception>
    public UiSemanticSnapshot CaptureSemantics(int maximumNodes = 1024, bool includeAccessibleNames = false)
    {
        VerifyRendering();
        if (maximumNodes is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumNodes));
        if (!HasCurrentSemanticLayout)
            throw new InvalidOperationException("Semantic capture requires a completed, current UI layout.");
        return UiSemanticCapture.Take(Id, _treeGeneration, _layoutGeneration, Viewport, Root, _focus, _capture,
            maximumNodes, includeAccessibleNames, LayerBlocksInput);
    }

    private bool HasCurrentSemanticLayout => !_updating && !_layingOut && !_disposing && _layoutGeneration != 0 &&
        !Viewport.IsEmpty && (_dirty & Geometry) == 0;

    /// <summary>Finds an addressable element from a complete snapshot that still matches the live session.</summary>
    /// <param name="snapshot">Previously captured semantic tree.</param>
    /// <param name="id">Case-sensitive semantic ID.</param>
    /// <returns>Availability and detached node data, on the UI owner thread.</returns>
    public UiSemanticTargetResult FindSemanticTarget(UiSemanticSnapshot snapshot, string id)
    {
        var status = ResolveSemanticTarget(snapshot, id, out _, out var node);
        return new(status, node);
    }

    /// <summary>Sends one normal input event only when the current hit or focus route starts within the requested target.</summary>
    /// <param name="snapshot">Complete, current snapshot from this session.</param>
    /// <param name="id">Case-sensitive semantic ID.</param>
    /// <param name="input">Pointer coordinates are in root logical units. Keyboard events require existing focus.</param>
    /// <returns>Routing outcome, origin and resulting focus and capture.</returns>
    public UiSemanticInputResult HandleSemanticInput(UiSemanticSnapshot snapshot, string id, UiInput input)
    {
        var status = ResolveSemanticTarget(snapshot, id, out var element, out var node);
        if (status != UiSemanticTargetStatus.Ready) return Result(status, null, InputResult(false));
        if (input.Kind is not (InputKind.PointerMove or InputKind.PointerDown or InputKind.PointerUp or InputKind.Wheel or
            InputKind.KeyDown or InputKind.KeyUp or InputKind.Text))
            return Result(UiSemanticTargetStatus.UnsupportedInput, null, InputResult(false));
        var request = new SemanticInput(snapshot, element!, node!.VisibleBounds);
        var pointer = IsPointer(input);
        var route = CurrentInputTarget(input, pointer);
        status = CheckSemanticRoute(request, input, pointer, route);
        if (status != UiSemanticTargetStatus.Ready) return Result(status, SemanticIdOf(route), InputResult(false));
        var result = RouteInput(input, request, out status, out var routedId);
        return Result(status, routedId, result);

        UiSemanticInputResult Result(UiSemanticTargetStatus outcome, string? hitId, UiInputResult routed) =>
            new(outcome, hitId, SemanticIdOf(_focus), SemanticIdOf(_capture), routed);
    }

    private bool IsCurrent(UiSemanticSnapshot snapshot) => HasCurrentSemanticLayout && snapshot.SessionId == Id &&
        snapshot.TreeGeneration == _treeGeneration && snapshot.LayoutGeneration == _layoutGeneration && snapshot.Viewport == Viewport;

    private UiSemanticTargetStatus ResolveSemanticTarget(UiSemanticSnapshot snapshot, string id, out Element? element, out UiSemanticNode? node)
    {
        VerifyRendering();
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        element = null; node = null;
        if (!IsCurrent(snapshot)) return UiSemanticTargetStatus.StaleSnapshot;
        if (snapshot.IsTruncated || snapshot.Nodes.IsDefault) return UiSemanticTargetStatus.IncompleteSnapshot;
        foreach (var candidate in snapshot.Nodes)
        {
            if (candidate.Id != id) continue;
            if (node != null) { node = null; return UiSemanticTargetStatus.Ambiguous; }
            node = candidate;
        }
        if (node == null) return UiSemanticTargetStatus.NotFound;
        foreach (var candidate in Descendants(Root))
        {
            if (candidate.SemanticId != id) continue;
            if (element != null) { element = null; node = null; return UiSemanticTargetStatus.Ambiguous; }
            element = candidate;
        }
        return element == null ? UiSemanticTargetStatus.NotFound : SemanticAvailability(element);
    }

    private UiSemanticTargetStatus SemanticAvailability(Element element)
    {
        var acceptsInput = true;
        for (Element? ancestor = element; ancestor != null; ancestor = ancestor.Parent)
        {
            if (!ancestor.IsVisible) return UiSemanticTargetStatus.Hidden;
            acceptsInput &= ancestor.IsEnabled && !ancestor.IsInputBlocked;
        }
        return acceptsInput && !LayerBlocksInput(element) ? UiSemanticTargetStatus.Ready : UiSemanticTargetStatus.Disabled;
    }

    private UiSemanticTargetStatus CheckSemanticRoute(SemanticInput request, UiInput input, bool pointer, Element? route)
    {
        if (!IsCurrent(request.Snapshot) || request.Element.IsDisposed || !request.Element.IsAttached)
            return UiSemanticTargetStatus.StaleSnapshot;
        var status = SemanticAvailability(request.Element);
        if (status != UiSemanticTargetStatus.Ready) return status;
        var within = IsWithin(route, request.Element);
        if (!pointer) return within ? UiSemanticTargetStatus.Ready : UiSemanticTargetStatus.NotFocused;
        var captured = _capture != null && ReferenceEquals(route, _capture);
        if (captured && !within) return UiSemanticTargetStatus.PointerCaptured;
        var capturedGesture = captured && input.Kind is (InputKind.PointerMove or InputKind.PointerUp);
        if (!float.IsFinite(input.X) || !float.IsFinite(input.Y) ||
            !capturedGesture && !request.VisibleBounds.Contains(input.X, input.Y))
            return UiSemanticTargetStatus.OutsideTarget;
        return within ? UiSemanticTargetStatus.Ready : UiSemanticTargetStatus.Obstructed;
    }

    private static bool IsWithin(Element? element, Element ancestor)
    {
        for (; element != null; element = element.Parent)
            if (ReferenceEquals(element, ancestor)) return true;
        return false;
    }

    private static string? SemanticIdOf(Element? element)
    {
        for (; element != null; element = element.Parent)
            if (element.SemanticId is { } id) return id;
        return null;
    }

    private readonly record struct SemanticInput(UiSemanticSnapshot Snapshot, Element Element, Rect VisibleBounds);

    private void RefreshParticipants()
    {
        if (!_participantsDirty) return;
        var nodes = Descendants(Root).ToArray();
        _dialogs = nodes.Where(element => element.Get(DialogFocus.Property) != null).ToArray();
        _tooltip.Overlays = nodes.OfType<OverlayHost>().ToArray();
        _participants = nodes.OfType<IUiFrameParticipant>().ToArray();
        _inputLayers = nodes.Where(element => element.Get(InputHandlers.Block) != null).ToArray();
        _windowInputOwners = nodes.Where(element => element is IUiInputObserver ||
                element.Get(InputHandlers.Window) != null || WindowShortcuts.HasBindings(element) ||
                element.Get(InputHandlers.Dismissal) != null)
            .OrderByDescending(element => element.Get(InputHandlers.Window)?.Priority ??
                (element as IUiInputObserver)?.InputPriority ?? 0).ToArray();
        _participantsDirty = false;
    }
    private void AdvanceParticipants()
    {
        RefreshParticipants(); var now = _time.GetTimestamp(); var elapsed = _time.GetElapsedTime(_lastTime, now); _lastTime = now;
        _transitions.Advance();
        var dispatching = _transitions.DispatchingParticipant;
        _transitions.DispatchingParticipant = true;
        try
        {
            foreach (var participant in _participants)
                if (CanAdvance(participant)) participant.AdvanceFrame(elapsed, this);
        }
        finally { _transitions.DispatchingParticipant = dispatching; }
    }

    private bool CanAdvance(IUiFrameParticipant participant) => participant is Element element
        && Eligible(element, allowUnavailable: participant is IUiTreeParticipant) && participant.NeedsFrame;
    /// <summary>Changes viewport; rejects resize while the host has borrowed the current frame.</summary>
    public void Resize(UiViewport viewport)
    {
        VerifyRendering(); viewport.Validate(); if (viewport == Viewport) return;
        try { Rendering.VerifyAvailable(); Rendering.Resize(viewport); }
        catch (UiRenderingException error) { ReportRenderingFailure(error); throw; }
        Viewport = viewport; _tooltip.Cancel(); Invalidated(Invalidation.Layout);
        SetDiagnosticState(_diagnostics);
        ViewportChanged?.Invoke(viewport);
    }
    /// <summary>Applies a theme to the tree.</summary>
    public void SetTheme(Theme theme) { VerifyRendering(); ArgumentNullException.ThrowIfNull(theme); Root.ApplyTheme(theme); }
    /// <summary>Runs posted work, layout and drawing only when invalidated. Returns whether a frame was drawn.</summary>
    public bool Update()
    {
        VerifyRendering(); if (_updating || _layingOut) throw new InvalidOperationException("UI Update cannot be reentrant.");
        _updating = true;
        var diagnostics = _diagnostics;
        var started = diagnostics?.Begin(UiPhase.Update) ?? 0;
        var completed = false;
        try
        {
            Rendering.VerifyAvailable();
            ReleaseDetachedPopups();
            _posted.Drain();
            if (_posted.TakeFrameRequest()) _dirty |= Invalidation.Render;
            VerifyRendering();
            AdvanceParticipants();
            SynchronizeDialogs();
            ClearDetachedInput();
            if (_dirty != 0 && Root.PendingFocus == null) RestoreTreeFocus();
            if (Viewport.IsEmpty || _dirty == 0 && !_tooltip.NeedsUpdate) { completed = true; return false; }
            var work = _dirty; _dirty = 0;
            try
            {
                if ((work & Geometry) != 0) Layout(diagnostics);
                ApplyDeferredFocus();
                var hintChanged = _tooltip.Update(new(Viewport.Width / Viewport.Scale, Viewport.Height / Viewport.Scale), Rendering.TextLayout);
                if (work == 0 && !hintChanged) { completed = true; return false; }
                VerifyRendering(); Draw(diagnostics); completed = true; return true;
            }
            catch { _dirty |= work | Invalidation.Render; throw; }
        }
        catch (UiRenderingException error) { ReportRenderingFailure(error); throw; }
        finally { _updating = false; diagnostics?.End(UiPhase.Update, started, completed); }
    }
    private void Layout(UiDiagnostics? diagnostics)
    {
        _layingOut = true;
        try
        {
            var logical = new Size(Viewport.Width / Viewport.Scale, Viewport.Height / Viewport.Scale);
            var started = diagnostics?.Begin(UiPhase.Measure) ?? 0;
            try { Root.Measure(logical, Rendering.TextLayout); }
            catch { diagnostics?.End(UiPhase.Measure, started, false); throw; }
            diagnostics?.End(UiPhase.Measure, started, true);
            started = diagnostics?.Begin(UiPhase.Arrange) ?? 0;
            try { Root.Arrange(new Rect(0, 0, logical.Width, logical.Height)); }
            catch { diagnostics?.End(UiPhase.Arrange, started, false); throw; }
            _layoutGeneration++;
            diagnostics?.End(UiPhase.Arrange, started, true);
        }
        finally { _layingOut = false; }
    }
    // Do not drain dispatch, advance the clock, draw, or consume render invalidation here.
    private void PrepareInputLayout()
    {
        var pending = _dirty & Geometry;
        if (pending == 0 || Viewport.IsEmpty) return;
        _dirty &= ~pending;
        try { Layout(_diagnostics); }
        catch (UiRenderingException error) { _dirty |= pending; ReportRenderingFailure(error); throw; }
        catch { _dirty |= pending; throw; }
    }
    private void Draw(UiDiagnostics? diagnostics)
    {
        var started = diagnostics?.Begin(UiPhase.Render) ?? 0;
        try { Rendering.Render(Root, Viewport, _presenters); }
        catch { diagnostics?.End(UiPhase.Render, started, false); throw; }
        diagnostics?.End(UiPhase.Render, started, true);
    }
    /// <summary>Routes host input in logical coordinates, applying pending layout without drawing a frame.</summary>
    public UiInputResult HandleInput(UiInput input) => RouteInput(input, null, out _, out _);

    private UiInputResult RouteInput(UiInput input, SemanticInput? semantic, out UiSemanticTargetStatus status, out string? routedId)
    {
        status = UiSemanticTargetStatus.Routed; routedId = null;
        VerifyRendering();
        if (_layingOut) throw new InvalidOperationException("Cannot route input during layout.");
        var keyboard = semantic == null && input.Kind is InputKind.KeyDown or InputKind.KeyUp or InputKind.Text &&
            input.Key != UiKey.Tab;
        // A key can follow activation before the next host update. Deliver bindings already
        // queued for that request before routing the key to its new editor.
        if (keyboard && !_updating && Root.PendingFocus is { Ready: false } request)
            _posted.DrainUntil(() => request.Ready || Root.PendingFocus != request);
        AdvanceParticipants();
        SynchronizeDialogs();
        ClearDetachedInput();
        var pointer = IsPointer(input);
        if (semantic == null && input.Kind != InputKind.FocusLost) PrepareInputLayout();
        if (keyboard) ApplyDeferredFocus();
        if (semantic is { } expected)
        {
            var beforePreview = CurrentInputTarget(input, pointer);
            var outcome = CheckSemanticRoute(expected, input, pointer, beforePreview);
            if (outcome != UiSemanticTargetStatus.Ready)
            { status = outcome; routedId = SemanticIdOf(beforePreview); return InputResult(false); }
        }
        if (input.Kind == InputKind.FocusLost || input.Kind == InputKind.PointerDown && _focus == null) _treeFocus = null;
        if (input.Kind == InputKind.PointerMove && !Viewport.IsEmpty && _capture == null)
            _tooltip.Move(input.X, input.Y);
        else _tooltip.Cancel();
        if (input.Kind == InputKind.KeyDown && input.Key is UiKey.Tab or UiKey.Escape &&
            _dialogStack.TryPeek(out var dialog) && dialog.Policy.Cancel is { } cancel)
        {
            if (input.Key == UiKey.Escape) cancel();
            else MoveTabFocus(dialog.Container, input.Shift);
            status = UiSemanticTargetStatus.Intercepted;
            routedId = SemanticIdOf(dialog.Container);
            return InputResult(true);
        }
        // A window leave updates hover observers without moving a captured drag.
        var previewInput = input.Kind == InputKind.PointerLeave ? new UiInput(InputKind.PointerMove, -1, -1) : input;
        if (input.Kind == InputKind.PointerLeave && _hover is { } hovered)
        {
            _hover = null;
            hovered.IsHovered = false;
        }
        var preferFocusedInput = input.Kind == InputKind.KeyDown && _focus is { } focused &&
            focused.Get(WindowShortcuts.PreferFocusedInput) && Eligible(focused, forInput: true);
        foreach (var element in _windowInputOwners)
        {
            if (!Eligible(element, forInput: true)) continue;
            var handledByDeclaration = element.Get(InputHandlers.Window) is { } handler && handler.Handle(previewInput, this) &&
                input.Kind is not (InputKind.FocusLost or InputKind.PointerLeave);
            if (handledByDeclaration || Eligible(element, forInput: true) &&
                ((!preferFocusedInput && WindowShortcuts.TryExecute(element, input, this)) || HandleDismissal(element, input) ||
                    element is IUiInputObserver observer && observer.PreviewInput(previewInput, this)))
            {
                status = UiSemanticTargetStatus.Intercepted;
                if (semantic != null) routedId = SemanticIdOf(element);
                return InputResult(true);
            }
        }
        if (input.Kind == InputKind.FocusLost) { CancelInput(); return new(false, false, false); }
        if (input.Kind == InputKind.PointerLeave) return InputResult(false);
        if (Viewport.IsEmpty) return new(false, false, _focus != null);
        // A non-consuming preview may have moved or replaced the target.
        if (semantic == null && _windowInputOwners.Length != 0) PrepareInputLayout();
        if (_inputLayers.Length != 0 || _participantsDirty) ClearDetachedInput();
        var target = CurrentInputTarget(input, pointer, includePendingBindings: semantic == null);
        // Consume a pointer event over stale rows so it cannot clear their focus or hit a control behind them.
        if (semantic == null && pointer && target != null && !Eligible(target, forInput: true))
            return InputResult(true);
        if (semantic is { } guarded)
        {
            routedId = SemanticIdOf(target);
            var outcome = CheckSemanticRoute(guarded, input, pointer, target);
            if (outcome != UiSemanticTargetStatus.Ready) { status = outcome; return InputResult(false); }
        }
        if (pointer)
        {
            var hover = Hit(Root, input.X, input.Y);
            if (_hover != hover)
            {
                if (_hover != null) _hover.IsHovered = false;
                _hover = hover;
                if (_hover != null) _hover.IsHovered = true;
                target = CurrentInputTarget(input, pointer);
                if (semantic is { } afterHover)
                {
                    routedId = SemanticIdOf(target);
                    var outcome = CheckSemanticRoute(afterHover, input, pointer, target);
                    if (outcome != UiSemanticTargetStatus.Ready) { status = outcome; return InputResult(false); }
                }
            }
        }
        if (input.Kind == InputKind.KeyDown && target != null && Eligible(target, forInput: true) &&
            ExecuteFocusShortcut(target, new(input.Key, input.Control, input.Shift)) is { } scope)
        {
            status = UiSemanticTargetStatus.Intercepted;
            routedId = SemanticIdOf(scope);
            return InputResult(true);
        }
        var handled = false;
        if (input.Kind == InputKind.KeyDown && input.Key == UiKey.Tab)
        {
            if (_focus != null && Eligible(_focus, forInput: true) && RouteElementInput(_focus, input))
                return new(true, _capture != null, true);
            handled = MoveTabFocus(Root, input.Shift);
        }
        else
        {
            try
            {
                for (var node = target; node != null && Eligible(node, forInput: true); node = node.Parent)
                    if (RouteElementInput(node, input)) { handled = true; break; }
            }
            catch (UiClipboardException error) { handled = true; ClipboardFailed?.Invoke(error); }
        }
        if (!handled && input.Kind == InputKind.KeyDown && target != null && ReferenceEquals(target, _focus) &&
            Eligible(target, forInput: true) &&
            ExecuteFocusShortcut(target, new(input.Key, input.Control, input.Shift), afterInput: true) is { } fallbackScope)
        {
            status = UiSemanticTargetStatus.Intercepted;
            routedId = SemanticIdOf(fallbackScope);
            return InputResult(true);
        }
        if (!handled && preferFocusedInput)
        {
            foreach (var element in _windowInputOwners)
            {
                if (!Eligible(element, forInput: true) || !WindowShortcuts.TryExecute(element, input, this)) continue;
                status = UiSemanticTargetStatus.Intercepted;
                if (semantic != null) routedId = SemanticIdOf(element);
                return InputResult(true);
            }
        }
        if (input.Kind == InputKind.PointerDown && input.Button == 0 && !handled)
        {
            Root.PendingFocus = null;
            _treeFocus = null;
            SetFocus(null);
        }
        return InputResult(handled);
    }
    private bool RouteElementInput(Element element, UiInput input)
    {
        if (element.HandleInput(input, this) ||
            element.Get(InputHandlers.Routed) is { } handler && Eligible(element, forInput: true) && handler(input, this))
            return true;

        if (!ReferenceEquals(element, _focus) || element.Get(InputHandlers.ClipboardCopy) is not { } selectText ||
            !Gestures.Copy.Matches(input with { Shift = false }) || !Eligible(element, forInput: true) || selectText() is not { } text)
            return false;

        SetClipboardText(text);
        return true;
    }

    private Element? ExecuteFocusShortcut(Element target, UiKeyGesture gesture, bool afterInput = false)
    {
        var modal = _dialogStack.TryPeek(out var dialog) && dialog.Policy.Cancel != null ? dialog.Container : null;
        if (modal != null && !Inside(target, modal)) return null;
        for (Element? scope = target; scope != null; scope = scope.Parent)
        {
            if (FocusShortcuts.TryExecute(scope, gesture, afterInput)) return scope;
            if (scope == modal || afterInput && scope.ReservesFocusShortcutAfterInput(gesture)) break;
        }
        return null;
    }

    private static bool IsPointer(UiInput input) => input.Kind is InputKind.PointerMove or InputKind.PointerDown or InputKind.PointerUp or InputKind.Wheel;
    private Element? CurrentInputTarget(UiInput input, bool pointer, bool includePendingBindings = false) =>
        pointer ? _capture ?? Hit(Root, input.X, input.Y, includePendingBindings) : _focus;
    private UiInputResult InputResult(bool handled)
    {
        if (_inputLayers.Length != 0 || _participantsDirty) ClearDetachedInput();
        return new(handled, _capture != null, _focus != null);
    }
    private static IEnumerable<Element> Descendants(Element root)
    { yield return root; foreach (var child in root.Children) foreach (var item in Descendants(child)) yield return item; }
    private bool Eligible(Element element, bool forInput = false, bool allowUnavailable = false, bool ignorePendingBindings = false)
    {
        if (element.IsDisposed || !element.IsAttached) return false;
        for (Element? node = element; node != null; node = node.Parent)
        {
            if ((!allowUnavailable && (!node.IsVisible || !node.IsEnabled)) ||
                forInput && (node.IsExplicitlyInputBlocked || !ignorePendingBindings && node.HasPendingBindingInputBlock)) return false;
            if (node == Root) return !forInput || !LayerBlocksInput(element);
        }
        return false;
    }
    private Element? Hit(Element element, float x, float y, bool includePendingBindings = false)
    {
        if (!Eligible(element, forInput: true, ignorePendingBindings: includePendingBindings) || !element.Bounds.Contains(x, y)) return null;
        if (element.ChildClipBounds.Contains(x, y))
            for (var i = element.Children.Count - 1; i >= 0; i--)
            {
                var hit = Hit(element.Children[i], x, y, includePendingBindings);
                if (hit != null) return hit;
            }
        return element;
    }
    private void ClearDetachedInput()
    {
        if (_focus != null && !Eligible(_focus, forInput: true, ignorePendingBindings: true)) SetFocus(null);
        if (_capture is { } capture && !Eligible(capture, forInput: true))
        {
            _capture = null;
            if (!capture.IsDisposed) capture.OnInputCancelled();
        }
        if (_hover != null && !Eligible(_hover, forInput: true)) { if (!_hover.IsDisposed) _hover.IsHovered = false; _hover = null; }
    }
    private bool _applyingDeferredFocus;
    private void ApplyDeferredFocus()
    {
        if (_applyingDeferredFocus || Root.PendingFocus is not { Ready: true } request ||
            Viewport.IsEmpty || (_dirty & Geometry) != 0) return;
        _applyingDeferredFocus = true;
        try
        {
            if (request.When?.Invoke() != false && Root.PendingFocus == request &&
                request.Target.Bounds is { Width: > 0, Height: > 0 } && WithinFocusScope(request.Target) &&
                CanFocus(request.Target))
            {
                FocusElement(request.Target);
                if (Root.PendingFocus == request && _focus == request.Target) request.OnFocused?.Invoke();
            }
        }
        finally
        {
            if (Root.PendingFocus == request) Root.PendingFocus = null;
            _applyingDeferredFocus = false;
        }
    }

    private void ElementDetaching(Element element)
    {
        if (!_disposing && element is OverlayHost { OwnedPopup: { } popup } host)
            (_detachedPopups ??= []).Add((host, popup));
        if (Root.PendingFocus is { } request && (request.Owner == element || request.Target == element))
            Root.PendingFocus = null;
        _tooltip.Detaching(element);
        if (_treeFocus?.Scope == element) _treeFocus = null;
        if (_focus == element) _focus = null; if (_capture == element) _capture = null; if (_hover == element) _hover = null;
    }

    private void ReleaseDetachedPopups()
    {
        if (_detachedPopups is not { } pending) return;
        _detachedPopups = null;
        List<Exception>? errors = null;
        foreach (var (host, popup) in pending)
        {
            if (host.IsAttached || host.IsDisposed || !ReferenceEquals(host.OwnedPopup, popup)) continue;
            try { host.Close(restoreFocus: false); }
            catch (Exception error) { (errors ??= []).Add(error); }
        }
        TreeChange.ThrowErrors(errors);
    }
    private void SetFocus(Element? element)
    {
        if (_focus == element) return;
        if (_focus is { IsDisposed: false } previous)
        {
            // Losing focus already cancels input. Drop an ineligible capture of that same owner before the callback.
            if (_capture == previous && !Eligible(previous, forInput: true)) _capture = null;
            previous.IsFocused = false;
            previous.OnInputCancelled();
        }
        _focus = element; if (_focus != null) _focus.IsFocused = true;
    }
    /// <inheritdoc />
    public Element? FocusedElement
    {
        get
        {
            VerifyRendering();
            return _focus is { Focusable: true } focus && Eligible(focus, forInput: true, ignorePendingBindings: true) ? focus : null;
        }
    }

    private bool CanFocus(Element element) => Eligible(element, forInput: true) && element.Focusable;

    /// <inheritdoc />
    public void Focus(Element element)
    {
        if (!TryFocus(element)) throw new ArgumentException("Element cannot receive focus.", nameof(element));
    }

    void IInputContext.CloseMenus()
    {
        VerifyRendering();
        RefreshParticipants();
        foreach (var owner in _windowInputOwners)
            if (owner is MenuBar menu && (menu.IsExpanded || menu.IsMenuOpen) && Eligible(menu))
                menu.CloseForWindowInput(this);
    }

    /// <inheritdoc />
    public bool TryFocus(Element element)
    {
        VerifyRendering();
        ArgumentNullException.ThrowIfNull(element);
        if (!CanFocus(element)) return false;
        Root.PendingFocus = null;
        FocusElement(element);
        return true;
    }

    private void FocusElement(Element element)
    {
        RememberTreeFocus(element);
        SetFocus(element);
        var bounds = element.Bounds;
        for (var ancestor = element.Parent; ancestor != null; ancestor = ancestor.Parent)
            if (ancestor is ScrollViewer scroll)
            {
                var previous = scroll.Offset; scroll.BringIntoView(bounds);
                bounds = bounds with { Y = bounds.Y - (scroll.Offset - previous) };
            }
    }
    /// <inheritdoc />
    public void Capture(Element element)
    { VerifyRendering(); if (!Eligible(element, forInput: true)) throw new ArgumentException("Element cannot capture input."); _tooltip.Cancel(); if (_capture != element) _capture?.OnInputCancelled(); _capture = element; }
    /// <inheritdoc />
    public void ReleaseCapture(Element element) { VerifyRendering(); if (_capture == element) _capture = null; }
    /// <inheritdoc />
    public string? GetClipboardText() { VerifyRendering(); return _clipboard?.GetText(); }
    /// <inheritdoc />
    public void SetClipboardText(string text) { VerifyRendering(); _clipboard?.SetText(text); }
    private void CancelInput()
    {
        Root.PendingFocus = null;
        _treeFocus = null;
        _tooltip.Cancel();
        var focus = _focus; var capture = _capture; var hover = _hover;
        _focus = null; _capture = null; _hover = null;
        UiCleanup.Complete(null,
            () => { if (focus is { IsDisposed: false }) focus.IsFocused = false; },
            () => { if (focus is { IsDisposed: false }) focus.OnInputCancelled(); },
            () => { if (capture is { IsDisposed: false } && capture != focus) capture.OnInputCancelled(); },
            () => { if (hover is { IsDisposed: false }) hover.IsHovered = false; });
    }
    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed) return;
        VerifyAccess(); Rendering.VerifyAvailable();
        if (_updating || _layingOut) throw new InvalidOperationException("UI session cannot be disposed during Update or layout.");
        if (_disposing || _reportingFailure) throw new InvalidOperationException("UI session disposal cannot be reentrant or occur during failure notification.");
        if (!Root.IsDisposed) Root.VerifyTreeAccess();
        _disposing = true;
        SetDiagnosticState(_diagnostics);
        var errors = new List<Exception>();
        void Release(Action action) { try { action(); } catch (Exception error) { errors.Add(error); } }
        // Focus-loss callbacks may update bound presentation. Cancel input while their dispatcher is still available,
        // then close it before detaching/disposal; any queued UI work is cancelled rather than run during teardown.
        Release(CancelInput); Release(ReleaseDetachedPopups); _posted.Close(); Root.Invalidated -= Invalidated;
        Release(Root.Dispose); Release(_presenters.Dispose); Release(Rendering.Dispose);
        _disposed = true; _disposing = false;
        _participants = []; _windowInputOwners = []; _inputLayers = []; _tooltip.Overlays = [];
        _dialogs = []; _dialogStack.Clear();
        SetDiagnosticState(_diagnostics);
        var handlers = Disposed; Disposed = null; ClipboardFailed = null; RenderingFailed = null;
        ViewportChanged = null;
        if (handlers != null) foreach (Action<IUiSession> handler in handlers.GetInvocationList()) Release(() => handler(this));
        if (errors.Count != 0) throw new AggregateException("UI session cleanup failed.", errors);
    }
}
