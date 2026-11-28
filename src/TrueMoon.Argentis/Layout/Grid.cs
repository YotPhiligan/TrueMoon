using TrueMoon.Argentis.Painting;

namespace TrueMoon.Argentis.Layout;

/// <summary>
/// A two-axis grid: rows and columns of automatic, starred or fixed tracks, with children placed by attached
/// row/column indices and spans. It emits cell rectangles only; a child keeps its own margin, padding, min/max,
/// explicit size and alignment, which <see cref="Element.Measure"/> and <see cref="Element.Arrange"/> apply.
/// </summary>
/// <remarks>
/// Resolution order is width first: columns resolve from naturally measured content, then each cell re-measures at
/// its resolved width and rows resolve from that. Row growth never feeds back into columns. Along one axis:
/// Pixel tracks keep their extent, Auto tracks take the largest single-track child and then grow for a child that
/// spans several tracks, and Star tracks share what the other tracks leave, proportionally to their share.
/// A Star track on an open-ended axis (for example the scroll axis of <see cref="ScrollViewer"/>) stays at its
/// track minimum, so scrolling content declares its tracks as Auto. When the axis is too small, Star tracks fall
/// back to their minimum first and Auto or Pixel tracks do not shrink: content overflows the grid instead of
/// being clipped. Overlapping cells are allowed and paint in child order, like <see cref="Panel"/>.
/// </remarks>
public sealed class Grid : ElementList
{
    /// <summary>Row index of a child in its owning grid, zero based.</summary>
    public static readonly UiProperty<int> RowProperty = new("Grid.Row", 0, Invalidation.Layout, static v => v >= 0);
    /// <summary>Column index of a child in its owning grid, zero based.</summary>
    public static readonly UiProperty<int> ColumnProperty = new("Grid.Column", 0, Invalidation.Layout, static v => v >= 0);
    /// <summary>How many rows a child covers, at least one.</summary>
    public static readonly UiProperty<int> RowSpanProperty = new("Grid.RowSpan", 1, Invalidation.Layout, static v => v >= 1);
    /// <summary>How many columns a child covers, at least one.</summary>
    public static readonly UiProperty<int> ColumnSpanProperty = new("Grid.ColumnSpan", 1, Invalidation.Layout, static v => v >= 1);
    /// <summary>Distance between rows in logical pixels.</summary>
    public static readonly UiProperty<float> RowSpacingProperty = new("Grid.RowSpacing", 0, Invalidation.Layout, SpacingValue);
    /// <summary>Distance between columns in logical pixels.</summary>
    public static readonly UiProperty<float> ColumnSpacingProperty = new("Grid.ColumnSpacing", 0, Invalidation.Layout, SpacingValue);

    private readonly List<GridTrack> _rows = [], _columns = [];
    private Element[] _cells = [];
    private int[] _row = [], _column = [], _rowSpan = [], _columnSpan = [];
    private float[] _desiredWidth = [], _desiredHeight = [], _cellWidth = [], _cellHeight = [];
    private float[] _rowSize = [], _columnSize = [], _rowOffset = [], _columnOffset = [];
    private int _cellCount;
    internal bool HasSharedTracks { get; private set; }
    private bool _hasNaturalExtents;

    private static bool SpacingValue(float v) => float.IsFinite(v) && v >= 0;

    /// <summary>Row definitions in order. Read-only: change them through <see cref="AddRow"/> or <see cref="SetRows(string)"/>.</summary>
    public IReadOnlyList<GridTrack> Rows => _rows;
    /// <summary>Column definitions in order. Read-only: change them through <see cref="AddColumn"/> or <see cref="SetColumns(string)"/>.</summary>
    public IReadOnlyList<GridTrack> Columns => _columns;

    /// <summary>Distance between rows in logical pixels.</summary>
    public float RowSpacing { get => Get(RowSpacingProperty); set => Set(RowSpacingProperty, value); }
    /// <summary>Distance between columns in logical pixels.</summary>
    public float ColumnSpacing { get => Get(ColumnSpacingProperty); set => Set(ColumnSpacingProperty, value); }

