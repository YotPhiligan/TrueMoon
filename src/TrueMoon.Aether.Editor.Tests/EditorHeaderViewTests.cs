using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Resources;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis.Windows;
using System.Collections.Concurrent;
using System.ComponentModel;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.Tests.Editing;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Tooling.Editing;
using TrueMoon.Aether.Tooling.Preview;
using TrueMoon.Aether.Tooling.Scenes;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Runtime.Semantics;
using TrueMoon.Argentis;
using Xunit;
using static TrueMoon.ManualTests.AetherEditorHost.UiQaProbe;

namespace TrueMoon.Aether.Editor.Tests;

public sealed class EditorHeaderViewTests
{
    private const string MenuButtonId = "editor.header.menu.more";
    private const string SaveButtonId = "editor.header.save-scene";
    [Fact]
    public void BrandIcon_PrecedesMenuAndKeepsCaptionRegionAcrossThemes()
    {
        using var test = new HeaderFixture(); using var ui = test.Ui(); ui.Update();
        var brand = test.Header.BrandIcon; var bounds = brand.Bounds;
        var icon = Assert.IsType<Icon>(brand);
        Assert.Equal(UiSymbol.TrueMoon, icon.Symbol); Assert.Equal(20f, icon.IconSize);
        Assert.Equal("TrueMoon", brand.AccessibleName); Assert.False(brand.Focusable);
        Assert.Equal(test.Header.Theme.Accent, brand.Foreground);
        Assert.Equal(28f, bounds.Width); Assert.Equal(32f, bounds.Height);
        Assert.True(bounds.X + bounds.Width <= test.Header.Menu.MoreButton.Bounds.X);
        var map = WindowRegionMap.Create(test.Frame);
        Assert.Equal(WindowRegionRole.Caption, map.HitTest(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2));
        ui.HandleInput(new(InputKind.PointerMove, test.Header.Menu.MoreButton.Bounds.X + 3, bounds.Y + bounds.Height / 2));
        test.Clock.Advance(180); ui.Update();
        Assert.Same(brand, test.Header.BrandIcon); Assert.Equal(bounds, brand.Bounds);
        ui.SetTheme(Theme.Light); ui.Update();
        Assert.Same(brand, test.Header.BrandIcon); Assert.Equal(bounds, brand.Bounds);
        Assert.Equal(Theme.Light.Accent, brand.Foreground);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DisclosureClick_OpensFileAfterRevealAndReturnsFocusOnDismissal(bool dismissWithEscape)
    {
        using var test = new HeaderFixture(false); using var ui = test.Ui(); ui.Update();
        var input = new SemanticUiInput(ui);
        var bounds = test.Header.Menu.MoreButton.Bounds;
        input.MoveTo(MenuButtonId);
        Assert.Null(test.Overlays.Popup);
        input.Click(MenuButtonId);
        test.Clock.Advance(179); ui.Update();
        Assert.Null(test.Overlays.Popup); Assert.True(input.IsFocused(MenuButtonId));
        test.Clock.Advance(1); ui.Update();
        var popup = Assert.IsAssignableFrom<Element>(test.Overlays.Popup);
        Assert.True(test.Header.Menu.IsMenuOpen); Assert.Equal(bounds, test.Header.Menu.MoreButton.Bounds);
        Assert.True(test.Row("file.exit").IsFocused);
        Assert.Equal(0, test.CloseRequests); Assert.Empty(test.RuntimeCalls);

        if (dismissWithEscape)
            input.Send(new(InputKind.KeyDown, Key: UiKey.Escape));
        else
            input.Click(MenuButtonId);

        Assert.Null(test.Overlays.Popup); Assert.True(popup.IsDisposed);
        Assert.True(input.IsFocused(MenuButtonId));
        test.Clock.Advance(180); ui.Update();
        Assert.False(test.Header.Menu.IsExpanded); Assert.Equal(0, test.Header.Menu.RevealProgress);
        Assert.Equal(0, test.CloseRequests); Assert.Empty(test.RuntimeCalls);
    }

    [Fact]
    public void NoProject_MenuRemainsKeyboardAccessibleWhileDocumentAndSimulationActionsAreDisabled()
    {
        using var test = new HeaderFixture(false); using var ui = test.Ui(); ui.Update();
        var input = new SemanticUiInput(ui);
        Assert.False(test.Header.RunButton.IsEnabled); Assert.False(test.Header.PauseButton.IsEnabled); Assert.False(test.Header.StopButton.IsEnabled);
        var model = test.Header.DataContext!;
        Assert.All(model.RuntimeCommands.Values, command => Assert.False(command.CanExecute));
        Assert.All(model.DocumentCommands.Values, command => Assert.False(command.CanExecute));
        input.Send(new(InputKind.KeyDown, Key: UiKey.F10));
        Assert.True(test.Header.Menu.IsExpanded); Assert.True(test.Header.Menu.Headings["file"].IsFocused);
        input.Send(new(InputKind.KeyDown, Key: UiKey.Down));
        var popup = Assert.IsAssignableFrom<Element>(test.Overlays.Popup);
        Assert.Equal("file.exit", Assert.Single(DocumentUiFixture.Tree(popup).OfType<MenuItem>(), row => row.IsFocused).ActionId);
        input.Send(new(InputKind.KeyDown, Key: UiKey.Enter));
        input.Send(new(InputKind.KeyUp, Key: UiKey.Enter));
        Assert.Equal(1, test.CloseRequests); Assert.Null(test.Overlays.Popup); Assert.True(input.IsFocused(MenuButtonId));
        Assert.Empty(test.RuntimeCalls);
    }

    [Fact]
    public void Reveal_ShiftsCaptionButKeepsSimulationAndNativeWindowButtonsFixed()
    {
        using var test = new HeaderFixture(); using var ui = test.Ui(); ui.Update();
        var input = new SemanticUiInput(ui);
        var title = test.Header.Caption.Bounds; var run = test.Header.RunButton.Bounds;
        var pause = test.Header.PauseButton.Bounds; var stop = test.Header.StopButton.Bounds;
        var native = test.Frame.DefaultTitleBar!.Children.Take(3).Select(element => element.Bounds).ToArray();
        input.MoveTo(MenuButtonId);
        test.Clock.Advance(90); ui.Update();
        Assert.InRange(test.Header.Menu.RevealProgress, 0.49f, 0.51f);
        Assert.True(test.Header.Caption.Bounds.X > title.X); Assert.True(test.Header.Caption.Bounds.Width < title.Width);
        Assert.Equal(run, test.Header.RunButton.Bounds); Assert.Equal(pause, test.Header.PauseButton.Bounds); Assert.Equal(stop, test.Header.StopButton.Bounds);
        test.Clock.Advance(90); ui.Update();
        Assert.Equal(1, test.Header.Menu.RevealProgress);
        Assert.Equal(native, test.Frame.DefaultTitleBar.Children.Take(3).Select(element => element.Bounds));
        input.Send(new(InputKind.KeyDown, Key: UiKey.Escape));
        test.Clock.Advance(180); ui.Update();
        Assert.Equal(0, test.Header.Menu.RevealProgress); Assert.Equal(title, test.Header.Caption.Bounds); Assert.False(ui.NeedsUpdate);
        Assert.True(input.IsFocused(MenuButtonId));
    }

    [Fact]
    public void ReducedMotionFinishesHeaderDisclosureImmediatelyAndPreservesMenuFocus()
    {
        using var test = new HeaderFixture(); using var ui = test.Ui();
        ui.Update();
        var input = new SemanticUiInput(ui);
        var menu = test.Header.Menu;
        var trigger = menu.MoreButton;
        var collapsedCaption = test.Header.Caption.Bounds;
        var fixedRun = test.Header.RunButton.Bounds;
        ui.Focus(trigger);
        input.MoveTo(MenuButtonId);
        test.Clock.Advance(90); ui.Update();
        Assert.Equal(.5f, menu.RevealProgress, 4);
        ui.SetTheme(ui.Themes.Current with { ReduceMotion = true });
        Assert.Equal(1, menu.RevealProgress);
        ui.Update();
        Assert.True(test.Header.Caption.Bounds.X > collapsedCaption.X);
        Assert.Equal(fixedRun, test.Header.RunButton.Bounds);
        input.Send(new(InputKind.KeyDown, Key: UiKey.Escape));
        Assert.Equal(0, menu.RevealProgress);
        Assert.False(menu.NeedsFrame);
        ui.Update();
        Assert.Equal(collapsedCaption, test.Header.Caption.Bounds);
        Assert.False(ui.NeedsUpdate);
        Assert.True(input.IsFocused(MenuButtonId));
    }

    /// <summary>What the header always keeps: the brand, the collapsed menu with its gap and the simulation group.</summary>
    private const float MinimumHeaderTracks = 28 + 32 + 10 + 96;

    [Theory]
    [InlineData(367)]
    [InlineData(368)]
    [InlineData(480)]
    public void NarrowExpandedMenu_KeepsSimulationButtonsInPlaceAndStopReachable(int width)
    {
        using var test = new HeaderFixture();
        using var ui = test.Ui();
        Settle(ui);
        var chrome = (int)(ui.Viewport.Width - test.Header.Bounds.Width);
        ui.Resize(new(chrome + width, 800));
        test.Refresh(SessionState.Playing, candidate: true);
        Settle(ui);
        var buttons = new[] { test.Header.RunButton, test.Header.PauseButton, test.Header.StopButton };
        var collapsed = buttons.Select(button => button.Bounds).ToArray();
        Assert.True(test.Header.StopButton.IsEnabled);

        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.F10));
        Settle(ui);

