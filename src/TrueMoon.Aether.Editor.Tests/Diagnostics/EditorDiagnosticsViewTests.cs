using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using System.ComponentModel;
using System.Reflection;
using SkiaSharp;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Diagnostics;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Diagnostics;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Runtime.Semantics;
using TrueMoon.Argentis;
using TrueMoon.Dependencies;
using TrueMoon.Diagnostics;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests.Diagnostics;

public sealed class EditorDiagnosticsViewTests
{
    [Theory]
    [InlineData(EditorDiagnosticMode.Structured, true)]
    [InlineData(EditorDiagnosticMode.StandardOutput, true)]
    [InlineData(EditorDiagnosticMode.Structured, false)]
    public void FollowTracksNewRowsAndPanelHeightWithoutIdleFrames(EditorDiagnosticMode mode, bool follow)
    {
        using var records = new DiagnosticConsoleFixture();
        using var processes = new EditorDiagnosticContextTests.Context();
        using var model = new EditorDiagnosticsViewModel(records, new() { MaximumProcesses = 64 }, new(), processes, processes)
            { IsOpen = true, Mode = mode, FollowTail = follow };
        records.Add(Enumerable.Range(1, 40).Select(i => DiagnosticConsoleFixture.Record(i, $"Event {i}")).ToArray());
        var rows = Enumerable.Range(1, 40).Select(i => EditorDiagnosticContextTests.Context.Process($"p{i}", "out", "err")).ToList();
        processes.Batch = new(true, true, rows.ToArray());
        model.Refresh();
        var view = new EditorDiagnosticsView(model, new EditorDiagnosticsViewStyle()) { Height = 360 };
        using var ui = IUiSessionFactory.Attach(view, new Surface(), new(1280, 720));
        var diagnostics = ui.EnableDiagnostics();
        ui.Update();
        var scroll = view.Scroll;
        var oldExtent = scroll.Extent;
        var oldHeight = scroll.ViewportHeight;
        Assert.True(scroll.Extent - oldHeight > 40);
        scroll.Offset = 40;
        ui.Update();
        records.Add(DiagnosticConsoleFixture.Record(41, "Added event"));
        rows.Add(EditorDiagnosticContextTests.Context.Process("p41", "new", ""));
        processes.Batch = new(true, true, rows.ToArray());
        model.Refresh();
        ui.Update();
        Assert.True(scroll.Extent > oldExtent);
        AssertPositionAndIdle();

        scroll.Offset = 40;
        ui.Update();
        Assert.Equal(40, scroll.Offset);
        view.Height = 300;
        ui.Update();
        Assert.True(scroll.ViewportHeight < oldHeight);
        Assert.Equal(720, ui.Viewport.Height);
        AssertPositionAndIdle();

        void AssertPositionAndIdle()
        {
            var expected = !follow ? 40 : mode == EditorDiagnosticMode.Structured ? scroll.Extent - scroll.ViewportHeight : 0;
            Assert.Equal(expected, scroll.Offset);
            var renders = diagnostics.Snapshot.Render.Completed;
            Assert.False(ui.NeedsUpdate);
            Assert.False(ui.Update());
            Assert.Equal(renders, diagnostics.Snapshot.Render.Completed);
        }
    }

