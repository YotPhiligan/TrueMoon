using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;

namespace TrueMoon.Argentis.Menus;

/// <summary>Borrowed popup operations for a control in an attached UI tree.</summary>
public interface IOverlayHost
{
    /// <summary>Whether this host is available in an attached tree.</summary>
    bool IsAttached { get; }
    /// <summary>Raised when the host joins or leaves a UI tree.</summary>
    event Action? AttachmentChanged;
    /// <summary>Raised after a popup is removed and released.</summary>
    event Action? Closed;
    /// <summary>Gets the visible popup, if any.</summary>
    Element? Popup { get; }
    /// <summary>Gets the attached owner of the current popup.</summary>
    Element? PopupOwner { get; }
    /// <summary>Adopts a popup at a root-coordinate anchor and remembers where focus should return.</summary>
    void Open(Element owner, Element popup, Rect anchor, IInputContext context, Element? returnFocus = null, bool tooltip = false);
    /// <summary>Disposes the current popup and optionally restores its previous focus target.</summary>
    void Close(bool restoreFocus = true);
    /// <summary>Updates the anchor when the owner still holds the active popup.</summary>
    void UpdatePopupAnchor(Element owner, Rect anchor);
    /// <summary>Releases a departing owner and hides its popup without restoring focus.</summary>
    /// <remarks>Safe to call during attachment notifications, when structural changes are deferred.</remarks>
    void ReleasePopupOwner(Element owner);
}
