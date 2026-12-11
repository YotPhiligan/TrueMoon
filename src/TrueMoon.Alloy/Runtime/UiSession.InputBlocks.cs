using TrueMoon.Argentis;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Menus;

namespace TrueMoon.Alloy.Runtime;

internal sealed partial class UiSession
{
    private Element[] _inputLayers = [];

    private bool LayerBlocksInput(Element element)
    {
        RefreshParticipants();
        foreach (var source in _inputLayers)
        {
            if (source.Get(InputHandlers.Block) is not { } block || !IsWithin(element, block.Target)) continue;
            var layer = source is OverlayHost host ? host.InteractivePopup : source;
            if (layer == null || IsWithin(layer, block.Target) || !VisibleInSession(layer)) continue;
            if (!block.WhileDismissalIsActive || source.Get(InputHandlers.Dismissal) is { } dismissal &&
                dismissal.IsActive?.Invoke() != false) return true;
        }
        return false;
    }

    private bool VisibleInSession(Element layer)
    {
        for (Element? node = layer; node != null; node = node.Parent)
        {
            if (!node.IsAttached || node.IsDisposed || !node.IsVisible) return false;
            if (node == Root) return true;
        }
        return false;
    }
}
