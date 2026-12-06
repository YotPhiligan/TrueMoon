using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;

namespace TrueMoon.Argentis;

public sealed partial class TreeView
{
    private long _selectionVersion;
    internal Func<(IEnumerable<MenuAction> Actions, Func<bool> IsCurrent)?>? ContextMenu { get; set; }
    internal Func<bool>? SynchronizeContextMenuSelection { get; set; }

    /// <summary>Opens the declared menu for the selected row, optionally at a supplied logical anchor.</summary>
    /// <returns>Whether a menu was opened.</returns>
    public bool OpenContextMenu(IInputContext context, Rect? anchor = null)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(context);
        if (_pressed != null || !IsEffectivelyEnabled || OverlayHost.FindAttached(this, outermost: true) is not { } host ||
            ContextMenu == null)
            return false;

        var attachment = AttachmentVersion;
        if (SynchronizeContextMenuSelection?.Invoke() == false || AttachmentVersion != attachment ||
            ContextMenu?.Invoke() is not { } menu) return false;

        var selection = _selectionVersion;
        bool IsCurrent() => IsAttached && AttachmentVersion == attachment && _selectionVersion == selection && menu.IsCurrent();
        var location = anchor ?? (_selected is { } id ? GetItemBounds(id) : null) ?? Bounds;
        return host.OpenContextMenu(this, menu.Actions, location, context, IsCurrent);
    }

    internal void InvalidateContextMenu() =>
        OverlayHost.FindAttached(this, outermost: true)?.InvalidateContextMenu(this);

    private bool HandleContextMenuInput(UiInput input, IInputContext context)
    {
        if (ContextMenu == null || _pressed != null) return false;
        if (input.Kind == InputKind.KeyDown && input.Key == UiKey.F10 && input.Shift && IsFocused)
            return OpenContextMenu(context);
        if (input.Kind != InputKind.PointerDown || input.Button != 1 || !VisibleArea().Contains(input.X, input.Y))
            return false;

        context.Focus(this);
        var row = HitRow(input.X, input.Y);
        Select(row < 0 ? null : _rows[row].Item.Id);
        OpenContextMenu(context, new Rect(input.X, input.Y, 0, 0));
        return true;
    }
}
