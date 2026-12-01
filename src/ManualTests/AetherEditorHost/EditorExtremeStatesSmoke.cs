using SkiaSharp;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Scenes;
using TrueMoon.Aether.Tooling.Scenes.Authoring;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Runtime.Semantics;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Styling;
using static TrueMoon.ManualTests.AetherEditorHost.UiQaProbe;

namespace TrueMoon.ManualTests.AetherEditorHost;

/// <summary>UIQA.4: extreme states combined — a narrow panel, a long Cyrillic diagnostic and keyboard confirmation.</summary>
/// <remarks>
/// Runs the same inspector View, factory and view model as the Transform profile, driven only through semantic IDs.
/// On a raster surface in Light and Dark: label readability, then focus, selection and error as three different signals.
/// </remarks>
internal static class EditorExtremeStatesSmoke
{
    private const string Apply = "editor.inspector.apply";
    private const string Panel = "editor.inspector";
    private const string Cancel = "editor.inspector.cancel";
    private const string Property = "far";
    private const string InvalidDraft = "1e100";
    private const string ValidDraft = "25";
    private const string LongDiagnostic = "Расстояние выходит за пределы числового диапазона проекции.";

    internal static Task RunRasterAsync(IUiSession ui, EditorInspectorView inspector, ComponentId camera,
        Func<SceneAuthoringState?> readDocument, Theme theme, string name, string directory) =>
        RunAsync(ui, inspector, camera, readDocument, theme, name, "raster", directory);

