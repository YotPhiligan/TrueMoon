using static AetherGuiConsumer.InspectorUiProbe;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Scenes;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Runtime.Semantics;
using TrueMoon.Argentis;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests.Inspector;

public sealed class EditorInspectorViewTests
{
    [Fact]
    public void DataContextReplacement_RebindsFocusedTransformAndKeepsNamedActions()
    {
        using var previous = new InspectorFixture();
        using var current = new InspectorFixture();
        var address = (DocumentData.Transform, "x");
        var original = previous.Property(address.Item1, address.Item2);
        var next = current.Property(address.Item1, address.Item2);
        next.Value = "27";
        var originalSubscribers = DocumentUiFixture.Subscribers(original);
        var nextSubscribers = DocumentUiFixture.Subscribers(next);
        using var view = EditorInspectorView.Create(previous.Model, new EditorInspectorViewStyle());
        var host = new Panel().WithChildren(view);
        using var ui = InspectorFixture.Ui(host);
        ui.Update();

        var semantic = new SemanticUiInput(ui);
        var id = InspectorSemanticIds.TransformField(address.Item1, address.Item2);
        var input = Assert.IsType<TextBox>(semantic.Control(id));
        var sectionHeader = semantic.Control(InspectorSemanticIds.Component(address.Item1));
        var transform = TransformControl(view, DocumentData.Transform);
        var apply = view.ApplyPart;
        var scroll = view.ScrollPart;
        semantic.Click(id);
        Assert.True(semantic.IsFocused(id));
        Assert.True(DocumentUiFixture.Subscribers(original) > originalSubscribers);
        original.Value = "99";

        view.DataContext = current.Model;
        Assert.True(view.ComponentListPart.IsInputBlocked);
        Assert.True(input.IsEffectivelyEnabled);
        Assert.Equal(originalSubscribers, DocumentUiFixture.Subscribers(original));
        Assert.Equal("27", input.Value);
        Assert.False(ui.HandleInput(new(InputKind.Text, Text: "0")).Handled);
        Assert.Equal("27", next.Value);
        // The old field has both a queued pre-switch notification and a later change.
        original.Value = "101";
        ui.Update();
        Assert.False(view.ComponentListPart.IsInputBlocked);
        Assert.Same(sectionHeader, semantic.Control(InspectorSemanticIds.Component(address.Item1)));
        Assert.Same(input, semantic.Control(id));
        Assert.Same(transform, TransformControl(view, DocumentData.Transform));
        Assert.True(semantic.IsFocused(id));
        Assert.Equal("27", input.Value);
        Assert.True(DocumentUiFixture.Subscribers(next) > nextSubscribers);
        Assert.Equal(ControlTone.Accent, apply.Tone);
        Assert.Same(apply, view.ApplyPart);
        Assert.Same(scroll, view.ScrollPart);

        semantic.Send(id, new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        semantic.Send(id, new(InputKind.Text, Text: "53"));
        Assert.Equal("53", next.Value);
        Assert.True(apply.IsEnabled);
        semantic.Click("editor.inspector.apply");
        Assert.Equal(53d, DocumentData.X(current.Owner.Document.Read().Content!));
        Assert.Equal(4d, DocumentData.X(previous.Owner.Document.Read().Content!));
        Assert.Equal("101", original.Value);

        host.Items.Remove(view);
        Assert.Equal(nextSubscribers, DocumentUiFixture.Subscribers(next));
        current.Model.Refresh(null);
        Assert.False(input.IsDisposed);
        host.Add(view);
        ui.Update();
        Assert.True(input.IsDisposed);
        Assert.Empty(RenderedFieldRows(view));
        Assert.Same(apply, view.ApplyPart);
        current.Refresh();
        ui.Update();
        Assert.Equal("53", Assert.IsType<TextBox>(semantic.Control(id)).Value);

        view.DataContext = null;
        ui.Update();
        Assert.Empty(RenderedFieldRows(view));
        Assert.All(view.ActionsPart.Children, action => Assert.False(action.IsEnabled));
        Assert.True(view.EmptyPart.IsVisible);
    }

    [Fact]
    public void RemovingFocusedTransformMovesKeyboardToAddComponent()
    {
        using var fixture = new InspectorFixture(InspectorFixture.WithIndependentEntity(false));
        fixture.Model.Refresh(DocumentData.Id(3).ToString("D"));
        fixture.Model.AddComponent(BuiltInComponents.TransformId, 1);
        var transform = fixture.Model.Components.Single(item => item.TypeId == BuiltInComponents.TransformId);
        var view = EditorInspectorView.Create(fixture.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view);
        ui.Update();
        var semantic = new SemanticUiInput(ui);
        var id = InspectorSemanticIds.TransformField(transform.Id, "x");
        var input = semantic.Control(id);
        semantic.Click(id);
        Assert.True(semantic.IsFocused(id));

        fixture.Model.RemoveComponent(transform.Id);
        ui.Update();
        Assert.Equal(UiSemanticTargetStatus.NotFound, semantic.Target(id));
        Assert.Null(Find<TransformEditor>(view, ComponentAddress(transform.Id) + ".transform"));
        Assert.True(input.IsDisposed);
        Assert.True(semantic.IsFocused(InspectorSemanticIds.AddComponent));
        Assert.False(view.AddChoicesPart.IsVisible);
        semantic.Send(InspectorSemanticIds.AddComponent, new(InputKind.KeyDown, Key: UiKey.Enter));
        semantic.Send(InspectorSemanticIds.AddComponent, new(InputKind.KeyUp, Key: UiKey.Enter));
        Assert.True(view.AddChoicesPart.IsVisible);
    }

    [Fact]
    public void DataContextRoundTripRebindsRetainedStringEditorAndDisconnectsIntermediateModel()
    {
        using var previous = new InspectorFixture();
        using var replacement = new InspectorFixture();
        var address = (DocumentData.Custom, "text");
        var original = previous.Property(address.Item1, address.Item2);
        var next = replacement.Property(address.Item1, address.Item2);
        original.Value = "original draft";
        next.Value = "replacement draft";
        var originalSubscribers = DocumentUiFixture.Subscribers(original);
        var nextSubscribers = DocumentUiFixture.Subscribers(next);
        var view = EditorInspectorView.Create(previous.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view);
        ui.Update();
        var semantic = new SemanticUiInput(ui);
        var id = InspectorSemanticIds.Field(address.Item1, address.Item2);
        var editor = Assert.IsType<RichTextEditor>(semantic.Control(id));
        var sectionHeader = semantic.Control(InspectorSemanticIds.Component(address.Item1));
        semantic.Click(id);

        view.DataContext = replacement.Model;
        Assert.True(view.ComponentListPart.IsInputBlocked);
        Assert.Equal("replacement draft", editor.Text);
        Assert.False(ui.HandleInput(new(InputKind.Text, Text: "blocked")).Handled);
        Assert.Equal("replacement draft", next.Value);
        Assert.Equal(originalSubscribers, DocumentUiFixture.Subscribers(original));
        view.DataContext = previous.Model;
        Assert.Equal("original draft", editor.Text);
        Assert.Equal(nextSubscribers, DocumentUiFixture.Subscribers(next));
        ui.Update();
        Assert.True(semantic.IsFocused(id));

        semantic.Send(id, new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        semantic.Send(id, new(InputKind.Text, Text: "replacement draft"));
        Assert.True(editor.CanUndo);
        view.DataContext = replacement.Model;
        ui.Update();
        Assert.False(view.ComponentListPart.IsInputBlocked);
        Assert.Same(sectionHeader, semantic.Control(InspectorSemanticIds.Component(address.Item1)));
        Assert.Same(editor, semantic.Control(id));
        Assert.True(semantic.IsFocused(id));
        Assert.False(editor.CanUndo);
        semantic.Send(id, new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        semantic.Send(id, new(InputKind.Text, Text: "edited"));
        Assert.Equal("edited", next.Value);
        Assert.Equal("replacement draft", original.Value);

        ui.Dispose();
        Assert.Equal(nextSubscribers, DocumentUiFixture.Subscribers(next));
        Assert.Equal(originalSubscribers, DocumentUiFixture.Subscribers(original));
    }

    [Fact]
    public void ReplacingAndReorderingFieldsKeepsTheFocusedEditorByComponentAndKey()
    {
        using var fixture = new InspectorFixture();
        using var model = new ProjectedFieldsModel(fixture);
        model.Refresh(InspectorFixture.Child);
        var component = model.Components.Single(item => item.Id == DocumentData.Custom);
        var original = component.Properties.Single(property => property.Key == "text");
        var flag = component.Properties.Single(property => property.Key == "flag");
        var number = component.Properties.Single(property => property.Key == "number");
        original.Value = "original draft";
        model.Present(component with { Properties = [flag, original, number] });
        var originalSubscribers = DocumentUiFixture.Subscribers(original);
        var numberSubscribers = DocumentUiFixture.Subscribers(number);
        using var view = EditorInspectorView.Create(model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view);
        var input = new SemanticUiInput(ui);
        var id = InspectorSemanticIds.Field(component.Id, original.Key);
        var editor = Assert.IsType<RichTextEditor>(input.Control(id));
        var removed = input.Control(InspectorSemanticIds.Field(component.Id, number.Key));
        input.Click(id);
        Assert.True(DocumentUiFixture.Subscribers(original) > originalSubscribers);

        var replacement = new InspectorProperty(component.Id, original.Schema, "Новое поле", PropertyValue.From("baseline"))
        {
            Value = "replacement draft"
        };
        model.Present(component with { Title = "Новый компонент", Properties = [replacement, flag] });
        Assert.True(view.ComponentListPart.IsInputBlocked);
        ui.Update();

        Assert.False(view.ComponentListPart.IsInputBlocked);
        Assert.Same(editor, input.Control(id));
        Assert.True(input.IsFocused(id));
        Assert.Equal("replacement draft", editor.Text);
        Assert.Contains("Новый компонент", editor.AccessibleName);
        Assert.Equal(InspectorSemanticIds.FieldRow(component.Id, replacement.Key), Section(view, component.Id).Body.Children[0].SemanticId);
        Assert.True(removed.IsDisposed);
        Assert.Equal(numberSubscribers, DocumentUiFixture.Subscribers(number));
        Assert.Equal(originalSubscribers, DocumentUiFixture.Subscribers(original));

        input.Send(id, new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        input.Send(id, new(InputKind.Text, Text: "edited"));
        Assert.Equal("edited", replacement.Value);
        Assert.Equal("original draft", original.Value);
    }

    [Fact]
    public void DataContextReplacement_PreservesStyledEnablementOfDynamicParts()
    {
        using var previous = new InspectorFixture();
        using var current = new InspectorFixture();
        var style = new EditorInspectorViewStyle();
        var view = EditorInspectorView.Create(previous.Model, style);
        using var ui = InspectorFixture.Ui(view);
        ui.Update();

        Element[] parts = [view.ComponentListPart, view.AddChoicesPart, view.RemovedPart];
        Assert.All(parts, part => Assert.True(part.IsEnabled));
        view.DataContext = current.Model;
        Assert.All(parts, part =>
        {
            Assert.True(part.IsInputBlocked);
            Assert.True(part.IsEnabled);
        });

        view.WithViewStyle(new DisabledDynamicPartsStyle());
        ui.Update();
        Assert.All(parts, part =>
        {
            Assert.False(part.IsInputBlocked);
            Assert.False(part.IsEnabled);
        });

        view.WithViewStyle(style);
        ui.Update();
        Assert.All(parts, part => Assert.True(part.IsEnabled));
        view.WithViewStyle(new DisabledDynamicPartsStyle());
        ui.Update();
        Assert.All(parts, part => Assert.False(part.IsEnabled));
    }

    [Fact]
    public void SchemaEditors_UseCheckboxTextAndMultilineControlsAndRemoveSectionsAbsentFromSelection()
    {
        using var test = new InspectorFixture();
        var view = new EditorInspectorView(test.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view); ui.Update();
        Assert.Same(test.Model, view.DataContext); Assert.Equal(5, RenderedComponents(view).Length); Assert.Equal(23, RenderedFieldRows(view).Count());
        var flag = Assert.IsType<CheckBox>(Field(view, (DocumentData.Custom, "flag")).Input);
        Assert.Equal(26f, flag.Height);
        Assert.Equal(new Thickness(28, 2, 4, 2), flag.Padding);
        Assert.IsType<TextBox>(Field(view, (DocumentData.Custom, "integer")).Input);
        Assert.IsType<TextBox>(Field(view, (DocumentData.Custom, "number")).Input);
        Assert.Equal(12f, Field(view, (DocumentData.Custom, "number")).Input.FontSize);
        Assert.Equal(new Thickness(4, 2, 4, 2), Field(view, (DocumentData.Custom, "number")).Input.Padding);
        Assert.Equal(26f, Field(view, (DocumentData.Custom, "number")).Input.Height);
        Assert.Equal(ControlTone.Accent, view.ApplyPart.Tone);
        var text = Assert.IsType<RichTextEditor>(Field(view, (DocumentData.Custom, "text")).Input);
        Assert.NotSame(text, Field(view, (DocumentData.Local, "text")).Input);
        Assert.Equal(DocumentData.Text, text.Text); Assert.False(text.Options.IsReadOnly);
        Assert.Equal(new Thickness(4), text.Padding);
        var nullable = Field(view, (DocumentData.Custom, "nullable"));
        Assert.True(nullable.Null!.IsChecked); Assert.False(nullable.Input.IsEnabled);
        Assert.Equal(58f, nullable.Null.Width);
        Assert.Equal(10f, nullable.Null.FontSize);
        var row = InspectorFixture.FieldRow(new(ui), DocumentData.Custom, "nullable");
        Assert.Equal(88f, row.LabelWidth);
        Assert.Equal(80f, row.MinimumValueWidth);
        Assert.Equal(11f, row.Label.FontSize);
        Assert.True(row.Empty.IsVisible);
        Assert.Equal(26f, row.Empty.Height);
        Assert.Equal(view.Theme.Disabled, row.Empty.Foreground);
        Assert.Null(Field(view, (DocumentData.Custom, "text")).Null);
        Assert.False(view.ApplyPart.IsEnabled);
        var interaction = Field(view, (DocumentData.Interaction, "enabled")).Input;

        test.Model.Refresh(InspectorFixture.Parent); ui.Update();
        Assert.Equal(2, RenderedComponents(view).Length); Assert.Equal(14, RenderedFieldRows(view).Count());
        Assert.DoesNotContain(DocumentData.Appearance, RenderedComponents(view)); Assert.DoesNotContain(DocumentData.Interaction, RenderedComponents(view));
        Assert.True(interaction.IsDisposed);
        var semantic = new SemanticUiInput(ui);
        Assert.Equal(UiSemanticTargetStatus.Ready, semantic.Target(InspectorSemanticIds.Restore(DocumentData.Appearance)));
        Assert.Equal(UiSemanticTargetStatus.Ready, semantic.Target(InspectorSemanticIds.Restore(DocumentData.Interaction)));
        test.Model.Refresh(null); ui.Update();
        Assert.Empty(RenderedComponents(view)); Assert.Empty(RenderedFieldRows(view)); Assert.True(view.EmptyPart.IsVisible);
        Assert.Equal("Сущность не выбрана", view.EmptyPart.Value);
        Assert.False(view.ApplyPart.IsEnabled); Assert.False(view.AddComponentPart.IsEnabled);
    }

    [Fact]
    public void TypedInputs_CommitBooleanNullIntegerAndMultilineTextAsOneTransactionThroughButtons()
    {
        using var test = new InspectorFixture();
        var view = new EditorInspectorView(test.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view); ui.Update();
        var boolean = Assert.IsType<CheckBox>(Field(view, (DocumentData.Custom, "flag")).Input);
        Click(ui, view, boolean); Assert.True(test.Property(DocumentData.Custom, "flag").BooleanValue);
        var nullable = Field(view, (DocumentData.Custom, "nullable"));
        Click(ui, view, nullable.Null!); Assert.False(test.Property(DocumentData.Custom, "nullable").IsNull); Assert.True(nullable.Input.IsEnabled);
        Enter(ui, view, nullable.Input, "");
        Enter(ui, view, Field(view, (DocumentData.Custom, "integer")).Input, "-9223372036854775808");
        const string edited = "UI text\nМир 🛰️";
        Enter(ui, view, Field(view, (DocumentData.Custom, "text")).Input, edited);
        Assert.True(view.ApplyPart.IsEnabled); Assert.False(view.AddComponentPart.IsEnabled);
        Click(ui, view, view.ApplyPart); ui.Update();

        var state = test.Owner.Document.Read().Content!; var custom = state.Resolved.Entities[DocumentData.Child].Components[DocumentData.Custom];
        Assert.True(custom.Properties["flag"].Value.GetBoolean()); Assert.Equal(long.MinValue, custom.Properties["integer"].Value.GetInteger());
        Assert.Equal("", custom.Properties["nullable"].Value.GetString()); Assert.Equal(edited, custom.Properties["text"].Value.GetString());
        Assert.Equal(1, state.UndoCount); Assert.False(test.Model.HasDraft); Assert.True(view.UndoPart.IsEnabled);
        Click(ui, view, view.UndoPart); ui.Update();
        Assert.False(boolean.IsChecked); Assert.True(nullable.Null!.IsChecked); Assert.False(test.Owner.Document.Read().IsDirty);
        Click(ui, view, view.RedoPart); ui.Update();
        Assert.Equal(edited, Assert.IsType<RichTextEditor>(Field(view, (DocumentData.Custom, "text")).Input).Text);
        Assert.True(boolean.IsChecked); Assert.False(nullable.Null!.IsChecked);
    }

    [Fact]
    public void ThemeRefreshAndStyleChange_PreserveRetainedEditorsDraftFocusSelectionAndScroll()
    {
        using var test = new InspectorFixture();
        var view = new EditorInspectorView(test.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view); ui.Update();
        var address = (DocumentData.Custom, "text"); var input = Assert.IsType<RichTextEditor>(Field(view, address).Input);
        Enter(ui, view, input, "retained draft\nМир");
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        var selection = input.SelectionLength; var offset = view.ScrollPart.Offset;
        var tree = DocumentUiFixture.Tree(view).ToArray(); var row = Field(view, address).Row;
        test.Refresh(); ui.Update(); ui.SetTheme(Theme.Light); view.WithViewStyle(new EditorInspectorViewStyle()); ui.Update();
        Assert.Same(input, Field(view, address).Input); Assert.Same(row, Field(view, address).Row);
        Assert.Equal(tree, DocumentUiFixture.Tree(view)); Assert.True(input.IsFocused);
        Assert.Equal(selection, input.SelectionLength); Assert.Equal("retained draft\nМир", input.Text);
        Assert.Equal(offset, view.ScrollPart.Offset); Assert.True(test.Model.HasDraft); Assert.True(view.ApplyPart.IsEnabled);
        Assert.Equal(Theme.Light.Error, view.ErrorPart.Foreground);
        test.Refresh(); Assert.False(ui.Update());
    }

    [Fact]
    public void Keyboard_ExplicitCommitCancelAndSharedHistoryRespectMultilineEditorsOwnUndo()
    {
        using var test = new InspectorFixture();
        var view = new EditorInspectorView(test.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view); ui.Update();
        var input = Assert.IsType<RichTextEditor>(Field(view, (DocumentData.Custom, "text")).Input);
        Enter(ui, view, input, "local edit");
        Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Z, Control: true)).Handled); ui.Update();
        Assert.Equal(7, test.Owner.Document.Read().Content!.Document.Revision);
        Assert.Equal(DocumentData.Text, input.Text); Assert.False(test.Model.HasDraft);
        Enter(ui, view, input, "committed text");
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter, Control: true)); ui.Update();
        Assert.Equal("committed text", test.Owner.Document.Read().Content!.Resolved.Entities[DocumentData.Child].Components[DocumentData.Custom].Properties["text"].Value.GetString());
        Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
        Enter(ui, view, input, "cancel me");
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape));
        Assert.False(test.Model.HasDraft, $"Error={test.Model.ErrorText}");
        Assert.Equal("committed text", test.Property(DocumentData.Custom, "text").Value);
        ui.Update(); ui.Update();
        Assert.Equal("committed text", input.Text); Assert.False(test.Model.HasDraft);
        ui.Focus(view.UndoPart); Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Z, Control: true)).Handled); ui.Update(); ui.Update();
        Assert.Equal(DocumentData.Text, input.Text); Assert.False(test.Owner.Document.Read().IsDirty);
        ui.Focus(view.RedoPart); Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Y, Control: true)).Handled); ui.Update(); ui.Update();
        Assert.Equal("committed text", input.Text); Assert.Equal(1, test.Owner.Document.Read().Content!.UndoCount);
    }

    [Fact]
    public void FieldValidation_ShowsAddressedErrorAndCancelRestoresControlWithoutPublishingOtherDrafts()
    {
        using var test = new InspectorFixture();
        var view = new EditorInspectorView(test.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view); ui.Update();
        Enter(ui, view, Field(view, (DocumentData.Custom, "number")).Input, "NaN");
        Enter(ui, view, Field(view, (DocumentData.Custom, "text")).Input, "do not publish");
        var field = test.Property(DocumentData.Custom, "number");
        var error = Field(view, (DocumentData.Custom, "number")).Input;
        Assert.True(error.HasError); Assert.Equal(field.Error, error.ErrorMessage); Assert.True(error.ValidationIconBounds.Width > 0);
        Assert.Contains(field.Error, view.ErrorPart.Text);
        Assert.False(view.ApplyPart.IsEnabled); Assert.True(view.CancelPart.IsEnabled);
        Click(ui, view, view.ApplyPart); Assert.Equal(0, test.Owner.Document.Read().Content!.UndoCount);
        Click(ui, view, view.CancelPart); ui.Update();
        Assert.Equal("1", Assert.IsType<TextBox>(Field(view, (DocumentData.Custom, "number")).Input).Value);
        Assert.Equal(DocumentData.Text, Assert.IsType<RichTextEditor>(Field(view, (DocumentData.Custom, "text")).Input).Text);
        Assert.False(error.HasError); Assert.Empty(error.ErrorMessage); Assert.Equal(default, error.ValidationIconBounds);
        Assert.False(test.Model.HasDraft); Assert.False(test.Owner.Document.Read().IsDirty);
    }

    [Fact]
    public void ComponentChanges_DisposeOnlyRemovedCardAndRetainUnchangedEditorsAndExpansion()
    {
        using var test = new InspectorFixture();
        var view = new EditorInspectorView(test.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view); ui.Update();
        var unchanged = Field(view, (DocumentData.Custom, "text")).Input;
        var localCard = Section(view, DocumentData.Local); var localInput = Field(view, (DocumentData.Local, "text")).Input;
        var header = Section(view, DocumentData.Custom).Header; Click(ui, view, header);
        Assert.False(Section(view, DocumentData.Custom).Body.IsVisible);
        Click(ui, view, localCard.Remove); ui.Update();
        Assert.DoesNotContain(DocumentData.Local, RenderedComponents(view)); Assert.True(localInput.IsDisposed);
        Assert.Same(unchanged, Field(view, (DocumentData.Custom, "text")).Input); Assert.False(unchanged.IsDisposed);
        Assert.False(Section(view, DocumentData.Custom).Body.IsVisible);
        Click(ui, view, view.UndoPart); ui.Update();
        Assert.Contains(DocumentData.Local, RenderedComponents(view)); Assert.NotSame(localInput, Field(view, (DocumentData.Local, "text")).Input);
        Assert.Same(unchanged, Field(view, (DocumentData.Custom, "text")).Input); Assert.False(Section(view, DocumentData.Custom).Body.IsVisible);
        Assert.False(test.Owner.Document.Read().IsDirty);
    }

    [Fact]
    public void ResetAndRestoreButtons_UseInheritanceInsteadOfCreatingDuplicateOccurrences()
    {
        using var test = new InspectorFixture();
        var view = new EditorInspectorView(test.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view); ui.Update();
        var reset = Field(view, (DocumentData.Custom, "nullable")).Reset;
        var input = new SemanticUiInput(ui);
        var resetId = $"editor.inspector.reset.{DocumentData.Custom.Value:N}.nullable";
        var restoreId = $"editor.inspector.component.{DocumentData.Interaction.Value:N}.restore";
        Assert.False(reset.IsVisible);
        Assert.Equal(UiSemanticTargetStatus.Hidden, input.Target(resetId));
        input.Click($"editor.inspector.component.{DocumentData.Custom.Value:N}.details");
        Assert.True(reset.IsVisible);
        input.Click(resetId);
        Assert.True(test.Property(DocumentData.Custom, "nullable").IsReset);
        input.Click("editor.inspector.apply");
        Assert.Equal("inherited", Assert.IsType<RichTextEditor>(Field(view, (DocumentData.Custom, "nullable")).Input).Text);
        Assert.False(reset.IsEnabled);
        test.Model.Refresh(InspectorFixture.Parent); ui.Update();
        var count = RenderedComponents(view).Length;
        input.Click(restoreId);
        Assert.Equal(count + 1, RenderedComponents(view).Length); Assert.Contains(DocumentData.Interaction, RenderedComponents(view));
        Assert.Equal(UiSemanticTargetStatus.NotFound, input.Target(restoreId));
        Assert.Equal(2, test.Owner.Document.Read().Content!.UndoCount);
    }

    [Fact]
    public void SchemaChoices_AddCorrectOccurrenceAndApplyScopedStylesToNewDynamicEditors()
    {
        using var test = new InspectorFixture();
        var view = new EditorInspectorView(test.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view); ui.Update();
        var before = RenderedComponents(view).ToHashSet(); Assert.False(view.AddChoicesPart.IsVisible);
        var input = new SemanticUiInput(ui);
        var choice = $"editor.inspector.add-component.{DocumentData.CustomType.Value:N}.2";
        Assert.Equal(UiSemanticTargetStatus.Hidden, input.Target(choice));
        input.Click(InspectorSemanticIds.AddComponent); Assert.True(view.AddChoicesPart.IsVisible);
        input.RejectDisabledClick(InspectorSemanticIds.AddChoice(BuiltInComponents.TransformId, 1));
        input.Click(choice);
        Assert.False(view.AddChoicesPart.IsVisible); Assert.Equal(6, RenderedComponents(view).Length);
        var added = Assert.Single(RenderedComponents(view), id => !before.Contains(id));
        var state = test.Owner.Document.Read().Content!;
        Assert.Equal(DocumentData.CustomType, state.Resolved.Entities[DocumentData.Child].Components[added].TypeId);
        Assert.Equal(2, state.Resolved.Entities[DocumentData.Child].Components[added].SchemaVersion); Assert.Equal(1, state.UndoCount);
        var number = Assert.IsType<TextBox>(Field(view, (added, "number")).Input);
        Assert.Equal(12f, number.FontSize); Assert.Equal(new Thickness(4, 2, 4, 2), number.Padding);
        Assert.Equal(26f, number.Height); Assert.Equal("1", number.Value);
        Assert.True(number.Bounds.Width > 0); Assert.True(number.Bounds.X + number.Bounds.Width <= Section(view, added).Body.Bounds.X + Section(view, added).Body.Bounds.Width + .01f);
        var multiline = Assert.IsType<RichTextEditor>(Field(view, (added, "text")).Input);
        Assert.True(float.IsNaN(multiline.Height)); Assert.Equal(18f, multiline.MinimumContentHeight); Assert.Equal(70f, multiline.MaximumContentHeight);
        Assert.InRange(multiline.Bounds.Height, 26f, 78f);
        Assert.True(Assert.IsType<CheckBox>(Field(view, (added, "flag")).Input).IsChecked);
        Assert.True(Field(view, (added, "nullable")).Null!.IsChecked);
    }

    [Fact]
    public void Disposal_DetachesDynamicBindingsAndLeavesBorrowedModelDocumentAndPreviewAlive()
    {
        using var test = new InspectorFixture();
        var view = new EditorInspectorView(test.Model, new EditorInspectorViewStyle()); var ui = InspectorFixture.Ui(view); ui.Update();
        var input = Assert.IsType<RichTextEditor>(Field(view, (DocumentData.Custom, "text")).Input);
        var tree = DocumentUiFixture.Tree(view).ToArray(); ui.Dispose();
        Assert.True(view.IsDisposed); Assert.All(tree, item => Assert.True(item.IsDisposed));
        test.Property(DocumentData.Custom, "text").Value = "after disposal"; test.Model.Apply();
        Assert.Equal("after disposal", test.Owner.Document.Read().Content!.Resolved.Entities[DocumentData.Child].Components[DocumentData.Custom].Properties["text"].Value.GetString());
        Assert.Equal(DocumentData.Text, input.Text); Assert.False(test.Owner.Commands.Read().Closed);
        Assert.Equal(0, test.Owner.Authoring.Products[0].Disposals);
        test.Model.ShowPreview(); DocumentUiFixture.Wait(test.Preview.Pending); Assert.Equal(8, test.Preview.Read().Presented!.Revision);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StyleFailure_CleansUnpublishedFormAndAggregatesCleanupFailureWithoutOwningModel(bool cleanupFailure)
    {
        using var test = new InspectorFixture();
        Element[] unpublished = [];
        var failure = new IOException("inspector style failed"); var cleanup = new IOException("inspector cleanup failed");
        var resource = new Resource(cleanupFailure ? cleanup : null);
        using var draft = new EditorInspectorView(test.Model, new FailingStyle(view =>
        {
            unpublished = [view.FormPart, view.ScrollPart, view.ComponentListPart];
            view.FormPart.Own(resource);
        }, failure));
        var error = Record.Exception(() => InspectorFixture.Ui(draft));
        if (cleanupFailure) Assert.Collection(Assert.IsType<AggregateException>(error).Flatten().InnerExceptions, item => Assert.Same(failure, item), item => Assert.Same(cleanup, item));
        else Assert.Same(failure, error);
        Assert.Equal(1, resource.Disposals);
        Assert.False(draft.IsDisposed);
        Assert.False(draft.IsAttached);
        Assert.Null(draft.Child);
        Assert.All(unpublished, part => Assert.True(part.IsDisposed));
        test.Property(DocumentData.Custom, "flag").BooleanValue = true; test.Model.Apply();
        Assert.True(test.Owner.Document.Read().Content!.Resolved.Entities[DocumentData.Child].Components[DocumentData.Custom].Properties["flag"].Value.GetBoolean());
        Assert.False(test.Owner.Commands.Read().Closed);
    }

    [Fact]
    public void EmptyPartCaption_FollowsTypedSelectionThroughBindingConverter()
    {
        using var test = new InspectorFixture();
        using var view = EditorInspectorView.Create(test.Model, new EditorInspectorViewStyle());
        var host = new Panel().WithChildren(view);
        using var ui = InspectorFixture.Ui(host);
        ui.Update();

        test.Refresh(InspectorFixture.Child);
        ui.Update();
        var id = DocumentData.Child.Value.ToString("D");
        Assert.Equal(id[..8] + "…" + id[^8..], view.EmptyPart.Value);

        test.Model.Refresh(null);
        ui.Update();
        Assert.True(view.EmptyPart.IsVisible);
        Assert.Equal("Сущность не выбрана", view.EmptyPart.Value);
    }

    [Fact]
    public void EmptyPartCaption_ExplainsMissingSceneDocument() =>
        Assert.Equal("Нет открытой authoring-сцены", InspectorSelectionText.Describe(new InspectorSelection(null, false)));

    private static void Click(IUiSession ui, EditorInspectorView view, Button button)
    {
        ui.Update(); view.ScrollPart.BringIntoView(button.Bounds); ui.Update();
        DocumentUiFixture.Click(ui, button); ui.Update();
    }
    private static void Enter(IUiSession ui, EditorInspectorView view, Element input, string value)
    {
        ui.Update(); view.ScrollPart.BringIntoView(input.Bounds); ui.Update(); ui.Focus(input);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        if (value.Length == 0) ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Backspace));
        else if (input is RichTextEditor)
        {
            var lines = value.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                if (i != 0) ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter));
                if (lines[i].Length != 0) ui.HandleInput(new(InputKind.Text, Text: lines[i]));
            }
        }
        else ui.HandleInput(new(InputKind.Text, Text: value));
        ui.Update();
    }
    private sealed class ProjectedFieldsModel(InspectorFixture fixture)
        : EditorInspectorViewModel(fixture.Owner.Commands, fixture.Preview), IEditorInspectorViewModel
    {
        private IReadOnlyList<InspectorComponent> _visibleComponents = [];
        IReadOnlyList<InspectorComponent> IEditorInspectorViewModel.Components => _visibleComponents;

        internal void Present(InspectorComponent component)
        {
            _visibleComponents = [component];
            OnPropertyChanged(nameof(Components));
        }
    }

    private sealed class DisabledDynamicPartsStyle : IViewStyle<EditorInspectorView>
    {
        public void Configure(IViewStyleBuilder<EditorInspectorView> styles)
        {
            new EditorInspectorViewStyle().Configure(styles);
            styles.Part(view => view.ComponentListPart).Set(UiProperties.Enabled, false);
            styles.Part(view => view.AddChoicesPart).Set(UiProperties.Enabled, false);
            styles.Part(view => view.RemovedPart).Set(UiProperties.Enabled, false);
        }
    }

    private sealed class FailingStyle(Action<EditorInspectorView> capture, Exception failure) : IViewStyle<EditorInspectorView>
    { public void Configure(IViewStyleBuilder<EditorInspectorView> styles) { styles.Part(view => { capture(view); return view.ErrorPart; }).FontSize(13); throw failure; } }
    private sealed class Resource(Exception? failure) : IDisposable
    { public int Disposals; public void Dispose() { Disposals++; if (failure != null) throw failure; } }
}
