using System.ComponentModel;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis.Windows;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Tooling.Editing;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Dependencies;
using Xunit;
using static TrueMoon.ManualTests.AetherEditorHost.UiQaProbe;

namespace TrueMoon.Aether.Editor.Tests;

public sealed class EditorStatusBarViewTests
{
    [Fact]
    public void StatusEllipsisAndHover_MeasureAndDrawTheSelectedWeightAndItalic()
    {
        using var test = new StatusFixture(); using var ui = test.Ui(); ui.Update();
        var summary = test.View.SummaryButton;
        ui.HandleInput(new(InputKind.PointerMove, summary.Bounds.X + 5, summary.Bounds.Y + 5)); test.Settle(ui);
        summary.Value = new string('W', 40); summary.FontFamily = "typography-family"; summary.FontWeight = 600; summary.FontItalic = true;
        var probe = new TypographyRecordingContext();
        using var presenters = UiPresenters.Create(EditorPresenters.Register);
        summary.Measure(new(120, 40), probe); summary.Arrange(new(0, 0, 120, 40)); UiTreeRenderer.Draw(summary, probe, presenters);
        var drawn = Assert.Single(probe.Texts); var area = summary.Bounds.Deflate(summary.Padding);
        Assert.EndsWith("…", drawn.Text);
        Assert.Equal((12f, "typography-family", 600, true), (drawn.Size, drawn.Family, drawn.Weight, drawn.Italic));
        var available = area.Width - 20;
        Assert.True(probe.Measure(drawn.Text, drawn.Size, drawn.Family, drawn.Weight, drawn.Italic).Width <= available);
        Assert.True(probe.Measure("W" + drawn.Text, drawn.Size, drawn.Family, drawn.Weight, drawn.Italic).Width > available);
        Assert.Contains(probe.Measures, call => call.Text == summary.Value && call.Weight == 600 && call.Italic);
        Assert.Contains(probe.Fills, call => call.Color == summary.Theme.ControlHover && call.Bounds.Width == 120);

        probe.Texts.Clear();
        summary.Arrange(new(0, 0, summary.Padding.Left + summary.Padding.Right + 20 +
            probe.Measure("…", drawn.Size, drawn.Family, drawn.Weight, drawn.Italic).Width, 40));
        UiTreeRenderer.Draw(summary, probe, presenters);
        Assert.Equal("…", Assert.Single(probe.Texts).Text);
    }
    [Theory]
    [InlineData(1f)] [InlineData(1.5f)] [InlineData(2f)]
    public void DefaultFrame_StatusBarReachesBottomBorderWithoutExtraRowAndKeepsResizeGripClear(float scale)
    {
        using var test = new StatusFixture();
        var frame = WindowFrame.CreateDefault("Editor", test.Overlays);
        frame.ApplyWindowState(new(true, false, true, true, true));
        using var ui = IUiSessionFactory.Attach(frame, new Surface(), new((int)(1280 * scale), (int)(800 * scale), scale));
        ui.Update(); ui.Update();
        var bar = test.View.Bar; var details = test.View.DetailsButton;
        Assert.Equal(new Rect(1, 771, 1278, 28), test.View.Bounds);
        Assert.Equal(test.View.Bounds, bar.Bounds);
        Assert.Equal(new Rect(1263, 783, 16, 16), frame.ResizeGrip!.Bounds);
        Assert.True(details.Bounds.X + details.Bounds.Width <= frame.ResizeGrip.Bounds.X);
        var regions = WindowRegionMap.Create(frame);
        Assert.Equal(WindowRegionRole.ResizeBottomRight, regions.HitTest(1271, 791));
        Assert.Equal(WindowRegionRole.Client, regions.HitTest(1262, 791));
        Assert.Equal(WindowRegionRole.Client, regions.HitTest(details.Bounds.X + 12, details.Bounds.Y + 12));
        frame.ApplyWindowState(new(true, true, true, true, true)); ui.Update();
        Assert.Equal(new Rect(1, 771, 1278, 28), test.View.Bounds);
        Assert.False(frame.ResizeGrip.IsVisible);
        Assert.Equal(WindowRegionRole.Client, WindowRegionMap.Create(frame).HitTest(1271, 791));
        frame.ApplyWindowState(new(true, false, true, true, true));
        ui.Resize(new((int)(1280 * scale), (int)(640 * scale), scale)); ui.SetTheme(Theme.Light); ui.Update(); ui.Update();
        Assert.Equal(new Rect(1, 611, 1278, 28), test.View.Bounds);
        Assert.Equal(test.View.Bounds, bar.Bounds);
        Assert.Equal(new Rect(1263, 623, 16, 16), frame.ResizeGrip.Bounds);
        Assert.Same(bar, test.View.Bar); Assert.Same(details, test.View.DetailsButton);
        Assert.True(details.Bounds.X + details.Bounds.Width <= frame.ResizeGrip.Bounds.X);
        Assert.False(ui.Update());
    }