    /// <summary>Appends one row definition and returns it, so its bounds stay addressable.</summary>
    /// <param name="length">Automatic, starred or fixed extent.</param>
    /// <param name="minimum">Smallest extent in logical pixels.</param>
    /// <param name="maximum">Largest extent, or NaN for no upper bound.</param>
    public GridTrack AddRow(GridLength length, float minimum = 0, float maximum = float.NaN)
    {
        VerifyAccess();
        return Add(_rows, length, minimum, maximum);
    }
    /// <summary>Appends one column definition and returns it, so its bounds stay addressable.</summary>
    /// <param name="length">Automatic, starred or fixed extent.</param>
    /// <param name="minimum">Smallest extent in logical pixels.</param>
    /// <param name="maximum">Largest extent, or NaN for no upper bound.</param>
    public GridTrack AddColumn(GridLength length, float minimum = 0, float maximum = float.NaN)
    {
        VerifyAccess();
        return Add(_columns, length, minimum, maximum);
    }

    /// <summary>Replaces every row definition from a specification such as <c>"Auto, 1*, 96"</c>.</summary>
    public void SetRows(string specification) => SetTracks(_rows, GridTrack.ParseSpecification(specification, "rows"), "rows");
    /// <summary>Replaces every column definition from a specification such as <c>"Auto, 1*, 96"</c>.</summary>
    public void SetColumns(string specification) => SetTracks(_columns, GridTrack.ParseSpecification(specification, "columns"), "columns");
    /// <summary>Replaces every row definition. An empty array clears the rows.</summary>
    public void SetRows(GridLength[] lengths) => SetTracks(_rows, Build(lengths), "rows");
    /// <summary>Replaces every column definition. An empty array clears the columns.</summary>
    public void SetColumns(GridLength[] lengths) => SetTracks(_columns, Build(lengths), "columns");

    /// <summary>Places a child in one cell and adds it to the tree.</summary>
    /// <remarks>The placement is validated before the child enters the tree, so a rejected call leaves the grid unchanged.</remarks>
    public Grid Cell(int row, int column, Element child) => Cell(row, column, 1, 1, child);
    /// <summary>Places a child over a span of cells and adds it to the tree.</summary>
    /// <remarks>The placement is validated before the child enters the tree, so a rejected call leaves the grid unchanged.</remarks>
    public Grid Cell(int row, int column, int rowSpan, int columnSpan, Element child)
    {
        VerifyTreeAccess();
        ValidatePlacement(row, column, rowSpan, columnSpan);
        Items.Add(child);
        // The child owns its placement, so a style or a later rewrite addresses the same attached values.
        if (row != 0) child.Set(RowProperty, row);
        if (column != 0) child.Set(ColumnProperty, column);
        if (rowSpan != 1) child.Set(RowSpanProperty, rowSpan);
        if (columnSpan != 1) child.Set(ColumnSpanProperty, columnSpan);
        return this;
    }

    /// <inheritdoc />
    protected override Size MeasureCore(Size available, ITextLayoutService text)
    {
        var scope = FindSharedScope();
        if (scope is { ApplyingSizes: false, CapturingSizes: false })
            throw new InvalidOperationException("Measure shared grid tracks through their SharedSizeScope.");
        var count = Collect();
        EnsureTracks();
        // Automatic tracks size to unconstrained content first, so text does not wrap into a column that has not
        // been sized yet. Only after that does each cell see the width its column really gives it. An empty grid
        // still resolves its fixed and starred tracks, so it keeps the extent those definitions ask for.
        for (var index = 0; index < count; index++)
            _cells[index].Measure(new Size(float.PositiveInfinity, float.PositiveInfinity), text);
        for (var index = 0; index < count; index++) _desiredWidth[index] = _cells[index].DesiredSize.Width;
        Resolve(_columns, _columnSize, _column, _columnSpan, _desiredWidth, available.Width, ColumnSpacing, scope);
        for (var index = 0; index < count; index++)
        {
            _cellWidth[index] = Extent(_columnSize, _column[index], _columnSpan[index], ColumnSpacing);
            _cells[index].Measure(new Size(_cellWidth[index], float.PositiveInfinity), text);
            _desiredHeight[index] = _cells[index].DesiredSize.Height;
        }

        Resolve(_rows, _rowSize, _row, _rowSpan, _desiredHeight, available.Height, RowSpacing, scope);
        for (var index = 0; index < count; index++)
        {
            _cellHeight[index] = Extent(_rowSize, _row[index], _rowSpan[index], RowSpacing);
            // A cell in one automatic row already saw its own height, so only a starred row or a span asks for
            // the third measure pass; the arrangement hands the rest their slot without another measure walk.
            if (_rowSpan[index] > 1 || _rows[_row[index]].Length.Kind == GridLengthKind.Star)
                _cells[index].Measure(new Size(_cellWidth[index], _cellHeight[index]), text);
        }

        if (scope is { CapturingSizes: true })
        {
            CaptureNaturalExtents(_columns, _columnSize);
            CaptureNaturalExtents(_rows, _rowSize);
            _hasNaturalExtents = true;
        }
        return new Size(Total(_columns, _columnSize, ColumnSpacing), Total(_rows, _rowSize, RowSpacing));
    }

