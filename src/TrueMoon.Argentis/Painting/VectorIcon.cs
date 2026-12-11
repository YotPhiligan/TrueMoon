namespace TrueMoon.Argentis.Painting;

/// <summary>An immutable icon contour in a square 24-unit view box.</summary>
public sealed class VectorIcon
{
    internal VectorIcon(string pathData, float strokeWidth = 0, bool useRasterCoverage = false) =>
        (PathData, StrokeWidth, UseRasterCoverage) = (pathData, strokeWidth, useRasterCoverage);

    internal bool UseRasterCoverage { get; }

    /// <summary>Declares a monochrome SVG path in the 24-unit icon view box.</summary>
    public static VectorIcon FromPath(string pathData, float strokeWidth = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pathData);
        if (!float.IsFinite(strokeWidth) || strokeWidth < 0) throw new ArgumentOutOfRangeException(nameof(strokeWidth));
        return new(pathData, strokeWidth);
    }

    /// <summary>SVG path commands in icon coordinates.</summary>
    public string PathData { get; }

    /// <summary>Stroke width in icon units. Zero selects filling.</summary>
    public float StrokeWidth { get; }

    /// <summary>Width and height of the icon view box.</summary>
    public const float ViewBoxSize = 24;
}
