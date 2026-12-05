using SkiaSharp;
using TrueMoon.Argentis.Painting;

namespace TrueMoon.Alloy.Rendering.Skia;

// Each rendering surface owns its cache. Raster and GPU use the same device-pixel coverage samples.
internal sealed class SkiaIconCoverage : IDisposable
{
    private const int Capacity = 16;
    private const int MaxSide = 128;
    private readonly Dictionary<CoverageKey, SKImage> _masks = new(Capacity);
    private readonly Queue<CoverageKey> _order = new(Capacity);
    private readonly SKPaint _tint = new();

    internal bool TryDraw(SKCanvas canvas, VectorIcon icon, SKPath path, SKPaint paint)
    {
        var matrix = canvas.TotalMatrix;
        if (matrix.SkewX != 0 || matrix.SkewY != 0 || matrix.Persp0 != 0 || matrix.Persp1 != 0 || matrix.Persp2 != 1
            || !float.IsFinite(matrix.TransX) || !float.IsFinite(matrix.TransY)
            || !(matrix.ScaleX > 0) || !(matrix.ScaleY > 0))
            return false;

        var x = MathF.Floor(matrix.TransX);
        var y = MathF.Floor(matrix.TransY);
        var phaseX = matrix.TransX - x;
        var phaseY = matrix.TransY - y;
        // Include a transparent border around the view box for the antialias fringe.
        var width = MathF.Ceiling(phaseX + matrix.ScaleX * VectorIcon.ViewBoxSize) + 2;
        var height = MathF.Ceiling(phaseY + matrix.ScaleY * VectorIcon.ViewBoxSize) + 2;
        if (width > MaxSide || height > MaxSide)
            return false;

        var key = new CoverageKey(icon, matrix.ScaleX, matrix.ScaleY, phaseX, phaseY);
        if (!_masks.TryGetValue(key, out var mask))
        {
            using var raster = SKSurface.Create(new SKImageInfo((int)width, (int)height, SKColorType.Alpha8, SKAlphaType.Premul));
            if (raster == null) return false;
            using var white = paint.Clone();
            white.Color = SKColors.White;
            raster.Canvas.Clear(SKColors.Transparent);
            raster.Canvas.SetMatrix(SKMatrix.CreateScaleTranslation(key.ScaleX, key.ScaleY, phaseX + 1, phaseY + 1));
            raster.Canvas.DrawPath(path, white);
            mask = raster.Snapshot();
            if (_masks.Count == Capacity)
            {
                _masks.Remove(_order.Dequeue(), out var oldest);
                oldest!.Dispose();
            }
            _masks.Add(key, mask);
            _order.Enqueue(key);
        }

        // The coverage was sampled at this pixel phase. Blit at integer coordinates without resampling.
        canvas.ResetMatrix();
        _tint.Color = paint.Color;
        canvas.DrawImage(mask, x - 1, y - 1, new SKSamplingOptions(SKFilterMode.Nearest), _tint);
        return true;
    }

    public void Dispose()
    {
        foreach (var mask in _masks.Values) mask.Dispose();
        _masks.Clear();
        _order.Clear();
        _tint.Dispose();
    }

    private readonly record struct CoverageKey(VectorIcon Icon, float ScaleX, float ScaleY, float PhaseX, float PhaseY);
}