    /// <inheritdoc />
    protected override void ArrangeCore(Rect area)
    {
        var scope = FindSharedScope();
        if (scope is { ApplyingSizes: false }) throw new InvalidOperationException("Measure the SharedSizeScope before arranging its grid.");
        var count = Collect();
        EnsureTracks();
        for (var index = 0; index < count; index++)
        {
            _desiredWidth[index] = _cells[index].DesiredSize.Width;
            _desiredHeight[index] = _cells[index].DesiredSize.Height;
        }

        // The slot can be wider or taller than the measure constraint, so the tracks resolve again against the
        // real area: a star track follows the stretch and no child is measured a second time here.
        Resolve(_columns, _columnSize, _column, _columnSpan, _desiredWidth, area.Width, ColumnSpacing, scope);
        Resolve(_rows, _rowSize, _row, _rowSpan, _desiredHeight, area.Height, RowSpacing, scope);
        Offsets(_rows, _rowSize, _rowOffset, RowSpacing);
        Offsets(_columns, _columnSize, _columnOffset, ColumnSpacing);
        for (var index = 0; index < count; index++)
        {
            var column = _column[index];
            var row = _row[index];
            _cells[index].Arrange(new Rect(
                area.X + _columnOffset[column], area.Y + _rowOffset[row],
                Extent(_columnSize, column, _columnSpan[index], ColumnSpacing),
                Extent(_rowSize, row, _rowSpan[index], RowSpacing)));
        }

        var children = Children;
        for (var index = 0; index < children.Count; index++)
            if (!children[index].IsVisible) children[index].Arrange(default);
    }

    private GridTrack Add(List<GridTrack> tracks, GridLength length, float minimum, float maximum)
    {
        var track = new GridTrack(length) { Minimum = minimum };
        track.Maximum = maximum;
        track.Attach(this);
        tracks.Add(track);
        Invalidate(Invalidation.Layout);
        return track;
    }

    /// <summary>A track edit is a layout change for the grid that owns the track.</summary>
    internal void InvalidateForTrack() => Invalidate(Invalidation.Layout);

    internal void RefreshSharedTracks()
    {
        HasSharedTracks = _rows.Exists(static track => track.SharedSizeGroup != null) ||
                          _columns.Exists(static track => track.SharedSizeGroup != null);
        Invalidate(Invalidation.Layout);
    }

    internal void ResetNaturalExtents() => _hasNaturalExtents = false;

    internal void CollectNaturalExtents(SharedSizeScope scope)
    {
        if (!_hasNaturalExtents) return;
        scope.Observe(_columns, isColumn: true);
        scope.Observe(_rows, isColumn: false);
    }

    private static void CaptureNaturalExtents(List<GridTrack> tracks, float[] sizes)
    {
        for (var index = 0; index < tracks.Count; index++)
            if (tracks[index].SharedSizeGroup != null) tracks[index].NaturalExtent = sizes[index];
    }

    private SharedSizeScope? FindSharedScope()
    {
        if (!HasSharedTracks) return null;
        for (var node = Parent; node != null; node = node.Parent)
            if (node is SharedSizeScope scope) return scope;
        throw new InvalidOperationException("Grid tracks with a SharedSizeGroup require a SharedSizeScope ancestor.");
    }

    private static GridTrack[] Build(GridLength[] lengths)
    {
        ArgumentNullException.ThrowIfNull(lengths);
        var tracks = new GridTrack[lengths.Length];
        for (var index = 0; index < lengths.Length; index++) tracks[index] = new GridTrack(lengths[index]);
        return tracks;
    }

    private void SetTracks(List<GridTrack> tracks, GridTrack[] replacement, string name)
    {
        VerifyAccess();
        // A definition set that no longer covers an existing cell would silently drop that child from layout.
        var children = Children;
        for (var index = 0; index < children.Count; index++)
        {
            var child = children[index];
            var start = name == "rows" ? child.Get(RowProperty) : child.Get(ColumnProperty);
            var span = name == "rows" ? child.Get(RowSpanProperty) : child.Get(ColumnSpanProperty);
            if (start + span <= replacement.Length) continue;
            throw new InvalidOperationException(
                $"The {name} set of {replacement.Length} cannot hold a child placed at {name} {start} with span {span}.");
        }

        for (var index = 0; index < tracks.Count; index++) tracks[index].Detach();
        tracks.Clear();
        for (var index = 0; index < replacement.Length; index++)
        {
            replacement[index].Attach(this);
            tracks.Add(replacement[index]);
        }

        RefreshSharedTracks();
    }

