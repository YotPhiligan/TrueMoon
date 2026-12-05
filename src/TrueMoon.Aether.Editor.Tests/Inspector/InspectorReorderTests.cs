using static AetherGuiConsumer.InspectorUiProbe;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Argentis.Editors;
using TrueMoon.Aether.Scenes;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using Xunit;
using Xunit.Abstractions;

namespace TrueMoon.Aether.Editor.Tests.Inspector;

public sealed class InspectorReorderTests(ITestOutputHelper output)
{
    [Fact]
    public void RenamingComponentAndReorderingStringField_UpdatesNamesAndKeepsFocusedDraft()
    {
        using var fixture = new InspectorFixture();
        using var model = new SectionProjection(fixture);
        model.Refresh(InspectorFixture.Child);
        var component = model.Components.Single(item => item.Id == DocumentData.Custom);
        var address = (component.Id, "text");
        model.Present([component]);
        var view = EditorInspectorView.Create(model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view);
        var input = new SemanticUiInput(ui);
        input.Drain();
        var textId = $"editor.inspector.field.{component.Id.Value:N}.text";
        var field = Field(view, address);
        var editor = Assert.IsType<RichTextEditor>(input.Control(textId));
        input.Click(textId);
        input.Send(textId, new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        input.Send(textId, new(InputKind.Text, Text: "unsaved"));
        Assert.Equal("unsaved", field.Property.Value);

        var rows = Section(view, component.Id).Body.Children;
        Assert.NotSame(field.Row, rows[0]);
        const string title = "Renamed component";
        model.Present([component with { Title = title }]);
        ui.Update();
        Assert.Equal(title, Section(view, component.Id).Header.Value);
        Assert.Equal($"{title} {field.Property.Label}", editor.AccessibleName);
        var renamed = Field(view, address);
        Assert.Equal($"Сбросить {title} · {field.Property.Label} к наследуемому значению или умолчанию", renamed.Reset.AccessibleName);
        Assert.Equal(renamed.Reset.AccessibleName, renamed.Reset.Tooltip);
        Assert.Equal(renamed.Reset.AccessibleName + " · сейчас недоступно", renamed.Reset.DisabledTooltip);
        Assert.Same(editor, renamed.Input);
        var nullable = Field(view, (component.Id, "nullable"));
        Assert.Equal($"Нет значения · {title} nullable", nullable.Null!.AccessibleName);
        Assert.Equal($"{title} nullable: null", InspectorFixture.FieldRow(input, component.Id, "nullable").Empty.AccessibleName);
        Assert.True(input.IsFocused(textId));
        Assert.Equal("unsaved", field.Property.Value);

        model.Present([component with
        {
            Title = title,
            Properties = [field.Property, .. component.Properties.Where(p => p != field.Property)]
        }]);
        ui.Update();

        Assert.Same(field.Row, rows[0]);
        Assert.Same(editor, input.Control(textId));
        Assert.True(input.IsFocused(textId));
        Assert.Equal("unsaved", editor.Text);
        Assert.True(field.Property.HasDraft);
        input.Send(textId, new(InputKind.Text, Text: "!"));
        Assert.Equal("unsaved!", Field(view, address).Property.Value);
        var document = fixture.Owner.Document.Read().Content!;
        Assert.Equal(DocumentData.Text, document.Resolved.Entities[DocumentData.Child].Components[component.Id].Properties["text"].Value.GetString());
        Assert.Equal(0, document.UndoCount);
    }

    [Fact]
    public void ChangingNeighbor_KeepsTransformEditorAttachedFocusedAndEditingItsDraft()
    {
        using var fixture = new InspectorFixture();
        using var model = new SectionProjection(fixture);
        model.Refresh(InspectorFixture.Child);
        var transform = model.Components.Single(c => c.Id == DocumentData.Transform);
        var neighbor = model.Components.Single(c => c.Id == DocumentData.Custom);
        InspectorComponent[] alone = [transform], first = [transform, neighbor], second = [neighbor, transform];
        model.Present(alone);
        var view = EditorInspectorView.Create(model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view, width: 336, height: 600);
        ui.Update();
        var address = (transform.Id, "x");
        var input = Assert.IsType<TextBox>(Field(view, address).Input);
        ui.Focus(input);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        ui.HandleInput(new(InputKind.Text, Text: "42"));
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Left, Shift: true));
        ui.Update();
        Assert.Equal("42", Field(view, address).Property.Value);
        Assert.True(input.IsFocused);
        Assert.Equal((1, 1), (input.SelectionStart, input.SelectionLength));

