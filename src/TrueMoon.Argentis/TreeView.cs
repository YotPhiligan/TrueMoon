using System.Globalization;
using System.Runtime.InteropServices;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;

namespace TrueMoon.Argentis;

/// <summary>Retained single-selection tree with clipped row drawing, keyboard navigation and parent drag/drop.
/// Use a ScrollViewer for scrolling. Consumers own edits; this control owns only expansion and input state.</summary>
public sealed partial class TreeView : Element, ITreeView
{
    /// <summary>Whether parent changes can be requested. Selection/navigation remain available when false.</summary>
    public static readonly UiProperty<bool> MoveEnabledProperty = new("MoveEnabled", false);
    /// <summary>Enables before/after edge drops and Ctrl+Up/Down placement requests. Parent-only behavior is the default.</summary>
    public static readonly UiProperty<bool> ReorderEnabledProperty = new("ReorderEnabled", false);
    /// <summary>Logical row height.</summary>
    [FluentStyleProperty]
    public static readonly UiProperty<float> RowHeightProperty = new("RowHeight", 24, Invalidation.Layout, v => float.IsFinite(v) && v > 0 && v <= 128);
    /// <summary>Logical indentation per level.</summary>
    [FluentStyleProperty]
    public static readonly UiProperty<float> IndentProperty = new("Indent", 16, Invalidation.Layout, v => float.IsFinite(v) && v >= 0 && v <= 64);
    private IReadOnlyList<TreeItem> _items = Array.Empty<TreeItem>(), _visible = Array.Empty<TreeItem>();
    private Dictionary<string, TreeItem> _byId = new(StringComparer.Ordinal);
    private Dictionary<string, List<TreeItem>> _children = new(StringComparer.Ordinal);
    private readonly HashSet<string> _expanded = new(StringComparer.Ordinal);
    private readonly List<Row> _rows = [];
    private string? _selected, _hover, _pressed, _dropParent;
    private string? _dropAnchor;
    private long? _pressedMoveRevision;
    private TreeDropPosition _dropPosition;
    private float _downX, _downY;
    private bool _dragging, _dropValid, _reveal;
    private IInputContext? _capture;
    private ITextLayoutService? _text;
    internal Func<long?>? MoveRevision { get; set; }
    /// <summary>Creates an empty tree. No services, models or caller items are owned.</summary>
    public TreeView()
    {
        PropertyChanged += Changed;
        AttachmentChanged += Attachment;
    }
    /// <summary>Gets immutable item data in declaration order.</summary>
    public IReadOnlyList<TreeItem> Items => _items;
    /// <summary>Gets visible preorder after expansion.</summary>
    public IReadOnlyList<TreeItem> VisibleItems => _visible;
    /// <inheritdoc />
    public string? SelectedId => _selected;
    internal bool ContainsItem(string id) => _byId.ContainsKey(id);
    /// <summary>Gets or sets parent-move admission.</summary>
    public bool MoveEnabled { get => Get(MoveEnabledProperty); set => Set(MoveEnabledProperty, value); }
    /// <summary>Gets or sets optional sibling placement input.</summary>
    public bool ReorderEnabled { get => Get(ReorderEnabledProperty); set => Set(ReorderEnabledProperty, value); }
    /// <summary>Gets or sets logical row height.</summary>
    public float RowHeight { get => Get(RowHeightProperty); set => Set(RowHeightProperty, value); }
    /// <summary>Gets or sets logical level indentation.</summary>
    public float Indent { get => Get(IndentProperty); set => Set(IndentProperty, value); }
    /// <inheritdoc />
    public override bool Focusable => true;
    /// <inheritdoc />
    [FluentEvent("tree")]
    public event Action<string?>? SelectionChanged;
    /// <summary>Raised when branch expansion changes.</summary>
    public event Action<string, bool>? ExpansionChanged;
    /// <inheritdoc />
    [FluentEvent("tree")]
    public event Action<TreeMove>? MoveRequested;
    /// <summary>Raised for admitted before/after requests; consumers commit their own ordering.</summary>
    [FluentEvent("tree")]
    public event Action<TreePlacement>? PlacementRequested;