    [Fact]
    public void RefreshFilterAndTheme_PreserveControlsFocusSelectionAndPausedScroll()
    {
        using var source = new DiagnosticConsoleFixture(); source.Add(Enumerable.Range(1, 100).Select(i => DiagnosticConsoleFixture.Record(i, "event " + i)).ToArray());
        using var model = source.Model(new() { RecordsPerRefresh = 128 }); model.IsOpen = true; model.FollowTail = false; model.Refresh();
        using var view = new EditorDiagnosticsView(model, new EditorDiagnosticsViewStyle());
        using var ui = IUiSessionFactory.Attach(view, new Surface(), new(1280, 360)); ui.Update();
        var tree = view.Events; var detail = view.Details; view.Events.Select("2"); ui.Update(); detail.Select(2, 8); view.Scroll.Offset = 100; ui.Update();
        Assert.Equal(new Thickness(4, 2, 4, 2), view.Search.Padding); Assert.Equal(12f, tree.FontSize);
        ui.Focus(view.Search); var oldText = detail.SelectedText;
        Assert.NotEmpty(oldText);
        source.Add(DiagnosticConsoleFixture.Record(101, "new row")); model.Refresh(); ui.Update();
        Assert.Same(tree, view.Events); Assert.Same(detail, view.Details); Assert.Equal("2", model.SelectedId);
        Assert.Equal(oldText, detail.SelectedText); Assert.Equal(100, view.Scroll.Offset); Assert.True(view.Search.IsFocused);
        model.Search = "absent"; ui.Update(); Assert.Empty(tree.Items); Assert.Equal("2", model.SelectedId); Assert.Equal(oldText, detail.SelectedText);
        model.Search = ""; ui.Update(); Assert.Equal("2", tree.SelectedId);
        var offset = view.Scroll.Offset; view.ApplyTheme(Theme.Light); ui.Update();
        Assert.Equal(oldText, detail.SelectedText); Assert.Equal(offset, view.Scroll.Offset); Assert.True(view.Search.IsFocused);
        Assert.Same(view, new SemanticUiInput(ui).Control("editor.diagnostics"));
    }