        var attachmentChanges = 0;
        input.AttachmentChanged += () => attachmentChanges++;
        model.Present(second); ui.Update();
        var neighborSection = Section(view, neighbor.Id).Section;
        var originalRows = RenderedFieldRows(view).ToDictionary(row => row.SemanticId!);
        var diagnostics = ui.EnableDiagnostics();
        // The normal regression takes one round trip. The optional profile repeats the exact same
        // model notification on a real CPU surface; no timing or allocation threshold is an assertion.
        var profile = Environment.GetEnvironmentVariable("TRUEMOON_EDITOR_REORDER_PROFILE") == "1";
        var warmup = profile ? 8 : 0;
        var samples = profile ? 32 : 2;
        var update = new double[samples]; var layout = new double[samples]; var draw = new double[samples];
        var bytes = new long[samples];
        for (var i = -warmup; i < samples; i++)
        {
            var order = (i & 1) == 0 ? first : second;
            var allocated = GC.GetAllocatedBytesForCurrentThread();
            model.Present(order);
            Assert.True(ui.Update());
            var allocatedInFrame = GC.GetAllocatedBytesForCurrentThread() - allocated;
            if (i >= 0)
            {
                var frame = diagnostics.Snapshot;
                update[i] = frame.Update.Last.TotalMicroseconds;
                layout[i] = (frame.Measure.Last + frame.Arrange.Last).TotalMicroseconds;
                draw[i] = frame.Render.Last.TotalMicroseconds;
                bytes[i] = allocatedInFrame;
            }
            Assert.Same(Section(view, order[0].Id).Section, view.ComponentListPart.Children[0]);
            Assert.Same(Section(view, order[1].Id).Section, view.ComponentListPart.Children[1]);
            Assert.Equal(originalRows.Count, RenderedFieldRows(view).Count());
            foreach (var (id, row) in originalRows) Assert.Same(row, Target<VStack>(view, id));
        }
        if (profile)
        {
            static double P95(double[] values) { Array.Sort(values); return values[(int)Math.Ceiling(values.Length * .95) - 1]; }
            output.WriteLine($"Reorder: samples={samples}, live rows={originalRows.Count}, attachment changes={attachmentChanges}, bytes/frame={bytes.Average():F0}, p95 us update={P95(update):F1}, layout={P95(layout):F1}, draw={P95(draw):F1}");
        }

