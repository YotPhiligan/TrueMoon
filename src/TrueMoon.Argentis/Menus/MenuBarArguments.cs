namespace TrueMoon.Argentis.Menus;

/// <summary>Arguments for creating a menu bar through the session's control factory.</summary>
/// <param name="Overlays">Borrowed popup host in the same UI tree.</param>
/// <param name="Groups">Ordered top-level groups to copy at creation.</param>
public readonly record struct MenuBarArguments(IOverlayHost Overlays, IEnumerable<MenuGroup> Groups);
