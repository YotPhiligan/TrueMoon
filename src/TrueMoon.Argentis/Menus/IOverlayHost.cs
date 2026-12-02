using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;

namespace TrueMoon.Argentis.Menus;

/// <summary>Borrowed popup operations for a control in an attached UI tree.</summary>
public interface IOverlayHost
{
    /// <summary>Gets the visible popup, if any.</summary>
    Element? Popup { get; }
    /// <summary>Gets the attached owner of the current popup.</summary>
    Element? PopupOwner { get; }
    /// <summary>Adopts a popup at a root-coordinate anchor and remembers where focus should return.</summary>
    void Open(Element owner, Element popup, Rect anchor, IInputContext context, Element? returnFocus = null, bool tooltip = false);
    /// <summary>Disposes the current popup and optionally restores its previous focus target.</summary>
    void Close(bool restoreFocus = true);
}
