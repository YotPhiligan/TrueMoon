namespace TrueMoon.Argentis.Layout;

internal sealed class TreeLabelAnchor(TreeView tree) : ContentControl
{
    internal static readonly UiProperty<string?> ItemIdProperty = new("ItemId", null, Invalidation.Layout);

    internal Rect? LabelBounds() => Get(ItemIdProperty) is { } id ? tree.GetItemLabelBounds(id) : null;

    internal override bool BlocksChildInput => LabelBounds() == null;
}
