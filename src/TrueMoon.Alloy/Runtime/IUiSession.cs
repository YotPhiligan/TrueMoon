using TrueMoon.Alloy.Runtime.Semantics;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Localization;
using TrueMoon.Argentis.Styling;

namespace TrueMoon.Alloy.Runtime;

/// <summary>Host access to one UI tree and its render surface. The creating host owns disposal.</summary>
public interface IUiSession : IDisposable, IInputContext, IUiViewportGeometry
{
    /// <summary>Stable process-local session identity.</summary>
    long Id { get; }
    /// <summary>Tree owned by this session.</summary>
    Element Root { get; }
    /// <summary>Named theme selection for this session on its owner thread.</summary>
    IUiThemeManager Themes => Root.Themes ?? throw new NotSupportedException("The session root has no theme manager.");
    /// <summary>Language selection and missing-key diagnostics for this session on its owner thread.</summary>
    IUiLanguage Language => Root.AttachedLanguage ?? throw new NotSupportedException("The session root has no language manager.");
    /// <summary>Captures resource resolution issues on the owner thread, including after disposal.</summary>
    IReadOnlyList<UiResourceIssue> ResourceIssues => [];
    /// <summary>Surface used by the host to present or acquire rendered output.</summary>
    IUiRenderSurface Rendering { get; }
    /// <summary>Whether the session has work to process on the UI thread.</summary>
    bool NeedsUpdate { get; }
    /// <summary>Whether the last output still needs to reflect visual changes.</summary>
    bool NeedsRender { get; }
    /// <summary>Dispatch limits selected at creation.</summary>
    UiDispatchOptions DispatchOptions { get; }
    /// <summary>Whether the session has released its resources.</summary>
    bool IsDisposed { get; }
    /// <summary>Whether rendering failed terminally.</summary>
    bool IsFaulted { get; }
    /// <summary>First terminal rendering failure.</summary>
    UiRenderingException? RenderingFailure { get; }
    /// <summary>Current collector, if observation has been enabled.</summary>
    UiDiagnostics? Diagnostics { get; }
    /// <summary>Starts observation or returns the existing collector.</summary>
    UiDiagnostics EnableDiagnostics(long? windowId = null);

    /// <summary>Raised after cleanup completes.</summary>
    event Action<IUiSession>? Disposed;
    /// <summary>Reports clipboard errors during input routing.</summary>
    event Action<UiClipboardException>? ClipboardFailed;
    /// <summary>Reports the first terminal rendering failure.</summary>
    event Action<UiRenderingException>? RenderingFailed;

    /// <summary>Sets the owning host's wake-up callback. The host clears it on detach.</summary>
    /// <remarks>The callback can run on a posting thread. It should signal the host and return promptly.</remarks>
    void SetUpdateSignal(Action? signal);
    /// <summary>Queues work on the UI thread.</summary>
    void Post(Action action);
    /// <summary>Runs work on the UI thread and reports completion.</summary>
    Task InvokeAsync(Action action, CancellationToken cancellationToken = default);
    /// <summary>Requests a redraw from any thread.</summary>
    void RequestFrame();
    /// <summary>Checks thread affinity and lifetime.</summary>
    void VerifyAccess();
    /// <summary>Checks access and the rendering state.</summary>
    void VerifyRendering();
    /// <summary>Records a terminal rendering failure. Returns true on the first report.</summary>
    bool ReportRenderingFailure(UiRenderingException failure);
    /// <summary>Applies framebuffer size and scale.</summary>
    void Resize(UiViewport viewport);
    /// <summary>Applies the theme to the tree.</summary>
    void SetTheme(Theme theme);
    /// <summary>Processes queued work and returns whether a frame was rendered.</summary>
    bool Update();
    /// <summary>Routes input on the UI thread.</summary>
    UiInputResult HandleInput(UiInput input);
    /// <summary>Captures a bounded snapshot of the current UI semantics.</summary>
    UiSemanticSnapshot CaptureSemantics(int maximumNodes = 1024, bool includeAccessibleNames = false);
    /// <summary>Looks up a target using a captured snapshot.</summary>
    UiSemanticTargetResult FindSemanticTarget(UiSemanticSnapshot snapshot, string id);
    /// <summary>Routes input to a target identified in the snapshot.</summary>
    UiSemanticInputResult HandleSemanticInput(UiSemanticSnapshot snapshot, string id, UiInput input);
}
