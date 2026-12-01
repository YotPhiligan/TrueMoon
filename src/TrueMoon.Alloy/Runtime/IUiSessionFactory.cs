using TrueMoon.Argentis;

namespace TrueMoon.Alloy.Runtime;

/// <summary>Creates UI sessions after their external graphics target becomes ready.</summary>
public interface IUiSessionFactory : IFactory<IUiSession, UiSessionCreation>
{
    /// <summary>Creates a direct host factory using a borrowed backend. Each created session is caller-owned.</summary>
    static IUiSessionFactory ForBackend(IRenderBackend backend)
    {
        ArgumentNullException.ThrowIfNull(backend);
        return new DirectFactory(backend);
    }

    /// <summary>Creates a caller-owned session. Root ownership transfers on success.</summary>
    IUiSession Create(Element root, UiRenderTarget target, UiViewport viewport, IUiClipboard? clipboard = null);

    IUiSession IFactory<IUiSession, UiSessionCreation>.Create(UiSessionCreation arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        return Create(arguments.Root, arguments.Target, arguments.Viewport, arguments.Clipboard);
    }

    private sealed class DirectFactory(IRenderBackend backend) : IUiSessionFactory
    {
        public IUiSession Create(Element root, UiRenderTarget target, UiViewport viewport, IUiClipboard? clipboard = null)
            => UiSession.Create(root, backend, target, viewport, clipboard);
    }
}
