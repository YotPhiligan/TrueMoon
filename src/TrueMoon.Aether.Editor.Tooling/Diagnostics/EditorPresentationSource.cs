using TrueMoon.Aether.Tooling.Diagnostics;
using TrueMoon.Alloy.Runtime;

namespace TrueMoon.Aether.Editor.Tooling.Diagnostics;

/// <summary>Samples the current editor surface when a diagnostic snapshot is requested on the UI owner.</summary>
internal sealed class EditorPresentationSource
{
    private readonly WeakReference<IUiSession> _current = new(null!);
    private volatile bool _stopped;

    public void Present(IUiSession ui) => _current.SetTarget(ui);
    public void Stop() => _stopped = true;

    public EditorDiagnosticPresentation? Read()
    {
        if (_stopped || !_current.TryGetTarget(out var ui) || ui.IsDisposed) return null;
        ui.VerifyAccess();
        var viewport = ui.Viewport;
        var backend = ui.Rendering.GetType();
        var device = (ui.Rendering as IUiRenderDiagnostics)?.DeviceInfo;
        return new(backend.FullName ?? backend.Name, viewport.Width, viewport.Height, viewport.Scale,
            device == null ? null : $"{device.Api} / {device.Name} / {device.Vendor} / {device.Version}");
    }
}