        Assert.Equal(1, test.Header.Menu.RevealProgress);
        Assert.Equal(collapsed, buttons.Select(button => button.Bounds).ToArray());
        Assert.InRange(test.Header.StopButton.Bounds.X + test.Header.StopButton.Bounds.Width,
            test.Header.Bounds.X, test.Header.Bounds.X + test.Header.Bounds.Width);
        DocumentUiFixture.Click(ui, test.Header.StopButton);
        DocumentUiFixture.Wait(test.Commands.Pending);
        Assert.Equal(new[] { EditorCommand.Stop }, test.RuntimeCalls.ToArray());
    }

    [Fact]
    public void TitleBarReflowWithoutViewportChange_UpdatesFileGroupAndHandsOffFocus()
    {
        using var test = new HeaderFixture(openDocument: true);
        using var ui = test.Ui();
        Settle(ui);
        var chrome = (int)(ui.Viewport.Width - test.Header.Bounds.Width);
        var viewport = new UiViewport(chrome + 373, 800);
        ui.Resize(viewport);
        Settle(ui);
        var save = Assert.IsType<IconButton>(test.Header.SaveButton);
        ui.Focus(save);
        Assert.True(save.IsFocused);

        test.Frame.TitleBarOverContent = true;
        ui.Update();
        test.Clock.Advance(200);
        Settle(ui);

        Assert.Equal(viewport, ui.Viewport);
        Assert.Equal(361, test.Header.Bounds.Width);
        Assert.Null(test.Header.FileActions);
        Assert.True(save.IsDisposed);
        Assert.Same(test.Header.Menu.MoreButton, ui.FocusedElement);

        test.Frame.TitleBarOverContent = false;
        Settle(ui);
        Assert.Equal(viewport, ui.Viewport);
        Assert.Equal(373, test.Header.Bounds.Width);
        Assert.NotNull(test.Header.SaveButton);
        Assert.Same(test.Header.Menu.MoreButton, ui.FocusedElement);
    }

    [Fact]
    public void FileBranch_UsesSessionFactoriesOnAttachAndEveryRecreation()
    {
        using var test = new HeaderFixture();
        var registry = new UiControlFactories();
        var buttons = new List<IconButton>();
        var stacks = new List<HStack>();
        registry.Register(new Factory<IconButton, (UiSymbol Symbol, string Name)>(args =>
        {
            var button = new IconButton(args.Symbol, args.Name);
            buttons.Add(button);
            return button;
        }));
        registry.Register(new Factory<HStack>(() =>
        {
            var stack = new HStack();
            stacks.Add(stack);
            return stack;
        }));
        using var ui = test.Ui(controlFactories: registry);
        Settle(ui);
        var first = CheckBranch();
        var firstButtons = first.Children.ToArray();
        Assert.Contains(test.Header.RunButton, buttons);

        ui.Resize(new(420, 800));
        Settle(ui);
        Assert.Null(test.Header.FileActions);
        Assert.True(first.IsDisposed);
        Assert.All(firstButtons, button => Assert.True(button.IsDisposed));

        ui.Resize(new(1280, 800));
        Settle(ui);
        Assert.NotSame(first, CheckBranch());

        HStack CheckBranch()
        {
            var group = Assert.IsType<HStack>(test.Header.FileActions);
            Assert.Contains(group, stacks);
            Assert.Equal(4, group.Children.Count);
            Assert.All(group.Children, button => Assert.Contains(Assert.IsType<IconButton>(button), buttons));
            return group;
        }
    }

    [Theory]
    [InlineData(1280, 800)]
    [InlineData(420, 260)]
    [InlineData(200, 120)]
    [InlineData(90, 60)]
    [InlineData(3, 3)]
    [InlineData(0, 0)]
    public void NarrowWindows_KeepHeaderGeometryFiniteAndClipWhatDoesNotFit(int width, int height)
    {
        using var test = new HeaderFixture(); using var ui = test.Ui(width, height);
        if (width == 0 || height == 0)
        {
            ui.Update();
            Assert.True(ui.Viewport.IsEmpty); Assert.Equal(default, test.Header.Bounds);
            Assert.All(new[] { test.Header.RunButton, test.Header.PauseButton, test.Header.StopButton }, button => Assert.Equal(default, button.Bounds));
            return;
        }
        Settle(ui);
        var header = test.Header.Bounds;
        foreach (var button in new[] { test.Header.RunButton, test.Header.PauseButton, test.Header.StopButton })
        {
            Assert.True(float.IsFinite(button.Bounds.X + button.Bounds.Y + button.Bounds.Width + button.Bounds.Height));
            Assert.True(button.Bounds.Width >= 0); Assert.True(button.Bounds.Height >= 0);
            // The fixed tracks are the honest minimum of the strip. Below it the last column runs past the area and
            // the header clips the overflow, instead of squeezing the actions into whatever the caption left over.
            Assert.True(button.Bounds.X >= header.X);
            Assert.True(button.Bounds.X + button.Bounds.Width <= header.X + Math.Max(header.Width, MinimumHeaderTracks));
            if (header.Width >= MinimumHeaderTracks)
                Assert.True(button.Bounds.X + button.Bounds.Width <= header.X + header.Width);
        }
        Assert.True(test.Header.Caption.Bounds.Width >= 0);
        Assert.True(test.Header.Caption.Bounds.Height >= 0);
        if (header.Width >= MinimumHeaderTracks) return;
        // Clipped away is also out of reach: the pointer no longer belongs to the action it cannot see.
        var stop = test.Header.StopButton;
        ui.HandleInput(new(InputKind.PointerMove, stop.Bounds.X + 3, stop.Bounds.Y + stop.Bounds.Height / 2));
        Settle(ui);
        Assert.False(stop.IsHovered);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public void FileGroupBoundary_FollowsTheLaidOutHeaderWidth(int offset)
    {
        using var test = new HeaderFixture(); using var ui = test.Ui(); ui.Update();
        // The window is resized by the room the frame keeps for itself, so the header lands on the boundary itself.
        var chrome = (int)(ui.Viewport.Width - test.Header.Bounds.Width);
        ui.Resize(new(chrome + (int)(HeaderFixture.WideHeaderWidth + offset), 800));
        Settle(ui);
        Assert.Equal(HeaderFixture.WideHeaderWidth + offset, test.Header.Bounds.Width);
        var actions = new[] { test.Header.OpenButton, test.Header.SaveButton, test.Header.UndoButton, test.Header.RedoButton };
        Assert.Equal(offset >= 0, test.Header.FileActions is not null);
        Assert.Equal(offset >= 0, actions.All(button => button is not null));
        Assert.Equal(offset >= 0, test.Header.FileActions?.Children.Count == 4);
        if (offset >= 0)
            foreach (var button in actions)
                Assert.True(button!.Bounds.X + button.Bounds.Width <= test.Header.RunButton.Bounds.X);
    }

    [Fact]
    public void FirstLayoutAfterSuspensionUsesAvailableWidthAndKeepsFocusOutsideTheFileGroup()
    {
        using var test = new HeaderFixture(openDocument: true);
        using var ui = test.Ui(0, 0);
        ui.Update();
        Assert.Equal(default, test.Header.Bounds);
        ui.Resize(new(420, 800));
        Settle(ui);
        Assert.Null(test.Header.FileActions);
        var menu = test.Header.Menu.MoreButton;
        ui.Focus(menu);
        ui.Resize(new(1280, 800));
        Settle(ui);
        Assert.NotNull(test.Header.SaveButton);
        Assert.Same(menu, ui.FocusedElement);
        ui.Resize(new(420, 800));
        Settle(ui);
        Assert.Null(test.Header.SaveButton);
        Assert.Same(menu, ui.FocusedElement);
    }

    [Fact]
    public void NarrowHeader_ReleasesFocusedFileActionToTheMenuThatKeepsTheCommand()
    {
        using var test = new HeaderFixture(openDocument: true); using var ui = test.Ui(); ui.Update();
        var saved = test.Header.SaveButton!;
        ui.Focus(saved);
        Assert.True(saved.IsFocused);
        ui.Resize(new(420, 800));
        Settle(ui);
        Assert.Null(test.Header.FileActions);
        Assert.False(saved.IsFocused);
        Assert.True(test.Header.Menu.MoreButton.IsFocused);
    }

    /// <summary>Runs the frames a width change needs: the laid-out area decides the group, and the slot applies it.</summary>
    private static void Settle(IUiSession ui)
    {
        for (var pass = 0; pass < 8 && ui.NeedsUpdate; pass++) ui.Update();
        Assert.False(ui.NeedsUpdate);
    }

    [Fact]
    public void MenuAndIconCommands_ShareIdentityAndRefreshWithAcknowledgedRuntimeState()
    {
        using var test = new HeaderFixture(); using var ui = test.Ui(); ui.Update();
        var model = test.Header.DataContext!;
        var simulation = test.Header.Menu.Groups.Single(group => group.Id == "simulation");
        Assert.Same(model.RunCommand, simulation.Actions.Single(action => action.Id == "simulation.run").Command);
        Assert.Same(model.RuntimeCommands[EditorCommand.Pause], simulation.Actions.Single(action => action.Id == "runtime.Pause").Command);
        Assert.Same(model.RuntimeCommands[EditorCommand.Stop], simulation.Actions.Single(action => action.Id == "runtime.Stop").Command);
        Assert.False(test.Header.RunButton.IsEnabled);
        test.Refresh(SessionState.Stopped, candidate: true); ui.Update();
        Assert.True(test.Header.RunButton.IsEnabled); Assert.False(test.Header.PauseButton.IsEnabled); Assert.False(test.Header.StopButton.IsEnabled);
        test.Header.Menu.OpenGroup("simulation", ui); ui.Update();
        var menuRun = test.Row("simulation.run"); Assert.Same(model.RunCommand, menuRun.Command); Assert.True(menuRun.IsEnabled);
        test.Refresh(SessionState.Playing, candidate: true); ui.Update();
        Assert.False(test.Header.RunButton.IsEnabled); Assert.False(menuRun.IsEnabled);
        Assert.True(test.Header.PauseButton.IsEnabled); Assert.True(test.Header.StopButton.IsEnabled);
        Assert.True(test.Row("runtime.Pause").IsEnabled); Assert.True(test.Row("runtime.Stop").IsEnabled);
        test.Refresh(SessionState.Paused, candidate: true); ui.Update();
        Assert.True(test.Header.RunButton.IsEnabled); Assert.False(test.Header.PauseButton.IsEnabled); Assert.True(test.Row("runtime.Step").IsEnabled);
    }

    [Fact]
    public void RuntimeIcons_StartAndPlayAsOneGestureThenPauseResumeAndStopWithoutBuilding()
    {
        using var test = new HeaderFixture(); using var ui = test.Ui(); ui.Update();
        test.Refresh(SessionState.Stopped, candidate: true); ui.Update();
        DocumentUiFixture.Click(ui, test.Header.RunButton); DocumentUiFixture.Wait(test.Commands.Pending);
        Assert.Equal(new[] { EditorCommand.Start, EditorCommand.Play }, test.RuntimeCalls.ToArray());
        test.Refresh(SessionState.Playing, candidate: true); ui.Update();
        DocumentUiFixture.Click(ui, test.Header.PauseButton); DocumentUiFixture.Wait(test.Commands.Pending);
        test.Refresh(SessionState.Paused, candidate: true); ui.Update();
        DocumentUiFixture.Click(ui, test.Header.RunButton); DocumentUiFixture.Wait(test.Commands.Pending);
        test.Refresh(SessionState.Playing, candidate: true); ui.Update();
        DocumentUiFixture.Click(ui, test.Header.StopButton); DocumentUiFixture.Wait(test.Commands.Pending);
        Assert.Equal(new[] { EditorCommand.Start, EditorCommand.Play, EditorCommand.Pause, EditorCommand.Play, EditorCommand.Stop }, test.RuntimeCalls.ToArray());
        Assert.Null(test.Commands.Error);
    }

    [Fact]
    public void OpenAuthoringDocument_BlocksRuntimeAndFileMenuUsesCurrentPathDraft()
    {
        using var test = new HeaderFixture(); using var ui = test.Ui(); ui.Update();
        test.Documents.PathDraft = "room.aetherscene"; test.Refresh(SessionState.Stopped, candidate: true); ui.Update();
        var model = test.Header.DataContext!;
        var file = test.Header.Menu.Groups.Single(group => group.Id == "file");
        Assert.Same(model.DocumentCommands[DocumentCommand.Open], file.Actions.Single(action => action.Id == "document.Open").Command);
        test.Header.Menu.OpenGroup("file", ui); ui.Update(); DocumentUiFixture.Click(ui, test.Row("document.Open"));
        Assert.Equal(DocumentCommand.Open, test.Documents.PathRequest); Assert.Empty(test.Owner.Store.Reads);
        test.Documents.ConfirmPath();
        test.Owner.Complete(); test.Refresh(SessionState.Stopped, candidate: true); ui.Update();
        Assert.Equal(test.Owner.Files.ScenePath, Assert.Single(test.Owner.Store.Reads));
        Assert.NotNull(test.Documents.Document!.Content); Assert.False(test.Header.RunButton.IsEnabled);
        model.RunCommand.Execute(); model.RuntimeCommands[EditorCommand.Start].Execute();
        Assert.Empty(test.RuntimeCalls); Assert.Equal("room.aetherscene", test.Documents.PathDraft);
    }

    [Fact]
    public void EditMenu_UsesTheSharedDocumentUndoRedoHistory()
    {
        using var test = new HeaderFixture(openDocument: true); using var ui = test.Ui(); ui.Update();
        test.Transform.Fields[0].Value = "42"; test.Transform.Apply(); ui.Update();
        Assert.Equal(42, DocumentData.X(test.Owner.Document.Read().Content!));
        test.Header.Menu.OpenGroup("edit", ui); ui.Update();
        Assert.True(test.Row("edit.undo").IsEnabled); Assert.False(test.Row("edit.redo").IsEnabled);
        DocumentUiFixture.Click(ui, test.Row("edit.undo")); ui.Update();
        Assert.Equal(4, DocumentData.X(test.Owner.Document.Read().Content!)); Assert.True(test.Transform.CanRedo);
        test.Header.Menu.OpenGroup("edit", ui); ui.Update(); DocumentUiFixture.Click(ui, test.Row("edit.redo")); ui.Update();
        Assert.Equal(42, DocumentData.X(test.Owner.Document.Read().Content!)); Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
        Assert.Empty(test.RuntimeCalls);
    }

    [Fact]
    public void HeaderFocusAfterMenu_HistoryShortcutsChangeTheSharedHistoryOncePerKeyGesture()
    {
        using var test = new HeaderFixture(openDocument: true); using var ui = test.Ui(); ui.Update();
        test.Transform.Fields[0].Value = "42"; test.Transform.Apply(); ui.Update();
        test.Header.Menu.OpenGroup("view", ui); ui.Update(); DocumentUiFixture.Click(ui, test.Row("view.theme")); ui.Update();
        Assert.True(test.Header.Menu.MoreButton.IsFocused); Assert.Null(test.Overlays.Popup);
        Assert.Equal(8, test.Owner.Document.Read().Content!.Document.Revision);
        Shortcut(ui, UiKey.Z); ui.Update();
        Assert.Equal(4, DocumentData.X(test.Owner.Document.Read().Content!));
        Assert.Equal(9, test.Owner.Document.Read().Content!.Document.Revision);
        Assert.Equal(0, test.Owner.Document.Read().Content!.UndoCount); Assert.Equal(1, test.Owner.Document.Read().Content!.RedoCount);
        Shortcut(ui, UiKey.Y); ui.Update();
        Assert.Equal(42, DocumentData.X(test.Owner.Document.Read().Content!));
        Assert.Equal(10, test.Owner.Document.Read().Content!.Document.Revision);
        Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount); Assert.Equal(0, test.Owner.Document.Read().Content!.RedoCount);
        Shortcut(ui, UiKey.Z); Shortcut(ui, UiKey.Z, shift: true); ui.Update();
        Assert.Equal(42, DocumentData.X(test.Owner.Document.Read().Content!));
        Assert.Equal(12, test.Owner.Document.Read().Content!.Document.Revision);
        Shortcut(ui, UiKey.Z); Shortcut(ui, UiKey.Y, shift: true); ui.Update();
        Assert.Equal(42, DocumentData.X(test.Owner.Document.Read().Content!));
        Assert.Equal(14, test.Owner.Document.Read().Content!.Document.Revision); Assert.Empty(test.RuntimeCalls);
    }

    [Fact]
    public void HeaderHistoryShortcutsRunBeforeFocusedEditorAndYieldWhenUnavailable()
    {
        using var test = new HeaderFixture(openDocument: true);
        using var ui = test.Ui();
        ui.Update();
        var field = new TextBox { UndoLimit = 5 };
        Assert.IsType<Grid>(test.Header.Child).Add(field);
        ui.Update();
        ui.Focus(field);
        Assert.True(ui.HandleInput(new(InputKind.Text, Text: "local draft")).Handled);
        test.Transform.Fields[0].Value = "42";
        test.Transform.Apply();
        ui.Update();

        Shortcut(ui, UiKey.Z);
        Assert.Equal("local draft", field.Value);
        Assert.Equal(4, DocumentData.X(test.Owner.Document.Read().Content!));
        Assert.False(test.Transform.CanUndo);

        Shortcut(ui, UiKey.Z);
        Assert.Empty(field.Value);
        Assert.Equal(9, test.Owner.Document.Read().Content!.Document.Revision);

        Shortcut(ui, UiKey.Y);
        Assert.Empty(field.Value);
        Assert.Equal(42, DocumentData.X(test.Owner.Document.Read().Content!));
        Assert.False(test.Transform.CanRedo);

        Shortcut(ui, UiKey.Y);
        Assert.Equal("local draft", field.Value);
        Assert.Equal(10, test.Owner.Document.Read().Content!.Document.Revision);
        Assert.Same(field, ui.FocusedElement);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HeaderFocusAfterMenu_FileShortcutsSaveOrSaveAsOnceAndCloseTheDocument(bool saveAs)
    {
        using var test = new HeaderFixture(openDocument: true); using var ui = test.Ui(); ui.Update();
        test.Transform.Fields[0].Value = "42"; test.Transform.Apply(); ui.Update();
        test.Documents.PathDraft = "copy.aetherscene";
        test.Header.Menu.OpenGroup("view", ui); ui.Update(); DocumentUiFixture.Click(ui, test.Row("view.theme")); ui.Update();
        Assert.True(test.Header.Menu.MoreButton.IsFocused);
        Shortcut(ui, UiKey.S, saveAs);
        if (saveAs) { Assert.Equal(DocumentCommand.SaveAs, test.Documents.PathRequest); Assert.Empty(test.Owner.Store.Writes); test.Documents.ConfirmPath(); }
        test.Owner.Complete(); test.Documents.Refresh(); ui.Update();
        var saved = Assert.Single(test.Owner.Store.Writes);
        Assert.Equal(saveAs ? Path.Combine(test.Owner.Files.Project.ScenesDirectory, "copy.aetherscene") : test.Owner.Files.ScenePath, saved.Path);
        Assert.Equal(8, saved.Document.Revision); Assert.False(test.Owner.Document.Read().IsDirty);
        if (saveAs) Assert.Null(saved.Expected); else Assert.Equal(new SceneFileStamp("observed-file"), saved.Expected);
        Shortcut(ui, UiKey.W); test.Owner.Complete(); test.Documents.Refresh(); ui.Update();
        Assert.Null(test.Owner.Document.Read().Content); Assert.Single(test.Owner.Store.Writes);
        Assert.False(test.Documents.AwaitingDecision); Assert.Equal("copy.aetherscene", test.Documents.PathDraft);
        Assert.Equal(0, test.CloseRequests); Assert.Empty(test.RuntimeCalls);
    }

    [Fact]
    public void HeaderFocus_DecisionEscapeCancelsAndSaveUsesThePromptPathWithoutReplacingThePendingIntent()
    {
        using var test = new HeaderFixture(); test.Owner.Run(DocumentCommand.New); test.Documents.Refresh();
        test.Documents.PathDraft = "ordinary-draft.aetherscene"; test.Documents.SavePathDraft = "prompt-save.aetherscene";
        using var ui = test.Ui(); ui.Update(); ui.Focus(test.Header.Menu.MoreButton);
        var original = test.Owner.Document.Read().Content!.Document;
        Shortcut(ui, UiKey.W); test.Owner.Decision(); test.Documents.Refresh(); ui.Update();
        var pending = test.Owner.Commands.Pending;
        Shortcut(ui, UiKey.W);
        Assert.Same(pending, test.Owner.Commands.Pending); Assert.Equal(DocumentCommand.Close, test.Owner.Commands.Read().Operation);
        Assert.True(test.Documents.AwaitingDecision); Assert.Empty(test.Owner.Store.Writes);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape)); ui.HandleInput(new(InputKind.KeyUp, Key: UiKey.Escape));
        test.Owner.Complete(); test.Documents.Refresh(); ui.Update();
        Assert.False(test.Documents.AwaitingDecision); Assert.Same(original, test.Owner.Document.Read().Content!.Document);
        Assert.Empty(test.Owner.Store.Writes);
        Shortcut(ui, UiKey.W); test.Owner.Decision(); test.Documents.Refresh(); ui.Update();
        Shortcut(ui, UiKey.S, shift: true); test.Owner.Complete(); test.Documents.Refresh(); ui.Update();
        var saved = Assert.Single(test.Owner.Store.Writes);
        Assert.Same(original, saved.Document); Assert.EndsWith("prompt-save.aetherscene", saved.Path);
        Assert.Null(test.Owner.Document.Read().Content); Assert.False(test.Documents.AwaitingDecision);
        Assert.Equal("ordinary-draft.aetherscene", test.Documents.PathDraft); Assert.Empty(test.RuntimeCalls);
    }

    [Fact]
    public void HeaderEscapeCancelsPendingDocumentDecisionBeforeInspectorDraft()
    {
        using var test = new HeaderFixture(openDocument: true);
        using var ui = test.Ui();
        ui.Update();
        ui.Focus(test.Header.Menu.MoreButton);
        test.Transform.Fields[0].Value = "42";
        test.Transform.Apply();
        test.Transform.Fields[0].Value = "43";
        test.Owner.BeginTransition("close");
        test.Owner.Decision();
        test.Documents.Refresh();
        ui.Update();
        Assert.True(test.Documents.AwaitingDecision);
        Assert.True(test.Transform.CanCancel);

        var escape = new UiInput(InputKind.KeyDown, Key: UiKey.Escape);
        Assert.True(ui.HandleInput(escape).Handled);
        test.Owner.Complete();
        test.Documents.Refresh();
        ui.Update();
        Assert.False(test.Documents.AwaitingDecision);
        Assert.False(ui.HandleInput(escape with { Kind = InputKind.KeyUp }).Handled);
        Assert.Equal("43", test.Transform.Fields[0].Value);
        Assert.True(test.Transform.HasDraft);

        Assert.True(ui.HandleInput(escape).Handled);
        Assert.Equal("42", test.Transform.Fields[0].Value);
        Assert.False(test.Transform.HasDraft);
        Assert.Equal(42, DocumentData.X(test.Owner.Document.Read().Content!));
        Assert.Empty(test.Owner.Store.Writes);
    }

    [Fact]
    public void HeaderFocus_CommitAndEscapeUseTheExistingTransformDraftWithoutDuplicatingHistory()
    {
        using var test = new HeaderFixture(openDocument: true); using var ui = test.Ui(); ui.Update();
        ui.Focus(test.Header.Menu.MoreButton); test.Transform.Fields[0].Value = "61";
        Shortcut(ui, UiKey.Enter); ui.Update();
        Assert.Equal(61, DocumentData.X(test.Owner.Document.Read().Content!)); Assert.False(test.Transform.HasDraft);
        Assert.Equal(8, test.Owner.Document.Read().Content!.Document.Revision); Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
        test.Transform.Fields[0].Value = "62";
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape)); ui.HandleInput(new(InputKind.KeyUp, Key: UiKey.Escape)); ui.Update();
        Assert.Equal("61", test.Transform.Fields[0].Value); Assert.False(test.Transform.HasDraft);
        Assert.Equal(61, DocumentData.X(test.Owner.Document.Read().Content!));
        Assert.Equal(8, test.Owner.Document.Read().Content!.Document.Revision); Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
    }

    [Fact]
    public void BodyTextInput_HistoryKeysDoNotInvokeTheHeaderHistoryShortcut()
    {
        using var test = new HeaderFixture(openDocument: true); var input = new TextBox();
        ((Panel)test.Overlays.Content).Add(input); using var ui = test.Ui(); ui.Update();
        test.Transform.Fields[0].Value = "42"; test.Transform.Apply(); ui.Update();
        ui.Focus(input); ui.HandleInput(new(InputKind.Text, Text: "local draft")); Assert.Equal("local draft", input.Value);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true)); var selection = input.SelectionLength;
        Shortcut(ui, UiKey.Z); Shortcut(ui, UiKey.Y); ui.Update();
        Assert.Equal("local draft", input.Value); Assert.Equal(selection, input.SelectionLength); Assert.True(input.IsFocused);
        Assert.Equal(42, DocumentData.X(test.Owner.Document.Read().Content!));
        Assert.Equal(8, test.Owner.Document.Read().Content!.Document.Revision); Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ApplyShortcutExecutesOnceInsideHeaderAndLeavesOutsideButtonItsEnter(bool shift)
    {
        using var test = new HeaderFixture(openDocument: true);
        var header = test.Header;
        var applyCalls = 0;
        var outsideClicks = 0;
        using var model = new DynamicMenuModel(header.DataContext!)
        {
            ApplyCommand = new DelegateUiCommand(() => applyCalls++)
        };
        header.DataContext = model;
        var outside = new Button("Outside").OnClick(() => outsideClicks++);
        ((Panel)test.Overlays.Content!).Add(outside);
        using var ui = test.Ui();
        ui.Update();

        ui.Focus(header.Menu.MoreButton);
        Shortcut(ui, UiKey.Enter, shift);
        Assert.Equal(1, applyCalls);
        Assert.False(header.Menu.IsExpanded);
        Assert.Same(header.Menu.MoreButton, ui.FocusedElement);

        ui.Focus(outside);
        Shortcut(ui, UiKey.Enter, shift);
        Assert.Equal(1, applyCalls);
        Assert.Equal(1, outsideClicks);
        Assert.Same(outside, ui.FocusedElement);
    }

    private static void Shortcut(IUiSession ui, UiKey key, bool shift = false)
    { ui.HandleInput(new(InputKind.KeyDown, Key: key, Control: true, Shift: shift)); ui.HandleInput(new(InputKind.KeyUp, Key: key, Control: true, Shift: shift)); }

    [Fact]
    public void ThemeAndStyleReplacement_PreserveRetainedHeaderAndInputFocus()
    {
        using var test = new HeaderFixture(); using var ui = test.Ui();
        var light = Theme.Light with { Accent = new(101, 42, 140) };
        ui.Themes.Register(light);
        ui.SetTheme(Theme.Dark with { Surface = Theme.Light.Surface, FontFamily = "Consolas", FontSize = 19, FontWeight = 500, FontItalic = true }); ui.Update();
        var tree = DocumentUiFixture.Tree(test.Header).ToArray(); ui.Focus(test.Header.Menu.MoreButton);
        var font = test.Header.Theme.FontFamily;
        test.Header.Menu.OpenGroup("view", ui);
        ui.Update();
        DocumentUiFixture.Click(ui, test.Row("view.theme"));
        Assert.Equal(light.Id, ui.Themes.Current.Id);
        Assert.Same(ui.Themes.Current, test.Header.Caption.Theme);
        Assert.Equal(light.Accent, test.Header.BrandIcon.Foreground);
        test.Header.WithViewStyle(new EditorHeaderViewStyle()); ui.Update();
        Assert.Equal(Theme.Light.Surface, test.Header.Theme.Surface); Assert.Equal(font, test.Header.Theme.FontFamily);
        Assert.Equal(19, test.Header.Theme.FontSize); Assert.Equal(500, test.Header.Theme.FontWeight); Assert.True(test.Header.Theme.FontItalic);
        Assert.Equal(600, test.Header.Caption.FontWeight);
        Assert.Equal(tree, DocumentUiFixture.Tree(test.Header)); Assert.True(test.Header.Menu.MoreButton.IsFocused);
        Assert.Equal(ControlTone.Positive, test.Header.RunButton.Tone); Assert.Equal(ControlTone.Danger, test.Header.StopButton.Tone);
        Assert.Equal(16, test.Header.RunButton.IconSize);
        Assert.True(test.Header.RunButton.RevealOnInteraction);
        Assert.True(test.Header.SaveButton.RevealOnInteraction);
        Assert.Equal(WindowRegionRole.Caption, test.Header.WindowRegion); Assert.Equal(WindowRegionRole.Client, test.Header.Menu.WindowRegion);
        Assert.False(ui.Update());
    }

    [Fact]
    public void SharedThemeActionSwitchesOnlyTheWindowWhoseMenuWasActivated()
    {
        using var first = new HeaderFixture();
        using var second = new HeaderFixture();
        second.Header.DataContext = first.Header.DataContext;
        using var firstUi = first.Ui();
        using var secondUi = second.Ui();
        firstUi.SetTheme(Theme.Dark with { FontSize = 17 });
        secondUi.SetTheme(Theme.Dark with { FontSize = 23 });
        var firstDark = firstUi.Themes.Current;
        var secondDark = secondUi.Themes.Current;

        first.Header.Menu.OpenGroup("view", firstUi);
        second.Header.Menu.OpenGroup("view", secondUi);
        firstUi.Update();
        secondUi.Update();
        var firstRow = first.Row("view.theme");
        var secondRow = second.Row("view.theme");
        DocumentUiFixture.Click(firstUi, firstRow);
        Assert.Equal(Theme.Light.Id, firstUi.Themes.Current.Id);
        Assert.Equal(17, firstUi.Themes.Current.FontSize);
        Assert.Same(firstUi.Themes.Current, first.Header.Caption.Theme);
        Assert.False(first.Header.Menu.IsMenuOpen);
        Assert.True(firstRow.IsDisposed);
        Assert.Same(secondDark, secondUi.Themes.Current);
        Assert.Same(secondDark, second.Header.Caption.Theme);
        Assert.True(second.Header.Menu.IsMenuOpen);
        Assert.Same(secondRow, secondUi.FocusedElement);

        var firstLight = firstUi.Themes.Current;
        firstRow.Command.Execute();
        Assert.Same(firstLight, firstUi.Themes.Current);
        secondUi.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter));
        secondUi.HandleInput(new(InputKind.KeyUp, Key: UiKey.Enter));
        Assert.Equal(Theme.Light.Id, secondUi.Themes.Current.Id);
        Assert.Equal(23, secondUi.Themes.Current.FontSize);
        Assert.Same(firstLight, firstUi.Themes.Current);
        Assert.NotSame(firstDark, firstLight);
    }

    [Theory]
    [InlineData(1280)]
    [InlineData(340)]
    public void ViewMenu_SelectsLanguageInItsWindowAndReturnsFocus(int width)
    {
        using var first = new HeaderFixture();
        using var second = new HeaderFixture();
        second.Header.DataContext = first.Header.DataContext;
        using var firstUi = first.Ui(width);
        using var secondUi = second.Ui();
        var input = new SemanticUiInput(firstUi);
        Settle(firstUi);
        Settle(secondUi);

        first.Header.Menu.OpenGroup("view", firstUi);
        second.Header.Menu.OpenGroup("view", secondUi);
        Settle(firstUi);
        Settle(secondUi);
        var firstPopup = Assert.IsAssignableFrom<Element>(first.Overlays.Popup);
        var otherPopup = Assert.IsAssignableFrom<Element>(second.Overlays.Popup);
        var otherFocus = secondUi.FocusedElement;
        Assert.NotNull(otherFocus);
        var english = first.Row("view.language.en");
        Assert.Equal("English", english.AccessibleName);
        Assert.Equal("Русский", first.Row("view.language.ru").AccessibleName);
        Assert.Equal("ru", firstUi.Language.Current.Name);
        Assert.Equal("Меню · F10", input.Node(MenuButtonId).AccessibleName);

        input.Send(new(InputKind.KeyDown, Key: UiKey.End));
        Assert.Same(english, firstUi.FocusedElement);
        input.Send(new(InputKind.KeyDown, Key: UiKey.Enter));
        input.Send(new(InputKind.KeyUp, Key: UiKey.Enter));
        Assert.Equal("en", firstUi.Language.Current.Name);
        Assert.Equal("File", first.Header.Menu.Headings["file"].Value);
        Assert.Equal("Menu · F10", input.Node(MenuButtonId).AccessibleName);
        Assert.True(firstPopup.IsDisposed);
        Assert.Null(first.Overlays.Popup);
        Assert.True(input.IsFocused(MenuButtonId));
        Assert.Equal("ru", secondUi.Language.Current.Name);
        Assert.Equal("Файл", second.Header.Menu.Headings["file"].Value);
        Assert.Equal("Меню · F10", second.Header.Menu.MoreButton.AccessibleName);
        Assert.Same(otherPopup, second.Overlays.Popup);
        Assert.Same(otherFocus, secondUi.FocusedElement);

        first.Header.Menu.OpenGroup("view", firstUi);
        Settle(firstUi);
        var russian = first.Row("view.language.ru");
        DocumentUiFixture.Click(firstUi, russian);
        Assert.Equal("ru", firstUi.Language.Current.Name);
        Assert.Equal("Файл", first.Header.Menu.Headings["file"].Value);
        Assert.Equal("Меню · F10", input.Node(MenuButtonId).AccessibleName);
        Assert.True(russian.IsDisposed);
        Assert.Null(first.Overlays.Popup);
        Assert.True(input.IsFocused(MenuButtonId));

        english.Command.Execute();
        Assert.Equal("ru", firstUi.Language.Current.Name);
        Assert.Same(otherPopup, second.Overlays.Popup);
        Assert.Same(otherFocus, secondUi.FocusedElement);
    }

    [Theory]
    [InlineData(1280)]
    [InlineData(340)]
    public void ViewMenu_ChangingLanguageWhileOpenPreservesTheRowAndReturnsFocusOnEscape(int width)
    {
        using var test = new HeaderFixture();
        using var ui = test.Ui(width);
        Settle(ui);
        var input = new SemanticUiInput(ui);
        var disclosure = input.Control(MenuButtonId);
        var disclosureId = input.Node(MenuButtonId).Id;
        var heading = test.Header.Menu.Headings["view"];

        test.Header.Menu.OpenGroup("view", ui);
        Settle(ui);
        var popup = Assert.IsAssignableFrom<Element>(test.Overlays.Popup);
        input.Send(new(InputKind.KeyDown, Key: UiKey.End));
        var row = test.Row("view.language.en");
        Assert.Same(row, ui.FocusedElement);
        Assert.Equal("Вид", heading.Value);

        ui.Language.Select("en");
        CheckOpenMenu("View");
        ui.Language.Select("ru");
        CheckOpenMenu("Вид");

        input.Send(new(InputKind.KeyDown, Key: UiKey.Escape));
        Assert.Null(test.Overlays.Popup);
        Assert.True(popup.IsDisposed);
        Assert.True(input.IsFocused(MenuButtonId));
        Assert.Same(disclosure, ui.FocusedElement);

        void CheckOpenMenu(string expectedHeading)
        {
            Settle(ui);
            Assert.Equal(expectedHeading, heading.Value);
            Assert.Same(heading, test.Header.Menu.Headings["view"]);
            Assert.Equal(disclosureId, input.Node(MenuButtonId).Id);
            Assert.Same(disclosure, input.Control(MenuButtonId));
            Assert.True(test.Header.Menu.IsMenuOpen);
            Assert.Same(popup, test.Overlays.Popup);
            Assert.Same(row, test.Row("view.language.en"));
            Assert.Same(row, ui.FocusedElement);
        }
    }

    [Fact]
    public void CaptionEllipsis_UsesTheStyledFaceAndKeepsTheSameVerticalAlignment()
    {
        using var test = new HeaderFixture();
        var fullCaption = new string('W', 80);
        const string fullTooltip = "Full scene title · path to the scene file";
        using var model = new DynamicMenuModel(test.Header.DataContext!, fullCaption) { CaptionDescriptionOverride = fullTooltip };
        test.Header.DataContext = model;
        using var ui = test.Ui();
        var caption = Assert.IsType<Text>(test.Header.Caption);
        caption.FontFamily = "typography-family"; caption.FontWeight = 600; caption.FontItalic = true;
        var probe = new TypographyRecordingContext();
        caption.Measure(new(150, 40), probe); caption.Arrange(new(0, 0, 150, 40)); UiTreeRenderer.Draw(caption, probe);
        var drawn = Assert.Single(probe.Texts);
        Assert.Equal(new string('W', 14) + "…", drawn.Text);
        Assert.Equal(fullCaption, caption.Value);
        Assert.Equal(fullTooltip, caption.Tooltip);
        Assert.Equal(fullTooltip, caption.AccessibleName);
        Assert.Equal((14f, "typography-family", 600, true), (drawn.Size, drawn.Family, drawn.Weight, drawn.Italic));
        Assert.All(probe.Measures, call => Assert.Equal((600, true), (call.Weight, call.Italic)));
        var ink = Assert.Single(probe.InkMeasures);
        Assert.Equal((14f, "typography-family", 600, true), (ink.Size, ink.Family, ink.Weight, ink.Italic));
        Assert.Equal(9f, drawn.Y);

        caption.Value = "g *"; probe.Texts.Clear();
        caption.Measure(new(150, 40), probe); caption.Arrange(new(0, 0, 150, 40)); UiTreeRenderer.Draw(caption, probe);
        Assert.Equal(ink, probe.InkMeasures[1]);
        Assert.Equal(drawn.Y, Assert.Single(probe.Texts).Y);
    }

    [Theory]
    [InlineData(6, "")]
    [InlineData(7, "…")]
    [InlineData(21, "A…")]
    [InlineData(28, "A\U0001F680…")]
    public void CaptionEllipsis_AtExactWidths_DoesNotSplitSurrogatePairs(float width, string expected)
    {
        using var test = new HeaderFixture();
        using var ui = test.Ui();
        var caption = test.Header.Caption;
        caption.Value = "A\U0001F680BC";
        caption.FontSize = 14; caption.FontWeight = 400; caption.FontItalic = false;
        var probe = new TypographyRecordingContext();
        caption.Measure(new(width, 40), probe);
        caption.Arrange(new(0, 0, width, 40));
        UiTreeRenderer.Draw(caption, probe);

        Assert.Equal(expected, Assert.Single(probe.Texts).Text);
        Assert.Equal("A\U0001F680BC", caption.Value);
        Assert.DoesNotContain(probe.Measures, call => call.Text == "A\uD83D…");
    }

    [Fact]
    public void WrappedHint_UsesStyledAdvancesAndLineHeightForEachRenderedLine()
    {
        using var test = new HeaderFixture(false); using var ui = test.Ui(); ui.Update();
        ui.HandleInput(new(InputKind.PointerMove, test.Header.RunButton.Bounds.X + 3, test.Header.RunButton.Bounds.Y + 3));
        test.Clock.Advance(500); ui.Update();
        var text = Assert.IsType<Text>(Assert.IsType<Border>(VisibleTooltip(ui)).Child);
        text.Value = "AAAA BBBB CCCC"; text.FontFamily = "typography-family"; text.FontSize = 14; text.FontWeight = 600; text.FontItalic = true;
        var probe = new TypographyRecordingContext();
        using var presenters = UiPresenters.Create(EditorPresenters.Register);
        text.Measure(new(50, 200), probe); text.Arrange(new(0, 0, 50, 200)); UiTreeRenderer.Draw(text, probe, presenters);
        Assert.Equal(new[] { "AAAA ", "BBBB ", "CCCC" }, probe.Texts.Select(call => call.Text));
        Assert.Equal(60, text.DesiredSize.Height);
        Assert.All(probe.Texts, call => Assert.Equal((14f, "typography-family", 600, true), (call.Size, call.Family, call.Weight, call.Italic)));
        Assert.Equal(new[] { 0f, 20f, 40f }, probe.Texts.Select(call => call.Y));
    }

    [Fact]
    public void DisabledIconTooltip_AppearsOnlyAfterDelayWithoutStealingFocusAndDismissesOnInput()
    {
        using var test = new HeaderFixture(false); using var ui = test.Ui(); ui.Update();
        ui.Focus(test.Header.Menu.MoreButton); var button = test.Header.RunButton.Bounds;
        ui.HandleInput(new(InputKind.PointerMove, button.X + 3, button.Y + 3)); test.Clock.Advance(499); ui.Update();
        Assert.Null(VisibleTooltip(ui)); Assert.True(test.Header.Menu.MoreButton.IsFocused);
        test.Clock.Advance(1); ui.Update();
        var popup = Assert.IsType<Border>(VisibleTooltip(ui));
        Assert.Equal(test.Header.RunButton.Tooltip + " · сейчас недоступно", Assert.IsType<Text>(popup.Child).Value);
        Assert.Null(test.Overlays.Popup); Assert.True(test.Header.Menu.MoreButton.IsFocused);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape)); ui.Update();
        Assert.Null(VisibleTooltip(ui)); Assert.True(popup.IsDisposed); Assert.True(test.Header.Menu.MoreButton.IsFocused);
    }

    [Fact]
    public void SaveClickAfterDataContextReplacementExecutesOnlyTheCurrentCommandOnce()
    {
        using var test = new HeaderFixture();
        var source = test.Header.DataContext!;
        var previousCalls = 0;
        var currentCalls = 0;
        using var previous = new DynamicMenuModel(source)
        {
            SaveAction = source.Save with { Command = new DelegateUiCommand(() => previousCalls++) }
        };
        using var current = new DynamicMenuModel(source)
        {
            SaveAction = source.Save with { Command = new DelegateUiCommand(() => currentCalls++) }
        };

        test.Header.DataContext = previous;
        using var ui = test.Ui();
        var input = new SemanticUiInput(ui);
        input.Click(SaveButtonId);
        Assert.Equal(1, previousCalls);
        Assert.Equal(0, currentCalls);

        test.Header.DataContext = current;
        input.Click(SaveButtonId);
        Assert.Equal(1, previousCalls);
        Assert.Equal(1, currentCalls);
    }

    [Fact]
    public void SaveCommand_HasOneShortcutAndAnIndependentPointerHintWithThemeDelay()
    {
        using var test = new HeaderFixture();
        using var ui = test.Ui();
        ui.SetTheme(Theme.Dark with { TooltipDelay = TimeSpan.FromMilliseconds(125) });
        Settle(ui);
        var button = Assert.IsType<IconButton>(test.Header.SaveButton);
        var save = test.Header.Menu.Groups.Single(group => group.Id == "file").Actions.Single(action => action.Id == "document.Save");
        Assert.Same(test.Header.DataContext!.DocumentCommands[DocumentCommand.Save], save.Command);
        var input = new SemanticUiInput(ui);
        Assert.Equal(save.Command.CanExecute ? UiSemanticTargetStatus.Ready : UiSemanticTargetStatus.Disabled,
            input.Target(SaveButtonId));
        Assert.Equal(save.Text, button.AccessibleName);
        Assert.Equal("Ctrl+S", save.Shortcut);
        Assert.Equal($"{save.Text} · {save.Shortcut}", button.Tooltip);

        ui.Focus(test.Header.Menu.MoreButton);
        test.Clock.Advance(125);
        ui.Update();
        Assert.Null(VisibleTooltip(ui));
        ui.HandleInput(new(InputKind.PointerMove, button.Bounds.X + 3, button.Bounds.Y + 3));
        test.Clock.Advance(124);
        ui.Update();
        Assert.Null(VisibleTooltip(ui));
        test.Clock.Advance(1);
        Settle(ui);
        var popup = Assert.IsType<Border>(VisibleTooltip(ui));
        Assert.Equal(button.IsEnabled ? button.Tooltip : button.Tooltip + " · сейчас недоступно", Assert.IsType<Text>(popup.Child).Value);
        Assert.Same(test.Header.Menu.MoreButton, ui.FocusedElement);
    }

    [Theory]
    [InlineData(1280, true)]
    [InlineData(340, false)]
    public void FileMenu_ChangingLanguageWhileOpenKeepsTheSaveRowAndReturnsFocusAfterSaving(int width, bool hasSaveButton)
    {
        using var test = new HeaderFixture(openDocument: true);
        using var ui = test.Ui(width);
        test.Transform.Fields[0].Value = "42";
        test.Transform.Apply();
        Settle(ui);
        var input = new SemanticUiInput(ui);
        Assert.Equal(hasSaveButton ? UiSemanticTargetStatus.Ready : UiSemanticTargetStatus.NotFound, input.Target(SaveButtonId));
        Assert.Equal("ru", ui.Language.Current.Name);

        OpenFile();
        var heading = test.Header.Menu.Headings["file"];
        var popup = Assert.IsAssignableFrom<Element>(test.Overlays.Popup);
        var save = test.Row("document.Save");
        var command = test.Header.DataContext!.DocumentCommands[DocumentCommand.Save];
        ui.Focus(save);
        Assert.Equal("Файл", heading.Value);
        Assert.Equal("Сохранить сцену", save.Value);

        ui.Language.Select("en-US");
        Settle(ui);
        Assert.Same(heading, test.Header.Menu.Headings["file"]);
        Assert.Same(popup, test.Overlays.Popup);
        Assert.Same(save, test.Row("document.Save"));
        Assert.Same(save, ui.FocusedElement);
        Assert.Same(command, save.Command);
        Assert.Equal("File", heading.Value);
        Assert.Equal("Save scene", save.AccessibleName);
        Assert.Equal(new[]
        {
            "New scene", "Open scene by path", "Save scene", "Save scene as", "Close scene", "Cancel operation", "Exit"
        }, popup.Children.OfType<MenuItem>().Select(row => row.Value).ToArray());
        if (hasSaveButton)
        {
            var button = Assert.IsType<IconButton>(input.Control(SaveButtonId));
            Assert.Equal("Save scene", input.Node(SaveButtonId).AccessibleName);
            Assert.Equal("Save scene · Ctrl+S", button.Tooltip);
        }

        input.Send(new(InputKind.KeyDown, Key: UiKey.Enter));
        input.Send(new(InputKind.KeyUp, Key: UiKey.Enter));
        test.Owner.Complete();
        test.Documents.Refresh();
        test.Clock.Advance(180);
        Settle(ui);
        Assert.Null(test.Overlays.Popup);
        Assert.True(popup.IsDisposed);
        Assert.True(input.IsFocused(MenuButtonId));
        var write = Assert.Single(test.Owner.Store.Writes);
        Assert.Equal(test.Owner.Files.ScenePath, write.Path);
        Assert.Equal(42, DocumentData.X(test.Owner.Document.Read().Content!));
        Assert.False(test.Owner.Document.Read().IsDirty);

        OpenFile();
        var reopened = Assert.IsAssignableFrom<Element>(test.Overlays.Popup);
        ui.Language.Select("ru");
        Settle(ui);
        Assert.Same(reopened, test.Overlays.Popup);
        Assert.Equal("Файл", heading.Value);
        Assert.Equal("Сохранить сцену", test.Row("document.Save").Value);
        input.Send(new(InputKind.KeyDown, Key: UiKey.Escape));
        Assert.True(reopened.IsDisposed);
        Assert.Null(test.Overlays.Popup);
        Assert.True(input.IsFocused(MenuButtonId));
        Assert.Single(test.Owner.Store.Writes);

        void OpenFile()
        {
            input.Send(new(InputKind.KeyDown, Key: UiKey.F10));
            input.Send(new(InputKind.KeyDown, Key: UiKey.Down));
            Assert.True(test.Header.Menu.IsMenuOpen);
        }
    }

    [Theory]
    [InlineData(false, "Сохранить сцену · Ctrl+S · сейчас недоступно", "Save scene · Ctrl+S · currently unavailable")]
    [InlineData(true, "Сохранить сцену · Ctrl+S", "Save scene · Ctrl+S")]
    public void SaveHint_ChangingLanguageRefreshesTheVisibleHintAndKeepsFocus(bool canSave, string russian, string english)
    {
        using var test = new HeaderFixture(hasProject: canSave, openDocument: canSave);
        using var ui = test.Ui();
        if (canSave)
        {
            test.Transform.Fields[0].Value = "42";
            test.Transform.Apply();
        }
        ui.SetTheme(Theme.Dark with { TooltipDelay = TimeSpan.Zero });
        Settle(ui);
        var input = new SemanticUiInput(ui);
        var button = Assert.IsType<IconButton>(input.Control(SaveButtonId));
        Assert.Equal(canSave, button.IsEnabled);
        ui.Focus(test.Header.Menu.MoreButton);
        ui.HandleInput(new(InputKind.PointerMove, button.Bounds.X + 3, button.Bounds.Y + 3));
        Settle(ui);
        var label = Assert.IsType<Text>(Assert.IsType<Border>(VisibleTooltip(ui)).Child);
        Assert.Equal(russian, label.Value);

        ui.Language.Select("en");
        Settle(ui);
        Assert.Same(button, input.Control(SaveButtonId));
        Assert.Same(label, Assert.IsType<Border>(VisibleTooltip(ui)).Child);
        Assert.Equal(english, label.Value);
        Assert.True(input.IsFocused(MenuButtonId));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FileTooltip_ResizeHidingItsButtonCancelsThePendingHint(bool delayExpiresWithResize)
    {
        using var test = new HeaderFixture(); using var ui = test.Ui(); ui.Update();
        var opening = test.Header.OpenButton!;
        var bounds = opening.Bounds;
        ui.HandleInput(new(InputKind.PointerMove, bounds.X + 4, bounds.Y + 4));
        Assert.Null(VisibleTooltip(ui));

        ui.Resize(new(420, 800));
        if (!delayExpiresWithResize) ui.Update();
        test.Clock.Advance(500);
        // The narrow header releases the whole file branch: the hovered button leaves the tree with it, so neither
        // the pending delay nor an open hint can survive on a control that is gone.
        Settle(ui);
        Assert.Null(test.Header.FileActions);
        Assert.Null(test.Header.OpenButton);
        // The slot owns the branch it replaces, so the hovered action is released with it and cannot be reused.
        Assert.True(opening.IsDisposed);
        Assert.Null(VisibleTooltip(ui));
        Assert.False(ui.NeedsUpdate);

        ui.Resize(new(1280, 800)); Settle(ui);
        var reopened = test.Header.OpenButton!;
        Assert.NotSame(opening, reopened);
        ui.HandleInput(new(InputKind.PointerMove, reopened.Bounds.X + 4, reopened.Bounds.Y + 4));
        test.Clock.Advance(500); ui.Update();
        var popup = Assert.IsType<Border>(VisibleTooltip(ui));
        Assert.StartsWith(reopened.AccessibleName, Assert.Single(DocumentUiFixture.Tree(popup).OfType<Text>()).Value);
    }

    [Fact]
    public void MenuOpening_CancelsPendingIconTooltipAndDoesNotReplaceTheMenuPopup()
    {
        using var test = new HeaderFixture(false); using var ui = test.Ui(); ui.Update();
        var button = test.Header.RunButton.Bounds;
        ui.HandleInput(new(InputKind.PointerMove, button.X + 3, button.Y + 3));
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.F10)); ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Down)); ui.Update();
        var popup = test.Overlays.Popup;
        var focus = Assert.IsType<MenuItem>(ui.FocusedElement);
        ui.HandleInput(new(InputKind.PointerMove, button.X + 3, button.Y + 3));
        test.Clock.Advance(600); ui.Update();
        Assert.Null(VisibleTooltip(ui)); Assert.Same(focus, ui.FocusedElement);
        Assert.NotNull(popup); Assert.Same(popup, test.Overlays.Popup); Assert.Same(test.Header.Menu, test.Overlays.PopupOwner);
        Assert.False(ui.NeedsUpdate);
    }

    [Fact]
    public void Reattach_RefreshesRetainedPartsAndRoutesARuntimeGestureOnce()
    {
        using var test = new HeaderFixture(openDocument: true);
        var header = test.Header;
        Assert.False(header.IsAttached);
        Assert.Throws<KeyNotFoundException>(() => header.Menu);
        Assert.Throws<KeyNotFoundException>(() => header.Caption);
        Assert.Throws<KeyNotFoundException>(() => header.RunButton);

        using var ui = test.Ui(); ui.Update();
        var titleBar = test.Frame.DefaultTitleBar!;
        var menu = header.Menu; var caption = header.Caption;
        var run = header.RunButton; var pause = header.PauseButton; var stop = header.StopButton;
        var menuRun = menu.Groups.Single(group => group.Id == "simulation").Actions.Single(action => action.Id == "simulation.run").Command;
        var documentTitle = caption.Value;
        Assert.EndsWith(" · room.aetherscene", documentTitle);
        Assert.False(run.IsEnabled); Assert.False(menuRun.CanExecute);

        titleBar.SetHeader(null);
        Assert.False(header.IsAttached); Assert.Null(titleBar.HeaderContent);
        test.Owner.Run(DocumentCommand.Close); test.Documents.Refresh();
        test.Refresh(SessionState.Stopped, candidate: true); ui.Update();
        Assert.True(test.Model.CanRun);
        Assert.Equal("TrueMoon Aether Editor · room Мир 🛰️", header.DataContext!.Caption);
        Assert.Equal(documentTitle, caption.Value); Assert.False(run.IsEnabled);

        titleBar.SetHeader(header); ui.Update();
        Assert.True(header.IsAttached);
        Assert.Same(menu, header.Menu); Assert.Same(caption, header.Caption);
        Assert.Same(run, header.RunButton); Assert.Same(pause, header.PauseButton); Assert.Same(stop, header.StopButton);
        Assert.Equal("TrueMoon Aether Editor · room Мир 🛰️", caption.Value);
        Assert.True(run.IsEnabled); Assert.False(pause.IsEnabled); Assert.False(stop.IsEnabled);
        Assert.Same(header.DataContext!.RunCommand, menuRun); Assert.True(menuRun.CanExecute);
        DocumentUiFixture.Click(ui, run); DocumentUiFixture.Wait(test.Commands.Pending);
        Assert.Equal(new[] { EditorCommand.Start, EditorCommand.Play }, test.RuntimeCalls.ToArray());
    }

    [Fact]
    public void PendingModelRefreshFollowsWindowAcrossAttachment()
    {
        using var test = new HeaderFixture();
        var header = test.Header.DataContext!;
        var notifications = 0;
        header.DocumentCommands[DocumentCommand.Save].CanExecuteChanged += () => notifications++;
        test.Owner.Run(DocumentCommand.Open, "room.aetherscene");
        test.Documents.Refresh();
        var panel = new Panel();
        using var ui = DocumentUiFixture.Ui(panel);
        panel.Add(test.Frame);
        panel.Items.Remove(test.Frame);
        ui.Update();
        Assert.Equal(0, notifications);
        panel.Add(test.Frame);
        ui.Update();
        Assert.Equal(1, notifications);
        Assert.EndsWith(" · room.aetherscene", header.Caption);
    }

    [Fact]
    public void ViewDisposal_ReleasesSubscriptionsAndControlsWhileBorrowedModelsRemainUsable()
    {
        using var test = new HeaderFixture(); var ui = test.Ui(); ui.Update();
        var changes = 0; test.Header.DataContext!.RunCommand.CanExecuteChanged += () => changes++;
        var run = test.Header.RunButton; ui.Dispose(); Assert.True(test.Header.IsDisposed); Assert.True(run.IsDisposed);
        test.Refresh(SessionState.Stopped, candidate: true);
        Assert.True(test.Model.CanRun); Assert.False(run.IsEnabled); Assert.Equal(0, changes);
        test.Documents.PathDraft = "still usable.aetherscene";
        Assert.Equal("still usable.aetherscene", test.Documents.PathDraft); Assert.False(test.Owner.Commands.Read().Closed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StyleFailure_DisposesDraftButLeavesUnpublishedHeaderAndBorrowedModelsCallerOwned(bool cleanupFailure)
    {
        using var owner = new DocumentUiFixture(); using var documents = new EditorDocumentViewModel(owner.Commands);
        using var preview = new EditorPreview((scene, _) => Task.FromResult(EditingFixture.Receipt(scene)), () => Task.CompletedTask);
        using var transform = new EditorTransformViewModel(owner.Commands, preview);
        var commands = new EditorCommands((_, _) => Task.CompletedTask, CancellationToken.None);
        var workspace = new EditorWorkspace(EditorScene.Demo());
        var simulation = new EditorSimulation(workspace, commands, documents.Service, transform.Editing, null);
        var panel = new Panel();
        var overlays = new OverlayHost(panel);
        using var ui = DocumentUiFixture.Ui(overlays);
        var failure = new IOException("header style failed"); var cleanup = new IOException("header cleanup failed");
        var resource = new Resource(cleanupFailure ? cleanup : null);
        Element[] draft = [];
        var style = new FailingStyle(view => draft = DocumentUiFixture.Tree(view).Skip(1).ToArray(), failure);
        var unpublished = HeaderFixture.CreateHeader(simulation, documents.Service, transform.Editing, new(panel, "Editor", () => { }), style);
        unpublished.Own(resource);

        Assert.Same(failure, Record.Exception(() => panel.Add(unpublished)));
        Assert.Empty(panel.Children); Assert.Null(unpublished.Parent);
        Assert.False(unpublished.IsAttached); Assert.False(unpublished.IsDisposed);
        Assert.Contains(draft, element => element is MenuBar);
        Assert.Contains(draft, element => element is IconButton);
        Assert.All(draft, element => Assert.True(element.IsDisposed));
        Assert.Equal(0, resource.Disposals);

        var error = Record.Exception(unpublished.Dispose);
        if (cleanupFailure) Assert.Same(cleanup, error);
        else Assert.Null(error);
        Assert.True(unpublished.IsDisposed); Assert.Equal(1, resource.Disposals);
        Assert.False(overlays.IsDisposed); Assert.True(overlays.IsAttached);
        workspace.Select("green-cube"); documents.PathDraft = "next.aetherscene"; transform.Refresh(null);
        Assert.Equal("green-cube", workspace.SelectedId); Assert.False(owner.Commands.Read().Closed);
    }

    [Fact]
    public void BoundMenuUpdatesGroupsWithoutReplacingTheBarOrHeadingControls()
    {
        using var fixture = new HeaderFixture();
        using var model = new DynamicMenuModel(fixture.Header.DataContext!);
        var panel = new Panel();
        var overlays = new OverlayHost(panel);
        var header = ViewCreation.Prepare(new EditorHeaderView(model), new EditorHeaderViewStyle());
        panel.Add(header);
        using var ui = DocumentUiFixture.Ui(overlays);
        ui.Update();
        var menu = header.Menu;
        var fileHeading = menu.Headings["file"];
        var viewHeading = menu.Headings["view"];
        menu.OpenGroup("file", ui);
        ui.Update();
        Assert.Same(menu, overlays.PopupOwner);
        var popup = Assert.IsAssignableFrom<Element>(overlays.Popup);
        var focus = ui.FocusedElement;
        int executions = 0;
        var action = new MenuAction("test.action", "Новая команда", new DelegateUiCommand(() => executions++));

        ReplaceGroup("view", [action]);
        ui.Update();
        Assert.Same(popup, overlays.Popup);
        Assert.Same(focus, ui.FocusedElement);

        ReplaceGroup("file", [action]);
        ui.Update();
        Assert.Same(menu, header.Menu);
        Assert.Same(fileHeading, menu.Headings["file"]);
        Assert.Same(viewHeading, menu.Headings["view"]);
        Assert.True(popup.IsDisposed);
        Assert.Null(overlays.Popup);
        Assert.Same(menu.MoreButton, ui.FocusedElement);

        menu.OpenGroup("file", ui);
        var row = Assert.IsType<MenuItem>(Assert.Single(overlays.Popup!.Children));
        Assert.Same(action.Command, row.Command);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter));
        ui.HandleInput(new(InputKind.KeyUp, Key: UiKey.Enter));
        Assert.Equal(1, executions);

        void ReplaceGroup(string id, IReadOnlyList<MenuAction> actions) => model.MenuGroups = model.MenuGroups
            .Select(group => group.Id == id ? new MenuGroup(group.Id, group.Label, actions) : group).ToArray();
    }

    [Fact]
    public void VisibleCommandTooltipTracksAvailabilityUnderStationaryPointer()
    {
        using var test = new HeaderFixture();
        using var ui = test.Ui();
        Settle(ui);
        var button = test.Header.PauseButton;
        Assert.False(button.IsEnabled);
        ui.Focus(test.Header.Menu.MoreButton);
        ui.HandleInput(new(InputKind.PointerMove, button.Bounds.X + 3, button.Bounds.Y + 3));
        test.Clock.Advance(500); Settle(ui);
        var label = Assert.IsType<Text>(Assert.IsType<Border>(VisibleTooltip(ui)).Child);
        Assert.Equal(button.Tooltip + " · сейчас недоступно", label.Value);
        test.Refresh(SessionState.Playing, candidate: true); Settle(ui);
        Assert.True(button.IsEnabled);
        Assert.Same(label, Assert.IsType<Border>(VisibleTooltip(ui)).Child);
        Assert.Equal(button.Tooltip, label.Value);
        Assert.Same(test.Header.Menu.MoreButton, ui.FocusedElement);
    }

    [Fact]
    public void ReplacingDataContextSwitchesMenuCommandsAndShortcutsAndReleasesSubscriptions()
    {
        using var first = new HeaderFixture();
        using var second = new HeaderFixture();
        first.Refresh(SessionState.Stopped, candidate: true);
        second.Refresh(SessionState.Stopped, candidate: true);
        using var original = new DynamicMenuModel(first.Header.DataContext!, "Original");
        using var replacement = new DynamicMenuModel(second.Header.DataContext!, "Replacement")
        {
            CaptionDescriptionOverride = "Full replacement caption",
            RunAction = second.Header.DataContext!.Run with { Icon = UiSymbol.Restore, Description = "Run replacement" }
        };
        var panel = new Panel();
        var overlays = new OverlayHost(panel);
        var header = ViewCreation.Prepare(new EditorHeaderView(original), new EditorHeaderViewStyle());
        panel.Add(header);
        using var ui = DocumentUiFixture.Ui(overlays);
        ui.SetTheme(Theme.Dark);
        ui.Update();
        var menu = header.Menu;
        var heading = menu.Headings["simulation"];
        var run = header.RunButton;
        var open = header.OpenButton!;
        menu.OpenGroup("simulation", ui);
        ui.Update();
        var oldPopup = overlays.Popup!;
        Assert.NotNull(ui.FocusedElement);
        Assert.Equal("Original", header.Caption.Value);
        Assert.True(original.PresentationSubscribers > 0);

        header.DataContext = replacement;
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter));
        ui.HandleInput(new(InputKind.KeyUp, Key: UiKey.Enter));
        Assert.Empty(first.RuntimeCalls);
        Assert.Empty(second.RuntimeCalls);
        Assert.Equal(0, original.PresentationSubscribers);

        ui.Update();
        Assert.True(oldPopup.IsDisposed);
        Assert.Null(overlays.Popup);
        Assert.Same(menu.MoreButton, ui.FocusedElement);
        Assert.Equal("Replacement", header.Caption.Value);
        Assert.Equal("Full replacement caption", header.Caption.AccessibleName);
        Assert.Equal("Full replacement caption", header.Caption.Tooltip);
        Assert.Equal(UiSymbol.Restore, run.Symbol);
        Assert.Equal("Run replacement", run.AccessibleName);
        Assert.Equal(replacement.RunAction.Hint, run.Tooltip);
        Assert.Equal(replacement.RunAction.Hint + " · сейчас недоступно", run.DisabledTooltip);
        Assert.Same(menu, header.Menu);
        Assert.Same(heading, menu.Headings["simulation"]);
        Assert.Same(run, header.RunButton);
        Assert.Same(open, header.OpenButton);
        var file = menu.Groups.Single(group => group.Id == "file");
        Assert.Same(replacement.DocumentCommands[DocumentCommand.Open],
            file.Actions.Single(action => action.Id == "document.Open").Command);
        menu.OpenGroup("simulation", ui);
        Assert.Same(replacement.RunCommand, overlays.Popup!.Children.OfType<MenuItem>()
            .Single(row => row.ActionId == "simulation.run").Command);
        menu.CloseMenu();
        DocumentUiFixture.Click(ui, run);
        DocumentUiFixture.Wait(second.Commands.Pending);
        Assert.Equal(new[] { EditorCommand.Start, EditorCommand.Play }, second.RuntimeCalls.ToArray());
        Assert.Empty(first.RuntimeCalls);

        DocumentUiFixture.Click(ui, open);
        Assert.Equal(DocumentCommand.Open, second.Documents.PathRequest);
        Assert.Null(first.Documents.PathRequest);
        second.Documents.PathDraft = "room.aetherscene";
        second.Documents.ConfirmPath();
        second.Owner.Complete();
        second.Documents.Refresh();
        ui.Focus(menu.MoreButton);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.S, Control: true, Shift: true));
        Assert.Equal(DocumentCommand.SaveAs, second.Documents.PathRequest);
        Assert.Null(first.Documents.PathRequest);

        header.DataContext = null;
        ui.Update();
        Assert.Equal("", header.Caption.Value);
        Assert.Equal("", header.Caption.AccessibleName);
        Assert.Equal("", header.Caption.Tooltip);
        Assert.Empty(menu.Groups);
        Assert.False(menu.MoreButton.IsEnabled);
        Assert.All(new[] { run, header.PauseButton, header.StopButton, open, header.SaveButton!, header.UndoButton!, header.RedoButton! }, button =>
        {
            Assert.False(button.IsEnabled);
            Assert.Equal("", button.AccessibleName);
            Assert.Equal("", button.Tooltip);
            Assert.Null(button.DisabledTooltip);
        });
        Assert.False(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.S, Control: true)).Handled);
        Assert.Equal(0, replacement.PresentationSubscribers);

        header.DataContext = replacement;
        ui.Update();
        Assert.True(panel.Items.Remove(header));
        Assert.Equal(0, replacement.PresentationSubscribers);
        panel.Add(header);
        ui.Update();
        Assert.True(replacement.PresentationSubscribers > 0);
        ui.Dispose();
        Assert.Equal(0, replacement.PresentationSubscribers);
        header.Dispose();
        Assert.Equal(0, replacement.PresentationSubscribers);
    }

    private sealed class DynamicMenuModel(IEditorHeaderViewModel source, string? caption = null) : IEditorHeaderViewModel
    {
        private IReadOnlyList<MenuGroup> _groups = source.MenuGroups;
        public event PropertyChangedEventHandler? PropertyChanged;
        public int PresentationSubscribers => PropertyChanged?.GetInvocationList().Length ?? 0;
        public IReadOnlyList<MenuGroup> MenuGroups
        {
            get => _groups;
            set { _groups = value; PropertyChanged?.Invoke(this, new(nameof(MenuGroups))); }
        }
        public string Caption => caption ?? source.Caption;
        public string? CaptionDescriptionOverride { get; init; }
        public string CaptionDescription => CaptionDescriptionOverride ?? caption ?? source.CaptionDescription;
        public IUiCommand RunCommand => source.RunCommand;
        public IReadOnlyDictionary<EditorCommand, IUiCommand> RuntimeCommands => source.RuntimeCommands;
        public IReadOnlyDictionary<DocumentCommand, IUiCommand> DocumentCommands => source.DocumentCommands;
        public EditorUiAction RunAction { get; init; } = source.Run;
        public EditorUiAction SaveAction { get; init; } = source.Save;
        EditorUiAction IEditorHeaderViewModel.Run => RunAction;
        EditorUiAction IEditorHeaderViewModel.Pause => source.Pause;
        EditorUiAction IEditorHeaderViewModel.Stop => source.Stop;
        EditorUiAction IEditorHeaderViewModel.Open => source.Open;
        EditorUiAction IEditorHeaderViewModel.Save => SaveAction;
        EditorUiAction IEditorHeaderViewModel.Undo => source.Undo;
        EditorUiAction IEditorHeaderViewModel.Redo => source.Redo;
        bool IEditorHeaderViewModel.TryCancel() => source.TryCancel();
        bool IEditorHeaderViewModel.DispatchDocumentShortcut(DocumentCommand command) => source.DispatchDocumentShortcut(command);
        public IUiCommand ApplyCommand { get; init; } = source.ApplyCommand;
        public void Dispose() { }
    }

    private sealed class FailingStyle(Action<EditorHeaderView> capture, Exception failure) : IViewStyle<EditorHeaderView>
    { public void Configure(IViewStyleBuilder<EditorHeaderView> styles) { styles.Part(view => { capture(view); return view.Caption; }).FontSize(14); throw failure; } }
    private sealed class Resource(Exception? failure) : IDisposable
    { public int Disposals; public void Dispose() { Disposals++; if (failure != null) throw failure; } }
}