    private void ValidatePlacement(int row, int column, int rowSpan, int columnSpan)
    {
        if (row < 0) throw new ArgumentOutOfRangeException(nameof(row), row, "A grid row index is at least zero.");
        if (column < 0) throw new ArgumentOutOfRangeException(nameof(column), column, "A grid column index is at least zero.");
        if (rowSpan < 1) throw new ArgumentOutOfRangeException(nameof(rowSpan), rowSpan, "A grid row span is at least one.");
        if (columnSpan < 1) throw new ArgumentOutOfRangeException(nameof(columnSpan), columnSpan, "A grid column span is at least one.");
        if (_rows.Count == 0 || _columns.Count == 0)
            throw new InvalidOperationException("Declare the rows and columns of a grid before placing a child in it.");
        if (row + rowSpan > _rows.Count)
            throw new ArgumentOutOfRangeException(nameof(row), row,
                $"The span covers rows {row}..{row + rowSpan - 1}, but the grid has {_rows.Count} row(s).");
        if (column + columnSpan > _columns.Count)
            throw new ArgumentOutOfRangeException(nameof(column), column,
                $"The span covers columns {column}..{column + columnSpan - 1}, but the grid has {_columns.Count} column(s).");
    }

    /// <summary>Collects visible children with their placement, clamping a span to the tracks that exist.</summary>
    private int Collect()
    {
        var children = Children;
        var count = 0;
        for (var index = 0; index < children.Count; index++)
        {
            var child = children[index];
            if (!child.IsVisible) continue;
            if (count == _cells.Length) GrowCells(count + 1);
            var row = child.Get(RowProperty);
            var column = child.Get(ColumnProperty);
            if (row >= _rows.Count || column >= _columns.Count)
                throw new InvalidOperationException(
                    $"A grid child is placed at row {row}, column {column}, but the grid has {_rows.Count} row(s) and {_columns.Count} column(s).");
            _cells[count] = child;
            _row[count] = row;
            _column[count] = column;
            _rowSpan[count] = Math.Min(child.Get(RowSpanProperty), _rows.Count - row);
            _columnSpan[count] = Math.Min(child.Get(ColumnSpanProperty), _columns.Count - column);
            count++;
        }

        _cellCount = count;
        return count;
    }

    private void GrowCells(int needed)
    {
        var size = _cells.Length == 0 ? 8 : _cells.Length;
        while (size < needed) size *= 2;
        Array.Resize(ref _cells, size);
        Array.Resize(ref _row, size);
        Array.Resize(ref _column, size);
        Array.Resize(ref _rowSpan, size);
        Array.Resize(ref _columnSpan, size);
        Array.Resize(ref _desiredWidth, size);
        Array.Resize(ref _desiredHeight, size);
        Array.Resize(ref _cellWidth, size);
        Array.Resize(ref _cellHeight, size);
    }

    private void EnsureTracks()
    {
        if (_rowSize.Length < _rows.Count)
        {
            Array.Resize(ref _rowSize, _rows.Count);
            Array.Resize(ref _rowOffset, _rows.Count);
        }

        if (_columnSize.Length < _columns.Count)
        {
            Array.Resize(ref _columnSize, _columns.Count);
            Array.Resize(ref _columnOffset, _columns.Count);
        }
    }

