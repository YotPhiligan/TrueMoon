using TrueMoon.Argentis;
using TrueMoon.Argentis.Painting;

namespace TrueMoon.Alloy.Runtime;

/// <summary>Stock label painting for display text and controls that compose a text label.</summary>
public sealed class TextPresenter : IElementPresenter<Text>
{
    /// <inheritdoc />
    public void Draw(Text state, IDrawingContext context) => DrawLabel(state, context);

    /// <summary>Paints the label in the padded bounds, using its effective enabled state.</summary>
    public static void DrawLabel(Text state, IDrawingContext context)
    {
        var area = state.Bounds.Deflate(state.Padding);
        var color = state.IsEffectivelyEnabled ? state.Foreground : state.Theme.Disabled;
        if (!state.Wrap)
        {
            var originY = state.SingleLineInkCenter is { } center ? area.Y + area.Height / 2 - center : area.Y;
            context.Text(state.SingleLineText, area.X, originY, color, state.FontSize, state.FontFamily, state.FontWeight, state.FontItalic);
            return;
        }
        var y = area.Y;
        foreach (var line in state.WrappedLines)
        {
            context.Text(line, area.X, y, color, state.FontSize, state.FontFamily, state.FontWeight, state.FontItalic);
            y += state.WrappedLineHeight;
        }
    }
}
