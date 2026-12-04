using AetherGuiConsumer;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Windows;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Hierarchy;
using TrueMoon.Aether.Editor.Tooling;
using System.Text.Json;
using SkiaSharp;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;

namespace TrueMoon.ManualTests.AetherEditorHost;

// Directed acceptance only drives this owned UI tree; no global/native input injection.
internal static class EditorStatusBarSmoke
{
    internal static async Task VerifyAsync(string directory, HostedUiWindow window, IUiSession ui, EditorView view, CancellationToken token)
    {
        var footer = view.FindStatusBar() ?? throw new InvalidOperationException("Status bar was not composed.");
        var captures = new List<string>();
        await ui.InvokeAsync(() => { ui.Focus(((EditorHierarchyView)view.FindHierarchy()!).Tree); EditorHeaderSmoke.Move(ui, view.Canvas); }).WaitAsync(token);
        await Until(() => !ui.NeedsUpdate);
        var viewport = view.Canvas.Bounds;
        await ui.InvokeAsync(() =>
        {
            Require(footer.Bounds.Height == 28 && footer.SummaryButton.FontSize == 12, "Compact status dimensions changed.");
            Require(footer.Bar.OverlayContent && footer.Background == Color.Transparent && footer.Bar.OverlayReveal == 0 &&
                footer.Bar.Backdrop is { BlurSigma: 0 }, "Idle status bar did not reveal the scene underneath.");
            var frame = (WindowFrame)ui.Root;
            var client = frame.Bounds.Deflate(frame.Padding);
            Require(footer.Bounds.Y + footer.Bounds.Height == client.Y + client.Height && footer.Bar.Bounds == footer.Bounds,
                "Status bar has an extra bottom row or unused container height.");
            Require(frame.ResizeGrip is not { IsVisible: true } grip ||
                footer.DetailsButton.Bounds.X + footer.DetailsButton.Bounds.Width <= grip.Bounds.X,
                "Resize grip overlaps the status actions.");
            Require(footer.DetailsButton.Bounds.Width == 24 && footer.DetailsButton.Bounds.Height == 24, "Details target changed.");
            Require(view.FindTransform() is not { } transform || !transform.TryGetPart<Button>("ShowPreview", out _) &&
                !transform.TryGetPart<Text>("PreviewStatus", out _), "Inline Transform Preview was composed beside the status bar.");
            Require(!footer.SummaryButton.Value.Contains("Tick") && !footer.SummaryButton.Value.Contains("PID"), "Diagnostics leaked into the primary status.");
        }).WaitAsync(token);
        await Capture("status-bar.png");
        await ui.InvokeAsync(() => EditorHeaderSmoke.Move(ui, footer.DetailsButton)).WaitAsync(token);
        // Native pointer samples may arrive between directed gestures and the rendered hover frame.
        await EditorHeaderSmoke.UntilAsync(ui, () => footer.Bar.OverlayReveal == 1 && footer.DetailsButton.IsHovered && !ui.NeedsUpdate, token,
            () => EditorHeaderSmoke.Move(ui, footer.DetailsButton));
        await ui.InvokeAsync(() =>
        {
            Require(footer.DetailsButton.CornerRadius == 0, "Status actions must have square corners.");
            Require(view.Canvas.Bounds == viewport && footer.Bar.Backdrop == footer.Theme.PanelBackdrop &&
                footer.Bar.Opacity == 1 && footer.SummaryButton.Opacity == 1, "Status hover reframed the scene or faded its controls.");
        }).WaitAsync(token);
        await Capture("status-hover.png");
        await ui.InvokeAsync(() => EditorHeaderSmoke.Click(ui, footer.DetailsButton)).WaitAsync(token);
        await Until(() => view.FindOverlays().Popup is EditorStatusPopupView && !ui.NeedsUpdate);
        EditorStatusPopupView popup = null!;
        await ui.InvokeAsync(() =>
        {
            popup = (EditorStatusPopupView)view.FindOverlays().Popup!;
            Require(ReferenceEquals(view.FindOverlays().PopupOwner, footer.DetailsButton), "Details owner changed.");
            Require(popup.Bounds.Y + popup.Bounds.Height <= footer.Bounds.Y, "Bottom popup did not open above the footer.");
            Require(ReferenceEquals(popup.DataContext, footer.DataContext) && popup.Backdrop != null, "Popup lost borrowed data or material.");
            EditorHeaderSmoke.Move(ui, view.Canvas);
        }).WaitAsync(token);
        await Until(() => footer.Bar.KeepBackdropVisible && footer.Bar.OverlayReveal == 1 && !ui.NeedsUpdate);
        Require(ReferenceEquals(view.FindOverlays().Popup, popup), "Backdrop frames dismissed the details or stole popup focus.");
        await Capture("status-details.png");
        var theme = footer.Theme;
        await ui.InvokeAsync(() => ui.SetTheme(Theme.Light with { FontFamily = theme.FontFamily })).WaitAsync(token);
        await Until(() => popup.Theme.Surface == Theme.Light.Surface && !ui.NeedsUpdate);
        Require(ReferenceEquals(view.FindOverlays().Popup, popup) && ReferenceEquals(view.FindStatusBar(), footer), "Theme rebuilt footer or popup.");
        await Capture("status-light.png");
        await ui.InvokeAsync(() =>
        {
            ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape));
            Require(view.FindOverlays().Popup == null && footer.DetailsButton.IsFocused, "Esc did not return details focus.");
            ui.SetTheme(theme);
        }).WaitAsync(token);
        await EditorHeaderSmoke.UntilAsync(ui, () => footer.PreviewButton.IsHovered && !ui.NeedsUpdate, token,
            () => EditorHeaderSmoke.Move(ui, footer.PreviewButton));
        await ui.InvokeAsync(() => EditorHeaderSmoke.Click(ui, footer.PreviewButton)).WaitAsync(token);
        await Until(() => view.FindOverlays().Popup is EditorStatusPopupView && !ui.NeedsUpdate);
        await Capture("status-preview.png");
        await ui.InvokeAsync(() =>
        {
            Require(((EditorStatusPopupView)view.FindOverlays().Popup!).Title.Value == "Edit Preview", "Preview trigger opened the wrong panel.");
            ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Tab));
            Require(view.FindOverlays().Popup == null, "Tab retained a stale popup.");
            EditorHeaderSmoke.Click(ui, footer.DetailsButton);
        }).WaitAsync(token);
        await Until(() => view.FindOverlays().Popup != null && !ui.NeedsUpdate);
        await ui.InvokeAsync(() =>
        {
            var area = view.Canvas.Bounds;
            ui.HandleInput(new(InputKind.PointerDown, area.X + area.Width / 2, area.Y + area.Height / 2));
            ui.HandleInput(new(InputKind.PointerUp, area.X + area.Width / 2, area.Y + area.Height / 2));
            Require(view.FindOverlays().Popup == null, "Outside click did not dismiss status details.");
            EditorHeaderSmoke.Click(ui, footer.DetailsButton);
            ui.HandleInput(new(InputKind.FocusLost));
            Require(view.FindOverlays().Popup == null, "FocusLost retained status details.");
        }).WaitAsync(token);
        await Until(() => !ui.NeedsUpdate);
        File.WriteAllText(Path.Combine(directory, "status.json"), JsonSerializer.Serialize(new
        {
            Passed = true, Compact = true, BottomAligned = true, ResizeGripClear = true,
            OverlayBackdrop = true, HoverWithoutReframe = true, PopupHoldsBackdrop = true,
            Details = true, Preview = true, ThemeRetention = true,
            Dismissal = true, InspectorPreviewHidden = true, Captures = captures
        }, new JsonSerializerOptions { WriteIndented = true }));

        async Task Until(Func<bool> predicate)
        {
            while (true)
            {
                var ready = false; await ui.InvokeAsync(() => ready = predicate()).WaitAsync(token);
                if (ready) return; await Task.Delay(10, token);
            }
        }
        async Task Capture(string name)
        {
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void Presented(IUiSession current)
            {
                if (current.NeedsUpdate) return;
                window.FramePresented -= Presented;
                try
                {
                    using var image = current.ReadbackOpenGLImage(); using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                    using var output = File.Create(Path.Combine(directory, name)); data.SaveTo(output); captures.Add(name); done.TrySetResult();
                }
                catch (Exception error) { done.TrySetException(error); }
            }
            window.FramePresented += Presented; window.RequestFrame();
            try { await done.Task.WaitAsync(token); } finally { window.FramePresented -= Presented; }
        }
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