    [Fact]
    public void PausedScroll_SurvivesSameModeModelReplacementAndNewRows()
    {
        using var previousSource = new DiagnosticConsoleFixture();
        using var nextSource = new DiagnosticConsoleFixture();
        previousSource.Add(Enumerable.Range(1, 40).Select(i => DiagnosticConsoleFixture.Record(i, $"Old event {i}")).ToArray());
        nextSource.Add(Enumerable.Range(101, 40).Select(i => DiagnosticConsoleFixture.Record(i, $"New event {i}")).ToArray());
        using var previous = previousSource.Model();
        using var next = nextSource.Model();
        previous.IsOpen = next.IsOpen = true;
        previous.FollowTail = next.FollowTail = false;
        previous.Refresh();
        next.Refresh();
        var view = new EditorDiagnosticsView(previous, new EditorDiagnosticsViewStyle());
        using var ui = IUiSessionFactory.Attach(view, new Surface(), new(1280, 360));
        ui.Update();
        var scroll = view.Scroll;
        Assert.True(scroll.Extent - scroll.ViewportHeight > 100);
        scroll.Offset = 100;
        ui.Update();

        previous.Mode = EditorDiagnosticMode.Health;
        view.DataContext = next;
        ui.Update();
        Assert.Same(scroll, view.Scroll);
        Assert.Equal("Structured", view.Mode.Value);
        Assert.Equal(100, scroll.Offset);
        Assert.Contains(view.Events.Items, item => item.Id == "101");

        nextSource.Add(DiagnosticConsoleFixture.Record(141, "New row while paused"));
        next.Refresh();
        ui.Update();
        Assert.Contains(view.Events.Items, item => item.Id == "141");
        Assert.Equal(100, scroll.Offset);
        Assert.False(ui.Update());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CopyGesture_UsesFocusedDiagnosticsControlAndLeavesOutsideInputUnhandled(bool shift)
    {
        using var source = new DiagnosticConsoleFixture();
        source.Add(DiagnosticConsoleFixture.Record(1, "first event"), DiagnosticConsoleFixture.Record(2, "selected event"));
        using var model = source.Model();
        model.IsOpen = true;
        model.Refresh();
        var console = new EditorDiagnosticsView(model, new EditorDiagnosticsViewStyle());
        const string outsideId = "outside.copy-test";
        var outside = new Button("Outside") { SemanticId = outsideId };
        var clipboard = new Clipboard();
        using var ui = IUiSessionFactory.Attach(new VStack().WithChildren(console, outside), new Surface(), new(1280, 420), clipboard);
        var input = new SemanticUiInput(ui);
        var copy = new UiInput(InputKind.KeyDown, Key: UiKey.C, Control: true, Shift: shift);
        const string eventsId = "editor.diagnostics.events", detailsId = "editor.diagnostics.details";

        ui.Focus(input.Control(eventsId));
        input.Send(eventsId, new(InputKind.KeyDown, Key: UiKey.End));
        Assert.Equal("2", model.SelectedId);
        Assert.Contains("selected event", model.Details);
        input.Send(eventsId, copy);
        Assert.Equal(model.Details, clipboard.Text);

        var details = Assert.IsType<RichTextEditor>(input.Control(detailsId));
        ui.Focus(details);
        details.Select(0, 5);
        var selection = details.SelectedText;
        Assert.NotEmpty(selection);
        Assert.NotEqual(model.Details, selection);
        input.Send(detailsId, copy);
        Assert.Equal(selection, clipboard.Text);

        ui.Focus(outside);
        input.Send(outsideId, copy, handled: false);
        Assert.Equal(selection, clipboard.Text);
        Assert.True(input.IsFocused(outsideId));
    }

    [Fact]
    public void CopyFollowAndReopen_UseRetainedModelAndDisposeOnlyOwnedControls()
    {
        using var source = new DiagnosticConsoleFixture(); source.Add(Enumerable.Range(1, 100).Select(i => DiagnosticConsoleFixture.Record(i, "event " + i)).ToArray());
        using var model = source.Model(new() { RecordsPerRefresh = 128 }); model.IsOpen = true; model.Refresh();
        var clipboard = new Clipboard(); var first = new EditorDiagnosticsView(model, new EditorDiagnosticsViewStyle());
        TreeView firstEvents;
        using (var ui = IUiSessionFactory.Attach(first, new Surface(), new(1280, 360), clipboard))
        {
            firstEvents = first.Events;
            var copy = new UiInput(InputKind.KeyDown, Key: UiKey.C, Control: true);
            ui.Update(); Assert.True(first.Scroll.Offset > 0);
            first.Events.Select("2"); ui.Focus(first.Events);
            Assert.True(ui.HandleInput(copy).Handled);
            Assert.Equal(model.Details, clipboard.Text);
            source.Add(DiagnosticConsoleFixture.Record(101, "event 101")); model.Refresh(); ui.Update();
            Assert.Same(firstEvents, ui.FocusedElement);
            Assert.Equal("2", firstEvents.SelectedId);
            Assert.Equal("2", model.SelectedId);
            Assert.Equal("101", firstEvents.Items[^1].Id);
            Assert.Equal(first.Scroll.Extent - first.Scroll.ChildClipBounds.Height, first.Scroll.Offset);
            Assert.False(ui.NeedsUpdate);

            ui.Focus(first.Search);
            clipboard.Text = "keep clipboard";
            ui.HandleInput(copy);
            Assert.Equal("keep clipboard", clipboard.Text);

            ui.Focus(first.Details);
            first.Details.Select(0, 5);
            var selection = first.Details.SelectedText;
            Assert.NotEmpty(selection);
            Assert.NotEqual(model.Details, selection);
            Assert.True(ui.HandleInput(copy).Handled);
            Assert.Equal(selection, clipboard.Text);

            var beforeResize = first.Scroll.Offset;
            ui.Resize(new(1280, 300)); ui.Update();
            Assert.Equal(first.Scroll.Extent - first.Scroll.ChildClipBounds.Height, first.Scroll.Offset);
            Assert.True(first.Scroll.Offset > beforeResize);
            model.IsOpen = false;
            ui.Update();
            Assert.False(first.IsVisible);
            source.Add(DiagnosticConsoleFixture.Record(102, "while closed"));
            model.Refresh();
            ui.Update();
            Assert.Equal(102, model.Rows.Count);
            Assert.Equal(101, firstEvents.Items.Count);
            model.IsOpen = true;
            ui.Update();
            Assert.True(first.IsVisible);
            Assert.Equal("102", firstEvents.Items[^1].Id);
            Assert.Equal("2", firstEvents.SelectedId);
        }
        Assert.True(first.IsDisposed); Assert.True(firstEvents.IsDisposed); Assert.Equal(0, source.Disposals);
        var reads = source.Reads; source.Add(DiagnosticConsoleFixture.Record(103)); model.Refresh(); Assert.Equal(reads + 1, source.Reads);
        using var reopened = new EditorDiagnosticsView(model, new EditorDiagnosticsViewStyle()); using var again = IUiSessionFactory.Attach(reopened, new Surface(), new(1280, 360)); again.Update();
        Assert.Equal(103, reopened.Events.Items.Count); Assert.Equal("2", reopened.Events.SelectedId); Assert.Equal(0, source.Disposals);
    }

    [Fact]
    public void ModelSubscription_DetachesResynchronizesAndRejectsOldConsoleNotifications()
    {
        using var source = new DiagnosticConsoleFixture();
        source.Add(Enumerable.Range(1, 100).Select(i => DiagnosticConsoleFixture.Record(i, "event " + i)).ToArray());
        using var model = source.Model(new() { RecordsPerRefresh = 128 });
        model.IsOpen = true;
        model.FollowTail = false;
        model.Refresh();
        var view = new EditorDiagnosticsView(model, new EditorDiagnosticsViewStyle());
        var firstRoot = new Panel().WithChildren(view);
        using var first = IUiSessionFactory.Attach(firstRoot, new Surface(), new(1280, 360));
        first.Update();
        var oldHandlers = Subscribers();
        Assert.NotNull(oldHandlers);
        var attachedCount = oldHandlers.GetInvocationList().Length;

        view.Scroll.Offset = 160;
        first.Update();
        Assert.Equal(160, view.Scroll.Offset);
        model.Mode = EditorDiagnosticMode.Health;
        model.Mode = EditorDiagnosticMode.Structured;
        Assert.True(first.NeedsUpdate);
        Assert.True(firstRoot.Items.Remove(view));
        Assert.Null(Subscribers());

        source.Add(DiagnosticConsoleFixture.Record(101, "while detached"));
        model.Refresh();
        model.ExportIncludesText = true;
        Assert.Equal(100, view.Events.Items.Count);
        Assert.Equal("Экспорт без текста", view.Export.Value);

        var secondRoot = new Panel().WithChildren(view);
        using var second = IUiSessionFactory.Attach(secondRoot, new Surface(), new(1280, 360));
        second.Update();
        Assert.Equal(attachedCount, Subscribers()!.GetInvocationList().Length);
        Assert.Equal(101, view.Events.Items.Count);
        Assert.Equal("Экспорт с текстом", view.Export.Value);
        Assert.Equal(160, view.Scroll.Offset);

        // Mode notifications would reset the paused scroll if an old handler could reach this view.
        oldHandlers(model, new PropertyChangedEventArgs(nameof(model.Mode)));
        first.Update();
        second.Update();
        Assert.Equal(160, view.Scroll.Offset);

        Assert.True(secondRoot.Items.Remove(view));
        Assert.Null(Subscribers());
        secondRoot.Items.Add(view);
        Assert.Equal(attachedCount, Subscribers()!.GetInvocationList().Length);
        model.Mode = EditorDiagnosticMode.Health;
        second.Update();
        Assert.Equal("Health", view.Mode.Value);
        Assert.Equal(0, view.Scroll.Offset);

        second.Dispose();
        Assert.Null(Subscribers());

        PropertyChangedEventHandler? Subscribers() => (PropertyChangedEventHandler?)typeof(Bindable)
            .GetField(nameof(INotifyPropertyChanged.PropertyChanged), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model);
    }

    [Fact]
    public void DataContextSwap_RetainsFocusedFilterAndClearTargetsCurrentModelAfterReattach()
    {
        using var previousSource = new DiagnosticConsoleFixture();
        using var nextSource = new DiagnosticConsoleFixture();
        previousSource.Add(DiagnosticConsoleFixture.Record(1, "previous"));
        nextSource.Add(DiagnosticConsoleFixture.Record(101, "replacement"));
        using var previous = previousSource.Model();
        using var next = nextSource.Model();
        previous.IsOpen = next.IsOpen = true;
        previous.FollowTail = next.FollowTail = false;
        previous.Refresh();
        next.Refresh();
        var view = new EditorDiagnosticsView(previous, new EditorDiagnosticsViewStyle());
        var root = new Panel().WithChildren(view);
        using var ui = IUiSessionFactory.Attach(root, new Surface(), new(1280, 360));
        ui.Update();
        var input = new SemanticUiInput(ui);
        const string clearId = "editor.diagnostics.clear";
        var search = view.Search;
        var events = view.Events;
        Assert.Same(search, view.GetRequiredPart<TextBox>("Search"));
        Assert.Same(events, view.GetRequiredPart<TreeView>("Events"));
        var clear = Assert.IsType<Button>(input.Control(clearId));
        Assert.Equal("1", Assert.Single(events.Items).Id);
        ui.Focus(search);
        Assert.True(search.IsFocused);

        previous.Mode = EditorDiagnosticMode.Health;
        view.DataContext = next;
        ui.Update();
        Assert.True(search.IsFocused);
        Assert.Equal("Structured", view.Mode.Value);
        ui.HandleInput(new(InputKind.Text, Text: "replacement"));
        ui.Update();
        Assert.Equal("", previous.Search);
        Assert.Equal("replacement", next.Search);
        Assert.Equal("101", Assert.Single(events.Items).Id);
        ui.Focus(events);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Down));
        ui.Update();
        Assert.Equal("101", next.SelectedId);
        Assert.Null(previous.SelectedId);