internal sealed class HeaderFixture : IDisposable
{
    private static readonly UiResourceCatalog Resources =
        UiResourceCatalog.Create(builder => builder.UseLocalization(EditorUiResources.WindowLocalization));
    /// <summary>The laid-out header width from which the file group joins the strip; the view owns this boundary.</summary>
    internal const float WideHeaderWidth = 368;
    public DocumentUiFixture Owner { get; }
    public EditorDocumentViewModel Documents { get; }
    public EditorTransformViewModel Transform { get; }
    public EditorPreview Preview { get; }
    public EditorCommands Commands { get; }
    public EditorWorkspace Workspace { get; }
    public IEditorSimulation Simulation { get; }
    public EditorViewModel Model { get; }
    public EditorHeaderView Header { get; }
    public OverlayHost Overlays { get; } = new(new Panel());
    public WindowFrame Frame { get; }
    public HeaderClock Clock { get; } = new();
    public ConcurrentQueue<EditorCommand> RuntimeCalls { get; } = new();
    public int CloseRequests { get; private set; }
    public HeaderFixture(bool hasProject = true, bool openDocument = false)
    {
        Owner = new(hasProject); if (openDocument) Owner.Run(DocumentCommand.Open, "room.aetherscene");
        Documents = new(Owner.Commands); Documents.Refresh();
        Preview = new((scene, _) => Task.FromResult(EditingFixture.Receipt(scene)), () => Task.CompletedTask);
        Transform = new(Owner.Commands, Preview); Transform.Refresh(openDocument ? DocumentData.Child.Value.ToString() : null);
        Commands = new((command, _) => { RuntimeCalls.Enqueue(command); return Task.CompletedTask; }, CancellationToken.None);
        Workspace = new(EditorScene.Demo(), hasProject);
        Simulation = new EditorSimulation(Workspace, Commands, Documents.Service, Transform.Editing, null);
        Model = new(Workspace, Commands, Documents.Service, Transform.Editing, null, null, Simulation);
        if (openDocument)
        {
            Model.Refresh(new(SessionState.Stopped), EditorWorkspaceTests.Status(GameEditorOperation.Idle, false));
            Model.Select(DocumentData.Child.Value.ToString());
        }
        Frame = WindowFrame.CreateDefault("Editor", Overlays);
        var title = Frame.DefaultTitleBar!;
        Header = CreateHeader(Simulation, Documents.Service, Transform.Editing, new(title, "TrueMoon Aether Editor · room Мир 🛰️", () => CloseRequests++));
        title.SetHeader(Header);
    }
    internal static EditorHeaderView CreateHeader(IEditorSimulation simulation, IEditorDocuments documents,
        IEditorDraftCommands draft, EditorHeaderArguments arguments, IViewStyle<EditorHeaderView>? style = null)
    {
        var models = new Factory<IEditorHeaderViewModel, EditorHeaderModelArguments>(args =>
            new EditorHeaderViewModel(simulation, documents, draft, args));
        return new EditorHeaderViewFactory(models, style ?? new EditorHeaderViewStyle()).Create(arguments);
    }

