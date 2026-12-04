using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Windows;
using System.Globalization;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using Xunit;
using static TrueMoon.ManualTests.AetherEditorHost.UiQaProbe;

namespace TrueMoon.Aether.Editor.Tests;

public sealed class EditorOverlayHeaderTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FluentOverlay_ReleasesHeaderAndStatusPopupsOnDetach(bool fromHeader)
    {
        using var test = new HeaderFixture(openDocument: true);
        using var status = new EditorStatusBarViewModel(test.Workspace, test.Simulation, test.Documents.Service, test.Transform.Editing);
        var editor = new EditorView(test.Model, new EditorViewStyle(), new()
        {
            CompactHeader = true,
            StatusBar = new(new Factory<IEditorStatusBarView>(() =>
                new EditorStatusBarView(status, new EditorStatusBarViewStyle(),
                    new Factory<IEditorStatusPopupView, EditorStatusPopupArguments>(args =>
                        new EditorStatusPopupView(status, new EditorStatusPopupViewStyle(), args)))))
        });
        var body = new ContentControl();
        body.SetContent(editor);
        var frame = WindowFrame.CreateDefault("Editor", body);
        var title = frame.DefaultTitleBar!;
        var header = HeaderFixture.CreateHeader(test.Simulation, test.Documents.Service, test.Transform.Editing,
            new(title, "Editor", static () => { }));
        title.SetHeader(header);
        using var ui = DocumentUiFixture.Ui(frame);
        ui.Update();
        var input = new SemanticUiInput(ui);
        IOverlayHost host = editor.FindOverlays();
        Assert.Same(editor.Child, host);
        Assert.IsType<EditorLayout>(Assert.Single(editor.Child!.Children));

        var first = OpenPopup();
        DismissAndCheckFocus(first);
        var detached = OpenPopup();
        body.SetContent(null);
        Assert.False(host.IsAttached);
        Assert.Null(host.Popup);
        Assert.Null(host.PopupOwner);
        ui.Update();
        Assert.True(detached.IsDisposed);
        Assert.False(editor.IsDisposed);
        Assert.False(header.Menu.IsMenuOpen);
        Assert.Null(ui.FocusedElement);

        body.SetContent(editor);
        ui.Update();
        Assert.Same(host, editor.FindOverlays());
        Assert.True(host.IsAttached);
        var reopened = OpenPopup();
        Assert.NotSame(detached, reopened);
        DismissAndCheckFocus(reopened);

        Element OpenPopup()
        {
            if (fromHeader)
            {
                input.Send(new(InputKind.KeyDown, Key: UiKey.F10));
                input.Send(new(InputKind.KeyDown, Key: UiKey.Down));
                Assert.Same(header.Menu, host.PopupOwner);
                var menu = Assert.IsAssignableFrom<Element>(host.Popup);
                Assert.Contains(menu.Children, child => child is MenuItem);
                return menu;
            }
            input.Click("editor.status.details");
            Assert.Same(editor.FindStatusBar()!.DetailsButton, host.PopupOwner);
            return Assert.IsType<EditorStatusPopupView>(host.Popup);
        }

        void DismissAndCheckFocus(Element popup)
        {
            input.Send(new(InputKind.KeyDown, Key: UiKey.Escape));
            Assert.True(popup.IsDisposed);
            Assert.Null(host.Popup);
            Assert.True(input.IsFocused(fromHeader ? "editor.header.menu.more" : "editor.status.details"));
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void WindowSaveShortcutWritesOnceAndDismissesAnOpenOrExpandedHeaderMenu(bool openMenu, bool expandMenu)
    {
        using var test = new HeaderFixture(openDocument: true);
        var editor = new EditorView(test.Model, new EditorViewStyle(), new()
        {
            CompactHeader = true,
            Documents = new(new Factory<EditorDocumentView>(() => new(test.Documents, new EditorDocumentViewStyle())))
        });
        var frame = WindowFrame.CreateDefault("Editor", editor);
        var title = frame.DefaultTitleBar!;
        var header = HeaderFixture.CreateHeader(test.Simulation, test.Documents.Service, test.Transform.Editing,
            new(title, "Editor", static () => { }));
        title.SetHeader(header);
        using var ui = DocumentUiFixture.Ui(frame);
        ui.Update();
        test.Transform.Fields[0].Value = "42";
        test.Transform.Apply();
        ui.Update();

        if (openMenu)
        {
            header.Menu.OpenGroup("file", ui);
            ui.Update();
            Assert.True(header.Menu.IsMenuOpen);
            Assert.IsType<MenuItem>(ui.FocusedElement);
        }
        else if (expandMenu)
        {
            Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.F10)).Handled);
            ui.Update();
            Assert.True(header.Menu.IsExpanded);
            Assert.Null(editor.FindOverlays().Popup);
            Assert.Same(header.Menu, ui.FocusedElement!.Parent);
            Assert.NotSame(header.Menu.MoreButton, ui.FocusedElement);
        }
        else Assert.Null(ui.FocusedElement);

        Assert.Empty(test.Owner.Store.Writes);
        Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.S, Control: true)).Handled);
        ui.HandleInput(new(InputKind.KeyUp, Key: UiKey.S, Control: true));
        test.Owner.Complete();
        Assert.False(header.Menu.IsMenuOpen);
        Assert.False(header.Menu.IsExpanded);
        Assert.Null(editor.FindOverlays().Popup);
        if (openMenu || expandMenu) Assert.Same(header.Menu.MoreButton, ui.FocusedElement);
        var save = Assert.Single(test.Owner.Store.Writes);
        Assert.Equal(test.Owner.Files.ScenePath, save.Path);
        Assert.Equal(8, save.Document.Revision);
        Assert.False(test.Owner.Document.Read().IsDirty);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void WindowSaveShortcutsUseTheComposedPathModeRegardlessOfHeader(bool compact, bool hasHeader)
    {
        using var test = new HeaderFixture();
        test.Owner.Run(DocumentCommand.New);
        test.Documents.Refresh();
        var editor = new EditorView(test.Model, new EditorViewStyle(), new()
        {
            CompactHeader = compact,
            Documents = new(new Factory<EditorDocumentView>(() => new(test.Documents, new EditorDocumentViewStyle(), compactHeader: compact)))
        });
        var frame = WindowFrame.CreateDefault("Editor", editor);
        if (hasHeader)
        {
            var title = frame.DefaultTitleBar!;
            title.SetHeader(HeaderFixture.CreateHeader(test.Simulation, test.Documents.Service, test.Transform.Editing,
                new(title, "Editor", static () => { })));
        }
        using var ui = DocumentUiFixture.Ui(frame);
        var input = new SemanticUiInput(ui);
        ui.Update();

        CheckSave(DocumentCommand.Save, "first.aetherscene", 0, shift: false);
        CheckSave(DocumentCommand.SaveAs, "copy.aetherscene", 1, shift: true);

        void CheckSave(DocumentCommand command, string file, int previousWrites, bool shift)
        {
            test.Documents.PathDraft = file;
            ui.Update();
            input.Send(new(InputKind.KeyDown, Key: UiKey.S, Control: true, Shift: shift));
            ui.HandleInput(new(InputKind.KeyUp, Key: UiKey.S, Control: true, Shift: shift));

            Assert.Equal(compact ? command : (DocumentCommand?)null, test.Documents.PathRequest);
            if (compact)
            {
                Assert.Equal(previousWrites, test.Owner.Store.Writes.Count);
                Assert.True(input.IsFocused("editor.document.path"));
                input.Click("editor.document.confirm-path");
            }

            test.Owner.Complete();
            test.Documents.Refresh();
            ui.Update();
            Assert.Null(test.Documents.PathRequest);
            Assert.Equal(previousWrites + 1, test.Owner.Store.Writes.Count);
            var path = Path.Combine(test.Owner.Files.Project.ScenesDirectory, file);
            Assert.Equal(path, test.Owner.Store.Writes.Last().Path);
            Assert.Equal(path, test.Owner.Document.Read().Path);
            Assert.False(test.Owner.Document.Read().IsDirty);
        }
    }

    [Fact]
    public void WindowSaveAsAndShiftCloseWorkWithoutFocus()
    {
        using var test = new HeaderFixture(openDocument: true);
        var editor = new EditorView(test.Model, new EditorViewStyle(), new()
        {
            CompactHeader = true,
            Documents = new(new Factory<EditorDocumentView>(() => new(test.Documents, new EditorDocumentViewStyle(), compactHeader: true)))
        });
        using var ui = DocumentUiFixture.Ui(editor);
        var input = new SemanticUiInput(ui);
        ui.Update();

        Assert.Null(ui.FocusedElement);
        input.Send(new(InputKind.KeyDown, Key: UiKey.S, Control: true, Shift: true));
        Assert.Equal(DocumentCommand.SaveAs, test.Documents.PathRequest);
        Assert.True(input.IsFocused("editor.document.path"));
        Assert.Empty(test.Owner.Store.Writes);

        input.Send(new(InputKind.KeyDown, Key: UiKey.Escape));
        Assert.Null(test.Documents.PathRequest);
        Assert.Null(ui.FocusedElement);
        input.Send(new(InputKind.KeyDown, Key: UiKey.W, Control: true, Shift: true));
        test.Owner.Complete();
        Assert.Null(test.Owner.Document.Read().Content);
        Assert.Empty(test.Owner.Store.Writes);
    }

    [Theory]
    [InlineData(UiKey.Y, false)]
    [InlineData(UiKey.Z, true)]
    [InlineData(UiKey.Y, true)]
    public void SceneHistorySkipsAnEmptyTextHistoryAndRunsOnceOutsideTheField(UiKey redoKey, bool shift)
    {
        using var test = new HeaderFixture(openDocument: true);
        var editor = new EditorView(test.Model, new EditorViewStyle(), new()
        {
            Documents = new(new Factory<EditorDocumentView>(() => new(test.Documents, new EditorDocumentViewStyle())))
        });
        using var ui = DocumentUiFixture.Ui(editor);
        var input = new SemanticUiInput(ui);
        ui.Update();
        test.Transform.Fields[0].Value = "42";
        test.Transform.Apply();
        test.Transform.Fields[0].Value = "43";
        test.Transform.Apply();
        var edited = test.Owner.Document.Read().Content!;
        Assert.Equal(2, edited.UndoCount);

        const string pathId = "editor.document.path";
        var path = Assert.IsType<TextBox>(input.Control(pathId));
        Assert.Equal(0, path.UndoLimit);
        var pathDraft = path.Value;
        var undo = new UiInput(InputKind.KeyDown, Key: UiKey.Z, Control: true);
        var redo = new UiInput(InputKind.KeyDown, Key: redoKey, Control: true, Shift: shift);
        input.Click(pathId);
        Assert.True(input.IsFocused(pathId));
        input.Send(pathId, undo, handled: false);
        Assert.Same(edited, test.Owner.Document.Read().Content);

        ui.Focus(editor.Canvas);
        SendSceneShortcut(undo);
        var onceUndone = test.Owner.Document.Read().Content!;
        Assert.Equal((1, 1), (onceUndone.UndoCount, onceUndone.RedoCount));

        input.Click(pathId);
        input.Send(pathId, redo, handled: false);
        Assert.Same(onceUndone, test.Owner.Document.Read().Content);
        Assert.Equal(pathDraft, path.Value);
        Assert.True(input.IsFocused(pathId));

        ui.Focus(editor.Canvas);
        SendSceneShortcut(undo);
        var twiceUndone = test.Owner.Document.Read().Content!;
        Assert.Equal((0, 2), (twiceUndone.UndoCount, twiceUndone.RedoCount));
        SendSceneShortcut(redo);
        var onceRedone = test.Owner.Document.Read().Content!;
        Assert.Equal((1, 1), (onceRedone.UndoCount, onceRedone.RedoCount));

        void SendSceneShortcut(UiInput key)
        {
            input.Send(key);
            input.Send(key with { Kind = InputKind.KeyUp }, handled: false);
        }
    }

    [Fact]
    public void WindowSaveShortcutConfirmsPendingCloseForTheEditorsDocumentDespiteADifferentHeaderModel()
    {
        using var previous = new HeaderFixture(openDocument: true);
        using var current = new HeaderFixture();
        current.Owner.Run(DocumentCommand.New);
        current.Documents.Refresh();
        current.Documents.PathDraft = "ordinary-draft.aetherscene";
        current.Documents.SavePathDraft = "dialog-save.aetherscene";
        var original = current.Owner.Document.Read().Content!.Document;
        var editor = new EditorView(current.Model, new EditorViewStyle(), new()
        {
            CompactHeader = true,
            Documents = new(new Factory<EditorDocumentView>(() => new(current.Documents, new EditorDocumentViewStyle(), compactHeader: true)))
        });
        var frame = WindowFrame.CreateDefault("Editor", editor);
        var title = frame.DefaultTitleBar!;
        var header = HeaderFixture.CreateHeader(previous.Simulation, previous.Documents.Service, previous.Transform.Editing,
            new(title, "Editor", static () => { }));
        title.SetHeader(header);
        using var ui = DocumentUiFixture.Ui(frame);
        ui.Update();

        current.Owner.BeginTransition("close");
        current.Owner.Decision();
        current.Documents.Refresh();
        ui.Update();
        Assert.Same(editor.FindDocuments()!.CancelChoice, ui.FocusedElement);
        Assert.Empty(current.Owner.Store.Writes);

        Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.S, Control: true)).Handled);
        ui.HandleInput(new(InputKind.KeyUp, Key: UiKey.S, Control: true));
        current.Owner.Complete();
        current.Documents.Refresh();
        ui.Update();

        var save = Assert.Single(current.Owner.Store.Writes);
        Assert.Same(original, save.Document);
        Assert.Equal(Path.Combine(current.Owner.Files.Project.ScenesDirectory, "dialog-save.aetherscene"), save.Path);
        Assert.Empty(previous.Owner.Store.Writes);
        Assert.Null(current.Owner.Document.Read().Content);
        Assert.False(current.Documents.AwaitingDecision);
        Assert.Equal("ordinary-draft.aetherscene", current.Documents.PathDraft);
    }

    [Fact]
    public void ToolbarButtons_FillOverlayTitleBarHeight()
    {
        using var test = new HeaderFixture();
        test.Frame.TitleBarOverContent = true;
        using var ui = test.Ui(); ui.Update();

        var header = test.Header;
        var title = test.Frame.DefaultTitleBar!;
        IconButton[] commands = [header.OpenButton, header.SaveButton, header.UndoButton, header.RedoButton,
            header.RunButton, header.PauseButton, header.StopButton];
        IconButton[] windowActions = [title.MinimizeButton, title.MaximizeButton, title.CloseButton];
        Assert.Equal(test.Frame.Bounds.Y + test.Frame.BorderWidth, title.Bounds.Y);
        Assert.All(commands.Concat(windowActions), button =>
        {
            Assert.Equal(title.Bounds.Y, button.Bounds.Y);
            Assert.Equal(title.Bounds.Height, button.Bounds.Height);
            Assert.True(button.RevealOnInteraction);
            Assert.Equal(Color.Transparent, button.Background);
            Assert.Equal(0, button.CornerRadius);
        });
        Assert.Equal(0, header.Menu.MoreButton.CornerRadius);
        Assert.All(header.Menu.Headings.Values, button => Assert.Equal(0, button.CornerRadius));
        Assert.All(commands, button => Assert.Equal(32, button.Bounds.Width));
        Assert.All(windowActions, button => Assert.Equal(title.Bounds.Height, button.Bounds.Width));
    }

    [Fact]
    public void Caption_ShowsSceneAndDirtyMarkerWhileRetainingTheSameControlAndBaseProjectTitle()
    {
        using var test = new HeaderFixture(openDocument: true); test.Frame.TitleBarOverContent = true;
        using var ui = test.Ui(); ui.Update();
        var caption = test.Header.Caption; var baseTitle = "TrueMoon Aether Editor · room Мир 🛰️";
        Assert.Equal(baseTitle + " · room.aetherscene", caption.Value);
        Assert.Contains(test.Owner.Files.ScenePath, caption.AccessibleName);
        test.Transform.Fields[0].Value = "42"; test.Transform.Apply(); test.Documents.Refresh(); ui.Update();
        Assert.Same(caption, test.Header.Caption); Assert.Equal(baseTitle + " · room.aetherscene *", caption.Value);
        test.Documents.Request(DocumentCommand.Save); test.Owner.Complete(); test.Documents.Refresh(); ui.Update();
        Assert.Equal(baseTitle + " · room.aetherscene", caption.Value); Assert.DoesNotContain("*", caption.Value);
        ui.SetTheme(Theme.Light); ui.Update(); Assert.Same(caption, test.Header.Caption);
        test.Documents.Request(DocumentCommand.Close); test.Owner.Complete(); test.Documents.Refresh(); ui.Update();
        Assert.Equal(baseTitle, caption.Value); Assert.Same(caption, test.Header.Caption);
        Assert.Contains(test.Owner.Files.Project.ScenesDirectory, caption.AccessibleName);
    }

    [Fact]
    public void CaptionHover_ShowsFullPathAfterDelayBelowHeaderWithoutChangingContentOrStealingFocus()
    {
        using var test = new HeaderFixture(openDocument: true); test.Frame.TitleBarOverContent = true;
        using var ui = test.Ui(); ui.Update(); ui.Focus(test.Header.Menu.MoreButton);
        var body = test.Frame.Content.Bounds; var caption = test.Header.Caption.Bounds;
        ui.HandleInput(new(InputKind.PointerMove, caption.X + caption.Width / 2, caption.Y + caption.Height / 2));
        test.Clock.Advance(499); ui.Update(); Assert.Null(VisibleTooltip(ui));
        test.Clock.Advance(1); ui.Update();
        var popup = Assert.IsType<Border>(VisibleTooltip(ui));
        Assert.Null(test.Overlays.Popup); Assert.True(test.Header.Menu.MoreButton.IsFocused);
        Assert.Contains(test.Owner.Files.ScenePath, string.Join("\n", DocumentUiFixture.Tree(popup).OfType<Text>().Select(text => text.Value)));
        Assert.True(popup.Bounds.Y >= test.Frame.DefaultTitleBar!.Bounds.Y + test.Frame.DefaultTitleBar.Bounds.Height);
        Assert.Equal(body, test.Frame.Content.Bounds); Assert.Equal(caption, test.Header.Caption.Bounds);
        Assert.Equal(1, test.Frame.DefaultTitleBar.OverlayReveal);
        ui.HandleInput(new(InputKind.PointerMove, body.X + body.Width / 2, 400)); test.Clock.Advance(160); ui.Update();
        Assert.Null(VisibleTooltip(ui)); Assert.Equal(body, test.Frame.Content.Bounds);
    }

    [Fact]
    public void CaptionTooltip_WrapsLongPathIntoSeparateGraphemeSafeLinesWithoutClippingOrMovingFocus()
    {
        using var test = new HeaderFixture(openDocument: true); test.Frame.TitleBarOverContent = true;
        using var ui = test.Ui(); ui.Update(); ui.Focus(test.Header.Menu.MoreButton);
        var fullText = test.Header.Caption.Value + "\r\nC:\\Scenes\\" +
            string.Concat(Enumerable.Repeat("Мир/🛰️/e\u0301/👩‍💻/", 20)) + "scene.aetherscene";
        Assert.NotEqual(fullText, test.Header.Caption.AccessibleName);
        test.Header.Caption.Tooltip = fullText; ui.Update();
        var body = test.Frame.Content.Bounds; var caption = test.Header.Caption.Bounds;
        ui.HandleInput(new(InputKind.PointerMove, caption.X + caption.Width / 2, caption.Y + caption.Height / 2));
        test.Clock.Advance(500); ui.Update();
        var popup = Assert.IsType<Border>(VisibleTooltip(ui));
        var hint = Assert.Single(DocumentUiFixture.Tree(popup).OfType<Text>());
        Assert.Equal(fullText, hint.Value); Assert.InRange(popup.Bounds.Width, 1f, 574f);
        Assert.True(popup.Bounds.Height > hint.FontSize + 14);
        using var presenters = UiPresenters.Create(EditorPresenters.Register);
        var drawing = new HintDrawing(); UiTreeRenderer.Draw(popup, drawing, presenters);
        Assert.True(drawing.Lines.Count > 2);
        var expected = fullText.Replace("\r", "").Replace("\n", "");
        Assert.Equal(expected, string.Concat(drawing.Lines.Select(line => line.Text)));
        var boundaries = StringInfo.ParseCombiningCharacters(expected).Append(expected.Length).ToHashSet();
        var end = 0; var lastY = float.NegativeInfinity;
        foreach (var line in drawing.Lines)
        {
            Assert.DoesNotContain("\r", line.Text); Assert.DoesNotContain("\n", line.Text);
            Assert.True(line.Y > lastY); lastY = line.Y;
            end += line.Text.Length; Assert.Contains(end, boundaries);
        }
        Assert.Contains(drawing.Lines, line => line.Text.Contains("🛰️", StringComparison.Ordinal));
        Assert.Contains(drawing.Lines, line => line.Text.Contains("👩‍💻", StringComparison.Ordinal));
        Assert.True(test.Header.Menu.MoreButton.IsFocused);
        Assert.Equal(body, test.Frame.Content.Bounds); Assert.Equal(caption, test.Header.Caption.Bounds);
    }

    [Fact]
    public void FileMenuKeepsFrostedHeaderActiveUntilItClosesAndFocusLeaves()
    {
        using var test = new HeaderFixture(); test.Frame.TitleBarOverContent = true;
        var outside = new Button("Body");
        Assert.IsType<Panel>(test.Overlays.Content).Add(outside);
        using var ui = test.Ui(); ui.Update();
        test.Header.Menu.OpenGroup("file", ui); ui.Update();
        ui.HandleInput(new(InputKind.PointerMove, 700, 400)); test.Clock.Advance(160); ui.Update();
        Assert.True(test.Header.Menu.IsMenuOpen);
        Assert.IsType<MenuItem>(ui.FocusedElement);
        var title = test.Frame.DefaultTitleBar!;
        Assert.Equal(1f, title.OverlayReveal);
        var body = test.Frame.Content.Bounds;
        Assert.Equal(5, test.Row("document.Open").CornerRadius);
        DocumentUiFixture.Click(ui, test.Row("document.Open")); ui.Update();
        Assert.Equal(DocumentCommand.Open, test.Documents.PathRequest); Assert.Empty(test.Owner.Store.Reads);
        Assert.Null(test.Overlays.Popup); Assert.Equal(body, test.Frame.Content.Bounds);
        test.Documents.CancelPath(); Assert.Empty(test.Owner.Store.Reads); Assert.Null(test.Documents.Document!.Content);
        ui.Focus(outside);
        test.Clock.Advance(200); ui.Update();
        Assert.Equal(0f, title.OverlayReveal);
        Assert.Same(outside, ui.FocusedElement);
        Assert.False(title.NeedsFrame);
    }

    private sealed class HintDrawing : IDrawingContext
    {
        public List<(string Text, float Y)> Lines { get; } = [];
        public void Save() { } public void Restore() { } public void Clip(Rect rectangle) { } public void Translate(float x, float y) { }
        public void Fill(Rect rectangle, Color color, float radius = 0) { } public void Stroke(Rect rectangle, Color color, float width = 1, float radius = 0) { }
        public void Text(string text, float x, float y, Color color, float fontSize, string fontFamily) => Lines.Add((text, y));
        public void Image(IImageSource source, Rect destination) { }
    }
}
