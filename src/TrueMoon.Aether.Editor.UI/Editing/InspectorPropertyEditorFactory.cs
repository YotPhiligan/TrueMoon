using TrueMoon.Aether.Scenes;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis;
using static TrueMoon.Aether.Editor.UI.Editing.EditorInspectorView;

namespace TrueMoon.Aether.Editor.UI.Editing;

internal static class InspectorPropertyEditorFactory
{
    internal static FieldRow CreateString(IUiBuildContext<IEditorInspectorViewModel> ui, InspectorFieldBinding<InspectorProperty> binding,
        string component, bool showDetails)
    {
        var property = binding.DataContext!;
        var input = ui.RichTextEditor(new() { WordWrap = true }).WithRole(EditorInspectorViewStyle.InspectorString)
            .SemanticId(InspectorSemanticIds.Field(property.ComponentId, property.Key))
            .AccessibleName(InputName(component, property)).MinWidth(0)
            .Configure(editor =>
            {
                editor.MinHeight = 0;
                editor.ColorRole = EditorColorRole.Text;
            })
            .BindTwoWay(RichTextEditor.TextProperty, binding, field => field.Value)
            .Bind(UiProperties.Enabled, binding, field => field.CanWrite);
        var nullable = property.IsNullable ? ui.CheckBox("null").WithRole(EditorInspectorViewStyle.InspectorNull)
            .SemanticId(InspectorSemanticIds.FieldNull(property.ComponentId, property.Key))
            .AccessibleName(NullName(component, property))
            .Configure(toggle => toggle.ColorRole = EditorColorRole.Text)
            .BindTwoWay(CheckBox.IsCheckedProperty, binding, field => field.IsNull)
            .Bind(UiProperties.Enabled, binding, field => field.CanChangeNull).Element : null;
        var line = ui.Create<PropertyEditorRow>(
                UiArgument.Named("editor", input.Element),
                UiArgument.Named("accessory", nullable),
                UiArgument.Named("label", property.Label)).WithRole(EditorInspectorViewStyle.InspectorField)
            .Configure(editor =>
            {
                editor.Label.WithRole(EditorInspectorViewStyle.InspectorVectorLabel);
                editor.Empty.WithRole(EditorInspectorViewStyle.InspectorEmptyValue).AccessibleName(EmptyName(component, property));
                editor.ValueWidth = float.NaN;
            });
        var reset = ui.IconButton(UiSymbol.Undo, ResetLabel(component, property)).Configure(button => ConfigureAction(button))
            .SemanticId(InspectorSemanticIds.FieldReset(property.ComponentId, property.Key))
            .WithRole(EditorInspectorViewStyle.InspectorReset).IsVisible(showDetails)
            .Bind(UiProperties.Enabled, binding, field => field.CanReset).OnClick(binding.Reset);
        var source = ui.Text().WithRole(EditorInspectorViewRoles.Metadata).Bind(Text.ValueProperty, binding, field => field.SourceText)
            .SemanticId(InspectorSemanticIds.FieldSource(property.ComponentId, property.Key))
            .IsVisible(showDetails);
        var row = ui.Create<FieldRow>().WithRole(EditorInspectorViewRoles.Stack).WithChildren(line,
            ui.HStack(reset, source).WithRole(EditorInspectorViewRoles.Row).IsVisible(showDetails)).Element;
        binding.Initialize(new(property, row, input.Element, nullable, reset.Element, source.Element), null);
        row.Initialize(binding, line.Element, null);
        return row;
    }

    internal static void UpdateComponentNames(FieldRow row, string component)
    {
        var controls = row.Controls;
        var property = controls.Property;
        controls.Input.AccessibleName = InputName(component, property);
        row.Editor.Label.Value = property.Label;
        if (row.Number is { } number) number.AccessibleName = property.Label + GestureHint;
        if (controls.Reset is IconButton reset) SetActionName(reset, ResetLabel(component, property));
        if (controls.Null != null) controls.Null.AccessibleName = NullName(component, property);
        row.Editor.Empty.AccessibleName = EmptyName(component, property);
    }

    private static string InputName(string component, InspectorProperty property) => component + " " + property.Label;
    private static string NullName(string component, InspectorProperty property) => "Нет значения · " + component + " " + property.Key;
    private static string EmptyName(string component, InspectorProperty property) => component + " " + property.Key + ": null";
    private static string ResetLabel(string component, InspectorProperty property) =>
        "Сбросить " + component + " · " + property.Label + " к наследуемому значению или умолчанию";