    private static async Task RunAsync(IUiSession ui, EditorInspectorView inspector, ComponentId camera,
        Func<SceneAuthoringState?> readDocument, Theme theme, string themeName, string backend, string directory)
    {
        Directory.CreateDirectory(directory);
        var scale = ui.Viewport.Scale;
        var fieldId = $"editor.inspector.field.{camera.Value:N}.{Property}";
        var panel = new Rect(0, 0, ui.Viewport.Width / scale, ui.Viewport.Height / scale);
        var checkpoints = new List<Checkpoint>();
        SKBitmap? beforeError = null;
        SKBitmap? beforeSelection = null;
        string? error = null;
        string committedValue = "";

        // The field subtree appears with the first layout, so every read goes through the live dictionary.
        TextBox Field() => (TextBox)inspector.Properties[(camera, Property)].Input;
        Rect FieldBounds() => Field().Bounds;
        Rect LabelStrip() => new(inspector.Properties[(camera, Property)].Row.Bounds.X,
            inspector.Properties[(camera, Property)].Row.Bounds.Y,
            inspector.Properties[(camera, Property)].Row.Bounds.Width,
            Math.Max(0, FieldBounds().Y - inspector.Properties[(camera, Property)].Row.Bounds.Y));
        Rect FocusStrip() => new(FieldBounds().X + 6, FieldBounds().Y + 1, FieldBounds().Width / 2 - 6, 3);
        void Scroll() => inspector.ScrollPart.BringIntoView(FieldBounds());
        void Settle() { ui.Update(); ui.Update(); }
        void KeyboardApply() => Shortcut(ui, Panel, new(InputKind.KeyDown, Key: UiKey.Enter, Control: true));

        SceneAuthoringState? original = null;
        int originalUndo = 0;
        try
        {
            await Step("ordinary-narrow", () => { ui.SetTheme(theme); Settle(); Scroll(); Settle(); }, pixels =>
            {
                original = readDocument();
                originalUndo = original!.UndoCount;
                committedValue = Field().Value;
                Require(!inspector.ErrorPart.IsVisible, "A clean inspector exposed a diagnostic panel.");
                var strip = LabelStrip();
                Require(strip.Height >= 10, "The narrow panel did not place the field label above the editor.");
                Require(Ink(pixels, strip, scale, theme.Foreground).Count > 0, "The field label has no visible ink in the narrow panel.");
                var visible = Target(ui, fieldId).Node!.VisibleBounds;
                Require(visible.Width > 0 && visible.X >= 0 && visible.X + visible.Width <= panel.Width + 1,
                    "The narrow field is not fully visible inside the panel.");
                RejectApply(ui, Apply);
            });
            await Step("long-cyrillic-error", () => { Click(ui, fieldId); Type(ui, fieldId, InvalidDraft); Settle(); Scroll(); Settle(); }, pixels =>
            {
                var node = Target(ui, fieldId).Node!;
                Require(node.IsFocused && node.HasError && Field().Value == InvalidDraft,
                    "The invalid draft lost focus, error state or its text.");
                Require(node.VisibleBounds.Width > 0 && node.VisibleBounds.Width == node.Bounds.Width,
                    "The narrow panel clipped the field being edited.");
                var diagnostic = inspector.ErrorPart;
                Require(diagnostic.IsVisible && diagnostic.Text.Contains(LongDiagnostic, StringComparison.Ordinal),
                    $"The inspector did not present the long Cyrillic diagnostic: \"{diagnostic.Text}\".");
                Require(diagnostic.Bounds.Width <= panel.Width, "The diagnostic panel is wider than the narrow panel.");
                var overlap = diagnostic.Bounds.X < FieldBounds().X + FieldBounds().Width &&
                    FieldBounds().X < diagnostic.Bounds.X + diagnostic.Bounds.Width &&
                    diagnostic.Bounds.Y < FieldBounds().Y + FieldBounds().Height &&
                    FieldBounds().Y < diagnostic.Bounds.Y + diagnostic.Bounds.Height;
                Require(!overlap, "The diagnostic panel overlaps the field being edited.");
                var line = ui.Rendering.TextLayout.Measure("Мд", diagnostic.FontSize, diagnostic.FontFamily,
                    diagnostic.FontWeight, diagnostic.FontItalic).Height;
                var ink = Ink(pixels, diagnostic.Bounds.Deflate(diagnostic.Padding), scale, theme.Error);
                Require(ink.Count > 0, "The long diagnostic has no visible ink.");
                Require(ink.Height > MathF.Ceiling(line * scale),
                    $"The long diagnostic did not soft-wrap: ink={ink.Height}, line={line * scale}.");
                Require(Ink(pixels, LabelStrip(), scale, theme.Foreground).Count > 0,
                    "The field label lost its ink once the diagnostic appeared.");
                Require(Focused(ui) == fieldId, "The keyboard focus left the field while the diagnostic stood.");
                RejectApply(ui, Apply);
                beforeSelection = pixels.Copy();
                beforeError = pixels.Copy();
            });
            await Step("keyboard-apply-rejected", () => { KeyboardApply(); Settle(); }, pixels =>
            {
                Require(ReferenceEquals(original, readDocument()), "Keyboard Apply committed a rejected draft.");
                Require(readDocument()!.UndoCount == originalUndo, "Keyboard Apply staged an undo entry for a rejected draft.");
                Require(Field().HasError && inspector.ErrorPart.IsVisible, "Keyboard Apply cleared the diagnostic without a fix.");
                Require(Focused(ui) == fieldId, "Keyboard Apply moved focus away from the field.");
                RejectApply(ui, Apply);
                Require(!Different(beforeError!, pixels, LabelStrip(), scale), "The rejected Apply changed the field label.");
            });
            await Step("selection-focus-error-differ", () => { SelectAll(ui, fieldId); }, pixels =>
            {
                var interior = FieldBounds().Deflate(Field().Padding);
                Require(Different(beforeSelection!, pixels, interior, scale), "Selecting the draft did not repaint the field.");
                Require(BlendedInk(beforeSelection!, pixels, interior, scale, theme.Accent, 100) > 0,
                    "The selection is not drawn with the accent highlight.");
                Require(Ink(pixels, FocusStrip(), scale, theme.Focus).Count > 0, "The focus outline is missing.");
                Require(Ink(pixels, Field().ValidationIconBounds, scale, theme.Error).Count > 0, "The field error marker is missing.");
                Require(Ink(pixels, FocusStrip(), scale, theme.Error).Count == 0,
                    "The focus outline strip also carries the error colour.");
                Require(Ink(pixels, Field().ValidationIconBounds, scale, theme.Focus).Count == 0,
                    "The error marker strip also carries the focus colour.");
            });
            await Step("escape-cancels-draft-from-field", () => { Shortcut(ui, Panel, new(InputKind.KeyDown, Key: UiKey.Escape)); Settle(); }, pixels =>
            {
                var node = Target(ui, fieldId).Node!;
                Require(node.IsFocused && !node.HasError, "Esc left the field unfocused or still in error.");
                Require(!Field().HasError && !inspector.ErrorPart.IsVisible, "Esc kept the draft error or the diagnostic panel.");
                Require(Field().Value == committedValue, $"Esc did not restore the committed value: \"{Field().Value}\".");
                Require(ReferenceEquals(original, readDocument()), "Esc changed the document snapshot.");
                Require(readDocument()!.UndoCount == originalUndo, "Esc changed the undo journal.");
                Require(Ink(pixels, LabelStrip(), scale, theme.Foreground).Count > 0, "The field label lost its ink after Esc.");
            });
            await Step("corrected-draft-returns-to-field", () => { Type(ui, fieldId, ValidDraft); Settle(); Scroll(); Settle(); }, pixels =>
            {
                Require(!Field().HasError && !inspector.ErrorPart.IsVisible, "The corrected draft kept the diagnostic.");
                Require(Target(ui, Apply).Status == UiSemanticTargetStatus.Ready, "The corrected draft did not enable Apply.");
                Require(Focused(ui) == fieldId, "Correcting the value moved focus away from the field.");
                Require(Ink(pixels, LabelStrip(), scale, theme.Foreground).Count > 0, "The field label became unreadable after the fix.");
            });
            await Step("keyboard-apply-commits", () => { KeyboardApply(); Settle(); }, _ =>
            {
                var committed = readDocument();
                Require(!ReferenceEquals(original, committed), "Keyboard Apply did not commit the draft.");
                Require(committed!.UndoCount == originalUndo + 1, "Keyboard Apply committed a different number of undo entries.");
                Require(!Field().HasError && !inspector.ErrorPart.IsVisible, "A committed draft left a diagnostic.");
                Require(Focused(ui) == fieldId, "Committing moved focus away from the field.");
                RejectApply(ui, Apply);
            });
        }
        catch (Exception failure) { error = failure.Message; throw; }
        finally
        {
            beforeError?.Dispose();
            beforeSelection?.Dispose();
            WriteReport(directory, backend, themeName, error, checkpoints);
        }

        Task Step(string id, Action act, Action<SKBitmap> check)
        {
            act();
            ui.Update();
            using var image = ui.SnapshotRasterImage();
            Snapshot(directory, ui, image, id, [fieldId, Panel, Apply, Cancel],
                inspector.ErrorPart.IsVisible ? inspector.ErrorPart.Text : null, check, checkpoints);
            return Task.CompletedTask;
        }
    }
}
