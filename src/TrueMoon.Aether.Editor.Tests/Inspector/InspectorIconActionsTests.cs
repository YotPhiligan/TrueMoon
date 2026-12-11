using static AetherGuiConsumer.InspectorUiProbe;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Argentis;
using TrueMoon.Alloy.Runtime;
using Xunit;
using static TrueMoon.ManualTests.AetherEditorHost.UiQaProbe;

namespace TrueMoon.Aether.Editor.Tests.Inspector;

public sealed class InspectorIconActionsTests
{
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void GroupResetTooltip_ExplainsInheritanceAndDisabledPendingResetWithoutStealingFocus(bool pending)
    {
        using var test = new IconsFixture(); var transform = TransformControl(test.View, DocumentData.Transform);
        if (pending) test.Owner.Model.ResetTransformGroup(TransformGroup.Position);
        test.Drain(); var input = transform.Rotation.First.Editor; test.Ui.Focus(input);
        test.Hover(transform.ResetPosition); test.Clock.Advance(499); test.Drain(); Assert.Null(test.Hint);
        test.Clock.Advance(1); test.Drain();
        Assert.Equal(transform.ResetPosition.AccessibleName + (pending ? " · сейчас недоступно" : ""),
            Assert.Single(DocumentUiFixture.Tree(test.Hint!).OfType<Text>()).Value);
        Assert.Contains("наследуемым", transform.ResetPosition.AccessibleName); Assert.True(input.IsFocused);
        Assert.False(test.Ui.NeedsUpdate); Assert.Equal(0, test.Owner.Owner.Document.Read().Content!.UndoCount);
    }

    [Fact]
    public void IconActions_UseCompactSemanticSymbolsWhileSchemaChoicesAndRemovedComponentNamesRemainVisible()
    {
        using var test = new IconsFixture();
        var view = test.View;
        var input = new SemanticUiInput(test.Ui);
        Assert.Equal(new[] { view.ApplyPart, view.CancelPart, view.UndoPart, view.RedoPart, view.AddComponentPart }, view.ActionsPart.Children);
        Assert.Equal(3f, view.ActionsPart.Spacing);
        AssertIcon(view.ApplyPart, UiSymbol.Check); AssertIcon(view.CancelPart, UiSymbol.Close);
        Assert.Equal(12f, view.ApplyPart.FontSize);
        AssertIcon(view.UndoPart, UiSymbol.Undo); AssertIcon(view.RedoPart, UiSymbol.Redo); AssertIcon(view.AddComponentPart, UiSymbol.Add);
        foreach (var section in RenderedComponents(view).Select(id => Section(view, id)))
        {
            Assert.Equal(1f, section.Section.BorderWidth);
            Assert.Equal(new Thickness(6), section.Section.Padding);
            Assert.Equal(4f, section.Body.Spacing);
            Assert.Equal(10f, section.Metadata.FontSize);
            Assert.Equal(view.Theme.Disabled, section.Metadata.Foreground);
            AssertIcon(section.Remove, UiSymbol.Delete);
            Assert.Same(section.Header.Parent, section.Remove.Parent);
            Assert.True(section.Header.Bounds.X + section.Header.Bounds.Width <= section.Remove.Bounds.X + .01f);
        }
        Assert.All(ModelFields(view), property => Assert.False(property.Reset.IsVisible));
        foreach (var component in RenderedComponents(view))
            input.Click(InspectorSemanticIds.Details(component));
        foreach (var property in ModelFields(view)) { Assert.True(property.Reset.IsVisible); AssertIcon(property.Reset, UiSymbol.Undo, 24); }
        var choices = test.Ui.CaptureSemantics().Nodes.Where(node => node.Id?.StartsWith(
            InspectorSemanticIds.AddComponent + ".", StringComparison.Ordinal) == true).ToArray();
        Assert.NotEmpty(choices);
        Assert.All(choices, node =>
        {
            var button = Assert.IsAssignableFrom<Button>(input.Control(node.Id!));
            Assert.IsNotType<IconButton>(button);
            Assert.NotEmpty(button.Value);
            Assert.Equal(12f, button.FontSize);
            Assert.Equal(26f, button.Height);
            Assert.Equal(new Thickness(4, 2, 4, 2), button.Padding);
        });

        test.Owner.Model.Refresh(InspectorFixture.Parent); test.Drain();
        Assert.Equal(2, test.Ui.CaptureSemantics().Nodes.Count(node => node.Id?.EndsWith(".restore", StringComparison.Ordinal) == true));
        foreach (var removed in test.Owner.Model.RemovedComponents)
        {
            var restore = Assert.IsType<IconButton>(input.Control(InspectorSemanticIds.Restore(removed.Id)));
            AssertIcon(restore, UiSymbol.Redo);
            Assert.Contains(restore.Parent!.Children.OfType<Text>(), label => label.Value == removed.Title && label.IsVisible);
        }
        var apply = view.ApplyPart; var tree = DocumentUiFixture.Tree(view).ToArray();
        test.Ui.SetTheme(Theme.Light); view.WithViewStyle(new EditorInspectorViewStyle()); test.Drain();
        Assert.Same(apply, view.ApplyPart); Assert.Equal(tree, DocumentUiFixture.Tree(view));
        AssertIcon(Field(view, (DocumentData.Custom, "text")).Reset, UiSymbol.Undo, 24);
    }

