using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Windows;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using System.Collections.Concurrent;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Scenes;
using TrueMoon.Aether.Tooling.Editing;
using TrueMoon.Aether.Tooling.Scenes.Authoring;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Runtime.Semantics;
using TrueMoon.Argentis;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests;

public sealed class EditorScreenTests
{
    private const string ThemeButtonId = "editor.toolbar.theme";

    [Fact]
    public void ThemeAction_PreservesTypographyAndRetainedReadOnlyDraftSelection()
    {
        var workspace = new EditorWorkspace(EditorScene.Demo()); using var model = Model(workspace);
        var view = new EditorView(model, new EditorViewStyle()); using var ui = Create(view);
        ui.SetTheme(Theme.Dark with { FontFamily = "Consolas", FontSize = 19, FontWeight = 500, FontItalic = true });
        var input = new SemanticUiInput(ui);
        input.Click(UiSemanticId.Create("editor.scene.entity", "green-cube"));
        var field = Descendants(view).OfType<TextBox>().Single(value => value.AccessibleName == "X");
        ui.Focus(field); ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        var theme = Assert.IsType<Button>(input.Control(ThemeButtonId));
        input.Click(ThemeButtonId);
        Assert.Equal(Theme.Light.Surface, view.Theme.Surface);
        Assert.Equal(("Consolas", 19f, 500, true), (view.Theme.FontFamily, view.Theme.FontSize, view.Theme.FontWeight, view.Theme.FontItalic));
        Assert.Same(field, Descendants(view).OfType<TextBox>().Single(value => value.AccessibleName == "X"));
        Assert.Equal("1.5", field.Value); Assert.Equal(3, field.SelectionLength); Assert.True(theme.IsFocused);
        Assert.Equal("green-cube", workspace.SelectedId); Assert.False(ui.Update());
    }

    [Fact]
    public void ToolbarThemeAction_SwitchesOnlyTheWindowWhoseButtonWasActivated()
    {
        using var model = Model();
        var firstView = new EditorView(model, new EditorViewStyle());
        var secondView = new EditorView(model, new EditorViewStyle());
        using var firstUi = Create(WindowFrame.CreateDefault("First", firstView));
        using var secondUi = Create(WindowFrame.CreateDefault("Second", secondView));
        firstUi.SetTheme(Theme.Dark with { FontSize = 17 });
        secondUi.SetTheme(Theme.Dark with { FontSize = 23 });
        firstUi.Update();
        secondUi.Update();
        var firstInput = new SemanticUiInput(firstUi);
        var secondInput = new SemanticUiInput(secondUi);
        var secondDark = secondUi.Themes.Current;

        firstInput.Click(ThemeButtonId);
        var firstLight = firstUi.Themes.Current;
        Assert.Equal(Theme.Light.Id, firstLight.Id);
        Assert.Equal(17, firstLight.FontSize);
        Assert.Same(firstLight, firstView.Theme);
        Assert.Same(secondDark, secondUi.Themes.Current);
        Assert.Same(secondDark, secondView.Theme);
        Assert.False(secondUi.NeedsUpdate);

        secondInput.Click(ThemeButtonId);
        Assert.Equal(Theme.Light.Id, secondUi.Themes.Current.Id);
        Assert.Equal(23, secondUi.Themes.Current.FontSize);
        Assert.Same(secondUi.Themes.Current, secondView.Theme);
        Assert.Same(firstLight, firstUi.Themes.Current);
    }