    /// <summary>
    /// Resolves one axis: fixed extents, then automatic tracks from the children that fill a single track, then the
    /// star share, then one growth pass for spans across tracks of different kinds, and finally the star share again
    /// because the fixed part may have grown. Every pass is bounded by the track count, and none iterates to a
    /// visual convergence.
    /// </summary>
    private void Resolve(List<GridTrack> tracks, float[] size, int[] index, int[] span, float[] desired, float limit, float spacing,
        SharedSizeScope? scope)
    {
        var count = tracks.Count;
        for (var track = 0; track < count; track++)
            size[track] = tracks[track].Length.Kind == GridLengthKind.Pixel ? tracks[track].Length.Value : 0;
        for (var cell = 0; cell < _cellCount; cell++)
        {
            if (span[cell] != 1 || tracks[index[cell]].Length.Kind != GridLengthKind.Auto) continue;
            size[index[cell]] = Math.Max(size[index[cell]], desired[cell]);
        }

        for (var track = 0; track < count; track++)
            if (tracks[track].Length.Kind != GridLengthKind.Star) size[track] = tracks[track].Clamp(size[track]);

        var shared = scope is { ApplyingSizes: true };
        if (shared)
            for (var track = 0; track < count; track++)
                if (tracks[track].SharedSizeGroup is { } group) size[track] = scope!.Extent(group);

        Share(tracks, size, limit, spacing);
        for (var cell = 0; cell < _cellCount; cell++)
        {
            if (span[cell] < 2) continue;
            var deficit = desired[cell] - Extent(size, index[cell], span[cell], spacing);
            if (deficit > 0) GrowAutomatic(tracks, size, index[cell], span[cell], deficit, shared);
        }

        Share(tracks, size, limit, spacing);
    }

    /// <summary>Hands the remaining axis space to the star tracks, proportionally to their share and inside their bounds.</summary>
    private static void Share(List<GridTrack> tracks, float[] size, float limit, float spacing)
    {
        float used = 0;
        var stars = 0;
        for (var track = 0; track < tracks.Count; track++)
        {
            if (tracks[track].Length.Kind != GridLengthKind.Star) { used += size[track]; continue; }
            // An open-ended axis has nothing to share, which leaves a star track at its minimum: that is the
            // contract inside a ScrollViewer, where the scroll axis is unbounded.
            size[track] = tracks[track].Minimum;
            used += size[track];
            stars++;
        }

        if (stars == 0 || !float.IsFinite(limit)) return;
        var extra = limit - used - spacing * Math.Max(0, tracks.Count - 1);
        for (var guard = stars; extra > 1e-4f && guard > 0; guard--)
        {
            float shares = 0;
            for (var track = 0; track < tracks.Count; track++)
                if (tracks[track].Length.Kind == GridLengthKind.Star && !AtMaximum(tracks[track], size[track])) shares += tracks[track].Length.Value;
            if (shares <= 0) break;

            var given = 0f;
            for (var track = 0; track < tracks.Count; track++)
            {
                if (tracks[track].Length.Kind != GridLengthKind.Star || AtMaximum(tracks[track], size[track])) continue;
                var room = tracks[track].Clamp(size[track] + extra * tracks[track].Length.Value / shares) - size[track];
                size[track] += room;
                given += room;
            }

            extra -= given;
            if (given <= 0) break;
        }
    }

    /// <summary>Adds a span deficit to the automatic tracks inside that span, split equally and bounded by their maximum.</summary>
    private static void GrowAutomatic(List<GridTrack> tracks, float[] size, int start, int length, float deficit, bool shared)
    {
        var automatic = 0;
        for (var track = start; track < start + length; track++)
            if (CanGrow(tracks[track], shared)) automatic++;
        for (var guard = automatic; deficit > 1e-4f && guard > 0; guard--)
        {
            var roomy = 0;
            for (var track = start; track < start + length; track++)
                if (CanGrow(tracks[track], shared) && !AtMaximum(tracks[track], size[track])) roomy++;
            if (roomy == 0) break;

            var given = 0f;
            for (var track = start; track < start + length; track++)
            {
                if (!CanGrow(tracks[track], shared)) continue;
                var room = tracks[track].Clamp(size[track] + deficit / roomy) - size[track];
                size[track] += room;
                given += room;
            }

            deficit -= given;
            if (given <= 0) break;
        }
    }

    private static bool CanGrow(GridTrack track, bool shared) =>
        track.Length.Kind == GridLengthKind.Auto && (!shared || track.SharedSizeGroup == null);

    private static bool AtMaximum(GridTrack track, float size) => !float.IsNaN(track.Maximum) && size >= track.Maximum;

    private static float Extent(float[] size, int start, int span, float spacing)
    {
        float total = spacing * (span - 1);
        for (var track = start; track < start + span; track++) total += size[track];
        return total;
    }

    private static float Total(List<GridTrack> tracks, float[] size, float spacing) =>
        tracks.Count == 0 ? 0 : Extent(size, 0, tracks.Count, spacing);

    private static void Offsets(List<GridTrack> tracks, float[] size, float[] offset, float spacing)
    {
        float cursor = 0;
        for (var track = 0; track < tracks.Count; track++)
        {
            offset[track] = cursor;
            cursor += size[track] + spacing;
        }
    }
}
