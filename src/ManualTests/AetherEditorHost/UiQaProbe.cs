using System.Security.Cryptography;
using System.Text.Json;
using SkiaSharp;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Runtime.Semantics;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;

namespace TrueMoon.ManualTests.AetherEditorHost;

/// <summary>Semantic and raster probes shared by the UIQA profiles.</summary>
/// <remarks>Every check reads the live session: geometry and state from a semantic snapshot, appearance from CPU or GPU pixels.</remarks>
internal static class UiQaProbe
{
    internal static readonly JsonSerializerOptions ReportJson = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    internal static Element? VisibleTooltip(IUiSession ui) => PointerTooltip.Layer(ui.Root).PointerHintVisual;

    internal static UiSemanticTargetResult Target(IUiSession ui, string id) => ui.FindSemanticTarget(ui.CaptureSemantics(), id);

    internal static string? Focused(IUiSession ui) => ui.CaptureSemantics().Nodes.SingleOrDefault(node => node.IsFocused)?.Id;

    internal static async Task AfterLayoutAsync(HostedUiWindow window, Func<IUiSession, bool> operation, CancellationToken token)
    {
        // Posted callbacks run inside Update. Semantic snapshots require a completed layout.
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void Presented(IUiSession current)
        {
            try
            {
                if (current.NeedsUpdate || !operation(current))
                {
                    window.RequestFrame();
                    return;
                }
                window.FramePresented -= Presented;
                completed.TrySetResult();
            }
            catch (Exception error)
            {
                window.FramePresented -= Presented;
                completed.TrySetException(error);
            }
        }
        window.FramePresented += Presented;
        window.RequestFrame();
        try { await completed.Task.WaitAsync(token); }
        finally { window.FramePresented -= Presented; }
    }

    internal static async Task ClickAfterLayoutAsync(HostedUiWindow window, Func<ScrollViewer> scroll, string id, CancellationToken token)
    {
        await AfterLayoutAsync(window, ui =>
        {
            var target = Target(ui, id);
            if (target.Status != UiSemanticTargetStatus.Ready) return false;
            scroll().BringIntoView(target.Node!.Bounds);
            return true;
        }, token);
        await AfterLayoutAsync(window, ui =>
        {
            var target = Target(ui, id);
            if (target.Status != UiSemanticTargetStatus.Ready || target.Node is not { VisibleBounds: { Width: > 0, Height: > 0 } })
                return false;
            Click(ui, id);
            return true;
        }, token);
    }

    internal static void Click(IUiSession ui, string id)
    {
        var target = Target(ui, id);
        Require(target.Status == UiSemanticTargetStatus.Ready, $"{id}: {target.Status}.");
        var b = target.Node!.VisibleBounds;
        Route(ui, id, Pointer(InputKind.PointerDown, b));
        // TextBox focuses on the down event; only command buttons consume the release.
        Route(ui, id, Pointer(InputKind.PointerUp, b), requireHandled: target.Node.Role != UiSemanticRole.TextInput);
    }

    internal static void SelectAll(IUiSession ui, string id) => Route(ui, id, new(InputKind.KeyDown, Key: UiKey.A, Control: true));

    internal static void Type(IUiSession ui, string id, string value)
    {
        SelectAll(ui, id);
        Route(ui, id, new(InputKind.Text, Text: value));
    }

    internal static void Route(IUiSession ui, string id, UiInput input, bool requireHandled = true)
    {
        var result = ui.HandleSemanticInput(ui.CaptureSemantics(), id, input);
        Require(result.Status == UiSemanticTargetStatus.Routed && (!requireHandled || result.Input.Handled),
            $"{id} {input.Kind}/{input.Key}: {result.Status}, handled={result.Input.Handled}, hit={result.HitTargetId}.");
    }

    /// <summary>Sends a View-level keyboard shortcut to an ID.</summary>
    /// <remarks>The inspector consumes Ctrl+Enter and Esc in its preview observer, so the semantic route reports
    /// Intercepted while the input is still handled; ordinary routed input stays strict through <see cref="Route"/>.</remarks>
    internal static void Shortcut(IUiSession ui, string id, UiInput input)
    {
        var result = ui.HandleSemanticInput(ui.CaptureSemantics(), id, input);
        Require(result.Status is UiSemanticTargetStatus.Routed or UiSemanticTargetStatus.Intercepted && result.Input.Handled,
            $"{id} {input.Kind}/{input.Key}: {result.Status}, handled={result.Input.Handled}, hit={result.HitTargetId}.");
    }