    internal static FieldRow Create(InspectorFieldBinding<InspectorProperty> binding, string component,
        bool showDetails, Action<ScrollViewer, ConditionalContent<RenderChoicesState?>, Guid?> toggleRenderChoices,
        Action restoreMeshMaterial, Func<RenderChoicesState?, ScrollViewer, Element?> renderChoices)
    {
        var property = binding.DataContext!;
        Element input;
        Element content;
        NumberBox? number = null;
        ScrollViewer? choices = null;
        ConditionalContent<RenderChoicesState?>? slot = null;
        if (property.IsRenderReference)
        {
            choices = new ScrollViewer { MaxHeight = 134 }.WithRole(RenderChoicesRole);
            choices.IsVisible = false;
            // The rows live in the slot: clearing the request releases them, a new asset snapshot rebuilds them.
            slot = new ConditionalContent<RenderChoicesState?>(null, state => renderChoices(state, choices));
            choices.SetContent(slot);
            content = input = new Button("Выбрать").WithRole(EditorInspectorViewRoles.Action).OnClick(() => toggleRenderChoices(choices, slot, null));
            if (property.Key == "mesh") input.SemanticId = $"editor.inspector.mesh.{property.ComponentId.Value:N}";
        }
        else if (property.Kind == PropertyValueKind.Boolean)
            content = input = new CheckBox().WithRole(EditorInspectorViewStyle.InspectorBoolean).BindTwoWay(CheckBox.IsCheckedProperty, binding, x => x.BooleanValue);
        else
        {
            number = new NumberBox().WithRole(EditorInspectorViewStyle.InspectorNumber);
            content = number;
            input = ConfigureScalarNumber(binding, property, number);
        }
        input.MinWidth = 0; input.MinHeight = 0;
        if (!property.IsRenderReference) input.Bind(UiProperties.Enabled, binding, x => x.CanWrite);
        input.ColorRole = property.Kind == PropertyValueKind.Boolean ? EditorColorRole.Boolean :
            property.Kind == PropertyValueKind.String ? EditorColorRole.Text : EditorColorRole.Number;
        input.AccessibleName = InputName(component, property);
        // Scalar fields keep one addressable ID per component occurrence and property, so routed input and
        // automation reach them the same way they reach the specialized Transform editors.
        if (!property.IsRenderReference) input.SemanticId = InspectorSemanticIds.Field(property.ComponentId, property.Key);
        var restoreMaterial = property.IsRenderReference && property.Key == "bindings";
        var reset = restoreMaterial
            ? new Button("Вернуть материал меша").WithRole(EditorInspectorViewRoles.Action).OnClick(restoreMeshMaterial)
            : Action(UiSymbol.Undo, ResetLabel(component, property)).WithRole(EditorInspectorViewStyle.InspectorReset)
                .Bind(UiProperties.Enabled, binding, x => x.CanReset).OnClick(binding.Reset);
        reset.SemanticId(InspectorSemanticIds.FieldReset(property.ComponentId, property.Key));
        if (restoreMaterial) reset.AccessibleName = reset.Value;
        var nullable = property.IsNullable ? new CheckBox("null").WithRole(EditorInspectorViewStyle.InspectorNull)
            .SemanticId(InspectorSemanticIds.FieldNull(property.ComponentId, property.Key))
            .BindTwoWay(CheckBox.IsCheckedProperty, binding, x => x.IsNull)
            .Bind(UiProperties.Enabled, binding, x => x.CanChangeNull) : null;
        if (nullable != null) { nullable.ColorRole = input.ColorRole; nullable.AccessibleName = NullName(component, property); }
        var source = new Text().WithRole(EditorInspectorViewRoles.Metadata).BindText(binding, x => x.SourceText)
            .SemanticId(InspectorSemanticIds.FieldSource(property.ComponentId, property.Key));
        source.IsVisible = showDetails; reset.IsVisible = restoreMaterial || showDetails && !property.IsRenderReference;
        var row = new FieldRow().WithRole(EditorInspectorViewRoles.Stack);
        var line = new PropertyEditorRow(content, nullable, property.Label).WithRole(EditorInspectorViewStyle.InspectorField);
        line.Label.WithRole(EditorInspectorViewStyle.InspectorVectorLabel); line.Empty.WithRole(EditorInspectorViewStyle.InspectorEmptyValue);
        line.Empty.AccessibleName = EmptyName(component, property);
        line.ValueWidth = property.Kind == PropertyValueKind.Boolean ? 96 : property.Kind == PropertyValueKind.String ? float.NaN : 120;
        line.ShowEmpty(property.IsNull);
        var details = new HStack().WithRole(EditorInspectorViewRoles.Row);
        if (!restoreMaterial) details.Add(reset);
        details.Add(source);
        details.IsVisible = showDetails;
        row.Add(line);
        var slotPanel = restoreMaterial ? new VStack().WithRole(EditorInspectorViewRoles.Stack) : null;
        List<InspectorPropertyControls.SlotPickerItem>? slotItems = null;
        if (slotPanel != null)
        {
            slotItems = [];
            slotPanel.BindItems(slotItems, item => new SlotPickerButton(item,
                id => toggleRenderChoices(choices!, slot!, id)), item => item.Slot.Id,
                static (element, item) => ((SlotPickerButton)element).Update(item));
            row.Add(slotPanel);
        }
        if (choices != null) row.Add(choices);
        if (restoreMaterial) row.Add(reset);
        row.Add(details);
        var controls = new InspectorPropertyControls(property, row, input, nullable, reset, source)
        {
            SlotPickers = slotPanel == null ? null : (slotPanel, slotItems!),
            RenderChoices = choices == null || slot == null ? null : (choices, slot)
        };
        binding.Initialize(controls, number);
        row.Initialize(binding, line, choices);
        return row;
    }

