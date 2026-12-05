using AetherGuiConsumer;
using static AetherGuiConsumer.InspectorUiProbe;
using SkiaSharp;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Runtime.Semantics;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Styling;
using static TrueMoon.ManualTests.AetherEditorHost.UiQaProbe;

namespace TrueMoon.ManualTests.AetherEditorHost;

internal static class EditorVisualStatesSmoke
{
    private const string Apply = "editor.inspector.apply";
    private const string Cancel = "editor.inspector.cancel";
    private const string Create = "editor.hierarchy.create";
    private const string Invalid = "Введите конечное число с точкой";
    private static readonly string LongDraft = new string('0', 80) + "12.5";

    internal static async Task RunNativeAsync(string directory, HostedUiWindow window, IUiSession ui, EditorView view,
        Func<int> undoCount, CancellationToken token)
    {
        var inspector = view.FindInspector() ?? throw new InvalidOperationException("Inspector is missing.");
        await NextFrame(current =>
        {
            if (Target(current, Create).Status != UiSemanticTargetStatus.Ready) return false;
            Click(current, Create);
            return true;
        });
        var initialUndo = 0;
        await NextFrame(_ =>
        {
            if (RenderedTransforms(inspector).Count() != 1) return false;
            initialUndo = undoCount();
            return true;
        });
        foreach (var (theme, name) in new[] { (Theme.Dark, "dark"), (Theme.Light, "light") })
        {
            var output = Path.Combine(directory, name);
            await RunAsync(ui, inspector, theme, name, "opengl", output, requireWrap: false, NativeStep);
        }
        await ui.InvokeAsync(() => Require(undoCount() == initialUndo, "Blocked Apply committed to the scene.")).WaitAsync(token);
        window.Close();
        await window.Completion.WaitAsync(token);

        async Task NativeStep(Action act, Action<SKImage> inspect)
        {
            // Posted callbacks run inside Update, where semantic capture is not allowed.
            await NextFrame(_ => { act(); return true; });
            await NextFrame(current =>
            {
                using var image = current.ReadbackOpenGLImage();
                inspect(image);
                return true;
            });
        }

        async Task NextFrame(Func<IUiSession, bool> step)
        {
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void Presented(IUiSession current)
            {
                if (current.NeedsUpdate) return;
                try
                {
                    if (!step(current)) return;
                    window.FramePresented -= Presented;
                    done.TrySetResult();
                }
                catch (Exception error) { done.TrySetException(error); }
            }
            window.FramePresented += Presented;
            try { window.RequestFrame(); await done.Task.WaitAsync(token); }
            finally { window.FramePresented -= Presented; }
        }
    }

    internal static Task RunRasterAsync(IUiSession ui, EditorInspectorView inspector, Theme theme, string name, string directory) =>
        RunAsync(ui, inspector, theme, name, "raster", directory, requireWrap: true, (act, inspect) =>
        {
            act();
            ui.Update();
            using var image = ui.SnapshotRasterImage();
            inspect(image);
            return Task.CompletedTask;
        });