    /// <inheritdoc />
    public void SetItems(IEnumerable<TreeItem> items)
    {
        VerifyAccess(); ArgumentNullException.ThrowIfNull(items);
        var values = new List<TreeItem>();
        foreach (var item in items)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.Id) || item.Text == null ||
                item.Text.Contains('\r') || item.Text.Contains('\n') || !Enum.IsDefined(item.Icon))
                throw new ArgumentException("Tree items require a key, single-line label and valid icon.", nameof(items));
            if (item.Detail is { Count: < 0 })
                throw new ArgumentException("Tree row counts must be nonnegative.", nameof(items));
            values.Add(item);
        }
        var byId = new Dictionary<string, TreeItem>(StringComparer.Ordinal);
        foreach (var item in values)
            if (!byId.TryAdd(item.Id, item)) throw new ArgumentException("Duplicate tree key.", nameof(items));
        var visited = new Dictionary<string, bool>(values.Count, StringComparer.Ordinal);
        var path = new List<string>();
        foreach (var item in values)
        {
            for (string? current = item.Id; current != null;)
            {
                if (visited.TryGetValue(current, out var complete))
                {
                    if (!complete) throw new ArgumentException("Cyclic tree parent.", nameof(items));
                    break;
                }
                if (!byId.TryGetValue(current, out var node)) throw new ArgumentException("Missing tree parent.", nameof(items));
                visited.Add(current, false);
                path.Add(current);
                current = node.ParentId;
            }
            foreach (var id in path) visited[id] = true;
            path.Clear();
        }
        CancelMove();
        if (_items.SequenceEqual(values)) return;
        _items = Array.AsReadOnly(values.ToArray()); _byId = byId;
        _children = byId.Keys.ToDictionary(id => id, _ => new List<TreeItem>(), StringComparer.Ordinal);
        foreach (var item in values) if (item.ParentId != null) _children[item.ParentId].Add(item);
        _expanded.IntersectWith(byId.Keys);
        var removed = _selected != null && !byId.ContainsKey(_selected);
        if (removed) _selected = null;
        _hover = null; Rebuild();
        if (removed) NotifySelectionChanged();
    }

    /// <summary>Replaces the snapshot using a typed source and its immutable row projection.</summary>
    public void SetItems<TItem>(IEnumerable<TItem> source, Func<TItem, TreeItem> describe)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(describe);
        SetItems(source.Select(describe));
    }
    /// <summary>Gets whether a branch is expanded.</summary>
    /// <param name="id">Existing key.</param><returns>Stored expansion state.</returns>
    public bool IsExpanded(string id) { VerifyAccess(); RequireItem(id); return _expanded.Contains(id); }
    /// <inheritdoc />
    public void SetExpanded(string id, bool expanded)
    {
        VerifyAccess(); RequireItem(id);
        if (_children[id].Count == 0 || (expanded ? !_expanded.Add(id) : !_expanded.Remove(id))) return;
        CancelMove(); Rebuild();
        if (!expanded && _selected != null && !_visible.Any(item => item.Id == _selected)) Select(id);
        ExpansionChanged?.Invoke(id, expanded);
    }
    /// <inheritdoc />
    public void Select(string? id)
    {
        VerifyAccess();
        if (id != null)
        {
            var item = RequireItem(id); var changed = false;
            for (var parent = item.ParentId; parent != null; parent = _byId[parent].ParentId) changed |= _expanded.Add(parent);
            if (changed) Rebuild();
        }
        var previous = _selected; _selected = id;
        if (id != null) { _reveal = true; Invalidate(Invalidation.Layout); }
        else if (previous != null) Invalidate();
        if (previous != id) NotifySelectionChanged();
    }

    private void NotifySelectionChanged()
    {
        _selectionVersion++;
        SelectionChanged?.Invoke(_selected);
    }
    /// <summary>Gets current logical row bounds, or null for an absent/collapsed item.</summary>
    /// <param name="id">Stable key.</param><returns>Row bounds before ancestor clipping.</returns>
    public Rect? GetItemBounds(string id)
    {
        VerifyAccess(); ArgumentNullException.ThrowIfNull(id);
        var index = _rows.FindIndex(row => row.Item.Id == id);
        return index < 0 ? null : RowBounds(index);
    }

    /// <summary>Gets the label slot after indentation and icons, in logical root coordinates.</summary>
    /// <param name="id">Stable item key.</param><returns>Label bounds, or null for an absent or collapsed item.</returns>
    public Rect? GetItemLabelBounds(string id)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(id);
        var index = _rows.FindIndex(row => row.Item.Id == id);
        if (index < 0) return null;
        var bounds = RowBounds(index);
        var row = _rows[index];
        var width = Math.Max(0, bounds.Width - 36);
        var indent = Math.Min(row.Depth * Indent, width);
        var detail = DetailExtent(in row, width - indent);
        return new Rect(bounds.X + indent + 34, bounds.Y, Math.Max(0, bounds.Width - indent - 34 - detail), bounds.Height);
    }
    private TreeItem RequireItem(string id) => id != null && _byId.TryGetValue(id, out var item) ? item :
        throw new ArgumentException("The tree item does not exist.", nameof(id));
    private void Rebuild()
    {
        _rows.Clear();
        var pending = new Stack<Row>(_items.Where(item => item.ParentId == null).Reverse().Select(item => new Row(item, 0)));
        while (pending.TryPop(out var row))
        {
            var children = _children[row.Item.Id];
            row.HasChildren = children.Count != 0;
            row.Expanded = _expanded.Contains(row.Item.Id);
            row.DetailText = row.Item.Detail?.Count.ToString(CultureInfo.InvariantCulture);
            _rows.Add(row);
            if (!row.Expanded) continue;
            for (var i = children.Count - 1; i >= 0; i--) pending.Push(new(children[i], row.Depth + 1));
        }
        _visible = Array.AsReadOnly(_rows.Select(row => row.Item).ToArray());
        Invalidate(Invalidation.Layout);
    }
    /// <inheritdoc />
    protected override Size MeasureCore(Size available, ITextLayoutService text)
    {
        _text = text;
        float width = 0;
        foreach (ref var row in CollectionsMarshal.AsSpan(_rows))
        {
            row.TextWidth = text.Measure(row.Item.Text, FontSize, FontFamily, FontWeight, FontItalic).Width;
            row.DetailWidth = row.DetailText is { } detail ? text.Measure(detail, FontSize, FontFamily, FontWeight, FontItalic).Width : 0;
            width = Math.Max(width, row.TextWidth + row.Depth * Indent + 36 + (row.DetailText == null ? 0 : row.DetailWidth + DetailGap));
        }
        return new(Math.Min(available.Width, width), _rows.Count * RowHeight);
    }
    /// <inheritdoc />
    protected override void ArrangeCore(Rect area)
    {
        if (!_reveal || _selected == null || GetItemBounds(_selected) is not { } selectedBounds) return;
        _reveal = false;
        for (var parent = Parent; parent != null; parent = parent.Parent)
            if (parent is ScrollViewer scroll) { scroll.BringIntoView(selectedBounds); break; }
    }
    internal Rect RowBounds(int index)
    {
        var area = Bounds.Deflate(Padding);
        return new(area.X, area.Y + index * RowHeight, area.Width, RowHeight);
    }
    internal Rect VisibleArea()
    {
        var area = Bounds.Deflate(Padding);
        for (var parent = Parent; parent != null; parent = parent.Parent)
        {
            var clip = parent.ChildClipBounds; var x = Math.Max(area.X, clip.X); var y = Math.Max(area.Y, clip.Y);
            area = new(x, y, Math.Max(0, Math.Min(area.X + area.Width, clip.X + clip.Width) - x),
                Math.Max(0, Math.Min(area.Y + area.Height, clip.Y + clip.Height) - y));
        }
        return area;
    }
    private int HitRow(float x, float y)
    {
        if (!VisibleArea().Contains(x, y)) return -1;
        var index = (int)MathF.Floor((y - Bounds.Y - Padding.Top) / RowHeight);
        return index >= 0 && index < _rows.Count ? index : -1;
    }
    internal ReadOnlySpan<Row> Rows => CollectionsMarshal.AsSpan(_rows);
    internal string? HoveredId => _hover;
    internal bool HasDropTarget => _dragging && _dropValid;
    internal TreeDropPosition DropPosition => _dropPosition;
    internal string? DropParent => _dropParent;
    internal string? DropAnchor => _dropAnchor;

    private const float DetailGap = 6;
    internal float DetailExtent(in Row row, float contentWidth) =>
        row.DetailText != null && contentWidth >= row.DetailWidth + DetailGap + FontSize ? row.DetailWidth + DetailGap : 0;

    internal string FitLabel(in Row row, float width)
    {
        var value = row.Item.Text;
        if (row.TextWidth <= width || _text == null) return value;
        var low = 0; var high = value.Length;
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (_text.Measure(value[..middle] + "…", FontSize, FontFamily, FontWeight, FontItalic).Width <= width) low = middle; else high = middle - 1;
        }
        if (low > 0 && char.IsHighSurrogate(value[low - 1])) low--;
        return low == 0 ? "" : value[..low] + "…";
    }
    /// <inheritdoc />
    public override bool HandleInput(UiInput input, IInputContext context)
    {
        if (!IsEffectivelyEnabled) { CancelMove(); return false; }
        if (HandleContextMenuInput(input, context)) return true;
        if (input.Kind is InputKind.PointerDown or InputKind.PointerUp && input.Button != 0) return false;
        if (input.Kind == InputKind.PointerDown)
        {
            context.Focus(this);
            var index = HitRow(input.X, input.Y); if (index < 0) return true;
            var row = _rows[index]; var bounds = RowBounds(index);
            var x = bounds.X + Math.Min(row.Depth * Indent, Math.Max(0, bounds.Width - 36));
            if (_children[row.Item.Id].Count != 0 && input.X >= x && input.X < x + 16)
            { SetExpanded(row.Item.Id, !_expanded.Contains(row.Item.Id)); return true; }
            Select(row.Item.Id);
            if (MoveEnabled)
            {
                _pressedMoveRevision = MoveRevision?.Invoke();
                _pressed = row.Item.Id; _downX = input.X; _downY = input.Y; _capture = context; context.Capture(this);
            }
            return true;
        }
        if (input.Kind == InputKind.PointerMove)
        {
            var index = HitRow(input.X, input.Y); var hover = index < 0 ? null : _rows[index].Item.Id;
            if (_hover != hover) { _hover = hover; Invalidate(); }
            if (_pressed == null) return false;
            if (CancelOutdatedMove()) return true;
            if (!_dragging && MathF.Pow(input.X - _downX, 2) + MathF.Pow(input.Y - _downY, 2) >= 16) _dragging = true;
            if (_dragging) { UpdateDrop(input.X, input.Y); Invalidate(); }
            return true;
        }
        if (input.Kind == InputKind.PointerUp && _pressed != null)
        {
            if (CancelOutdatedMove()) return true;
            if (_dragging) UpdateDrop(input.X, input.Y);
            var move = _dragging && _dropValid && MoveEnabled ? new TreeMove(_pressed, _dropParent) : (TreeMove?)null;
            var placement = move != null && _dropPosition != TreeDropPosition.Into && _dropAnchor != null ? new TreePlacement(_pressed, _dropParent, _dropAnchor, _dropPosition) : (TreePlacement?)null;
            CancelMove();
            if (placement is { } relative) PlacementRequested?.Invoke(relative);
            else if (move is { } request) MoveRequested?.Invoke(request);
            return true;
        }
        if (input.Kind != InputKind.KeyDown) return false;
        if (input.Key == UiKey.Escape && _pressed != null) { CancelMove(); return true; }
        if (_rows.Count == 0) return false;
        var selectedIndex = _rows.FindIndex(row => row.Item.Id == _selected);
        var selectedItem = selectedIndex < 0 ? null : _rows[selectedIndex].Item;
        if (ReorderEnabled && input.Control && input.Key is UiKey.Up or UiKey.Down)
        {
            if (!MoveEnabled || selectedItem == null) return false;
            var siblings = _items.Where(item => item.ParentId == selectedItem.ParentId).ToList();
            var index = siblings.FindIndex(item => item.Id == selectedItem.Id); var target = index + (input.Key == UiKey.Up ? -1 : 1);
            if (target >= 0 && target < siblings.Count)
                PlacementRequested?.Invoke(new(selectedItem.Id, selectedItem.ParentId, siblings[target].Id, input.Key == UiKey.Up ? TreeDropPosition.Before : TreeDropPosition.After));
            return true;
        }
        if (input.Control && input.Key is UiKey.Left or UiKey.Right)
        {
            if (!MoveEnabled || selectedItem == null) return false;
            string? parent = null;
            if (input.Key == UiKey.Left)
            { if (selectedItem.ParentId == null) return true; parent = _byId[selectedItem.ParentId].ParentId; }
            else
            {
                var siblings = _items.Where(item => item.ParentId == selectedItem.ParentId).ToList();
                var index = siblings.FindIndex(item => item.Id == selectedItem.Id); if (index <= 0) return true;
                parent = siblings[index - 1].Id;
            }
            if (CanMove(selectedItem.Id, parent)) MoveRequested?.Invoke(new(selectedItem.Id, parent));
            return true;
        }
        switch (input.Key)
        {
            case UiKey.Up: Select(_rows[Math.Max(0, selectedIndex - 1)].Item.Id); return true;
            case UiKey.Down: Select(_rows[Math.Min(_rows.Count - 1, selectedIndex + 1)].Item.Id); return true;
            case UiKey.Home: Select(_rows[0].Item.Id); return true;
            case UiKey.End: Select(_rows[^1].Item.Id); return true;
            case UiKey.Left when selectedItem != null:
                if (_expanded.Contains(selectedItem.Id)) SetExpanded(selectedItem.Id, false);
                else if (selectedItem.ParentId != null) Select(selectedItem.ParentId);
                return true;
            case UiKey.Right when selectedItem != null && _children[selectedItem.Id].Count != 0:
                if (_expanded.Contains(selectedItem.Id)) Select(_children[selectedItem.Id][0].Id); else SetExpanded(selectedItem.Id, true);
                return true;
            case UiKey.Enter or UiKey.Space when selectedItem != null:
                SetExpanded(selectedItem.Id, !_expanded.Contains(selectedItem.Id)); return true;
            default: return false;
        }
    }
    private bool CanMove(string id, string? parent)
    {
        if (_byId[id].ParentId == parent) return false;
        for (var current = parent; current != null; current = _byId[current].ParentId) if (current == id) return false;
        return true;
    }
    private void UpdateDrop(float x, float y)
    {
        var index = HitRow(x, y); _dropParent = index < 0 ? null : _rows[index].Item.Id;
        _dropPosition = TreeDropPosition.Into; _dropAnchor = null;
        if (ReorderEnabled && index >= 0)
        {
            var bounds = RowBounds(index); var offset = y - bounds.Y;
            if (offset < RowHeight / 4 || offset >= RowHeight * 3 / 4)
            {
                _dropPosition = offset < RowHeight / 4 ? TreeDropPosition.Before : TreeDropPosition.After;
                _dropAnchor = _rows[index].Item.Id; _dropParent = _rows[index].Item.ParentId;
            }
        }
        _dropValid = VisibleArea().Contains(x, y) && _pressed != null && (_dropPosition == TreeDropPosition.Into ? CanMove(_pressed, _dropParent) : CanPlace(_pressed, _dropParent, _dropAnchor!));
    }
    private bool CanPlace(string id, string? parent, string anchor)
    {
        if (id == anchor) return false;
        for (var current = parent; current != null; current = _byId[current].ParentId) if (current == id) return false;
        return true;
    }
    /// <summary>Cancels a pending gesture and releases its owned capture without requesting an edit.</summary>
    public void CancelMove()
    {
        VerifyAccess(); var context = _capture; var changed = _pressed != null;
        _capture = null; _pressed = null; _dragging = _dropValid = false; _dropParent = _dropAnchor = null; _dropPosition = TreeDropPosition.Into;
        if (context != null) context.ReleaseCapture(this);
        if (changed) Invalidate();
    }

    internal bool CancelOutdatedMove()
    {
        if (_pressed == null || _pressedMoveRevision == MoveRevision?.Invoke()) return false;
        CancelMove();
        return true;
    }
    private void Changed(Element sender, object property)
    {
        if (ReferenceEquals(property, MoveEnabledProperty) && !MoveEnabled ||
            ReferenceEquals(property, ReorderEnabledProperty) || ReferenceEquals(property, RowHeightProperty) || ReferenceEquals(property, IndentProperty)) CancelMove();
    }
    private void Attachment() { if (!IsAttached) CancelMove(); }
    /// <inheritdoc />
    public override void OnInputCancelled() => CancelMove();
    /// <inheritdoc />
    public override void Dispose()
    {
        try { base.Dispose(); }
        finally
        {
            if (IsDisposed)
            { _capture = null; _pressed = null; SelectionChanged = null; ExpansionChanged = null; MoveRequested = null; PlacementRequested = null; _text = null; ContextMenu = null; MoveRevision = null; }
        }
    }
    internal record struct Row(TreeItem Item, int Depth)
    {
        internal bool HasChildren, Expanded;
        internal string? DetailText;
        internal float TextWidth, DetailWidth;
    }
}