    [Fact]
    public void CompactSegments_Use28PixelBar12PixelText14PixelSymbolsAndRetainIdentityAcrossThemes()
    {
        using var test = new StatusFixture(); using var ui = test.Ui(); ui.Update();
        var view = test.View; var summary = view.SummaryButton; var preview = view.PreviewButton; var entities = view.Entities;
        Assert.Equal(28, view.Bounds.Height); Assert.Equal(24, view.DetailsButton.Bounds.Width);
        Assert.Equal(24, view.Bar.Padding.Right); // Reserve the native resize grip.
        Assert.All(new Element[] { summary, preview, entities, view.CancelButton }, element => Assert.Equal(12, element.FontSize));
        Button[] actions = [summary, preview, view.CancelButton, view.SourceButton, view.DetailsButton];
        Assert.All(actions, button => Assert.Equal(0, button.CornerRadius));
        Assert.Equal(5, test.BodyButton.CornerRadius);
        Assert.False(view.CancelButton.IsVisible); Assert.Equal(0, summary.BorderWidth); Assert.Equal(0, preview.BorderWidth);
        using var presenters = UiPresenters.Create(EditorPresenters.Register);
        var drawing = new RecordingDrawing(); UiTreeRenderer.Draw(summary, drawing, presenters);
        var text = Assert.Single(drawing.Texts);
        Assert.Equal(test.Model.Summary, text.Value); Assert.Equal(12, text.Font);
        var area = summary.Bounds.Deflate(summary.Padding);
        var symbol = drawing.Fills.Where(fill => fill.Color != Color.Transparent && fill.Bounds.Width <= 14 && fill.Bounds.Height <= 14).ToArray();
        Assert.NotEmpty(symbol);
        Assert.Equal(12.25f, symbol.Max(fill => fill.Bounds.X + fill.Bounds.Width) - symbol.Min(fill => fill.Bounds.X), 2);
        Assert.All(symbol, fill =>
        {
            Assert.InRange(fill.Bounds.X, area.X, area.X + 14);
            Assert.InRange(fill.Bounds.X + fill.Bounds.Width, area.X, area.X + 14);
            Assert.InRange(fill.Bounds.Y, area.Y + (area.Height - 14) / 2, area.Y + (area.Height + 14) / 2);
        });
        Assert.Equal(area.X + 20, text.X);
        ui.HandleInput(new(InputKind.PointerMove, summary.Bounds.X + 5, summary.Bounds.Y + 5)); test.Settle(ui);
        var hovered = new RecordingDrawing(); UiTreeRenderer.Draw(summary, hovered, presenters);
        var highlight = Assert.Single(hovered.Fills, fill => fill.Color == summary.Theme.ControlHover);
        Assert.Equal(summary.Bounds.X, highlight.Bounds.X);
        Assert.True(highlight.Bounds.Width < summary.Bounds.Width);
        Assert.True(highlight.Bounds.Width >= area.X - summary.Bounds.X + 20 + test.Model.Summary.Length * 6);
        ui.HandleInput(new(InputKind.PointerMove, 100, 100)); test.Settle(ui);
        ui.SetTheme(Theme.Light); ui.Update();
        Assert.Same(summary, view.SummaryButton); Assert.Same(preview, view.PreviewButton); Assert.Same(entities, view.Entities);
        Assert.All(actions, button => Assert.Equal(0, button.CornerRadius));
        Assert.Equal(Color.Transparent, view.Background); Assert.Equal(Theme.Light.Foreground, summary.Foreground);
        Assert.True(view.Bar.OverlayContent); Assert.Equal(0, view.Bar.Backdrop!.BlurSigma);
        Assert.Equal(12, summary.FontSize); Assert.False(ui.Update());
    }

    [Fact]
    public void Details_ExposeActualRuntimeAndCountWithoutStartingAnyCommandAndToggleClosed()
    {
        using var test = new StatusFixture(); using var ui = test.Ui(); ui.Update();
        var input = new SemanticUiInput(ui);
        const string detailsId = "editor.status.details";
        test.Source.Model.Refresh(new(SessionState.Playing, ProcessId: 2608, Tick: 913), EditorWorkspaceTests.Status(GameEditorOperation.Idle, false)); ui.Update();
        input.Click(detailsId);
        var popup = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        Assert.Equal("Сведения о редакторе", popup.Title.Value);
        var rows = DocumentUiFixture.Tree(popup).OfType<Text>().Select(text => text.Value).ToArray();
        Assert.Contains(rows, value => value.Contains("Tick 913") && value.Contains("PID 2608"));
        Assert.Contains("7 объектов", rows); Assert.Contains("Edit Preview: выкл.", rows);
        Assert.False(popup.StartPreview.IsEnabled); Assert.False(popup.StopPreview.IsEnabled);
        Assert.False(popup.Error.IsVisible); Assert.Equal(test.Overlays.Theme.MenuBackdrop, popup.Backdrop);
        Assert.Empty(test.Source.RuntimeCalls); Assert.False(test.Source.Preview.Read().Active);
        input.Click(detailsId);
        Assert.Null(test.Overlays.Popup); Assert.True(popup.IsDisposed); Assert.True(input.IsFocused(detailsId));
    }

    [Theory]
    [InlineData("escape")]
    [InlineData("tab")]
    [InlineData("outside")]
    [InlineData("focus-lost")]
    public void DetailsDismissal_ReleasesPopupAndRestoresOrAdvancesFocus(string dismissal)
    {
        using var test = new StatusFixture(); using var ui = test.Ui(); ui.Update();
        DocumentUiFixture.Click(ui, test.View.DetailsButton); ui.Update();
        var popup = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        ui.HandleInput(dismissal switch
        {
            "escape" => new(InputKind.KeyDown, Key: UiKey.Escape),
            "tab" => new(InputKind.KeyDown, Key: UiKey.Tab),
            "outside" => new(InputKind.PointerDown, test.BodyButton.Bounds.X + 3, test.BodyButton.Bounds.Y + 3),
            _ => new(InputKind.FocusLost)
        }); ui.Update();
        Assert.Null(test.Overlays.Popup); Assert.True(popup.IsDisposed);
        if (dismissal is "escape" or "outside") Assert.True(test.View.DetailsButton.IsFocused);
        if (dismissal == "tab") Assert.True(test.BodyButton.IsFocused);
        test.Settle(ui);
        Assert.Empty(test.Source.RuntimeCalls); Assert.False(ui.NeedsUpdate);
    }

