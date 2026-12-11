using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using SkiaSharp;
using TrueMoon.Argentis;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests.Editing;

public sealed class EditorTransformViewTests
{
    [Fact]
    public void ReplacingContextKeepsFocusedEditorsAndReleasesOldFieldObservers()
    {
        using var first = new EditingFixture();
        using var second = new EditingFixture();
        var originalField = first.Field("x");
        var replacementField = second.Field("x");
        originalField.Value = "14";
        replacementField.Value = "27";
        var originalModelSubscribers = DocumentUiFixture.Subscribers(first.Model);
        var originalFieldSubscribers = DocumentUiFixture.Subscribers(originalField);
        var replacementModelSubscribers = DocumentUiFixture.Subscribers(second.Model);
        var replacementFieldSubscribers = DocumentUiFixture.Subscribers(replacementField);
        var view = new EditorTransformView(first.Model, new EditorTransformViewStyle());
        using var ui = DocumentUiFixture.Ui(view);
        ui.Update();
        var editors = view.Fields.ToArray();
        var input = view.Fields["x"];
        var apply = view.Apply;
        ui.Focus(input);
        Assert.Equal("14", input.Value);
        Assert.True(DocumentUiFixture.Subscribers(originalField) > originalFieldSubscribers);
        originalField.Value = "18";

        view.DataContext = second.Model;
        Assert.Equal(originalFieldSubscribers, DocumentUiFixture.Subscribers(originalField));
        Assert.True(DocumentUiFixture.Subscribers(replacementField) > replacementFieldSubscribers);
        Assert.Same(input, ui.FocusedElement);
        Assert.Equal("27", input.Value);
        ui.Update();
        Assert.All(editors, pair => Assert.Same(pair.Value, view.Fields[pair.Key]));
        Assert.Same(apply, view.Apply);
        Assert.Same(input, ui.FocusedElement);
        Assert.Equal("27", input.Value);
        Assert.Equal(originalModelSubscribers, DocumentUiFixture.Subscribers(first.Model));

        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        ui.HandleInput(new(InputKind.Text, Text: "31"));
        Assert.Equal("31", replacementField.Value);
        Assert.Equal("18", originalField.Value);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter, Control: true));
        Assert.Equal(31, DocumentData.X(second.Owner.Document.Read().Content!));
        Assert.Equal(4, DocumentData.X(first.Owner.Document.Read().Content!));

        view.DataContext = null;
        ui.Update();
        Assert.Empty(view.Fields);
        Assert.True(input.IsDisposed);
        Assert.False(view.IsEnabled);
        Assert.Equal(replacementModelSubscribers, DocumentUiFixture.Subscribers(second.Model));
        Assert.Equal(replacementFieldSubscribers, DocumentUiFixture.Subscribers(replacementField));
    }

    [Fact]
    public void ContextReplacementReusesMatchingKeysWhenFieldsMoveOrDisappear()
    {
        using var first = new EditingFixture();
        using var second = new EditingFixture();
        using var original = new ProjectedTransformModel(first, "x", "y");
        using var replacement = new ProjectedTransformModel(second, "z", "x");
        var removedField = original.Fields.Single(source => source.Key == "y");
        var removedBaseline = DocumentUiFixture.Subscribers(removedField);
        var view = new EditorTransformView(original, new EditorTransformViewStyle());
        using var ui = DocumentUiFixture.Ui(view);
        ui.Update();
        var x = view.Fields["x"];
        var y = view.Fields["y"];
        ui.Focus(x);

        view.DataContext = replacement;
        Assert.Equal(removedBaseline, DocumentUiFixture.Subscribers(removedField));
        ui.Update();

        Assert.Equal(2, view.Fields.Count);
        Assert.Same(x, view.Fields["x"]);
        Assert.Same(x, ui.FocusedElement);
        Assert.True(y.IsDisposed);
        Assert.DoesNotContain("y", view.Fields.Keys);
        Assert.True(view.Fields["z"].Bounds.Y < x.Bounds.Y);
    }

    [Fact]
    public void ReplacingFieldAtSameKeyRebindsFocusedEditorWithinCurrentModel()
    {
        using var fixture = new EditingFixture();
        using var model = new ProjectedTransformModel(fixture, "x");
        var oldField = ((IEditorInspectorViewModel)model).Fields.Single();
        var replacement = new TransformField(oldField.ComponentId, oldField.Key, "Новое поле", 27);
        var oldSubscribers = DocumentUiFixture.Subscribers(oldField);
        using var view = new EditorTransformView(model, new EditorTransformViewStyle());
        using var ui = DocumentUiFixture.Ui(view);
        ui.Update();
        var editor = view.Fields["x"];
        ui.Focus(editor);
        Assert.True(DocumentUiFixture.Subscribers(oldField) > oldSubscribers);

        model.PresentFields(replacement);
        ui.Update();
        Assert.Same(editor, view.Fields["x"]);
        Assert.Same(editor, ui.FocusedElement);
        Assert.Equal("27", editor.Value);
        Assert.Equal(replacement.InputAccessibleName, editor.AccessibleName);
        Assert.Equal(oldSubscribers, DocumentUiFixture.Subscribers(oldField));

        Enter(ui, editor, "31");
        Assert.Equal("31", replacement.Value);
        Assert.Equal("4", oldField.Value);
    }

    [Fact]
    public void TwoWayInputs_CommitAndCancelThroughButtonsAndShowFieldValidation()
    {
        using var test = new EditingFixture(); var model = test.Model;
        var view = new EditorTransformView(model, new EditorTransformViewStyle()); using var ui = DocumentUiFixture.Ui(view); ui.Update();
        Assert.Same(model, view.DataContext); Assert.Equal(9, view.Fields.Count); Assert.All(view.Fields.Values, field => Assert.True(field.IsEnabled));
        Assert.False(view.Apply.IsEnabled); Assert.False(view.Cancel.IsEnabled); Assert.False(view.Undo.IsEnabled); Assert.False(view.Redo.IsEnabled);
        Assert.Equal(132, view.Fields["x"].Width); Assert.Equal(26, view.Fields["x"].Height); Assert.Equal(new Thickness(4, 2, 4, 2), view.Fields["x"].Padding); Assert.Equal(ControlTone.Accent, view.Apply.Tone);
        Enter(ui, view.Fields["x"], "14.5"); ui.Update(); Assert.Equal("14.5", test.Field("x").Value); Assert.True(view.Apply.IsEnabled);
        DocumentUiFixture.Click(ui, view.Apply); ui.Update();
        Assert.Equal(14.5, DocumentData.X(test.Owner.Document.Read().Content!)); Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
        Assert.True(view.Undo.IsEnabled); Assert.False(view.Apply.IsEnabled); Assert.False(model.HasDraft);
        Enter(ui, view.Fields["sy"], "0"); ui.Update(); Assert.False(view.Apply.IsEnabled); Assert.True(view.Cancel.IsEnabled);
        var error = view.Fields["sy"];
        Assert.True(error.HasError); Assert.Equal(test.Field("sy").Error, error.ErrorMessage);
        Assert.True(error.ValidationIconBounds.Width > 0);
        DocumentUiFixture.Click(ui, view.Apply); Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
        DocumentUiFixture.Click(ui, view.Cancel); ui.Update(); Assert.Equal("1", view.Fields["sy"].Value); Assert.Empty(test.Field("sy").Error);
        Assert.False(error.HasError); Assert.Empty(error.ErrorMessage); Assert.Equal(default, error.ValidationIconBounds);
        DocumentUiFixture.Click(ui, view.Undo); ui.Update(); Assert.Equal("4", view.Fields["x"].Value); Assert.True(view.Redo.IsEnabled);
        DocumentUiFixture.Click(ui, view.Redo); ui.Update(); Assert.Equal("14.5", view.Fields["x"].Value); Assert.False(view.Redo.IsEnabled);
    }

    [Fact]
    public void RefreshAndThemeStyleChange_PreserveDraftTreeFocusSelectionAndInputIdentity()
    {
        using var test = new EditingFixture(); var view = new EditorTransformView(test.Model, new EditorTransformViewStyle()); using var ui = DocumentUiFixture.Ui(view); ui.Update();
        var input = view.Fields["x"]; Enter(ui, input, "73.25"); ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        var selection = input.SelectionLength; var tree = DocumentUiFixture.Tree(view).ToArray(); var fields = test.Model.Fields.ToArray();
        test.Model.Refresh(DocumentData.Child.Value.ToString()); ui.Update(); ui.SetTheme(Theme.Light); view.WithViewStyle(new EditorTransformViewStyle()); ui.Update();
        Assert.Equal(tree, DocumentUiFixture.Tree(view)); Assert.Equal(fields, test.Model.Fields); Assert.Same(input, view.Fields["x"]);
        Assert.True(input.IsFocused); Assert.Equal(selection, input.SelectionLength); Assert.Equal("73.25", input.Value); Assert.Equal("73.25", test.Field("x").Value);
        Assert.True(test.Model.CanApply); Assert.Equal(Theme.Light.Error, view.Error.Foreground);
        var notifications = 0; test.Model.PropertyChanged += (_, _) => notifications++;
        foreach (var field in test.Model.Fields) field.PropertyChanged += (_, _) => notifications++;
        test.Model.Refresh(DocumentData.Child.Value.ToString()); Assert.False(ui.Update()); Assert.Equal(0, notifications); Assert.All(tree, element => Assert.False(element.IsDisposed));
    }

    [Fact]
    public void Keyboard_ExplicitCommitEscapeAndHistoryShareModelWhileFocusedTextKeepsShortcutOwnership()
    {
        using var test = new EditingFixture(); var view = new EditorTransformView(test.Model, new EditorTransformViewStyle()); using var ui = DocumentUiFixture.Ui(view); ui.Update();
        var input = view.Fields["x"]; Enter(ui, input, "31");
        Assert.False(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Z, Control: true)).Handled);
        Assert.Equal(7, test.Owner.Document.Read().Content!.Document.Revision);
        Assert.Equal("31", input.Value); Assert.Equal("31", test.Field("x").Value);
        Enter(ui, input, "32"); Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter, Control: true)).Handled); ui.Update();
        Assert.Equal(32, DocumentData.X(test.Owner.Document.Read().Content!)); Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
        Enter(ui, input, "33"); Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape)).Handled); ui.Update();
        Assert.Equal("32", input.Value); Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
        ui.Focus(view.Undo); Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Z, Control: true)).Handled); ui.Update();
        Assert.Equal("4", input.Value);
        ui.Focus(view.Redo); Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Z, Control: true, Shift: true)).Handled); ui.Update();
        Assert.Equal("32", input.Value);
        ui.Focus(view.Undo); Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Z, Control: true)).Handled); ui.Update();
        ui.Focus(view.Redo); Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Y, Control: true)).Handled); ui.Update();
        Assert.Equal("32", input.Value);
        ui.Focus(view.Undo);
        Assert.False(ui.HandleInput(new(InputKind.KeyUp, Key: UiKey.Z, Control: true)).Handled); Assert.False(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Z)).Handled);
        Assert.False(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape)).Handled);
    }

    [Fact]
    public void PreviewButtons_ShowActualCommittedRevisionAndStopWithoutCommittingUnfinishedInput()
    {
        using var test = new EditingFixture(); var view = new EditorTransformView(test.Model, new EditorTransformViewStyle()); using var ui = DocumentUiFixture.Ui(view); ui.Update();
        Enter(ui, view.Fields["x"], "51"); ui.Update(); DocumentUiFixture.Click(ui, view.ShowPreview); DocumentUiFixture.Wait(test.Preview.Pending);
        test.Model.Refresh(DocumentData.Child.Value.ToString()); ui.Update(); Assert.Contains("кадр r7", view.PreviewStatus.Value);
        Assert.Equal(7, Assert.Single(test.Shown).Revision); Assert.Equal(4, DocumentData.X(test.Owner.Document.Read().Content!)); Assert.Equal("51", view.Fields["x"].Value);
        DocumentUiFixture.Click(ui, view.Apply); DocumentUiFixture.Wait(test.Preview.Pending); test.Model.Refresh(DocumentData.Child.Value.ToString()); ui.Update();
        Assert.Equal(new long[] { 7, 8 }, test.Shown.Select(s => s.Revision)); Assert.Contains("кадр r8", view.PreviewStatus.Value); Assert.True(view.StopPreview.IsEnabled);
        DocumentUiFixture.Click(ui, view.StopPreview); DocumentUiFixture.Wait(test.Preview.Pending); test.Model.Refresh(DocumentData.Child.Value.ToString()); ui.Update();
        Assert.False(test.Preview.Read().Active); Assert.False(view.StopPreview.IsEnabled); Assert.True(view.ShowPreview.IsEnabled); Assert.Contains("выключен", view.PreviewStatus.Value);
        Assert.Equal(51, DocumentData.X(test.Owner.Document.Read().Content!)); Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
    }

    [Fact]
    public void RasterPreviewModes_KeepFieldLayoutAndOnlyInlineModePaintsPreviewControls()
    {
        using var test = new EditingFixture();
        var style = new EditorTransformViewStyle();
        var inline = new EditorTransformView(test.Model, style);
        var hosted = new EditorTransformView(test.Model, style, showPreviewControls: false);
        var viewport = new UiViewport(520, 560);
        var backend = new SkiaRasterRenderBackend();
        using var inlineUi = IUiSessionFactory.ForBackend(backend).Create(inline, new RasterUiTarget(), viewport);
        using var hostedUi = IUiSessionFactory.ForBackend(backend).Create(hosted, new RasterUiTarget(), viewport);
        inlineUi.Update(); hostedUi.Update();

        foreach (var (key, input) in inline.Fields)
            Assert.Equal(input.Bounds, hosted.Fields[key].Bounds);
        Assert.Equal(inline.Apply.Bounds, hosted.Apply.Bounds);
        Assert.False(hosted.TryGetPart<Button>("ShowPreview", out _));
        Assert.False(hosted.TryGetPart<Button>("StopPreview", out _));
        Assert.False(hosted.TryGetPart<Text>("PreviewStatus", out _));

        using var inlineImage = inlineUi.SnapshotRasterImage();
        using var hostedImage = hostedUi.SnapshotRasterImage();
        using var inlinePixels = SKBitmap.FromImage(inlineImage);
        using var hostedPixels = SKBitmap.FromImage(hostedImage);
        var button = inline.ShowPreview.Bounds;
        var x = (int)(button.X + button.Width / 2);
        var y = (int)(button.Y + button.Height / 2);
        Assert.NotEqual(inlinePixels.GetPixel(x, y), hostedPixels.GetPixel(x, y));
    }

    [Fact]
    public void ViewDisposal_DetachesBindingsAndPreservesBorrowedModelDocumentAndPreview()
    {
        using var test = new EditingFixture(); var view = new EditorTransformView(test.Model, new EditorTransformViewStyle()); var ui = DocumentUiFixture.Ui(view); ui.Update();
        var input = view.Fields["x"]; var form = view.Child!;
        ui.Dispose(); Assert.True(view.IsDisposed); Assert.True(input.IsDisposed); Assert.True(form.IsDisposed);
        test.Field("x").Value = "63"; test.Model.Apply(); Assert.Equal(63, DocumentData.X(test.Owner.Document.Read().Content!)); Assert.Equal("4", input.Value);
        test.Model.ShowPreview(); DocumentUiFixture.Wait(test.Preview.Pending); Assert.NotNull(test.Preview.Read().Presented);
        Assert.False(test.Owner.Commands.Read().Closed); Assert.Equal(0, test.Owner.RuntimeStops); Assert.Equal(0, test.Owner.Authoring.Disposals);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void AttachStyleFailure_LeavesNoPublishedFieldsAndLeavesRootCleanupToItsOwner(bool cleanupFailure)
    {
        using var test = new EditingFixture();
        var failure = new IOException("transform style failed"); var cleanup = new IOException("form cleanup failed");
        var resource = new Resource(cleanupFailure ? cleanup : null);
        Element? form = null;
        var unpublished = new EditorTransformView(test.Model, new FailingStyle(view => { form = view.Child; view.Own(resource); }, failure));
        Assert.Same(failure, Record.Exception(() => { using var ui = DocumentUiFixture.Ui(unpublished); }));
        Assert.True(form!.IsDisposed); Assert.Empty(unpublished.Fields);
        Assert.False(unpublished.IsDisposed);
        var ownerCleanup = Record.Exception(unpublished.Dispose);
        if (cleanupFailure) Assert.Same(cleanup, ownerCleanup);
        else Assert.Null(ownerCleanup);
        Assert.Equal(1, resource.Disposals); Assert.True(unpublished.IsDisposed);
        test.Field("x").Value = "71"; test.Model.Apply(); Assert.Equal(71, DocumentData.X(test.Owner.Document.Read().Content!)); Assert.False(test.Owner.Commands.Read().Closed);
    }

    private sealed class ProjectedTransformModel : EditorInspectorViewModel, IEditorInspectorViewModel
    {
        private IReadOnlyList<TransformField> _visibleFields;

        internal ProjectedTransformModel(EditingFixture fixture, params string[] keys)
            : base(fixture.Owner.Commands, fixture.Preview)
        {
            _visibleFields = keys.Select(key => Fields.Single(source => source.Key == key)).ToArray();
            Refresh(DocumentData.Child.Value.ToString());
        }

        IReadOnlyList<TransformField> IEditorInspectorViewModel.Fields => _visibleFields;

        internal void PresentFields(params TransformField[] fields)
        {
            _visibleFields = fields;
            OnPropertyChanged(nameof(Fields));
        }
    }

    private sealed class FailingStyle(Action<EditorTransformView> capture, Exception failure) : IViewStyle<EditorTransformView>
    { public void Configure(IViewStyleBuilder<EditorTransformView> styles) { styles.Part(view => { capture(view); return view.Error; }).FontSize(13); throw failure; } }
    private sealed class Resource(Exception? failure) : IDisposable
    { public int Disposals; public void Dispose() { Disposals++; if (failure != null) throw failure; } }

    private static void Enter(TrueMoon.Alloy.Runtime.IUiSession ui, TextBox field, string value)
    { ui.Focus(field); ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true)); ui.HandleInput(new(InputKind.Text, Text: value)); }
}