    internal static void RejectApply(IUiSession ui, string id)
    {
        var snapshot = ui.CaptureSemantics();
        var target = ui.FindSemanticTarget(snapshot, id);
        Require(target.Status == UiSemanticTargetStatus.Disabled && target.Node is { IsVisible: true, IsEnabled: false },
            $"{id} should be visible but disabled, not {target.Status}.");
        var result = ui.HandleSemanticInput(snapshot, id, Pointer(InputKind.PointerDown, target.Node!.VisibleBounds));
        Require(result.Status == UiSemanticTargetStatus.Disabled && !result.Input.Handled, $"Disabled {id} accepted input.");
    }

    internal static UiInput Pointer(InputKind kind, Rect b) => new(kind, b.X + b.Width / 2, b.Y + b.Height / 2);

    internal static SKRectI PixelArea(SKBitmap pixels, Rect area, float scale) => new(
        Math.Clamp((int)MathF.Ceiling(area.X * scale), 0, pixels.Width),
        Math.Clamp((int)MathF.Ceiling(area.Y * scale), 0, pixels.Height),
        Math.Clamp((int)MathF.Floor((area.X + area.Width) * scale), 0, pixels.Width),
        Math.Clamp((int)MathF.Floor((area.Y + area.Height) * scale), 0, pixels.Height));

    internal static bool Different(SKBitmap before, SKBitmap after, Rect area, float scale)
    {
        var rect = PixelArea(after, area, scale);
        Require(rect.Width > 0 && rect.Height > 0, "Pixel comparison region is empty.");
        for (var y = rect.Top; y < rect.Bottom; y++)
            for (var x = rect.Left; x < rect.Right; x++)
                if (before.GetPixel(x, y) != after.GetPixel(x, y)) return true;
        return false;
    }

    internal static (int Count, int Height) Ink(SKBitmap pixels, Rect area, float scale, Color color)
    {
        var rect = PixelArea(pixels, area, scale);
        var first = rect.Bottom; var last = rect.Top - 1; var count = 0;
        for (var y = rect.Top; y < rect.Bottom; y++)
            for (var x = rect.Left; x < rect.Right; x++)
            {
                var pixel = pixels.GetPixel(x, y);
                if (Math.Abs(pixel.Red - color.R) > 24 || Math.Abs(pixel.Green - color.G) > 24 || Math.Abs(pixel.Blue - color.B) > 24) continue;
                first = Math.Min(first, y); last = y; count++;
            }
        return (count, count == 0 ? 0 : last - first + 1);
    }

    /// <summary>Counts pixels that match the opaque-over-opaque blend of <paramref name="accent"/> at <paramref name="alpha"/> over the same point in <paramref name="before"/>.</summary>
    internal static int BlendedInk(SKBitmap before, SKBitmap after, Rect area, float scale, Color accent, byte alpha)
    {
        var rect = PixelArea(after, area, scale);
        var count = 0;
        for (var y = rect.Top; y < rect.Bottom; y++)
            for (var x = rect.Left; x < rect.Right; x++)
            {
                var origin = before.GetPixel(x, y); var current = after.GetPixel(x, y);
                var red = (accent.R * alpha + origin.Red * (255 - alpha)) / 255;
                var green = (accent.G * alpha + origin.Green * (255 - alpha)) / 255;
                var blue = (accent.B * alpha + origin.Blue * (255 - alpha)) / 255;
                if (Math.Abs(current.Red - red) > 24 || Math.Abs(current.Green - green) > 24 || Math.Abs(current.Blue - blue) > 24) continue;
                count++;
            }
        return count;
    }

    internal static void Snapshot(string directory, IUiSession ui, SKImage image, string id, string[] targetIds,
        string? diagnostic, Action<SKBitmap> check, List<Checkpoint> checkpoints)
    {
        var path = Path.Combine(directory, id + ".png");
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        using (var output = File.Open(path, FileMode.CreateNew)) png.SaveTo(output);
        using (var pixels = SKBitmap.FromImage(image)) check(pixels);
        using var input = File.OpenRead(path);
        var snapshot = ui.CaptureSemantics(includeAccessibleNames: true);
        checkpoints.Add(new(id, Path.GetFileName(path), Convert.ToHexString(SHA256.HashData(input)), snapshot.Viewport,
            snapshot.Nodes.SingleOrDefault(node => node.IsFocused)?.Id,
            snapshot.Nodes.Where(node => node.Id is { } nodeId && targetIds.Contains(nodeId)).ToArray(), diagnostic));
    }

    internal static void WriteReport(string directory, string backend, string themeName, string? error, List<Checkpoint> checkpoints) =>
        File.WriteAllText(Path.Combine(directory, "report.json"), JsonSerializer.Serialize(new
        {
            Passed = error == null, Error = error, Backend = backend, Theme = themeName, Checkpoints = checkpoints
        }, ReportJson));

    internal static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    internal sealed record Checkpoint(string Id, string Png, string Sha256, UiViewport Viewport, string? Focused,
        UiSemanticNode[] Targets, string? Diagnostic);
}
