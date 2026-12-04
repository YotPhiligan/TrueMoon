using AetherGuiConsumer;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Windows;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.Tooling;
using System.Text.Json;
using System.ComponentModel;
using System.Runtime.InteropServices;
using SkiaSharp;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Runtime.Semantics;
using TrueMoon.Argentis;

namespace TrueMoon.ManualTests.AetherEditorHost;

// Directed input and framebuffer readback affect only this application's UI session.
internal static partial class EditorHeaderSmoke
{
    internal static EditorHeaderView GetHeader(IUiSession ui) =>
        (ui.Root as WindowFrame)?.DefaultTitleBar?.HeaderContent as EditorHeaderView
        ?? throw new InvalidOperationException("Compact header was not composed.");

    internal static async Task VerifyAsync(string directory, HostedUiWindow window, IUiSession ui, EditorView view, CancellationToken token,
        bool verifyNarrow = false)
    {
        EditorHeaderView header = null!;
        var documents = view.FindDocuments() ?? throw new InvalidOperationException("Document tools were not composed.");
        var captures = new List<string>();
        float caption = 0, run = 0;
        Rect brand = default, disclosure = default;
        object? typography = null;
        await UiQaProbe.AfterLayoutAsync(window, current =>
        {
            Require(UiQaProbe.Target(current, "editor.toolbar.build").Status == UiSemanticTargetStatus.NotFound,
                "Compact editor still creates standalone runtime controls.");
            return true;
        }, token);
        await ui.InvokeAsync(() =>
        {
            header = GetHeader(ui);
            var frame = (WindowFrame)ui.Root;
            Require(frame.Theme.FontFamily == FontDefaults.Family && header.Caption.FontWeight == 600,
                "Editor did not adopt the framework default family and semibold caption style.");
            using var style = new SKFontStyle(600, 5, SKFontStyleSlant.Upright);
            using var face = SKFontManager.Default.MatchFamily(FontDefaults.Family, style)
                ?? SKFontManager.Default.MatchFamily(FontDefaults.FallbackFamily, style)
                ?? SKTypeface.FromFile(Path.Combine(AppContext.BaseDirectory, "Assets/Fonts/NotoSans-Regular.ttf"));
            using var font = new SKFont(face, header.Caption.FontSize);
            typography = new { RequestedFamily = frame.Theme.FontFamily, EffectiveFamily = face.FamilyName,
                EffectiveWeight = face.FontWeight, CaptionWeight = header.Caption.FontWeight, ui.Viewport.Scale };
            Require(ui.Rendering.TextLayout.Measure("Привет WWW", header.Caption.FontSize, FontDefaults.Family, 600, false).Width == font.MeasureText("Привет WWW"),
                "Editor system catalog disagrees with native semibold measurement.");
            Require(frame.TitleBarOverContent && frame.DefaultTitleBar!.OverlayContent && frame.Content is EditorMainWindow main && ReferenceEquals(main.EditorView, view) &&
                view.Canvas.Bounds.Y < frame.TitleBar.Bounds.Y + frame.TitleBar.Bounds.Height &&
                view.Canvas.Bounds.Y + view.Canvas.Bounds.Height > view.FindStatusBar()!.Bounds.Y && !documents.IsVisible,
                "Viewport did not extend beneath chrome or idle document tools reserved space.");
            Require(header.Menu.RevealProgress == 0, "Menu must initially be collapsed.");
            brand = header.BrandIcon.Bounds; disclosure = header.Menu.MoreButton.Bounds;
            Require(brand.Width >= 20 && brand.X + brand.Width <= disclosure.X, "TrueMoon mark must precede the menu.");
            Require(!header.BrandIcon.Focusable && header.Menu.MoreButton.BorderWidth == 0, "Brand/disclosure semantics changed.");
            caption = header.Caption.Bounds.X; run = header.RunButton.Bounds.X;
            Move(ui, header.Menu.MoreButton);
        }).WaitAsync(token);
        await UntilAsync(ui, () => header.Menu.RevealProgress == 1 && !ui.NeedsUpdate, token, () => Move(ui, header.Menu.MoreButton));
        await ui.InvokeAsync(() =>
        {
            Require(header.Caption.Bounds.X > caption + 100, "Disclosure did not move the caption.");
            Require(header.RunButton.Bounds.X == run, "Disclosure moved fixed simulation controls.");
            Require(header.BrandIcon.Bounds == brand && header.Menu.MoreButton.Bounds == disclosure, "Disclosure moved the brand or its hit target.");
            Require(!header.Menu.IsMenuOpen, "Hover must reveal headings without opening a dropdown.");
            Require(header.Menu.MoreButton.CornerRadius == 0 && header.Menu.Headings.Values.All(button => button.CornerRadius == 0),
                "Title bar menu buttons must have square corners.");
            var title = ((WindowFrame)ui.Root).DefaultTitleBar!;
            Require(title.OverlayReveal == 1, $"Header hover did not reveal its frosted background: reveal={title.OverlayReveal}, active={title.State.Active}.");
        }).WaitAsync(token);
        await Capture("header-expanded.png");
        await ui.InvokeAsync(() => Click(ui, header.Menu.Headings["view"])).WaitAsync(token);
        await UntilAsync(ui, () => header.Menu.IsMenuOpen && view.FindOverlays().Popup!.Children.OfType<MenuItem>().Any(item => item.ActionId == "view.theme") && !ui.NeedsRender, token,
            () => HoldGroup(ui, header.Menu, view.FindOverlays(), "view"));
        await Capture("header-menu.png");
        var oldSurface = header.Theme.Surface;
        var oldTypography = (header.Theme.FontFamily, header.Theme.FontSize, header.Theme.FontWeight, header.Theme.FontItalic);
        await ClickActionAsync(ui, view, "view", "view.theme", token);
        await UntilAsync(ui, () => header.Theme.Surface != oldSurface, token);
        await ui.InvokeAsync(() => Require(ReferenceEquals(GetHeader(ui), header), "Theme rebuilt header.")).WaitAsync(token);
        Require((header.Theme.FontFamily, header.Theme.FontSize, header.Theme.FontWeight, header.Theme.FontItalic) == oldTypography,
            "Theme switch changed editor typography.");
        await ClickActionAsync(ui, view, "view", "view.theme", token);
        await UntilAsync(ui, () => header.Theme.Surface == oldSurface, token);
        await ui.InvokeAsync(() => { header.Menu.CloseMenu(); Move(ui, view.Canvas); }).WaitAsync(token);
        await UntilAsync(ui, () => header.Menu.RevealProgress == 0 && !ui.NeedsUpdate, token);
        await ui.InvokeAsync(() =>
        {
            var original = ui.Themes.Current;
            try
            {
                ui.SetTheme(original with { ReduceMotion = true });
                Move(ui, header.Menu.MoreButton);
                Require(header.Menu.RevealProgress == 1 && !header.Menu.NeedsFrame,
                    "Reduced motion did not reveal the header menu during input.");
                header.Menu.CloseMenu();
                Require(header.Menu.RevealProgress == 0 && !header.Menu.NeedsFrame,
                    "Reduced motion did not collapse the header menu immediately.");
                Move(ui, view.Canvas);
            }
            finally { ui.SetTheme(original); }
        }).WaitAsync(token);
        await ui.InvokeAsync(() => Click(ui, header.Menu.MoreButton)).WaitAsync(token);
        await UntilAsync(ui, () => header.Menu.IsMenuOpen && !ui.NeedsUpdate, token);
        await ui.InvokeAsync(() =>
        {
            Require(view.FindOverlays().Popup!.Children.OfType<MenuItem>().Any(row => row.ActionId == "document.New"), "Disclosure did not open File.");
            Require(header.BrandIcon.Bounds == brand && header.Menu.MoreButton.Bounds == disclosure, "Click moved the brand or disclosure.");
        }).WaitAsync(token);
        await Capture("header-file-menu.png");
        await ui.InvokeAsync(() =>
        {
            Click(ui, header.Menu.MoreButton);
            Require(header.Menu.MoreButton.IsFocused && view.FindOverlays().Popup == null,
                "Second disclosure click must close File and retain a focus target.");
        }).WaitAsync(token);
        await UntilAsync(ui, () => header.Menu.RevealProgress == 0 && !ui.NeedsUpdate, token);
        await ui.InvokeAsync(() =>
        {
            ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.F10));
            ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Right));
            ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Down));
        }).WaitAsync(token);
        await UntilAsync(ui, () => header.Menu.IsMenuOpen && !ui.NeedsUpdate, token);
        await ui.InvokeAsync(() =>
        {
            ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape));
            Require(header.Menu.MoreButton.IsFocused && !header.Menu.IsExpanded && view.FindOverlays().Popup == null, "Esc did not dismiss and restore focus.");
            Move(ui, header.RunButton);
        }).WaitAsync(token);
        await UntilAsync(ui, () => UiQaProbe.VisibleTooltip(ui) is Border { Child: Text hint } &&
            hint.Value.Contains(header.RunButton.AccessibleName) && !ui.NeedsUpdate, token, () => Move(ui, header.RunButton));
        await Capture("header-tooltip.png");
        await ui.InvokeAsync(() => { Move(ui, view.Canvas); ui.HandleInput(new(InputKind.FocusLost)); }).WaitAsync(token);
        await UntilAsync(ui, () => header.Menu.RevealProgress == 0 && view.FindOverlays().Popup == null && !ui.NeedsUpdate, token);
        await Capture("header-collapsed.png");

        var close = ((WindowFrame)ui.Root).DefaultTitleBar!.CloseButton;
        await ui.InvokeAsync(() =>
        {
            Require(close.Background == Color.Transparent && close.Bounds.Width == close.Bounds.Height, "Idle Close button must be transparent and square.");
            Require(close.CornerRadius == 0, "Window actions must have square corners.");
            var idleGlyph = close.Foreground;
            Move(ui, close);
            Require(close.IsHovered && close.Background.A > 0 && close.Foreground != idleGlyph, "Close hover did not reveal its surface and emphasize the glyph.");
        }).WaitAsync(token);
        await Capture("header-button-hover.png");
        await ui.InvokeAsync(() =>
        {
            var pause = header.PauseButton;
            ui.Focus(close);
            Move(ui, pause);
            Require(close.IsFocused && !close.IsHovered && close.Background.A > 0, "Close focus did not retain its surface after pointer leave.");
            Require(!pause.IsEnabled && pause.Background == Color.Transparent && pause.Foreground == pause.Theme.Disabled,
                "Disabled Pause must show a muted glyph without a surface.");
        }).WaitAsync(token);
        await Capture("header-button-focus.png");
        await ui.InvokeAsync(() => { Move(ui, view.Canvas); ui.HandleInput(new(InputKind.FocusLost)); }).WaitAsync(token);

        await NativeCaptionMoveAsync(window, ui, header, token);
        await NativeCaptionLeaveAsync(window, token);
        await UntilAsync(ui, () => ((WindowFrame)ui.Root).DefaultTitleBar!.OverlayReveal == 0 && !ui.NeedsUpdate, token);
        var narrow = verifyNarrow ? await VerifyNarrowAsync() : null;
        File.WriteAllText(Path.Combine(directory, "header.json"), JsonSerializer.Serialize(new
        {
            Passed = true, Hover = true, CaptionShift = true, FixedSimulationButtons = true, Keyboard = true,
            ThemeRetention = true, ReducedMotionDisclosure = true, Tooltip = true, FocusLost = true, BrandMark = true, DisclosureOpensFirst = true,
            DisclosureToggle = true, FullAreaViewport = true, HoverBackdrop = true, NativeCaptionHover = true, IdleDocumentToolsHidden = true,
            BrandBounds = brand, DisclosureBounds = disclosure, ButtonStates = true, Captures = captures, Typography = typography,
            Narrow = narrow
        }, new JsonSerializerOptions { WriteIndented = true }));

        async Task<object> VerifyNarrowAsync()
        {
            const int targetHeaderWidth = 350;
            UiViewport original = default, resized = default;
            var windowWidth = 0; var height = 0; var width = 0;
            Rect strip = default;
            Rect[] simulation = [];
            await ui.InvokeAsync(() =>
            {
                original = ui.Viewport;
                windowWidth = (int)MathF.Round(original.Width / original.Scale);
                height = (int)MathF.Round(original.Height / original.Scale);
                width = windowWidth - (int)MathF.Round(header.Bounds.Width) + targetHeaderWidth;
                Require(header.FileActions is not null, "Wide header must start with file actions.");
            }).WaitAsync(token);

            window.Resize(width, height);
            await UntilAsync(ui, () => ui.Viewport.Width != original.Width && !ui.NeedsUpdate &&
                MathF.Abs(header.Bounds.Width - targetHeaderWidth) <= 2 && header.FileActions == null, token);
            await ui.InvokeAsync(() =>
            {
                resized = ui.Viewport;
                strip = header.Bounds;
                simulation = SimulationBounds();
                ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.F10));
            }).WaitAsync(token);
            await UntilAsync(ui, () => header.Menu.RevealProgress == 1 && !ui.NeedsUpdate, token);
            await ui.InvokeAsync(() =>
            {
                Require(simulation.SequenceEqual(SimulationBounds()) && simulation.All(button =>
                    button.Width > 0 && button.X >= strip.X && button.X + button.Width <= strip.X + strip.Width),
                    "The expanded menu moved the simulation controls outside the narrow header.");
                var regions = WindowRegionMap.Create(ui.Root);
                Require(simulation.All(button => regions.HitTest(button.X + button.Width / 2, button.Y + button.Height / 2) ==
                    WindowRegionRole.Client), "Narrow simulation controls must remain in the client region.");
            }).WaitAsync(token);
            await Capture("header-narrow-expanded.png");

            await ui.InvokeAsync(() => Click(ui, header.Menu.Headings["file"])).WaitAsync(token);
            await UntilAsync(ui, () => header.Menu.IsMenuOpen && view.FindOverlays().Popup!.Children.OfType<MenuItem>()
                .Any(item => item.ActionId == "document.Open") && !ui.NeedsUpdate, token);
            await Capture("header-narrow-file-menu.png");
            await ui.InvokeAsync(() =>
            {
                ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape));
                Require(header.Menu.MoreButton.IsFocused && view.FindOverlays().Popup == null,
                    "Closing the narrow File menu did not return focus to the disclosure.");
                ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.F10));
                ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Left));
                Require(header.Menu.Headings["simulation"].IsFocused, "Keyboard navigation lost the last menu group.");
                ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Down));
            }).WaitAsync(token);
            await UntilAsync(ui, () => header.Menu.IsMenuOpen && view.FindOverlays().Popup!.Children.OfType<MenuItem>()
                .Any(item => item.ActionId == "runtime.Stop") && !ui.NeedsUpdate, token);
            await Capture("header-narrow-simulation-menu.png");
            await ui.InvokeAsync(() =>
            {
                ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape));
                Move(ui, view.Canvas);
            }).WaitAsync(token);
            window.Resize(windowWidth, height);
            await UntilAsync(ui, () => ui.Viewport.Width == original.Width && header.FileActions != null &&
                header.Menu.RevealProgress == 0 && !ui.NeedsUpdate, token);
            return new { Viewport = resized, Header = strip, Simulation = simulation, FileMenuOpened = true,
                SimulationMenuOpenedByKeyboard = true, FocusRestored = true };

            Rect[] SimulationBounds() => [header.RunButton.Bounds, header.PauseButton.Bounds, header.StopButton.Bounds];
        }

        async Task Capture(string name)
        {
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void Presented(IUiSession current)
            {
                if (current.NeedsUpdate) return;
                window.FramePresented -= Presented;
                try
                {
                    using var image = current.ReadbackOpenGLImage(); using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                    using var output = File.Create(Path.Combine(directory, name)); data.SaveTo(output); captures.Add(name); completion.TrySetResult();
                }
                catch (Exception error) { completion.TrySetException(error); }
            }
            window.FramePresented += Presented; window.RequestFrame();
            try { await completion.Task.WaitAsync(token); } finally { window.FramePresented -= Presented; }
        }
    }
    // Only the owned HWND is messaged on its owner thread; the user's cursor, focus and OS settings are untouched.
    internal static Task NativeCaptionMoveAsync(HostedUiWindow window, IUiSession ui, EditorHeaderView header, CancellationToken token)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        window.PostWindow(host =>
        {
            try
            {
                var handle = host.NativeWindow.Native!.Win32!.Value.Hwnd;
                var area = header.BrandIcon.Bounds;
                var point = new NativePoint { X = (int)MathF.Round((area.X + area.Width / 2) * ui.Viewport.Scale), Y = (int)MathF.Round((area.Y + area.Height / 2) * ui.Viewport.Scale) };
                if (ClientToScreen(handle, ref point) == 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
                var packed = (nint)((uint)(ushort)point.X | (uint)(ushort)point.Y << 16);
                Require(SendMessageW(handle, 0x84, 0, packed) == 2, "Native header point lost Caption metadata.");
                UiInput? received = null;
                void Observe(UiInput input) { if (input.Kind == InputKind.PointerMove) received = input; }
                host.Input += Observe;
                try { SendMessageW(handle, 0xA0, 2, packed); host.DispatchPendingWindowInput(); }
                finally { host.Input -= Observe; }
                Require(received is { } move && Math.Abs(move.X - (area.X + area.Width / 2)) <= 1 && Math.Abs(move.Y - (area.Y + area.Height / 2)) <= 1,
                    "Native caption hover did not reach the UI in logical coordinates.");
                var title = ((WindowFrame)ui.Root).DefaultTitleBar!;
                Require(title.NeedsFrame || title.OverlayReveal == 1, "Native hover did not schedule the title backdrop transition.");
                // TrackMouseEvent follows the real cursor, which this directed proof never moves.
                // Complete this owner-driven transition before the OS may post its real-pointer leave.
                title.AdvanceFrame(TimeSpan.FromMilliseconds(160), ui);
                Require(title.OverlayReveal == 1, "Native caption hover did not reveal the title backdrop.");
                done.TrySetResult();
            }
            catch (Exception error) { done.TrySetException(error); }
        });
        return done.Task.WaitAsync(token);
    }
    private static Task NativeCaptionLeaveAsync(HostedUiWindow window, CancellationToken token)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        window.PostWindow(host =>
        {
            try { SendMessageW(host.NativeWindow.Native!.Win32!.Value.Hwnd, 0x2A2, 0, 0); host.DispatchPendingWindowInput(); done.TrySetResult(); }
            catch (Exception error) { done.TrySetException(error); }
        });
        return done.Task.WaitAsync(token);
    }
    [StructLayout(LayoutKind.Sequential)] private struct NativePoint { internal int X, Y; }
    [LibraryImport("user32.dll", SetLastError = true)] private static partial int ClientToScreen(nint window, ref NativePoint point);
    [LibraryImport("user32.dll")] private static partial nint SendMessageW(nint window, uint message, nuint wparam, nint lparam);
    internal static async Task ClickActionAsync(IUiSession ui, EditorView view, string group, string action, CancellationToken token, bool confirmPath = true)
    {
        MenuBar menu = null!;
        await ui.InvokeAsync(() =>
        {
            menu = GetHeader(ui).Menu;
            menu.CloseMenu();
            ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.F10));
        }).WaitAsync(token);
        await UntilAsync(ui, () => menu.RevealProgress == 1 && !ui.NeedsRender, token,
            () => { if (!menu.IsExpanded) ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.F10)); });
        await ui.InvokeAsync(() => Click(ui, menu.Headings[group])).WaitAsync(token);
        await UntilAsync(ui, () =>
        {
            if (!menu.IsMenuOpen || ui.NeedsRender ||
                view.FindOverlays().Popup?.Children.OfType<MenuItem>().SingleOrDefault(row => row.ActionId == action) is not { } item)
                return false;
            Require(item.IsEnabled && item.Bounds.Width > 0 && item.Bounds.Height > 0, "Menu action is unavailable: " + action);
            Click(ui, item);
            return true;
        }, token, () => HoldGroup(ui, menu, view.FindOverlays(), group));
        if (confirmPath && (action is "document.Open" or "document.Save" or "document.SaveAs"))
            await ConfirmDocumentPathAsync(ui, view, token);
    }
    internal static async Task ConfirmDocumentPathAsync(IUiSession ui, EditorView view, CancellationToken token)
    {
        var requested = false;
        await ui.InvokeAsync(() => requested = view.FindDocuments()?.DataContext is EditorDocumentViewModel { IsPathPromptOpen: true }).WaitAsync(token);
        if (!requested) return;
        await UntilAsync(ui, () => view.FindDocuments() is { IsVisible: true } tools && tools.Actions.IsVisible && tools.ConfirmPath.IsEnabled && !ui.NeedsUpdate, token);
        await ui.InvokeAsync(() => Click(ui, view.FindDocuments()!.ConfirmPath)).WaitAsync(token);
    }
    // Native focus changes can legitimately dismiss an owned popup between directed gestures.
    // Retry only opening this group; never repeat an application command.
    private static void HoldGroup(IUiSession ui, MenuBar menu, IOverlayHost overlays, string group)
    {
        if (overlays.Popup != null) return;
        if (!menu.IsExpanded) ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.F10));
        if (menu.RevealProgress == 1) Click(ui, menu.Headings[group]);
    }
    internal static async Task UntilAsync(IUiSession ui, Func<bool> condition, CancellationToken token, Action? holdInput = null)
    {
        while (true)
        {
            var ready = false; await ui.InvokeAsync(() => { holdInput?.Invoke(); ready = condition(); }).WaitAsync(token);
            if (ready) return; await Task.Delay(10, token);
        }
    }
    internal static void Move(IUiSession ui, Element element) => ui.HandleInput(new(InputKind.PointerMove,
        element.Bounds.X + element.Bounds.Width / 2, element.Bounds.Y + element.Bounds.Height / 2));
    internal static void Click(IUiSession ui, Element element)
    {
        var bounds = element.Bounds; var x = bounds.X + bounds.Width / 2; var y = bounds.Y + bounds.Height / 2;
        ui.HandleInput(new(InputKind.PointerDown, x, y)); ui.HandleInput(new(InputKind.PointerUp, x, y));
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
