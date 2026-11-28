using System.Globalization;

namespace TrueMoon.Argentis.Layout;

/// <summary>
/// One grid track: a <see cref="GridLength"/> plus the bounds layout may move it to. A track never changes on its
/// own, so its bounds are validated when they are written rather than during layout.
/// </summary>
public sealed class GridTrack(GridLength length)
{
    private Grid? _owner;
    private GridLength _length = length;
    private float _minimum, _maximum = float.NaN;
    private string? _sharedSizeGroup;
    internal float NaturalExtent { get; set; }

    /// <summary>Creates an automatic track.</summary>
    public GridTrack() : this(GridLength.Auto) { }

    /// <summary>How the track asks for space. Writing it re-lays out the grid that owns the track.</summary>
    public GridLength Length
    {
        get => _length;
        set
        {
            if (_sharedSizeGroup != null && value.Kind != GridLengthKind.Auto)
                throw new InvalidOperationException("A shared size group requires an Auto track.");
            _length = value;
            Changed();
        }
    }
    /// <summary>Smallest extent in logical pixels; zero by default. A star track uses it when there is nothing to share.</summary>
    public float Minimum
    {
        get => _minimum;
        set
        {
            if (!float.IsFinite(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), value, "A track minimum is a finite extent of at least zero.");
            if (float.IsFinite(_maximum) && value > _maximum)
                throw new ArgumentOutOfRangeException(nameof(value), value, $"A track minimum cannot exceed its maximum {_maximum.ToString(CultureInfo.InvariantCulture)}.");
            if (_minimum == value) return;
            _minimum = value;
            Changed();
        }
    }
    /// <summary>Largest extent in logical pixels; NaN means no upper bound.</summary>
    public float Maximum
    {
        get => _maximum;
        set
        {
            if (!float.IsNaN(value) && (!float.IsFinite(value) || value < _minimum))
                throw new ArgumentOutOfRangeException(nameof(value), value, $"A track maximum is NaN or a finite extent of at least {_minimum.ToString(CultureInfo.InvariantCulture)}.");
            if (_maximum == value) return;
            _maximum = value;
            Changed();
        }
    }

    /// <summary>Optional case-sensitive Auto track group in the nearest <see cref="SharedSizeScope"/>.</summary>
    public string? SharedSizeGroup
    {
        get => _sharedSizeGroup;
        set
        {
            _owner?.VerifyAccess();
            if (value != null && (string.IsNullOrWhiteSpace(value) || _length.Kind != GridLengthKind.Auto))
                throw new ArgumentException("A shared size group needs a name and an Auto track.", nameof(value));
            if (value == _sharedSizeGroup) return;
            _sharedSizeGroup = value;
            _owner?.RefreshSharedTracks();
        }
    }

    /// <summary>A track belongs to one grid, so an addressable edit reaches that grid's layout.</summary>
    internal void Attach(Grid owner)
    {
        if (_owner != null && !ReferenceEquals(_owner, owner))
            throw new InvalidOperationException("A grid track definition belongs to one grid and axis; declare a separate track for each.");
        _owner = owner;
    }

    internal void Detach() => _owner = null;

    private void Changed() => _owner?.InvalidateForTrack();

    /// <summary>Reads a comma or space separated specification, naming the specification and position when a track is invalid.</summary>
    /// <param name="specification">Track lengths in order, for example <c>"Auto, 1*, 96"</c>.</param>
    /// <param name="name">The word used in diagnostics, for example <c>rows</c>.</param>
    internal static GridTrack[] ParseSpecification(string specification, string name)
    {
        ArgumentNullException.ThrowIfNull(specification);
        var parts = specification.Split([',', ' ', '\t', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries);
        var tracks = new GridTrack[parts.Length];
        for (var index = 0; index < parts.Length; index++)
        {
            try { tracks[index] = new GridTrack(GridLength.ParseTrack(parts[index], $"{name} specification \"{specification}\" position {index + 1}")); }
            catch (FormatException error) { throw new FormatException($"The {name} specification \"{specification}\" is invalid: {error.Message}", error); }
        }

        return tracks;
    }

    /// <summary>Clamps a measured or requested extent into the track bounds; NaN upper bound means no limit.</summary>
    internal float Clamp(float extent)
    {
        var size = Math.Max(_minimum, extent);
        return float.IsNaN(_maximum) ? size : Math.Min(size, _maximum);
    }
}