    [Fact]
    public void EmptyViewportText_UsesConfiguredTypographyIncludingSize()
    {
        using var viewport = new EditorViewport { EmptyText = "Привет", FontFamily = "typography-family", FontSize = 21, FontWeight = 600, FontItalic = true };
        using var presenters = UiPresenters.Create(EditorPresenters.Register);
        var probe = new TypographyRecordingContext(); viewport.Measure(new(600, 420), probe); viewport.Arrange(new(0, 0, 600, 420)); UiTreeRenderer.Draw(viewport, probe, presenters);
        var drawn = Assert.Single(probe.Texts);
        Assert.Equal(("Привет", 21f, "typography-family", 600, true), (drawn.Text, drawn.Size, drawn.Family, drawn.Weight, drawn.Italic));
    }
    [Fact]
    public void ShellGeometry_FillsBodyWithViewportAndPaintsAnchoredIslandsAboveIt()
    {
        using var layout = new EditorLayout(new Box(), new Box(), new Box(), new Box(), new Box());
        layout.Measure(new(1280, 720), new TextLayout()); layout.Arrange(new(0, 0, 1280, 720));
        var toolbar = Assert.IsType<Box>(layout.Toolbar);
        Assert.Equal(new Rect(0, 0, 1280, 52), toolbar.Bounds);
        Assert.Equal(new Rect(0, 52, 1280, 640), layout.Viewport.Bounds);
        Assert.Equal(new Rect(8, 60, 264, 10), layout.Hierarchy.Bounds);
        Assert.Equal(new Rect(936, 60, 336, 10), layout.Inspector.Bounds);
        Assert.Equal(new Rect(0, 692, 1280, 28), layout.Status.Bounds);
        Assert.Equal(new[] { toolbar, layout.Viewport, layout.Hierarchy, layout.Inspector, layout.Status }, layout.Children);
    }
    [Theory] [InlineData(0f, 0f)] [InlineData(3f, 20f)] [InlineData(1100f, 700f)]
    public void ShellGeometry_SmallBoundsStayFiniteNonnegativeAndClipped(float width, float height)
    {
        using var layout = new EditorLayout(new Box(), new Box(), new Box(), new Box(), new Box());
        layout.Measure(new(width, height), new TextLayout()); layout.Arrange(new(0, 0, width, height));
        Assert.All(layout.Children, child => { var b = child.Bounds; Assert.True(float.IsFinite(b.X + b.Y + b.Width + b.Height)); Assert.True(b.Width >= 0 && b.Height >= 0); Assert.InRange(b.X + b.Width, 0, width); Assert.InRange(b.Y + b.Height, 0, height); });
    }
    [Fact]
    public void InvalidShellChildren_AreRejectedBeforeAdoption()
    {
        using var first = new Box(); using var second = new Box(); using var third = new Box(); using var fourth = new Box();
        Assert.Throws<ArgumentException>(() => new EditorLayout(first, second, third, fourth, first)); Assert.Null(first.Parent); Assert.Null(second.Parent);
        Assert.Throws<ArgumentNullException>(() => new EditorLayout(first, second, third, fourth, null!)); Assert.Null(first.Parent);
        using var owner = new Panel(); owner.Add(first);
        Assert.Throws<ArgumentException>(() => new EditorLayout(first, second, third, fourth, new Box())); Assert.Same(owner, first.Parent); Assert.Null(second.Parent);
    }
    [Fact]
    public void HierarchyInput_UpdatesReadOnlyGridAndThemePreservesSelectionAndFocus()
    {
        var workspace = new EditorWorkspace(EditorScene.Demo()); using var model = Model(workspace); var view = new EditorView(model, new EditorViewStyle());
        using var ui = Create(view);
        var input = new SemanticUiInput(ui);
        var greenTarget = UiSemanticId.Create("editor.scene.entity", "green-cube");
        input.Click(greenTarget);
        Assert.Equal("green-cube", workspace.SelectedId);
        Assert.Equal(ControlTone.Accent, Assert.IsType<Button>(input.Control(greenTarget)).Tone);
        Assert.Equal(ControlTone.Neutral, Assert.IsType<Button>(input.Control(UiSemanticId.Create("editor.scene.entity", "red-cube"))).Tone);
        var field = Descendants(view).OfType<TextBox>().Single(x => x.AccessibleName == "X"); Assert.True(field.IsReadOnly); Assert.Equal("1.5", field.Value);
        ui.Focus(field); ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true)); var selected = field.SelectionLength;
        ui.HandleInput(new(InputKind.Text, Text: "99")); Assert.Equal("1.5", field.Value);
        ui.SetTheme(Theme.Light); ui.Update(); Assert.True(field.IsFocused); Assert.Equal(selected, field.SelectionLength); Assert.Equal("green-cube", workspace.SelectedId); Assert.Equal(Theme.Light.ReadOnly, field.Background);
        workspace.Select("switch"); ui.Update();
        Assert.Same(field, Descendants(view).OfType<TextBox>().Single(x => x.AccessibleName == "X"));
        Assert.Equal("0", field.Value);
        Assert.True(field.IsFocused);
    }
    [Fact]
    public void FallbackExplorer_RetainsRowAndFocusAcrossReorderAndModelReplacement()
    {
        const string captionTarget = "editor.scene.caption";
        const string statusTarget = "editor.status.summary";
        var source = DocumentData.Scene();
        using var authoring = DocumentData.Factory().Create(source);
        var workspace = new EditorWorkspace(EditorScene.Demo());
        workspace.SetDocument(authoring.Read());
        using var model = Model(workspace);
        var idle = EditorWorkspaceTests.Status(GameEditorOperation.Idle, false);
        model.Refresh(new(SessionState.Stopped, Tick: 7), idle);
        var view = new EditorView(model, new EditorViewStyle());
        using var ui = Create(view);
        var input = new SemanticUiInput(ui);
        var parentId = DocumentData.Parent.Value.ToString("D");
        var childId = DocumentData.Child.Value.ToString("D");
        var parentTarget = UiSemanticId.Create("editor.scene.entity", parentId);
        var childTarget = UiSemanticId.Create("editor.scene.entity", childId);
        var row = Assert.IsType<Button>(input.Control(childTarget));
        var originalCommand = ((IEditorViewModel)model).GetSelectEntityCommand(childId);
        var initialRevision = workspace.SelectionRevision;
        input.Click(childTarget);
        Assert.Equal(childId, model.SelectedId);
        Assert.Equal(initialRevision + 1, workspace.SelectionRevision);
        Assert.True(input.IsFocused(childTarget));
        var caption = Assert.IsType<Text>(input.Control(captionTarget));
        Assert.Equal(source.Id.Value.ToString("D"), caption.Value);
        Assert.Equal(source.Id.Value.ToString("D"), input.Node(captionTarget).AccessibleName);
        Assert.Contains("Tick 7", Assert.IsType<string>(input.Node(statusTarget).AccessibleName));
        Assert.True(input.Control(parentTarget).Bounds.Y < row.Bounds.Y);

        Assert.True(authoring.EditHierarchy(new(DocumentData.Operation(source.Revision),
            placements: [new(DocumentData.Child, null, EntityPlacement.Before, DocumentData.Parent)])).Succeeded);
        workspace.SetDocument(authoring.Read());
        Assert.Same(row, input.Control(childTarget));
        Assert.True(row.Bounds.Y < input.Control(parentTarget).Bounds.Y);
        Assert.True(input.IsFocused(childTarget));

        var replacement = new SceneDocument(new(DocumentData.Id(101)), source.Revision,
            source.Entities, source.Definitions, source.Schemas);
        using var replacementAuthoring = DocumentData.Factory().Create(replacement);
        var replacementWorkspace = new EditorWorkspace(EditorScene.Demo());
        replacementWorkspace.SetDocument(replacementAuthoring.Read());
        using var replacementModel = Model(replacementWorkspace);
        replacementModel.Refresh(new(SessionState.Paused, Tick: 42), idle);
        view.DataContext = replacementModel;
        Assert.Same(row, input.Control(childTarget));
        Assert.True(input.Control(parentTarget).Bounds.Y < row.Bounds.Y);
        Assert.True(input.IsFocused(childTarget));
        Assert.Same(caption, input.Control(captionTarget));
        Assert.Equal(replacement.Id.Value.ToString("D"), caption.Value);
        Assert.Equal(replacement.Id.Value.ToString("D"), input.Node(captionTarget).AccessibleName);
        var replacementStatus = Assert.IsType<string>(input.Node(statusTarget).AccessibleName);
        Assert.Equal(replacementModel.StatusText, replacementStatus);
        Assert.Contains("Tick 42", replacementStatus);
        Assert.Equal(parentId, replacementModel.SelectedId);

        workspace.SetDocument(null);
        workspace.Select("red-cube");
        var originalRevision = workspace.SelectionRevision;
        originalCommand.Execute();
        Assert.Equal(originalRevision, workspace.SelectionRevision);
        model.Refresh(new(SessionState.Stopped, Tick: 77), idle);
        Assert.Same(row, input.Control(childTarget));
        Assert.Equal(replacement.Id.Value.ToString("D"), input.Node(captionTarget).AccessibleName);
        Assert.Equal(replacementStatus, input.Node(statusTarget).AccessibleName);
        Assert.Equal(ControlTone.Neutral, row.Tone);

        var replacementRevision = replacementWorkspace.SelectionRevision;
        input.Send(childTarget, new(InputKind.KeyDown, Key: UiKey.Enter));
        input.Send(childTarget, new(InputKind.KeyUp, Key: UiKey.Enter));
        Assert.Equal(childId, replacementModel.SelectedId);
        Assert.Equal(replacementRevision + 1, replacementWorkspace.SelectionRevision);
        Assert.Equal(ControlTone.Accent, row.Tone);
        Assert.Equal("red-cube", model.SelectedId);
        Assert.Equal(originalRevision, workspace.SelectionRevision);
        Assert.True(input.IsFocused(childTarget));

        view.DataContext = null;
        input.Drain();
        Assert.Empty(caption.Value);
        Assert.Null(input.Node(captionTarget).AccessibleName);
        Assert.Null(input.Node(statusTarget).AccessibleName);
        Assert.Empty(input.TargetIds("editor.scene.entity"));
        Assert.True(row.IsDisposed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FallbackStyle_AppliesToBothLayoutsAndRowsAddedAfterLayout(bool compact)
    {
        var workspace = new EditorWorkspace(EditorScene.Demo());
        workspace.ClearSelection();
        using var model = Model(workspace);
        var view = new EditorView(model, new EditorViewStyle(), new() { CompactHeader = compact });
        var frame = WindowFrame.CreateDefault("Editor", view);
        frame.TitleBarOverContent = compact;
        using var ui = Create(frame);
        var theme = Theme.Dark with { ReduceMotion = true, PanelBackdrop = null };
        ui.SetTheme(theme);
        var input = new SemanticUiInput(ui);
        var caption = Assert.IsType<Text>(input.Control("editor.scene.caption"));
        var paneItems = Assert.IsType<VStack>(caption.Parent);
        var paneContent = Assert.IsType<VStack>(paneItems.Parent);
        var explorer = Assert.IsType<Border>(paneContent.Parent);
        Assert.Equal(14f, caption.FontSize);
        Assert.Equal(600, caption.FontWeight);
        Assert.Equal(6f, paneItems.Spacing);
        Assert.Equal(10f, paneContent.Spacing);
        Assert.Equal(13f, Assert.IsType<Text>(paneContent.Children[0]).FontSize);
        Assert.Equal(new Thickness(10), explorer.Padding);
        Assert.Equal(8f, explorer.CornerRadius);
        Assert.Equal(1f, explorer.BorderWidth);
        Assert.Equal(theme.Surface, explorer.Background);
        Assert.Equal(new Thickness(8), input.Control("editor.hierarchy.island").Padding);
        Assert.Equal(new Thickness(8), input.Control("editor.inspector.island").Padding);
        var viewport = input.Control("editor.viewport.frame");
        Assert.Equal(new Thickness(1), viewport.Padding);
        Assert.Equal(1f, viewport.BorderWidth);
        Assert.Equal(!compact, ui.CaptureSemantics().Nodes.Any(node => node.Id == "editor.toolbar"));

        var childId = DocumentData.Child.Value.ToString("D");
        var entityTarget = UiSemanticId.Create("editor.scene.entity", childId);
        var propertyTarget = UiSemanticId.Create("editor.properties.value", "0.x");
        Assert.Equal(UiSemanticTargetStatus.NotFound, input.Target(entityTarget));
        Assert.Equal(UiSemanticTargetStatus.NotFound, input.Target(propertyTarget));
        using var authoring = DocumentData.Factory().Create(DocumentData.Scene());
        workspace.SetDocument(authoring.Read());
        input.Click(entityTarget);
        var entity = Assert.IsType<Button>(input.Control(entityTarget));
        Assert.Equal(34f, entity.Height);
        Assert.Equal(6f, Assert.IsType<VStack>(entity.Parent).Spacing);
        var value = Assert.IsType<TextBox>(input.Control(propertyTarget));
        Assert.Equal("4", value.Value);
        var row = Assert.IsType<PropertyRow>(value.Parent!.Parent);
        Assert.Equal(36f, row.Height);
        Assert.Equal(2f, Assert.IsType<VStack>(row.Parent).Spacing);
        var label = Assert.Single(value.Parent.Children.OfType<Text>());
        Assert.Equal(14f, label.FontSize);
        Assert.Equal(new Thickness(8), label.Padding);
    }

    [Fact]
    public void FallbackExplorer_SelectsUnicodeAndLongKeysBySemanticId()
    {
        var unicode = new SceneEntity { Id = "Куб в сцене" };
        var longKey = new SceneEntity { Id = new string('x', 128) };
        var workspace = new EditorWorkspace(new("Encoded keys", 1, [unicode, longKey]));
        using var model = Model(workspace);
        var view = new EditorView(model, new EditorViewStyle());
        using var ui = Create(view);
        var input = new SemanticUiInput(ui);

        foreach (var id in new[] { unicode.Id, longKey.Id })
        {
            var target = UiSemanticId.Create("editor.scene.entity", id);
            Assert.Equal(id, input.Node(target).AccessibleName);
            input.Click(target);
            Assert.Equal(id, model.SelectedId);
            Assert.True(input.IsFocused(target));
        }

        var propertyTarget = UiSemanticId.Create("editor.properties.value", "0.Интерактивен");
        Assert.Equal("Нет", Assert.IsType<TextBox>(input.Control(propertyTarget)).Value);
    }

    [Fact]
    public void FallbackProperties_RetainRowAndFocusAcrossValueUpdateAndModelReplacement()
    {
        var xTarget = UiSemanticId.Create("editor.properties.value", "0.x");
        var firstFlagTarget = UiSemanticId.Create("editor.properties.value", "0.flag");
        var secondFlagTarget = UiSemanticId.Create("editor.properties.value", "1.flag");
        var source = DocumentData.Scene();
        using var authoring = DocumentData.Factory().Create(source);
        var workspace = new EditorWorkspace(EditorScene.Demo());
        workspace.SetDocument(authoring.Read());
        workspace.Select(DocumentData.Child.Value.ToString("D"));
        using var model = Model(workspace);
        var view = new EditorView(model, new EditorViewStyle());
        using var ui = Create(view);
        var input = new SemanticUiInput(ui);
        var hint = input.Node("editor.inspector.hint");
        Assert.True(hint.IsVisible);
        Assert.True(hint.VisibleBounds.Width > 0);
        Assert.Equal(12f, hint.Bounds.Height);
        var field = Assert.IsType<TextBox>(input.Control(xTarget));
        var row = Assert.IsType<PropertyRow>(field.Parent!.Parent);
        Assert.True(field.IsReadOnly);
        Assert.Equal("4", field.Value);
        Assert.Equal("false", Assert.IsType<TextBox>(input.Control(firstFlagTarget)).Value);
        Assert.Equal("true", Assert.IsType<TextBox>(input.Control(secondFlagTarget)).Value);
        ui.Focus(field);
        Assert.True(input.IsFocused(xTarget));

        Assert.True(authoring.Apply(DocumentData.Edit(source.Revision, 81)).Succeeded);
        workspace.SetDocument(authoring.Read());
        AssertRetained("81");

        using var replacementAuthoring = DocumentData.Factory().Create(source);
        Assert.True(replacementAuthoring.Apply(DocumentData.Edit(source.Revision, 19)).Succeeded);
        var replacementWorkspace = new EditorWorkspace(EditorScene.Demo());
        replacementWorkspace.SetDocument(replacementAuthoring.Read());
        replacementWorkspace.Select(DocumentData.Child.Value.ToString("D"));
        using var replacementModel = Model(replacementWorkspace);
        view.DataContext = replacementModel;
        AssertRetained("19");

        workspace.ClearSelection();
        AssertRetained("19");
        view.DataContext = null;
        input.Drain();
        Assert.True(row.IsDisposed);

        void AssertRetained(string value)
        {
            var current = Assert.IsType<TextBox>(input.Control(xTarget));
            Assert.Same(field, current);
            Assert.Same(row, current.Parent!.Parent);
            Assert.Equal(value, current.Value);
            Assert.True(input.IsFocused(xTarget));
        }
    }

    [Fact]
    public async Task CommandButtons_DispatchOnlyEnabledCommandsAndBusyStateCanStopOrCancel()
    {
        var workspace = new EditorWorkspace(EditorScene.Demo()); var commands = new ConcurrentQueue<EditorCommand>();
        var dispatcher = new EditorCommands((command, _) => { commands.Enqueue(command); return Task.CompletedTask; }, CancellationToken.None);
        using var model = new EditorViewModel(workspace, dispatcher); var view = new EditorView(model, new EditorViewStyle());
        using (var ui = Create(view))
        {
            var input = new SemanticUiInput(ui);
            input.RejectDisabledClick("editor.toolbar.start");
            Assert.Empty(commands);
            input.Click("editor.toolbar.build");
            model.Refresh(new(SessionState.Paused), EditorWorkspaceTests.Status(GameEditorOperation.Build, false));
            input.RejectDisabledClick("editor.toolbar.play");
            input.Click("editor.toolbar.stop");
            input.Click("editor.toolbar.cancel");
        }
        await dispatcher.Pending;
        Assert.Equal(new[] { EditorCommand.Build, EditorCommand.Stop, EditorCommand.Cancel }.Order(), commands.Order());
    }

    [Fact]
    public async Task Toolbar_UsesCurrentModelAvailabilityAndExecutesOnlyItsCommand()
    {
        const string build = "editor.toolbar.build";
        var oldCalls = new ConcurrentQueue<EditorCommand>();
        var newCalls = new ConcurrentQueue<EditorCommand>();
        var oldCommands = new EditorCommands((command, _) => { oldCalls.Enqueue(command); return Task.CompletedTask; }, CancellationToken.None);
        var newCommands = new EditorCommands((command, _) => { newCalls.Enqueue(command); return Task.CompletedTask; }, CancellationToken.None);
        using var oldModel = new EditorViewModel(new(EditorScene.Demo()), oldCommands);
        using var newModel = new EditorViewModel(new(EditorScene.Demo()), newCommands);
        var idle = EditorWorkspaceTests.Status(GameEditorOperation.Idle, false);
        var busy = EditorWorkspaceTests.Status(GameEditorOperation.Build, false);
        newModel.Refresh(new(SessionState.Stopped), busy);
        var view = new EditorView(oldModel, new EditorViewStyle());
        using (var ui = Create(view))
        {
            var input = new SemanticUiInput(ui);
            Assert.Equal(UiSemanticTargetStatus.Ready, input.Target(build));
            var button = input.Control(build);

            view.DataContext = newModel;
            Assert.Same(button, input.Control(build));
            input.RejectDisabledClick(build);

            newModel.Refresh(new(SessionState.Stopped), idle);
            oldModel.Refresh(new(SessionState.Stopped), busy);
            Assert.Equal(UiSemanticTargetStatus.Ready, input.Target(build));
            input.Click(build);

            view.DataContext = null;
            Assert.Same(button, input.Control(build));
            input.RejectDisabledClick(build);
        }

        await Task.WhenAll(oldCommands.Pending, newCommands.Pending);
        Assert.Empty(oldCalls);
        Assert.Equal(EditorCommand.Build, Assert.Single(newCalls));
    }

    [Theory] [InlineData(1f)] [InlineData(1.5f)] [InlineData(2f)]
    public void DefaultFrame_LayoutUsesLogicalUnitsAndSettlesWithoutRedraw(float scale)
    {
        using var model = Model(); var view = new EditorView(model, new EditorViewStyle()); var frame = WindowFrame.CreateDefault("Editor", view); frame.ApplyWindowState(new(true, false, true, true, true));
        using var ui = IUiSessionFactory.Attach(frame, new Surface(), new UiViewport((int)(1280 * scale), (int)(800 * scale), scale));
        ui.Update(); Assert.Equal(new Rect(1, 37, 1278, 762), view.Bounds); Assert.Equal(0, view.CornerRadius);
        var snapshot = ui.CaptureSemantics();
        var toolbar = SemanticUiInput.Node(snapshot, "editor.toolbar");
        Assert.True(toolbar.IsVisible);
        Assert.Equal(new Rect(1, 37, 1278, 52), toolbar.Bounds);
        Assert.Equal(new Rect(1, 89, 1278, 682), SemanticUiInput.Node(snapshot, "editor.viewport.frame").Bounds);
        Assert.Equal(new Rect(2, 90, 1276, 680), SemanticUiInput.Node(snapshot, "editor.viewport.canvas").Bounds);
        model.Refresh(new(SessionState.Stopped), EditorWorkspaceTests.Status(GameEditorOperation.Idle, false)); Assert.False(ui.Update());
    }
    [Fact]
    public void Disposal_UnsubscribesModelAndKeepsBorrowedWorkspaceAndModelUsable()
    {
        var workspace = new EditorWorkspace(EditorScene.Demo()); using var model = Model(workspace); var view = new EditorView(model, new EditorViewStyle()); using (var ui = Create(view)) ui.Update();
        Assert.True(view.IsDisposed); model.Select("green-cube"); Assert.Equal("green-cube", workspace.SelectedId); Assert.Equal("green-cube", model.SelectedId); Assert.Equal(7, workspace.EntityCount);
    }
    private static EditorViewModel Model(EditorWorkspace? workspace = null) => new(workspace ?? new(EditorScene.Demo()),
        new EditorCommands((_, _) => Task.CompletedTask, CancellationToken.None));
    private static IUiSession Create(Element root) => IUiSessionFactory.Attach(root, new Surface(), new UiViewport(1280, 800));
    private static IEnumerable<Element> Descendants(Element root) { foreach (var child in root.Children) { yield return child; foreach (var next in Descendants(child)) yield return next; } }
    private sealed class Box : Element { protected override Size MeasureCore(Size available, ITextLayoutService text) => new(10, 10); }
    private sealed class TextLayout : ITextLayoutService { public Size Measure(string text, float fontSize, string fontFamily) => new(text.Length * fontSize / 2, fontSize); }
    private sealed class Surface : IUiRenderSurface
    { public ITextLayoutService TextLayout { get; } = new TextLayout(); public void VerifyAvailable() { } public void Resize(UiViewport viewport) { } public void Render(Element root, UiViewport viewport, UiPresenters? presenters = null) { } public void Dispose() { } }
}