    [Fact]
    public void Tooltip_DisabledIconAppearsAtExact500MillisecondsWithoutStealingFocusOrKeepingIdleFrames()
    {
        using var test = new IconsFixture(); var view = test.View; var input = Field(view, (DocumentData.Transform, "x")).Input;
        test.Ui.Focus(input); test.Hover(view.ApplyPart);
        Assert.False(view.ApplyPart.IsEnabled);
        test.Clock.Advance(499); test.Drain();
        Assert.Null(test.Hint); Assert.True(input.IsFocused); Assert.False(test.Ui.NeedsUpdate);
        test.Clock.Advance(1); test.Drain();
        var popup = Assert.IsType<Border>(test.Hint);
        Assert.Equal(view.ApplyPart.AccessibleName + " · сейчас недоступно", Assert.Single(DocumentUiFixture.Tree(popup).OfType<Text>()).Value);
        Assert.Null(test.Host.Popup); Assert.True(input.IsFocused);
        Assert.False(test.Ui.NeedsUpdate); Assert.False(test.Ui.Update());
        Assert.Equal(0, test.Owner.Owner.Document.Read().Content!.UndoCount); Assert.False(test.Owner.Model.HasDraft);
    }

    [Fact]
    public void Tooltip_TargetChangeRestartsDelayAndOnlyCurrentIconCanOwnTheHint()
    {
        using var test = new IconsFixture();
        test.Hover(test.View.ApplyPart); test.Clock.Advance(499); test.Drain();
        test.Hover(test.View.CancelPart); test.Clock.Advance(1); test.Drain();
        Assert.Null(test.Hint); Assert.False(test.Ui.NeedsUpdate);
        test.Clock.Advance(498); test.Drain(); Assert.Null(test.Hint);
        test.Clock.Advance(1); test.Drain();
        Assert.Equal(test.View.CancelPart.AccessibleName + " · сейчас недоступно",
            Assert.Single(DocumentUiFixture.Tree(test.Hint!).OfType<Text>()).Value);
        Assert.Null(test.Host.Popup);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Tooltip_UsesSessionThemeAndUpdatesExistingHintOnThemeChange(bool light)
    {
        using var test = new IconsFixture(); var initial = light ? Theme.Light : Theme.Dark;
        test.Ui.SetTheme(initial); test.Drain(); test.ShowHint(test.View.AddComponentPart);
        var popup = test.Hint!;
        Assert.Equal(initial.MenuBackdrop, popup.Backdrop);
        var next = light ? Theme.Dark : Theme.Light; test.Ui.SetTheme(next); test.Drain();
        Assert.Same(popup, test.Hint); Assert.Equal(next.MenuBackdrop, popup.Backdrop);
        Assert.Equal(next.Foreground, Assert.Single(DocumentUiFixture.Tree(popup).OfType<Text>()).Foreground);
    }

    [Fact]
    public void Tooltip_WithoutAncestorHostShowsDisabledExplanationWithoutMutatingTheDocument()
    {
        using var owner = new InspectorFixture(); var clock = new HeaderClock();
        var view = new EditorInspectorView(owner.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view, clock); ui.Update(); ui.Update();
        var bounds = view.ApplyPart.Bounds; var before = owner.Owner.Document.Read().Content;
        ui.HandleInput(new(InputKind.PointerMove, bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2));
        clock.Advance(1000); ui.Update(); ui.Update();
        Assert.Equal(view.ApplyPart.DisabledTooltip, Assert.IsType<Text>(Assert.IsType<Border>(VisibleTooltip(ui)).Child).Value);
        Assert.False(ui.NeedsUpdate); Assert.Same(view, ui.Root); Assert.Same(before, owner.Owner.Document.Read().Content);
        Assert.False(owner.Model.HasDraft); Assert.False(ui.Update());
    }

    [Theory]
    [InlineData("pointer-leave")]
    [InlineData("pointer-down")]
    [InlineData("key")]
    [InlineData("focus-lost")]
    [InlineData("wheel")]
    [InlineData("selection")]
    [InlineData("component-selection")]
    [InlineData("hide")]
    [InlineData("scroll")]
    public void Tooltip_InputOrContextChangeDisposesOwnedHintWithoutPublishingAnEdit(string change)
    {
        using var test = new IconsFixture();
        if (change == "scroll") { test.Ui.Resize(new(1280, 200)); test.Drain(); Assert.True(test.View.ScrollPart.Extent > test.View.ScrollPart.Bounds.Height); }
        var target = change == "component-selection"
            ? Assert.IsType<IconButton>(new SemanticUiInput(test.Ui).Control(InspectorSemanticIds.Details(DocumentData.Custom)))
            : test.View.ApplyPart;
        test.ShowHint(target); var initialOffset = test.View.ScrollPart.Offset;
        var popup = test.Hint!; var before = test.Owner.Owner.Document.Read().Content;
        switch (change)
        {
            case "pointer-leave": test.Ui.HandleInput(new(InputKind.PointerMove, 1200, 790)); break;
            case "pointer-down": test.Ui.HandleInput(new(InputKind.PointerDown, 1200, 790)); break;
            case "key": test.Ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A)); break;
            case "focus-lost": test.Ui.HandleInput(new(InputKind.FocusLost)); break;
            case "wheel": test.Ui.HandleInput(new(InputKind.Wheel, 10, 10, WheelDelta: -1)); break;
            case "selection":
            case "component-selection": test.Owner.Model.Refresh(InspectorFixture.Parent); break;
            case "hide": test.View.IsVisible = false; break;
            case "scroll": test.View.ScrollPart.Offset = 50; break;
        }
        test.Drain(); test.Clock.Advance(1000); test.Drain();
        if (change == "scroll") Assert.True(test.View.ScrollPart.Offset > initialOffset);
        Assert.Null(test.Hint); Assert.True(popup.IsDisposed); Assert.False(test.Ui.NeedsUpdate);
        Assert.Same(before, test.Owner.Owner.Document.Read().Content); Assert.False(test.Owner.Model.HasDraft);
        Assert.False(test.Host.IsDisposed);
        if (change == "hide")
        {
            test.View.IsVisible = true; test.Drain(); test.ShowHint(test.View.ApplyPart);
            Assert.Equal(test.View.ApplyPart.AccessibleName + " · сейчас недоступно", Assert.Single(DocumentUiFixture.Tree(test.Hint!).OfType<Text>()).Value);
        }
    }

    [Fact]
    public void Tooltip_DetachClosesPopupAndReattachmentRequiresFreshHoverWithoutOwningHostOrModel()
    {
        using var test = new IconsFixture(); test.ShowHint(test.View.AddComponentPart);
        var popup = test.Hint!; test.Content.Items.Remove(test.View); test.Drain();
        Assert.Null(test.Hint); Assert.True(popup.IsDisposed); Assert.False(test.View.IsDisposed); Assert.False(test.Host.IsDisposed);
        test.Content.Add(test.View); test.Drain(); test.Clock.Advance(1000); test.Drain();
        Assert.Null(test.Hint); Assert.False(test.Ui.NeedsUpdate);
        test.ShowHint(test.View.AddComponentPart);
        Assert.Equal(test.View.AddComponentPart.AccessibleName, Assert.Single(DocumentUiFixture.Tree(test.Hint!).OfType<Text>()).Value);
        test.Content.Items.Remove(test.View); test.Drain(); test.View.Dispose();
        Assert.False(test.Host.IsDisposed); Assert.False(test.Owner.Owner.Commands.Read().Closed);
        test.Owner.Property(DocumentData.Custom, "text").Value = "model survives"; test.Owner.Model.Apply();
        Assert.Equal(1, test.Owner.Owner.Document.Read().Content!.UndoCount);
    }

    [Fact]
    public void Tooltip_ExistingForeignPopupIsNeverReplacedOrClosedByInspectorHoverOrDisposal()
    {
        using var test = new IconsFixture(); var foreignOwner = test.Content; var popup = new Text("foreign popup");
        test.Host.Open(foreignOwner, popup, new(500, 10, 10, 10), test.Ui, tooltip: true); test.Drain();
        test.Hover(test.View.ApplyPart); test.Clock.Advance(600); test.Drain();
        Assert.Null(test.Hint); Assert.Same(popup, test.Host.Popup); Assert.Same(foreignOwner, test.Host.PopupOwner); Assert.False(test.Ui.NeedsUpdate);
        test.Content.Items.Remove(test.View); test.View.Dispose(); test.Drain();
        Assert.Same(popup, test.Host.Popup); Assert.False(popup.IsDisposed); Assert.False(test.Host.IsDisposed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NumericDragSuppressesTooltipUntilReleaseOrEscapeAndFreshHover(bool escape)
    {
        using var test = new IconsFixture();
        var box = TransformControl(test.View, DocumentData.Transform).Position.First;
        var target = test.View.AddComponentPart;
        test.ShowHint(target);
        var previous = test.Hint!;
        var grip = box.DragBounds;
        var down = test.Ui.HandleInput(new(InputKind.PointerDown, grip.X + grip.Width / 2, grip.Y + grip.Height / 2));
        Assert.True(down.PointerCaptured);
        Assert.True(box.IsDragging);
        Assert.Null(test.Hint);
        Assert.True(previous.IsDisposed);

        var bounds = target.Bounds;
        var x = bounds.X + bounds.Width / 2;
        var y = bounds.Y + bounds.Height / 2;
        for (var i = 0; i < 2; i++)
        {
            Assert.True(test.Ui.HandleInput(new(InputKind.PointerMove, x + i, y)).PointerCaptured);
            test.Clock.Advance(1000);
            test.Drain();
            Assert.True(box.IsDragging);
            Assert.Null(test.Hint);
        }

        var end = escape ? new UiInput(InputKind.KeyDown, Key: UiKey.Escape) : new UiInput(InputKind.PointerUp, x, y);
        Assert.False(test.Ui.HandleInput(end).PointerCaptured);
        Assert.False(box.IsDragging);
        test.Clock.Advance(1000);
        test.Drain();
        Assert.Null(test.Hint);
        test.Hover(target);
        test.Clock.Advance(499);
        test.Drain();
        Assert.Null(test.Hint);
        test.Clock.Advance(1);
        test.Drain();
        Assert.Equal(target.IsEffectivelyEnabled ? target.Tooltip : target.DisabledTooltip,
            Assert.IsType<Text>(Assert.IsType<Border>(test.Hint).Child).Value);
    }

    private static void AssertIcon(Button button, UiSymbol symbol, float side = 26)
    {
        Assert.Equal(symbol, Assert.IsAssignableFrom<IconButton>(button).Symbol); Assert.Equal("", button.Value);
        Assert.False(string.IsNullOrWhiteSpace(button.AccessibleName));
        Assert.Equal(button.AccessibleName, button.Tooltip);
        Assert.Equal(button.AccessibleName + " · сейчас недоступно", button.DisabledTooltip);
        Assert.Equal(side, button.Width); Assert.Equal(side, button.Height); Assert.Equal(new Thickness(0), button.Padding);
        Assert.Equal(side, button.Bounds.Width); Assert.Equal(side, button.Bounds.Height);
    }

    private sealed class IconsFixture : IDisposable
    {
        public InspectorFixture Owner { get; } = new();
        public EditorInspectorView View { get; }
        public Panel Content { get; } = new();
        public OverlayHost Host { get; }
        public HeaderClock Clock { get; } = new();
        public IUiSession Ui { get; }
        public Element? Hint => VisibleTooltip(Ui);
        public IconsFixture()
        {
            View = new(Owner.Model, new EditorInspectorViewStyle()); Content.Add(View); Host = new(Content);
            Ui = InspectorFixture.Ui(Host, Clock); Drain();
        }
        public void Drain() { Ui.Update(); Ui.Update(); }
        public void Hover(Button button)
        {
            View.ScrollPart.BringIntoView(button.Bounds); Drain();
            var bounds = button.Bounds; Ui.HandleInput(new(InputKind.PointerMove, bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2));
        }
        public void ShowHint(Button button) { Hover(button); Clock.Advance(500); Drain(); Assert.NotNull(Hint); }
        public void Dispose() { Ui.Dispose(); if (!View.IsDisposed) View.Dispose(); Owner.Dispose(); }
    }
}