    public void Refresh(SessionState state, bool candidate = false) => Model.Refresh(new(state), EditorWorkspaceTests.Status(GameEditorOperation.Idle, candidate));
    public MenuItem Row(string id) => DocumentUiFixture.Tree(Overlays.Popup!).OfType<MenuItem>().Single(row => row.ActionId == id);
    public IUiSession Ui(int width = 1280, int height = 800, IUiControlFactories? controlFactories = null) =>
        IUiSessionFactory.ForBackendWithResources(new HeaderBackend(), Resources, controlFactories: controlFactories, timeProvider: Clock)
            .Create(Frame, new HeaderTarget(), new(width, height));
    public void Dispose() { Frame.Dispose(); Model.Dispose(); Transform.Dispose(); Documents.Dispose(); Preview.Dispose(); Owner.Dispose(); }
    private sealed class HeaderTarget : UiRenderTarget;
    private sealed class HeaderBackend : IRenderBackend
    {
        public IUiRenderSurface CreateSurface(UiRenderTarget target, UiViewport viewport) => new HeaderSurface();
    }
    private sealed class HeaderSurface : IUiRenderSurface
    {
        public ITextLayoutService TextLayout { get; } = new HeaderTextLayout();
        public void VerifyAvailable() { } public void Resize(UiViewport viewport) { } public void Render(Element root, UiViewport viewport, UiPresenters? presenters = null) { } public void Dispose() { }
    }
    private sealed class HeaderTextLayout : ITextLayoutService
    { public Size Measure(string text, float fontSize, string fontFamily) => new(text.Length * fontSize / 2, fontSize); }
}

internal sealed class HeaderClock : TimeProvider
{
    private long _ticks;
    public override long TimestampFrequency => 1000;
    public override long GetTimestamp() => _ticks;
    public void Advance(long milliseconds) => _ticks += milliseconds;
}