    [Fact]
    public void SummaryAndPreviewTriggers_ReplaceOnlyTheirTransientPopupAndNeverExecuteOnFocus()
    {
        using var test = new StatusFixture(openDocument: true); using var ui = test.Ui(); ui.Update();
        DocumentUiFixture.Click(ui, test.View.SummaryButton); ui.Update();
        var first = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        Assert.Equal("Сведения о редакторе", first.Title.Value);
        Assert.True(first.StartPreview.IsFocused); Assert.False(test.Source.Preview.Read().Active);
        DocumentUiFixture.Click(ui, test.View.PreviewButton); ui.Update();
        var second = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        Assert.True(first.IsDisposed); Assert.NotSame(first, second); Assert.Equal("Edit Preview", second.Title.Value);
        Assert.Same(test.View.PreviewButton, test.Overlays.PopupOwner); Assert.True(second.StartPreview.IsFocused);
        Assert.False(test.Source.Preview.Read().Active); Assert.Empty(test.Source.RuntimeCalls);
        Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape)).Handled);
        Assert.Null(test.Overlays.Popup);
        Assert.True(second.IsDisposed);
        Assert.Same(test.View.PreviewButton, ui.FocusedElement);
    }

    [Fact]
    public void PreviewPopup_StartAndStopUseSharedCommittedPreviewAndKeepThePopupAndFocus()
    {
        using var test = new StatusFixture(openDocument: true); using var ui = test.Ui(); ui.Update();
        test.Source.Transform.Fields[0].Value = "81";
        DocumentUiFixture.Click(ui, test.View.PreviewButton); ui.Update();
        var popup = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        DocumentUiFixture.Click(ui, popup.StartPreview); DocumentUiFixture.Wait(test.Source.Preview.Pending);
        test.Source.Transform.Refresh(DocumentData.Child.Value.ToString()); ui.Update();
        Assert.Same(popup, test.Overlays.Popup); Assert.True(popup.StartPreview.IsFocused);
        Assert.True(test.Source.Preview.Read().Active); Assert.Equal(7, test.Source.Preview.Read().Presented!.Revision);
        Assert.True(popup.StopPreview.IsEnabled); Assert.Equal("Edit Preview: вкл.", test.View.PreviewButton.Value);
        Assert.Equal("81", test.Source.Transform.Fields[0].Value); Assert.Equal(0, test.Source.Owner.Document.Read().Content!.UndoCount);
        DocumentUiFixture.Click(ui, popup.StopPreview); DocumentUiFixture.Wait(test.Source.Preview.Pending);
        test.Source.Transform.Refresh(DocumentData.Child.Value.ToString()); ui.Update();
        Assert.Same(popup, test.Overlays.Popup);
        Assert.False(test.Source.Preview.Read().Active); Assert.Null(test.Source.Preview.Read().Presented);
        Assert.Equal("Edit Preview: выкл.", test.View.PreviewButton.Value); Assert.False(popup.StopPreview.IsEnabled);
        Assert.Equal("81", test.Source.Transform.Fields[0].Value); Assert.Empty(test.Source.RuntimeCalls);
    }

    [Fact]
    public void CancellationSegment_TracksBusyOperationAndInvokesExistingCommand()
    {
        using var test = new StatusFixture(); using var ui = test.Ui(); ui.Update();
        test.Source.Model.Refresh(new(SessionState.Stopped), EditorWorkspaceTests.Status(GameEditorOperation.Build, false)); ui.Update();
        Assert.True(test.View.CancelButton.IsVisible); Assert.True(test.View.CancelButton.IsEnabled);
        Assert.Equal("Сборка проекта…", test.View.SummaryButton.Value);
        DocumentUiFixture.Click(ui, test.View.CancelButton); DocumentUiFixture.Wait(test.Source.Commands.Pending);
        Assert.Equal(new[] { EditorCommand.Cancel }, test.Source.RuntimeCalls.ToArray());
        test.Source.Refresh(SessionState.Stopped); ui.Update();
        Assert.False(test.View.CancelButton.IsVisible); Assert.False(test.View.CancelButton.IsEnabled);
    }

    [Fact]
    public void CancelTooltipKeepsFocusAndYieldsToStatusDetails()
    {
        using var test = new StatusFixture();
        using var ui = test.Ui();
        ui.SetTheme(Theme.Dark with { TooltipDelay = TimeSpan.Zero });
        test.Source.Model.Refresh(new(SessionState.Stopped), EditorWorkspaceTests.Status(GameEditorOperation.Build, false));
        test.Settle(ui);
        ui.Focus(test.BodyButton);
        var cancel = test.View.CancelButton;
        var hover = new UiInput(InputKind.PointerMove, cancel.Bounds.X + 3, cancel.Bounds.Y + 3);
        ui.HandleInput(hover); test.Settle(ui);
        var hint = Assert.IsType<Border>(VisibleTooltip(ui));
        Assert.Equal("Отменить текущую операцию", Assert.IsType<Text>(hint.Child).Value);
        Assert.Same(test.BodyButton, ui.FocusedElement);

        DocumentUiFixture.Click(ui, test.View.DetailsButton); test.Settle(ui);
        var popup = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        var focus = ui.FocusedElement;
        Assert.NotNull(focus);
        ui.HandleInput(hover); test.Settle(ui);
        Assert.Null(VisibleTooltip(ui)); Assert.Same(popup, test.Overlays.Popup);
        Assert.Same(focus, ui.FocusedElement);
    }

    [Fact]
    public void ReplacingDataContextRoutesStatusCommandsAndOpenPopupToTheCurrentModel()
    {
        using var test = new StatusFixture();
        using var alternateSource = new HeaderFixture();
        using var alternate = new EditorStatusBarViewModel(alternateSource.Workspace, alternateSource.Simulation, alternateSource.Documents.Service, alternateSource.Transform.Editing);
        var originalSubscribers = DocumentUiFixture.Subscribers(test.Model);
        var alternateSubscribers = DocumentUiFixture.Subscribers(alternate);
        using var ui = test.Ui();
        ui.Update();
        var summary = test.View.SummaryButton;
        var semantic = new SemanticUiInput(ui);
        const string summaryTarget = "editor.status.summary";
        const string summaryPrefix = "Состояние редактора · открыть сведения · ";
        Assert.Equal(summaryPrefix + test.Model.Summary, semantic.Node(summaryTarget).AccessibleName);
        DocumentUiFixture.Click(ui, summary);
        ui.Update();
        var popup = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        Assert.Same(test.Model, popup.DataContext);

        alternateSource.Model.Refresh(new(SessionState.Stopped), EditorWorkspaceTests.Status(GameEditorOperation.Build, false));
        test.View.DataContext = alternate;
        Assert.Same(alternate, popup.DataContext);
        ui.Update();
        Assert.Same(summary, test.View.SummaryButton);
        Assert.Equal(originalSubscribers, DocumentUiFixture.Subscribers(test.Model));
        Assert.Equal(alternate.Summary, summary.Value);
        Assert.Equal(summaryPrefix + alternate.Summary, semantic.Node(summaryTarget).AccessibleName);
        Assert.Equal(alternate.PreviewSummary, test.View.PreviewButton.Value);
        Assert.Equal(alternate.EntityText, semantic.Node("editor.status.entities").AccessibleName);
        Assert.Same(popup, test.Overlays.Popup);
        Assert.Same(alternate, popup.DataContext);
        Assert.Contains(DocumentUiFixture.Tree(popup).OfType<Text>(), text => text.Value == alternate.Summary);
        test.Overlays.Close();
        ui.Update();
        Assert.True(test.View.Bar.KeepBackdropVisible);
        Assert.True(test.View.CancelButton.IsVisible);
        Assert.True(test.View.CancelButton.IsEnabled);
        DocumentUiFixture.Click(ui, test.View.CancelButton);
        DocumentUiFixture.Wait(alternateSource.Commands.Pending);
        Assert.Equal(new[] { EditorCommand.Cancel }, alternateSource.RuntimeCalls.ToArray());
        Assert.Empty(test.Source.RuntimeCalls);

        DocumentUiFixture.Click(ui, test.View.DetailsButton);
        ui.Update();
        Assert.Same(alternate, Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup).DataContext);
        test.Overlays.Close();
        test.View.DataContext = null;
        ui.Update();
        Assert.False(test.View.IsEnabled);
        Assert.False(test.View.Bar.KeepBackdropVisible);
        test.View.DataContext = test.Model;
        ui.Update();
        Assert.True(test.View.IsEnabled);
        ui.Dispose();
        Assert.Equal(alternateSubscribers, DocumentUiFixture.Subscribers(alternate));
    }

    [Fact]
    public void ErrorPopup_NormalizesCrLfAndRetainsDiagnosticSelectionFocusAndIdentityAcrossThemeChanges()
    {
        using var test = new StatusFixture();
        test.Source.Model.Refresh(new(SessionState.Faulted), EditorWorkspaceTests.Status(GameEditorOperation.Idle, false),
            new IOException("first complete line\r\nsecond complete line\rthird complete line"));
        using var ui = test.Ui(raster: true); ui.Update();
        Assert.Equal(test.View.Theme.Error, test.View.SummaryButton.Foreground);
        DocumentUiFixture.Click(ui, test.View.DetailsButton); ui.Update();
        var popup = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        Assert.Equal("Ошибка: first complete line\nsecond complete line\nthird complete line", popup.Error.Text);
        Assert.True(popup.Error.IsVisible); popup.Error.Select(8, 5); ui.Focus(popup.Error);
        var error = popup.Error; var document = error.Document;
        ui.SetTheme(Theme.Light); ui.Update();
        Assert.Same(popup, test.Overlays.Popup); Assert.Same(error, popup.Error); Assert.Same(document, error.Document);
        Assert.Equal(8, error.SelectionStart); Assert.Equal(5, error.SelectionLength); Assert.True(error.IsFocused);
        Assert.Equal(Theme.Light.Error, error.Foreground); Assert.Equal(Theme.Light.MenuBackdrop, popup.Backdrop);
        ui.HandleInput(new(InputKind.Text, Text: "replace diagnostic")); ui.Update();
        Assert.Same(document, error.Document); Assert.Contains("second complete line", error.Text);
    }

    [Fact]
    public void ResponsiveOverflow_PreservesSegmentVisibilityAndMakesItsDetailsAvailable()
    {
        using var test = new StatusFixture(); using var ui = test.Ui(220); ui.Update(); ui.Update();
        Assert.Equal(new[] { test.View.Entities, test.View.PreviewButton }, test.View.Bar.OverflowedItems);
        Assert.True(test.View.Entities.IsVisible); Assert.True(test.View.PreviewButton.IsVisible);
        Assert.True(test.View.DetailsButton.Bounds.Width > 0); Assert.True(test.View.SummaryButton.Bounds.Width > 0);
        DocumentUiFixture.Click(ui, test.View.DetailsButton); ui.Update();
        var popup = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        Assert.Contains(DocumentUiFixture.Tree(popup).OfType<Text>(), text => text.Value == test.Model.EntityText);
        Assert.Contains(DocumentUiFixture.Tree(popup).OfType<Text>(), text => text.Value == test.Model.PreviewSummary);
    }

    [Fact]
    public void OpenPreviewPopup_WhenItsTriggerOverflowsClosesAndReturnsFocusToDetails()
    {
        using var test = new StatusFixture(openDocument: true); using var ui = test.Ui(); ui.Update();
        var input = new SemanticUiInput(ui);
        input.Click("editor.status.preview");
        var popup = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup); Assert.True(popup.StartPreview.IsFocused);
        ui.Resize(new(220, 800)); ui.Update(); ui.Update();
        Assert.Contains(test.View.PreviewButton, test.View.Bar.OverflowedItems);
        Assert.Null(test.Overlays.Popup); Assert.True(popup.IsDisposed); Assert.True(input.IsFocused("editor.status.details"));
        Assert.False(test.Overlays.NeedsFrame); Assert.False(test.Source.Preview.Read().Active); Assert.Empty(test.Source.RuntimeCalls);
        test.Settle(ui); Assert.False(ui.NeedsUpdate);
    }

    [Fact]
    public void PendingOverflowFocus_DoesNotStealFocusFromAReplacementPopup()
    {
        using var test = new StatusFixture(openDocument: true); using var ui = test.Ui(); ui.Update();
        DocumentUiFixture.Click(ui, test.View.PreviewButton); ui.Update();
        var previous = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        ui.Resize(new(220, 800)); ui.Update(); Assert.True(test.Overlays.NeedsFrame);
        var other = new Button("Other popup");
        test.Overlays.Open(test.BodyButton, other, test.BodyButton.Bounds, ui, test.BodyButton); ui.Focus(other);
        ui.Update(); ui.Update();
        Assert.True(previous.IsDisposed); Assert.Same(other, test.Overlays.Popup); Assert.True(other.IsFocused);
        Assert.False(test.View.DetailsButton.IsFocused); Assert.False(test.Overlays.NeedsFrame);
    }

    [Fact]
    public void PendingPreviewOverflow_DoesNotCloseTheReplacementSourcePopup()
    {
        using var test = new SourcePresentationFixture();
        var view = test.CreateView(); test.Content.Add(view);
        using var ui = test.Ui(); ui.Update();
        Assert.True(view.SourceButton.IsVisible);
        DocumentUiFixture.Click(ui, view.PreviewButton); ui.Update();
        var previous = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);

        // Leave room for source and entities but not the wider Preview segment.
        var bar = view.Bar;
        var width = (int)MathF.Ceiling(bar.Padding.Left + bar.Padding.Right + view.DetailsButton.DesiredSize.Width +
            120 + 3 * 8 + view.SourceButton.DesiredSize.Width + view.Entities.DesiredSize.Width);
        ui.Resize(new(width, 800)); ui.Update();
        Assert.Same(view.PreviewButton, Assert.Single(bar.OverflowedItems));
        Assert.Same(previous, test.Overlays.Popup);
        Assert.True(test.Overlays.NeedsFrame);

        // Routing another input would advance participants before it reaches the trigger.
        var replacement = new EditorStatusPopupView(test.Status, new EditorStatusPopupViewStyle(), new(false));
        var source = view.SourceButton;
        test.Overlays.Open(source, replacement, source.Bounds, ui, source);
        Assert.Same(replacement, test.Overlays.Popup);
        Assert.True(previous.IsDisposed);
        Assert.Same(source, test.Overlays.PopupOwner);
        ui.Focus(source);
        ui.Update(); ui.Update();
        Assert.Same(replacement, test.Overlays.Popup);
        Assert.Same(source, test.Overlays.PopupOwner);
        Assert.False(replacement.IsDisposed);
        Assert.Same(source, ui.FocusedElement);
        Assert.False(test.Overlays.NeedsFrame);
    }

    [Fact]
    public void PendingOverflowFocus_KeepsAnEligibleFocusWhenThePopupCloses()
    {
        using var test = new StatusFixture(openDocument: true); using var ui = test.Ui(); ui.Update();
        DocumentUiFixture.Click(ui, test.View.PreviewButton); ui.Update();
        var popup = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        ui.Resize(new(220, 800)); ui.Update(); Assert.True(test.Overlays.NeedsFrame);
        ui.Focus(test.BodyButton); ui.Update(); ui.Update();
        Assert.Null(test.Overlays.Popup);
        Assert.True(popup.IsDisposed);
        Assert.Same(test.BodyButton, ui.FocusedElement);
        Assert.False(test.Overlays.NeedsFrame);
    }

    [Fact]
    public void DetachingDuringPopupOverflow_CancelsDeferredFocusWithoutDisposingBorrowedModel()
    {
        using var test = new StatusFixture(openDocument: true); using var ui = test.Ui(); ui.Update();
        DocumentUiFixture.Click(ui, test.View.PreviewButton); ui.Update();
        var popup = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        ui.Resize(new(220, 800)); ui.Update(); Assert.True(test.Overlays.NeedsFrame);
        var content = Assert.IsType<Panel>(test.Overlays.Content); content.Items.Remove(test.View);
        Assert.False(test.View.IsAttached); Assert.False(test.View.IsDisposed);
        ui.Update(); Assert.Null(test.Overlays.Popup); Assert.True(popup.IsDisposed);
        content.Add(test.View); ui.Resize(new(1280, 800)); ui.Update(); ui.Focus(test.BodyButton); ui.Update();
        Assert.True(test.BodyButton.IsFocused); Assert.False(test.View.DetailsButton.IsFocused);
        Assert.False(test.Overlays.NeedsFrame); Assert.True(test.Model.CanPreview); Assert.False(test.Source.Owner.Commands.Read().Closed);

        DocumentUiFixture.Click(ui, test.View.PreviewButton); ui.Update();
        var reattachedPopup = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        ui.Resize(new(220, 800)); ui.Update();
        Assert.True(test.Overlays.NeedsFrame);
        ui.Update();
        Assert.True(reattachedPopup.IsDisposed);
        Assert.True(test.View.DetailsButton.IsFocused);
    }

    [Fact]
    public void MovingStatusBarBetweenOverlaysClosesThePreviousPopupAndRestoresFocusInTheNewHost()
    {
        using var test = new StatusFixture(openDocument: true);
        using var ui = test.Ui();
        ui.Update();
        DocumentUiFixture.Click(ui, test.View.PreviewButton);
        var oldPopup = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);

        var outer = Assert.IsType<Panel>(test.Overlays.Content);
        var inner = new Panel();
        var newHost = new OverlayHost(inner);
        outer.Add(newHost);
        Assert.True(outer.Items.Remove(test.View));
        inner.Add(test.View);
        ui.Update();

        Assert.Null(test.Overlays.Popup);
        Assert.True(oldPopup.IsDisposed);
        DocumentUiFixture.Click(ui, test.View.DetailsButton);
        var details = Assert.IsType<EditorStatusPopupView>(newHost.Popup);
        Assert.Equal("Сведения о редакторе", details.Title.Value);
        Assert.Same(test.View.DetailsButton, newHost.PopupOwner);
        Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape)).Handled);
        Assert.True(details.IsDisposed);
        Assert.Same(test.View.DetailsButton, ui.FocusedElement);
    }

    [Fact]
    public void Disposal_ReleasesPopupAndAllBindingsWithoutDisposingBorrowedModels()
    {
        using var test = new StatusFixture(); var ui = test.Ui(); ui.Update();
        DocumentUiFixture.Click(ui, test.View.DetailsButton); ui.Update();
        var popup = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        var error = popup.Error; var summaryButton = test.View.SummaryButton; var summary = summaryButton.Value;
        ui.Dispose(); Assert.True(test.View.IsDisposed); Assert.True(popup.IsDisposed); Assert.True(error.IsDisposed);
        test.Source.Refresh(SessionState.Playing); test.Source.Documents.PathDraft = "still valid.aetherscene";
        Assert.Equal("Симуляция", test.Model.Summary); Assert.Equal(summary, summaryButton.Value);
        Assert.False(test.Source.Owner.Commands.Read().Closed); Assert.Equal("still valid.aetherscene", test.Source.Documents.PathDraft);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PopupFactoryFailure_LeavesHostEmptyAndPreservesTriggerFocusAndBorrowedModel(bool nullProduct)
    {
        using var source = new HeaderFixture();
        using var model = new EditorStatusBarViewModel(source.Workspace, source.Simulation, source.Documents.Service, source.Transform.Editing);
        using var host = new OverlayHost(new Panel()); var failure = new IOException("popup activation failed");
        using var view = new EditorStatusBarView(model, new EditorStatusBarViewStyle(),
            new Factory<EditorStatusPopupView, EditorStatusPopupArguments>(_ => nullProduct ? null! : throw failure));
        ((Panel)host.Content).Add(view);
        using var ui = DocumentUiFixture.Ui(host); ui.Update(); ui.Focus(view.DetailsButton);
        var error = Record.Exception(() => DocumentUiFixture.Click(ui, view.DetailsButton));
        if (nullProduct) Assert.IsType<InvalidOperationException>(error); else Assert.Same(failure, error);
        Assert.Null(host.Popup); Assert.True(view.DetailsButton.IsFocused); Assert.False(view.IsDisposed);
        source.Refresh(SessionState.Playing); ui.Update(); Assert.Equal("Симуляция", view.SummaryButton.Value);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void BusyAndError_RetainMaterialWithoutHoverAndReleaseWhenReadyWithoutChangingFocus(bool error)
    {
        using var test = new StatusFixture(); using var ui = test.Ui(); ui.Update(); ui.Focus(test.BodyButton);
        var bounds = test.View.Bounds; var summary = test.View.SummaryButton;
        test.Source.Model.Refresh(new(error ? SessionState.Faulted : SessionState.Stopped),
            EditorWorkspaceTests.Status(error ? GameEditorOperation.Idle : GameEditorOperation.Build, false),
            error ? new IOException("status failure") : null);
        test.Settle(ui);
        Assert.True(test.View.Bar.KeepBackdropVisible); Assert.Equal(1, test.View.Bar.OverlayReveal);
        Assert.Equal(test.View.Theme.PanelBackdrop, test.View.Bar.Backdrop);
        Assert.Equal(error ? EditorStatusKind.Error : EditorStatusKind.Busy, test.Model.Kind);
        Assert.Equal(error ? test.View.Theme.Error : test.View.Theme.Accent, summary.Foreground);
        Assert.True(test.BodyButton.IsFocused); Assert.False(test.View.DetailsButton.IsFocused);
        Assert.Equal(bounds, test.View.Bounds); Assert.False(ui.NeedsUpdate);
        test.Source.Refresh(SessionState.Stopped); test.Settle(ui);
        Assert.False(test.View.Bar.KeepBackdropVisible); Assert.Equal(0, test.View.Bar.OverlayReveal);
        Assert.Equal(bounds, test.View.Bounds); Assert.Same(summary, test.View.SummaryButton);
        Assert.True(test.BodyButton.IsFocused); Assert.Empty(test.Source.RuntimeCalls); Assert.False(ui.NeedsUpdate);
    }

    [Fact]
    public void DetailsPopup_HoldsMaterialWhilePointerIsInSceneAndReleasesAfterFocusReturnsToScene()
    {
        using var test = new StatusFixture(openDocument: true); using var ui = test.Ui(); ui.Update();
        var bar = test.View.Bar; var bounds = test.BodyButton.Bounds;
        DocumentUiFixture.Click(ui, test.View.PreviewButton); test.Settle(ui);
        var popup = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        ui.HandleInput(new(InputKind.PointerMove, 600, 200)); test.Settle(ui);
        Assert.Equal(1, bar.OverlayReveal); Assert.True(bar.KeepBackdropVisible);
        Assert.Same(popup, test.Overlays.Popup); Assert.True(popup.StartPreview.IsFocused);
        Assert.False(test.View.DetailsButton.IsFocused); Assert.Equal(bounds, test.BodyButton.Bounds);
        test.Overlays.Close(false); ui.Focus(test.BodyButton); test.Settle(ui);
        Assert.True(popup.IsDisposed); Assert.Null(test.Overlays.Popup);
        Assert.False(bar.KeepBackdropVisible); Assert.Equal(0, bar.OverlayReveal);
        Assert.Equal(bounds, test.BodyButton.Bounds); Assert.True(test.BodyButton.IsFocused);
        Assert.False(test.Source.Preview.Read().Active); Assert.Empty(test.Source.RuntimeCalls); Assert.False(ui.NeedsUpdate);
    }

    [Fact]
    public void CatalogRows_ReorderingRetainsFocusAndReattachAppliesLatestSelection()
    {
        var model = new CatalogStatus();
        var opening = DocumentData.Id(100);
        var first = new EditorProjectModelRow(opening, DocumentData.Id(101), "First", "first.gltf", false, true);
        var second = new EditorProjectModelRow(opening, DocumentData.Id(102), "Second", "second.gltf", false, true);
        model.Publish(first, second);
        using var popup = new EditorStatusPopupView(model, new EditorStatusPopupViewStyle(), new(false));
        var host = new Panel().WithChildren(popup);
        using var ui = DocumentUiFixture.Ui(host);
        ui.Update();
        var secondCheck = CheckAt(1);
        ui.Focus(secondCheck);

        model.Publish(second, first);
        ui.Update();
        Assert.Same(secondCheck, CheckAt(0));
        Assert.Same(secondCheck, ui.FocusedElement);

        host.Items.Remove(popup);
        Assert.Equal(0, model.Subscribers);
        model.Publish(second with { Selected = true }, first);
        Assert.False(secondCheck.IsChecked);
        host.Add(popup);
        ui.Update();
        Assert.True(model.Subscribers > 0);
        Assert.Same(secondCheck, CheckAt(0));
        Assert.True(secondCheck.IsChecked);
        Assert.Equal("Second · second.gltf", secondCheck.Value);
        ui.Focus(secondCheck);
        ActivateFocused(ui);
        Assert.Same(model.ProjectModels[0], model.Selected);
        model.Publish();
        ui.Update();
        Assert.True(secondCheck.IsDisposed);
        Assert.Empty(popup.ModelCatalogRows.Children);
        Assert.False(popup.ModelCatalogList.IsVisible);

        CheckBox CheckAt(int index) => Assert.Single(popup.ModelCatalogRows.Children[index].Children.OfType<CheckBox>());
    }

    [Fact]
    public void ReimportRows_ReorderAndExecuteLatestGenerationForTheRetainedButton()
    {
        var model = new CatalogStatus();
        var opening = DocumentData.Id(100);
        var first = new EditorModelReimportAction(opening, DocumentData.Id(101), 2, "First", true);
        var second = new EditorModelReimportAction(opening, DocumentData.Id(102), 3, "Second", true);
        model.PublishReimports(first, second);
        using var popup = new EditorStatusPopupView(model, new EditorStatusPopupViewStyle(), new(false));
        using var ui = DocumentUiFixture.Ui(new Panel().WithChildren(popup));
        ui.Update();
        var target = Assert.IsAssignableFrom<Button>(popup.ReimportActions.Children[1]);
        ui.Focus(target);

        var newer = second with { Generation = 8 };
        model.PublishReimports(newer, first);
        ui.Update();
        Assert.Same(target, popup.ReimportActions.Children[0]);
        Assert.Same(target, ui.FocusedElement);
        ActivateFocused(ui);
        Assert.Same(newer, model.Reimported);

        model.PublishReimports(first);
        ui.Update();
        Assert.True(target.IsDisposed);
        Assert.Single(popup.ReimportActions.Children);
        model.PublishReimports();
        ui.Update();
        Assert.Empty(popup.ReimportActions.Children);
        Assert.False(popup.ReimportActions.IsVisible);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PopupContextReplacementRetainsRowFocusAndReturnsToTriggerOnEscape(bool focusCatalog)
    {
        var original = new CatalogStatus();
        var replacement = new CatalogStatus();
        var opening = DocumentData.Id(100);
        var source = DocumentData.Id(101);
        var oldRow = new EditorProjectModelRow(opening, source, "Old", "old.gltf", false, true);
        var newRow = oldRow with { Name = "New", SourcePath = "new.gltf" };
        var oldAction = new EditorModelReimportAction(opening, source, 2, "Model", true);
        var newAction = oldAction with { Generation = 9 };
        original.Publish(oldRow);
        original.PublishReimports(oldAction);
        replacement.Publish(newRow);
        replacement.PublishReimports(newAction);
        replacement.PublishCatalogMessage("Каталог новой модели");
        using var test = new StatusFixture();
        using var ui = test.Ui();
        ui.Update();
        var input = new SemanticUiInput(ui);
        const string trigger = "editor.status.summary";
        input.Click(trigger);
        var popup = Assert.IsType<EditorStatusPopupView>(test.Overlays.Popup);
        popup.DataContext = original;
        ui.Update();
        Assert.True(original.Subscribers > 0);
        Assert.False(popup.ModelCatalogMessage.IsVisible);
        Assert.True(popup.ModelCatalogList.IsVisible);
        Assert.True(popup.ReimportActions.IsVisible);
        var choice = Assert.Single(popup.ModelCatalogRows.Children[0].Children.OfType<CheckBox>());
        var reimport = Assert.IsAssignableFrom<Button>(Assert.Single(popup.ReimportActions.Children));
        Element focusedRow = focusCatalog ? choice : reimport;
        ui.Focus(focusedRow);

        popup.DataContext = replacement;
        ActivateFocused(ui);
        Assert.Null(original.Selected);
        Assert.Null(replacement.Selected);
        Assert.Null(original.Reimported);
        Assert.Null(replacement.Reimported);
        Assert.Equal(0, original.Subscribers);
        ui.Update();
        Assert.Same(choice, Assert.Single(popup.ModelCatalogRows.Children[0].Children.OfType<CheckBox>()));
        Assert.Same(reimport, Assert.Single(popup.ReimportActions.Children));
        Assert.Same(focusedRow, ui.FocusedElement);
        Assert.Equal("New · new.gltf", choice.Value);
        Assert.True(popup.ModelCatalogMessage.IsVisible);
        Assert.Equal("Каталог новой модели", popup.ModelCatalogMessage.Value);
        ActivateFocused(ui);
        ui.Focus(focusCatalog ? reimport : choice);
        ActivateFocused(ui);
        Assert.Same(newAction, replacement.Reimported);
        Assert.Same(newRow, replacement.Selected);
        Assert.Null(original.Selected);
        Assert.Null(original.Reimported);

        replacement.PublishCatalogMessage("");
        ui.Update();
        Assert.False(popup.ModelCatalogMessage.IsVisible);
        Assert.True(replacement.Subscribers > 0);
        input.Send(new(InputKind.KeyDown, Key: UiKey.Escape));
        Assert.Null(test.Overlays.Popup);
        Assert.True(popup.IsDisposed);
        Assert.True(input.IsFocused(trigger));
        Assert.Equal(0, replacement.Subscribers);
    }



    private static void ActivateFocused(IUiSession ui)
    {
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter));
        ui.HandleInput(new(InputKind.KeyUp, Key: UiKey.Enter));
    }

    private sealed class CatalogStatus : IEditorStatusBarViewModel
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        internal int Subscribers => PropertyChanged?.GetInvocationList().Length ?? 0;
        public IReadOnlyList<EditorProjectModelRow> ProjectModels { get; private set; } = [];
        public IReadOnlyList<EditorModelReimportAction> ModelReimports { get; private set; } = [];
        public string ModelCatalogMessage { get; private set; } = "";
        internal EditorProjectModelRow? Selected { get; private set; }
        internal EditorModelReimportAction? Reimported { get; private set; }
        public void SelectModel(EditorProjectModelRow row) => Selected = row;
        public void ReimportModel(EditorModelReimportAction action) => Reimported = action;
        public void Publish(params EditorProjectModelRow[] rows)
        {
            ProjectModels = rows;
            PropertyChanged?.Invoke(this, new(nameof(ProjectModels)));
        }
        public void PublishReimports(params EditorModelReimportAction[] actions)
        {
            ModelReimports = actions;
            PropertyChanged?.Invoke(this, new(nameof(ModelReimports)));
        }
        public void PublishCatalogMessage(string message)
        {
            ModelCatalogMessage = message;
            PropertyChanged?.Invoke(this, new(nameof(ModelCatalogMessage)));
        }
        public string Summary => "Готово";
        public EditorStatusKind Kind => EditorStatusKind.Ready;
        public string EntityText => "";
        public string RuntimeDetails => "";
        public string OperationDetails => "";
        public string PreviewSummary => "";
        public string PreviewDetails => "";
        public string SourceSummary => "";
        public string SourceDetails => "";
        public EditorStatusKind SourceKind => EditorStatusKind.Ready;
        public bool HasSource => false;
        public string ErrorDetails => "";
        public bool HasError => false;
        public bool CanCancel => false;
        public IUiCommand CancelCommand { get; } = new DelegateUiCommand(() => { }, () => false);
        public bool CanPreview => false;
        public bool CanStopPreview => false;
        public Task CancelAsync() => Task.CompletedTask;
        public void ShowPreview() { }
        public Task StopPreviewAsync() => Task.CompletedTask;
    }

    private sealed class ManualTime : TimeProvider
    {
        private long _ticks;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => _ticks;
        public void Advance() => _ticks += TimeSpan.FromMilliseconds(160).Ticks;
    }

    private sealed class StatusFixture : IDisposable
    {
        private ManualTime Time { get; } = new();
        public HeaderFixture Source { get; }
        public EditorStatusBarViewModel Model { get; }
        public EditorStatusBarView View { get; }
        public OverlayHost Overlays { get; }
        public Button BodyButton { get; } = new Button("Body");
        public StatusFixture(bool openDocument = false)
        {
            Source = new(openDocument: openDocument); Model = new(Source.Workspace, Source.Simulation, Source.Documents.Service, Source.Transform.Editing);
            var content = new Panel(); Overlays = new(content);
            View = new(Model, new EditorStatusBarViewStyle(),
                new Factory<EditorStatusPopupView, EditorStatusPopupArguments>(args => new(Model, new EditorStatusPopupViewStyle(), args)))
                { VerticalAlignment = LayoutAlignment.End };
            BodyButton.Width = 80; BodyButton.Height = 30;
            BodyButton.HorizontalAlignment = LayoutAlignment.Start; BodyButton.VerticalAlignment = LayoutAlignment.Start;
            content.Add(BodyButton); content.Add(View);
        }
        public IUiSession Ui(int width = 1280, bool raster = false) => raster ?
            IUiSessionFactory.ForBackend(new SkiaRasterRenderBackend(), dispatchOptions: new(), configurePresenters: EditorPresenters.Register).Create(Overlays, new RasterUiTarget(), new(width, 800)) :
            IUiSessionFactory.Attach(Overlays, new Surface(), new(width, 800), null, new UiDispatchOptions(), Time);
        public void Settle(IUiSession ui) { ui.Update(); Time.Advance(); ui.Update(); ui.Update(); }
        public void Dispose() { Overlays.Dispose(); Model.Dispose(); Source.Dispose(); }
    }
    private sealed class Surface : IUiRenderSurface
    {
        public ITextLayoutService TextLayout { get; } = new TextLayout();
        public void VerifyAvailable() { } public void Resize(UiViewport viewport) { } public void Render(Element root, UiViewport viewport, UiPresenters? presenters = null) { } public void Dispose() { }
    }
    private sealed class TextLayout : ITextLayoutService
    { public Size Measure(string text, float fontSize, string fontFamily) => new(text.Length * fontSize / 2, fontSize); }
    private sealed class RecordingDrawing : IDrawingContext
    {
        public List<(Rect Bounds, Color Color)> Fills { get; } = [];
        public List<(string Value, float X, float Font)> Texts { get; } = [];
        public void Save() { } public void Restore() { } public void Clip(Rect rectangle) { } public void Translate(float x, float y) { }
        public void Fill(Rect rectangle, Color color, float radius = 0) => Fills.Add((rectangle, color));
        public void Stroke(Rect rectangle, Color color, float width = 1, float radius = 0) { }
        public void Text(string text, float x, float y, Color color, float fontSize, string fontFamily) => Texts.Add((text, x, fontSize));
        public void Image(IImageSource source, Rect destination) { }
    }
}