    private static TextBox ConfigureScalarNumber(InspectorFieldBinding<InspectorProperty> binding, InspectorProperty property, NumberBox number)
    {
        number.NumericKind = property.Kind == PropertyValueKind.Integer ? NumericValueKind.Integer : NumericValueKind.Real;
        if (property.Kind == PropertyValueKind.Integer || property.DisplayNumberInDegrees) number.Step = 1;
        if (property.IsLayerMask) { number.Minimum = 0; number.Maximum = uint.MaxValue; }
        number.AccessibleName = property.Label + GestureHint;
        var input = number.Editor.WithRole(EditorInspectorViewStyle.InspectorInput).BindTwoWay(TextBox.ValueProperty, binding, x => x.Value);
        ConnectNumericGesture(binding, number);
        return input;
    }

    private const string GestureHint = " · перетаскивание: 4 пикселя на шаг; ↑/↓; Shift ×10, Ctrl ×0.1; Esc — отменить жест";

    internal static void ConnectNumericGesture<TProperty>(InspectorFieldBinding<TProperty> binding, NumberBox box)
        where TProperty : InspectorProperty
    {
        long gestureId = 0;
        box.CanAdjust = () => binding.DataContext is { } current && binding.Model?.CanAdjustNumeric(current) == true;
        box.IsGestureCurrent = () => binding.DataContext is { } current && binding.Model?.IsNumericGestureCurrent(current, gestureId) == true;
        box.GestureStarted += () =>
        {
            if (binding.DataContext is { } current) gestureId = binding.Model?.BeginNumericGesture(current) ?? 0;
        };
        box.GestureEnded += result =>
        {
            var id = gestureId;
            gestureId = 0;
            binding.Model?.FinishNumericGesture(result, id);
        };
    }

    private sealed class SlotPickerButton : Button
    {
        private InspectorRenderSlot _slot;

        internal SlotPickerButton(InspectorPropertyControls.SlotPickerItem item, Action<Guid> open)
        {
            _slot = item.Slot;
            this.WithRole(EditorInspectorViewRoles.Action).OnClick(() => open(_slot.Id));
            SemanticId = $"editor.inspector.material.slot.{_slot.Id:N}";
            Update(item);
        }

        internal void Update(InspectorPropertyControls.SlotPickerItem item)
        {
            _slot = item.Slot;
            var material = item.Materials.FirstOrDefault(choice => choice.Id == _slot.Material);
            Value = _slot.Name + " · " + (material?.Name ?? "Выбрать");
            AccessibleName = "Материал слота " + _slot.Name;
            IsEnabled = _slot.CanSelect && item.Materials.Count != 0;
        }
    }
}