    private static async Task RunAsync(IUiSession ui, EditorInspectorView inspector, Theme theme, string themeName, string backend,
        string directory, bool requireWrap, Func<Action, Action<SKImage>, Task> frame)
    {
        Directory.CreateDirectory(directory);
        var checkpoints = new List<Checkpoint>();
        var component = default(TrueMoon.Aether.Scenes.ComponentId);
        var x = "";
        var y = "";
        TextBox X() => (TextBox)Field(inspector, (component, "x")).Input;
        TextBox Y() => (TextBox)Field(inspector, (component, "y")).Input;
        SKBitmap? shortText = null;
        string? error = null;
        try
        {
            await Step("ready", () => ui.SetTheme(theme), _ =>
            {
                component = inspector.DataContext!.Components.Single(item => item.Properties.Any(property => property is TransformField)).Id;
                x = $"editor.inspector.transform.{component.Value:N}.x";
                y = $"editor.inspector.transform.{component.Value:N}.y";
                RejectApply(ui, Apply);
                Require(!inspector.ErrorPart.IsVisible, "A clean inspector exposed an error.");
            });
            await Step("focused-x", () => { Click(ui, x); Type(ui, x, "7"); }, pixels =>
            {
                Require(Focused(ui) == x && X().Value == "7" && X().HorizontalOffset == 0, "The short draft or its focus was lost.");
                Require(Target(ui, Apply).Status == UiSemanticTargetStatus.Ready, "A valid draft did not enable Apply.");
                Require(FocusInk(pixels, X()) > 0 && FocusInk(pixels, Y()) == 0, "X focus was not drawn or leaked to Y.");
                if (requireWrap) shortText = pixels.Copy();
            });
            if (requireWrap)
                await Step("clipped-x", () => Type(ui, x, LongDraft), pixels =>
                {
                    Require(X().Value == LongDraft && X().HorizontalOffset > 0 && !X().HasError, "A long valid draft did not scroll.");
                    var before = shortText ?? throw new InvalidOperationException("Missing baseline pixels.");
                    Require(Different(before, pixels, X().Bounds.Deflate(new(4)), ui.Viewport.Scale), "The long draft did not change X pixels.");
                    Require(!Different(before, pixels, Y().Bounds.Deflate(new(2)), ui.Viewport.Scale), "Long X text drew over Y.");
                    var bounds = X().Bounds;
                    Require(!Different(before, pixels, new(bounds.X + 2, bounds.Y + 5, X().Padding.Left - 2, bounds.Height - 10),
                        ui.Viewport.Scale), "Long X text escaped into the left padding.");
                    before.Dispose(); shortText = null;
                });
            await Step("tab-to-y", () => Route(ui, x, new(InputKind.KeyDown, Key: UiKey.Tab)), pixels =>
            {
                Require(Focused(ui) == y, "Tab did not move focus from X to Y.");
                Require(FocusInk(pixels, X()) == 0 && FocusInk(pixels, Y()) > 0, "The focus outline did not move to Y.");
            });
            await Step("validation-error", () => Type(ui, y, "-"), pixels =>
            {
                var node = Target(ui, y).Node!;
                Require(node.IsFocused && node.HasError && Y().Value == "-", "The invalid Y draft lost focus or validation state.");
                RejectApply(ui, Apply);
                var diagnostic = inspector.ErrorPart;
                Require(diagnostic.IsVisible && diagnostic.Text.Contains(Invalid, StringComparison.Ordinal) && !diagnostic.Text.Contains('\n'),
                    "The inspector did not present the expected single-paragraph error.");
                Require(FocusInk(pixels, Y()) > 0, "Validation hid the focused Y outline.");
                var ink = Ink(pixels, diagnostic.Bounds.Deflate(diagnostic.Padding), ui.Viewport.Scale, theme.Error);
                Require(ink.Count > 0, "The error message has no visible ink.");
                if (requireWrap)
                {
                    var singleLine = ui.Rendering.TextLayout.Measure("Mg", diagnostic.FontSize, diagnostic.FontFamily,
                        diagnostic.FontWeight, diagnostic.FontItalic).Height;
                    Require(ink.Height > MathF.Ceiling(singleLine * ui.Viewport.Scale),
                        $"The diagnostic did not soft-wrap within its clip: ink={ink.Height}, line={singleLine * ui.Viewport.Scale}.");
                }
            });
            await Step("canceled", () => Click(ui, Cancel), _ =>
            {
                Require(!Y().HasError && !inspector.ErrorPart.IsVisible && !inspector.DataContext!.HasDraft, "Cancel did not clear the invalid draft.");
                RejectApply(ui, Apply);
            });
        }
        catch (Exception failure) { error = failure.Message; throw; }
        finally
        {
            shortText?.Dispose();
            WriteReport(directory, backend, themeName, error, checkpoints);
        }

        int FocusInk(SKBitmap pixels, TextBox editor)
        {
            var bounds = editor.Bounds;
            // Sample the upper edge, away from corners, validation badge and text/caret.
            return Ink(pixels, new(bounds.X + 6, bounds.Y + 1, bounds.Width / 2 - 6, 3), ui.Viewport.Scale, theme.Focus).Count;
        }

        Task Step(string id, Action act, Action<SKBitmap> check) => frame(act, image =>
            Snapshot(directory, ui, image, id, [x, y, Apply, Cancel],
                inspector.ErrorPart.IsVisible ? inspector.ErrorPart.Text : null, check, checkpoints));
    }
}