        model.Present([neighbor with { Title = "Updated neighbor" }, transform]); ui.Update();
        Assert.Equal("Updated neighbor", Section(view, neighbor.Id).Header.Value);
        Assert.Same(neighborSection, Section(view, neighbor.Id).Section);
        model.Present(alone); ui.Update();
        Assert.True(neighborSection.IsDisposed);
        Assert.Same(input, Field(view, address).Input);
        Assert.Equal(0, attachmentChanges);
        var focused = Assert.Single(ui.CaptureSemantics().Nodes, n => n.IsFocused);
        Assert.Equal($"editor.inspector.transform.{transform.Id.Value:N}.x", focused.Id);
        Assert.Equal((1, 1), (input.SelectionStart, input.SelectionLength));
        Assert.True(ui.HandleInput(new(InputKind.Text, Text: "3")).Handled);
        Assert.Equal("43", Field(view, address).Property.Value);
        Assert.True(model.HasDraft);
        Assert.Equal(0, fixture.Owner.Document.Read().Content!.UndoCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReplacingPropertyAtSameAddress_RoutesInputToNewSourceAndPreservesNeighbor(bool changesEditorType)
    {
        using var fixture = new InspectorFixture();
        using var model = new SectionProjection(fixture);
        model.Refresh(InspectorFixture.Child);
        var transform = model.Components.Single(c => c.Id == DocumentData.Transform);
        var component = model.Components.Single(c => c.Id == DocumentData.Custom);
        var address = (component.Id, "number");
        var neighborAddress = (transform.Id, "x");
        model.Present([transform, component]);
        var view = EditorInspectorView.Create(model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(view);
        ui.Update();
        var previous = Field(view, address);
        var neighbor = Field(view, neighborAddress);
        var neighborInput = Assert.IsType<TextBox>(neighbor.Input);
        ui.Focus(neighborInput);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        Assert.True(ui.HandleInput(new(InputKind.Text, Text: "42")).Handled);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Left, Shift: true));
        ui.Update();

        var initialValue = changesEditorType ? PropertyValue.From(false) : PropertyValue.From(8.5);
        var schema = changesEditorType ? new ComponentPropertySchema(address.Item2, PropertyValueKind.Boolean, initialValue) : previous.Property.Schema;
        var replacement = new InspectorProperty(component.Id, schema, previous.Property.Label, static () => { });
        replacement.Load(initialValue, "replacement", local: true);
        replacement.Enable(true);
        var previousValue = previous.Property.Value;
        model.Present([transform, component with
        {
            Properties = component.Properties.Select(field => field == previous.Property ? replacement : field).ToArray()
        }]);
        ui.Update();

        var current = Field(view, address);
        Assert.Same(replacement, current.Property);
        Assert.Equal(changesEditorType, previous.Row.IsDisposed);
        Assert.Equal(changesEditorType, previous.Input.IsDisposed);
        if (!changesEditorType) Assert.Same(previous.Input, current.Input);
        Assert.Same(neighbor.Row, Field(view, neighborAddress).Row);
        Assert.True(neighborInput.IsFocused);
        Assert.Equal((1, 1), (neighborInput.SelectionStart, neighborInput.SelectionLength));
        Assert.Equal("42", neighborInput.Value);

        if (changesEditorType)
        {
            var toggle = Assert.IsType<CheckBox>(current.Input);
            Assert.False(toggle.IsChecked);
            ui.Focus(toggle);
            ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Space));
            Assert.True(ui.HandleInput(new(InputKind.KeyUp, Key: UiKey.Space)).Handled);
            Assert.True(replacement.BooleanValue);
        }
        else
        {
            var input = Assert.IsType<TextBox>(current.Input);
            Assert.Equal("8.5", input.Value);
            ui.Focus(input);
            ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
            Assert.True(ui.HandleInput(new(InputKind.Text, Text: "12.5")).Handled);
            Assert.Equal("12.5", replacement.Value);
        }
        ui.Update();
        Assert.Equal(previousValue, previous.Property.Value);
        Assert.Equal("42", neighbor.Property.Value);
        Assert.Equal(0, fixture.Owner.Document.Read().Content!.UndoCount);
    }

    // The projection changes the published fields or order, not how UiSession routes input.
    private sealed class SectionProjection(InspectorFixture fixture)
        : EditorInspectorViewModel(fixture.Owner.Commands, fixture.Preview), IEditorInspectorViewModel
    {
        private IReadOnlyList<InspectorComponent> _visible = [];
        IReadOnlyList<InspectorComponent> IEditorInspectorViewModel.Components => _visible;
        internal void Present(IReadOnlyList<InspectorComponent> components)
        {
            _visible = components;
            OnPropertyChanged(nameof(Components));
        }
    }
}
