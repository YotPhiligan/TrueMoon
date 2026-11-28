using TrueMoon.Argentis.Painting;

namespace TrueMoon.Argentis.Layout;

/// <summary>Shares extents between named automatic grid tracks within one layout subtree.</summary>
/// <remarks>Measures natural sizes, then remeasures participating grids once if group sizes differ.
/// A nested scope owns its own groups. Group names must stay on one axis within this scope.</remarks>
public sealed class SharedSizeScope : ContentControl
{
    private readonly List<Grid> _grids = [];
    private readonly Dictionary<string, Group> _groups = new(StringComparer.Ordinal);
    private bool _measuringNaturalSizes;
    private bool _hasSizes;

    protected override Size MeasureCore(Size available, ITextLayoutService text)
    {
        _hasSizes = false;
        _groups.Clear();
        if (Child is not { } child) return default;
        try
        {
            Collect(child);
            ResetGridLayouts();
            _measuringNaturalSizes = true;
            try { child.Measure(available, text); }
            finally { _measuringNaturalSizes = false; }

            foreach (var grid in _grids) grid.CollectNaturalExtents(this);
            var requiresRemeasure = false;
            foreach (var (name, group) in _groups)
            {
                if (group.Extent > group.Maximum)
                    throw new InvalidOperationException($"Shared size group '{name}' requires {group.Extent}, above its track maximum {group.Maximum}.");
                requiresRemeasure |= group.Extent != group.SmallestNaturalExtent;
            }

            _hasSizes = true;
            if (requiresRemeasure)
            {
                ResetGridLayouts();
                child.Measure(available, text);
            }
            return child.DesiredSize;
        }
        catch
        {
            _hasSizes = false;
            ResetGridLayouts();
            throw;
        }
        finally { _grids.Clear(); }
    }

    private void Collect(Element node)
    {
        if (!node.IsVisible || node is SharedSizeScope) return;
        if (node is Grid { HasSharedTracks: true } grid)
        {
            grid.ResetNaturalExtents();
            _grids.Add(grid);
        }
        foreach (var child in node.Children) Collect(child);
    }

    private void ResetGridLayouts()
    {
        foreach (var grid in _grids) grid.ResetLayoutBelow(this);
    }

    internal bool ApplyingSizes => !_measuringNaturalSizes && _hasSizes;
    internal bool CapturingSizes => _measuringNaturalSizes;

    internal float Extent(string name) => _groups.TryGetValue(name, out var group) ? group.Extent
        : throw new InvalidOperationException($"Shared size group '{name}' has no measured extent in this scope.");

    internal void Observe(List<GridTrack> tracks, bool isColumn)
    {
        for (var index = 0; index < tracks.Count; index++)
        {
            var track = tracks[index];
            if (track.SharedSizeGroup is not { } name) continue;
            var maximum = float.IsNaN(track.Maximum) ? float.PositiveInfinity : track.Maximum;
            var extent = track.NaturalExtent;
            if (_groups.TryGetValue(name, out var existing))
            {
                if (isColumn != existing.IsColumn)
                    throw new InvalidOperationException($"Shared size group '{name}' cannot contain both rows and columns.");
                _groups[name] = new(isColumn, Math.Max(extent, existing.Extent),
                    Math.Min(extent, existing.SmallestNaturalExtent), Math.Min(maximum, existing.Maximum));
            }
            else _groups.Add(name, new(isColumn, extent, extent, maximum));
        }
    }

    private readonly record struct Group(bool IsColumn, float Extent, float SmallestNaturalExtent, float Maximum);
}
