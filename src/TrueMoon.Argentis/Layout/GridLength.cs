using System.Globalization;

namespace TrueMoon.Argentis.Layout;

/// <summary>How a grid track takes space along its axis: content, a share of the remainder, or a fixed extent.</summary>
public enum GridLengthKind
{
    /// <summary>The track is as large as its content asks, clamped by the track's minimum and maximum.</summary>
    Auto,
    /// <summary>The track shares the space the other tracks leave, proportionally to <see cref="GridLength.Value"/>.</summary>
    Star,
    /// <summary>The track is a fixed extent in logical pixels.</summary>
    Pixel,
}

/// <summary>
/// One grid track length. Build it through <see cref="Auto"/>, <see cref="Pixel(float)"/>, <see cref="Star(float)"/>
/// or a specification string, so an invalid extent never reaches a track. The zero value is <see cref="Auto"/>.
/// </summary>
public readonly struct GridLength : IEquatable<GridLength>
{
    private GridLength(GridLengthKind kind, float value)
    {
        Kind = kind;
        Value = value;
    }

    /// <summary>How the track takes space.</summary>
    public GridLengthKind Kind { get; }
    /// <summary>Star shares or pixel extents; zero for <see cref="GridLengthKind.Auto"/>.</summary>
    public float Value { get; }

    /// <summary>A content-sized track.</summary>
    public static GridLength Auto => new(GridLengthKind.Auto, 0);

    /// <summary>A fixed extent in logical pixels.</summary>
    public static GridLength Pixel(float pixels)
    {
        if (!float.IsFinite(pixels) || pixels < 0)
            throw new ArgumentOutOfRangeException(nameof(pixels), pixels, "A pixel track is a finite extent of at least zero.");
        return new(GridLengthKind.Pixel, pixels);
    }

    /// <summary>A proportional track; the share is greater than zero.</summary>
    public static GridLength Star(float share = 1)
    {
        if (!float.IsFinite(share) || share <= 0)
            throw new ArgumentOutOfRangeException(nameof(share), share, "A star track has a finite share greater than zero.");
        return new(GridLengthKind.Star, share);
    }

    /// <summary>Reads one track length: <c>Auto</c>, <c>*</c>, <c>2*</c> or a pixel number.</summary>
    /// <param name="specification">A single track, without separators.</param>
    public static GridLength Parse(string specification) => ParseTrack(specification, "the argument");

    /// <summary>Reads one track length and names the specification and its position in the failure.</summary>
    internal static GridLength ParseTrack(string specification, string position)
    {
        if (string.IsNullOrWhiteSpace(specification))
            throw new FormatException($"The track at {position} is empty; use Auto, a star share such as 2*, or a pixel extent such as 96.");
        var text = specification.Trim();
        if (text.Equals("Auto", StringComparison.OrdinalIgnoreCase)) return Auto;
        if (text.EndsWith('*'))
        {
            var head = text[..^1].Trim();
            if (head.Length == 0) return Star(1);
            return float.TryParse(head, NumberStyles.Float, CultureInfo.InvariantCulture, out var share)
                ? Star(share)
                : throw new FormatException($"The track at {position} is '{specification}': a star share is a number before '*', for example 2*.");
        }

        return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var pixels)
            ? Pixel(pixels)
            : throw new FormatException($"The track at {position} is '{specification}': use Auto, a star share such as 2*, or a pixel extent such as 96.");
    }

    /// <inheritdoc />
    public bool Equals(GridLength other) => Kind == other.Kind && Value.Equals(other.Value);
    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is GridLength other && Equals(other);
    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(Kind, Value);
    /// <inheritdoc />
    public override string ToString() => Kind switch
    {
        GridLengthKind.Star => Value == 1 ? "*" : Value.ToString(CultureInfo.InvariantCulture) + "*",
        GridLengthKind.Pixel => Value.ToString(CultureInfo.InvariantCulture),
        _ => "Auto",
    };
}