        Assert.True(root.Items.Remove(view));
        next.Mode = EditorDiagnosticMode.Health;
        root.Items.Add(view);
        ui.Update();
        Assert.Same(events, view.Events);
        Assert.Same(clear, input.Control(clearId));
        input.RejectDisabledClick(clearId);
        next.Mode = EditorDiagnosticMode.Structured;
        Assert.Equal(UiSemanticTargetStatus.Ready, input.Target(clearId));
        Assert.Single(events.Items);
        ui.Focus(clear);
        input.Send(clearId, new(InputKind.KeyDown, Key: UiKey.Enter));
        input.Send(clearId, new(InputKind.KeyUp, Key: UiKey.Enter));
        Assert.Empty(events.Items);
        Assert.Empty(next.Entries);
        Assert.Single(previous.Entries);
        Assert.Single(nextSource.Records);
    }

    [Fact]
    public void ButtonsUseCurrentCommandsAndAvailabilityAfterDataContextSwap()
    {
        using var previousSource = new DiagnosticConsoleFixture();
        using var nextSource = new DiagnosticConsoleFixture();
        previousSource.Add(DiagnosticConsoleFixture.Record(1, "previous"));
        nextSource.Add(DiagnosticConsoleFixture.Record(2, "current", level: DiagnosticLevel.Critical));
        using var previous = previousSource.Model();
        using var next = nextSource.Model();
        previous.IsOpen = next.IsOpen = true;
        next.Mode = EditorDiagnosticMode.Compiler;
        next.MinimumLevel = DiagnosticLevel.Critical;
        previous.Refresh();
        next.Refresh();
        var view = new EditorDiagnosticsView(previous, new EditorDiagnosticsViewStyle());
        using var ui = IUiSessionFactory.Attach(view, new Surface(), new(1280, 360));
        var input = new SemanticUiInput(ui);
        const string mode = "editor.diagnostics.mode", level = "editor.diagnostics.level", group = "editor.diagnostics.group";
        const string clear = "editor.diagnostics.clear", follow = "editor.diagnostics.follow", close = "editor.diagnostics.close";
        string[] structuredCommands = [level, group, clear];

        var levelButton = input.Control(level);
        Assert.All(structuredCommands, id => Assert.Equal(UiSemanticTargetStatus.Ready, input.Target(id)));
        view.DataContext = next;
        Assert.Same(levelButton, input.Control(level));
        Assert.All(structuredCommands, input.RejectDisabledClick);
        Assert.Equal(DiagnosticLevel.Critical, next.MinimumLevel);

        input.Click(mode);
        Assert.Equal(EditorDiagnosticMode.Structured, next.Mode);
        Assert.Equal(EditorDiagnosticMode.Structured, previous.Mode);
        previous.Mode = EditorDiagnosticMode.Health;
        Assert.All(structuredCommands, id => Assert.Equal(UiSemanticTargetStatus.Ready, input.Target(id)));
        input.Click(level);
        Assert.Null(next.MinimumLevel);
        input.Click(level);
        Assert.Equal(DiagnosticLevel.Trace, next.MinimumLevel);
        Assert.Null(previous.MinimumLevel);
        input.Click(group);
        Assert.False(next.GroupRepeats);
        Assert.True(previous.GroupRepeats);
        input.Click(follow);
        Assert.False(next.FollowTail);
        Assert.True(previous.FollowTail);
        Assert.Single(next.Entries);
        input.Click(clear);
        Assert.Empty(next.Entries);
        Assert.Single(previous.Entries);
        input.Click(close);
        Assert.False(next.IsOpen);
        Assert.True(previous.IsOpen);
    }

    [Theory]
    [InlineData(false, 215)]
    [InlineData(true, 360)]
    public void Console_ResizeKeepsEqualColumnsAndClearUsesModeAdmission(bool raster, int narrowHeight)
    {
        using var source = new DiagnosticConsoleFixture();
        source.Add(DiagnosticConsoleFixture.Record(1, "entry"));
        using var model = source.Model();
        model.IsOpen = true;
        model.FollowTail = false;
        model.Refresh();
        var view = new EditorDiagnosticsView(model, new EditorDiagnosticsViewStyle());
        using var ui = raster
            ? IUiSessionFactory.ForBackend(new SkiaRasterRenderBackend()).Create(view, new RasterUiTarget(), new(1280, 360))
            : IUiSessionFactory.Attach(view, new Surface(), new(1280, 360));
        var input = new SemanticUiInput(ui);
        const string clearId = "editor.diagnostics.clear";
        AssertGeometry(1280, 360);
        AssertGeometry(720, narrowHeight);
        Assert.Single(view.Events.Items);

        ui.Resize(new(1280, 360));
        model.Mode = EditorDiagnosticMode.Health;
        input.RejectDisabledClick(clearId);
        model.Mode = EditorDiagnosticMode.Structured;
        input.Click(clearId);
        Assert.Empty(view.Events.Items);
        Assert.Empty(model.Entries);

        void AssertGeometry(int width, int height)
        {
            ui.Resize(new(width, height));
            ui.Update();
            var content = view.Child!.Bounds;
            var left = view.Scroll.Bounds;
            var right = view.Details.Bounds;
            Assert.Equal(content.X, left.X);
            Assert.Equal((content.Width - 8) / 2, left.Width);
            Assert.Equal(left.X + left.Width + 8, right.X);
            Assert.Equal(left.Width, right.Width);
            Assert.Equal(left.Y, right.Y);
            Assert.Equal(left.Height, right.Height);
            Assert.True(left.Height > 0);
            Assert.Equal(view.Summary.Bounds.Y + view.Summary.Bounds.Height, left.Y);
            Assert.Equal(left.Y + left.Height, view.IncludeText.Bounds.Y);

            var bottomPadding = new Thickness(0, 0, 0, 4);
            Assert.All(new[] { view.Actions, view.Search.Parent, view.Session.Parent, view.Summary,
                view.IncludeText.Parent?.Parent, view.ExportStatus.Parent },
                section => Assert.Equal(bottomPadding, Assert.IsAssignableFrom<Element>(section).Padding));
            Assert.Equal(6, view.Actions.Spacing);
            Assert.Equal(28, view.Actions.Height);
            var clear = Assert.IsType<Button>(input.Control(clearId));
            Assert.Equal(26, clear.Height);
            Assert.Equal(new Thickness(6, 2, 6, 2), clear.Padding);
            Assert.Equal(new Thickness(32, 2, 6, 2), view.IncludeText.Padding);
            Assert.Equal(11, view.ExportStatus.FontSize);

            if (!raster) return;
            using var image = ui.SnapshotRasterImage();
            using var pixels = SKBitmap.FromImage(image);
            var y = (int)(right.Y + right.Height / 2);
            var gap = pixels.GetPixel((int)right.X - 4, y);
            var details = pixels.GetPixel((int)(right.X + right.Width * 0.75f), y);
            Assert.NotEqual(gap, details);
        }
    }

    [Fact]
    public void FailedStyle_DisposesUnpublishedContentAndRetainsBorrowedModel()
    {
        using var source = new DiagnosticConsoleFixture(); using var model = source.Model();
        TreeView? tree = null;
        var expected = new IOException("style failed");
        using var draft = new EditorDiagnosticsView(model, new FailingStyle(view => tree = view.Events, expected));
        using var surface = new Surface();
        var error = Assert.Throws<IOException>(() => IUiSessionFactory.Attach(draft, surface, new(1280, 800)));
        Assert.Same(expected, error);
        Assert.False(draft.IsDisposed);
        Assert.False(draft.IsAttached);
        Assert.Null(draft.Child);
        Assert.NotNull(tree); Assert.True(tree.IsDisposed);
        source.Add(DiagnosticConsoleFixture.Record(1)); model.Refresh(); Assert.Single(model.Entries); Assert.Equal(0, source.Disposals);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ShellConsole_PreservesSceneSurfaceAndReservesSpaceAboveFooter(bool overlay)
    {
        const string consoleId = "editor.diagnostics";
        using var source = new DiagnosticConsoleFixture(); using var diagnostics = source.Model();
        using var model = new EditorViewModel(new(EditorScene.Demo()), new((_, _) => Task.CompletedTask, CancellationToken.None));
        using var view = new EditorView(model, new EditorViewStyle(), new()
        {
            CompactHeader = overlay,
            Diagnostics = new(new Factory<EditorDiagnosticsView>(() => new(diagnostics, new EditorDiagnosticsViewStyle())))
        });
        using var ui = IUiSessionFactory.Attach(view, new Surface(), new(1280, 720)); ui.Update();
        var semantic = new SemanticUiInput(ui);
        var console = Assert.IsType<EditorDiagnosticsView>(semantic.Control(consoleId));
        Assert.False(semantic.Node(consoleId).IsVisible);
        var layout = Assert.IsType<EditorLayout>(Assert.Single(view.Child!.Children)); var original = layout.Viewport.Bounds;
        diagnostics.IsOpen = true;
        var consoleNode = semantic.Node(consoleId);
        Assert.True(consoleNode.IsVisible);
        var bounds = consoleNode.Bounds;
        Assert.True(bounds.Height > 100); Assert.Equal(layout.Status.Bounds.Y, bounds.Y + bounds.Height);
        Assert.True(layout.Hierarchy.Bounds.Y + layout.Hierarchy.Bounds.Height <= bounds.Y);
        if (overlay) Assert.Equal(original, layout.Viewport.Bounds);
        else Assert.True(layout.Viewport.Bounds.Y + layout.Viewport.Bounds.Height <= bounds.Y);
        diagnostics.IsOpen = false;
        Assert.False(semantic.Node(consoleId).IsVisible);
        Assert.Equal(original, layout.Viewport.Bounds);
        Assert.Same(console, semantic.Control(consoleId));
        Assert.False(console.IsDisposed);
    }

    private sealed class FailingStyle(Action<EditorDiagnosticsView> capture, Exception error) : IViewStyle<EditorDiagnosticsView>
    {
        public void Configure(IViewStyleBuilder<EditorDiagnosticsView> styles)
        { styles.Part(view => { capture(view); return view.Details; }); throw error; }
    }
    private sealed class Clipboard : IUiClipboard
    { public string? Text; public string? GetText() => Text; public void SetText(string text) => Text = text; }
    internal sealed class Surface : IUiRenderSurface
    {
        public ITextLayoutService TextLayout { get; } = new Layout();
        public void VerifyAvailable() { }
        public void Resize(UiViewport viewport) { }
        public void Render(Element root, UiViewport viewport, UiPresenters? presenters = null) { }
        public void Dispose() { }
    }
    private sealed class Layout : ITextLayoutService, IRichTextLayoutService
    {
        public Size Measure(string text, float fontSize, string fontFamily) => new(text.Length * fontSize / 2, fontSize);
        public IRichTextLayout CreateRichTextLayout(RichTextDocument document, RichTextStyle defaults, float? wrapWidth, RichTextAlignment alignment) => new RichLayout(document.Text);
    }
    private sealed class RichLayout(string text) : IRichTextLayout
    {
        public Size Size => new(400, Math.Max(1, text.Count(character => character == '\n') + 1) * 16);
        public int HitTest(float x, float y) => Math.Clamp((int)(x / 6), 0, text.Length);
        public Rect GetCaretBounds(int index) => new(index * 6, 0, 1, 16);
        public int MoveVertical(int index, int direction, float preferredX) => index;
        public int GetLineBoundary(int index, bool end) => end ? text.Length : 0;
        public void Dispose() { }
    }
}
