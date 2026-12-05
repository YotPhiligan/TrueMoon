using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis;
using static TrueMoon.Aether.Editor.UI.Editing.EditorInspectorView;

namespace TrueMoon.Aether.Editor.UI.Editing;

internal static class InspectorTransformEditorFactory
{
    internal static Parts Create(IDataContext<IEditorInspectorViewModel> context,
        IEditorInspectorViewModel model, InspectorComponent component)
    {
        var editor = new TransformEditor().WithRole(EditorInspectorViewRoles.Stack);
        ConfigureAction(editor.ResetPosition).WithRole(EditorInspectorViewStyle.InspectorReset).SemanticId(InspectorSemanticIds.GroupReset(component.Id, "position"))
            .Bind(UiProperties.Enabled, context, p => p.CanResetPosition)
            .OnClick(() => context.DataContext?.ResetTransformGroup(TransformGroup.Position));
        ConfigureAction(editor.ResetRotation).WithRole(EditorInspectorViewStyle.InspectorReset).SemanticId(InspectorSemanticIds.GroupReset(component.Id, "rotation"))
            .Bind(UiProperties.Enabled, context, p => p.CanResetRotation)
            .OnClick(() => context.DataContext?.ResetTransformGroup(TransformGroup.Rotation));
        ConfigureAction(editor.ResetScale).WithRole(EditorInspectorViewStyle.InspectorReset).SemanticId(InspectorSemanticIds.GroupReset(component.Id, "scale"))
            .Bind(UiProperties.Enabled, context, p => p.CanResetScale)
            .OnClick(() => context.DataContext?.ResetTransformGroup(TransformGroup.Scale));
        editor.Degrees.WithRole(EditorInspectorViewStyle.InspectorBoolean).BindTwoWay(CheckBox.IsCheckedProperty, context, p => p.AnglesInDegrees)
            .Bind(UiProperties.Enabled, context, p => p.CanChangeAngleUnits);
        editor.Rotation.Label.BindText(context, p => p.RotationLabel);
        editor.LinkScale.WithRole(EditorInspectorViewStyle.InspectorBoolean).BindTwoWay(CheckBox.IsCheckedProperty, context, p => p.ScaleLinked)
            .Bind(UiProperties.Enabled, context, p => p.CanLinkScale);
        var details = new VStack().WithRole(EditorInspectorViewRoles.Stack).Configure(panel => panel.IsVisible = false);
        var fields = new List<InspectorFieldBinding<TransformField>>(9);
        Configure(editor.Position, ["x", "y", "z"]);
        Configure(editor.Rotation, ["pitch", "yaw", "roll"]);
        Configure(editor.Scale, ["sx", "sy", "sz"]);
        return new(editor, details, fields);

        void Configure(Vector3Editor row, string[] keys)
        {
            row.WithRole(EditorInspectorViewStyle.InspectorVector); row.Label.WithRole(EditorInspectorViewStyle.InspectorVectorLabel);
            var boxes = new[] { row.First, row.Second, row.Third };
            var cells = new[] { row.FirstCell, row.SecondCell, row.ThirdCell };
            for (var i = 0; i < keys.Length; i++)
            {
                var property = (TransformField)component.Properties.Single(p => p.Key == keys[i]);
                boxes[i].WithRole(EditorInspectorViewStyle.InspectorNumber);
                boxes[i].Minimum = property.Key is "sx" or "sy" or "sz" ? float.Epsilon : -float.MaxValue;
                boxes[i].Maximum = float.MaxValue;
                if (property.IsAngle)
                {
                    boxes[i].Bind(NumberBox.StepProperty, context, p => p.RotationStep)
                        .Bind(NumberBox.MinimumProperty, context, p => p.RotationMinimum)
                        .Bind(NumberBox.MaximumProperty, context, p => p.RotationMaximum);
                }
                else if (property.Key is "sx" or "sy" or "sz") boxes[i].Step = .01;
                var binding = new InspectorFieldBinding<TransformField>(model, property);
                InspectorPropertyEditorFactory.ConnectNumericGesture(binding, boxes[i]);
                boxes[i].Bind(UiProperties.AccessibleName, binding, p => p.NumericGestureHint);
                var input = boxes[i].Editor.WithRole(EditorInspectorViewStyle.InspectorInput)
                    .SemanticId(InspectorSemanticIds.TransformField(component.Id, property.Key))
                    .BindTwoWay(TextBox.ValueProperty, binding, p => p.DisplayValue)
                    .Bind(UiProperties.AccessibleName, binding, p => p.InputAccessibleName)
                    .Bind(UiProperties.Enabled, binding, p => p.CanWrite);
                input.MinHeight = 0;
                boxes[i].Prefix.WithRole(EditorInspectorViewStyle.InspectorVectorLabel);
                var reset = Action(UiSymbol.Undo, "Сбросить " + component.Title + " · " + property.Label + " к наследуемому значению или умолчанию")
                    .SemanticId(InspectorSemanticIds.FieldReset(component.Id, property.Key))
                    .Bind(UiProperties.AccessibleName, binding, p => p.ResetAccessibleName)
                    .Bind(UiProperties.Tooltip, binding, p => p.ResetAccessibleName)
                    .Bind(UiProperties.DisabledTooltip, binding, p => p.ResetAccessibleName, UnavailableAction)
                    .WithRole(EditorInspectorViewStyle.InspectorReset).Bind(UiProperties.Enabled, binding, p => p.CanReset).OnClick(binding.Reset);
                var source = new Text().WithRole(EditorInspectorViewRoles.Metadata).BindText(binding, p => p.SourceText)
                    .SemanticId(InspectorSemanticIds.FieldSource(component.Id, property.Key));
                reset.IsVisible = false; source.IsVisible = false;
                var cell = cells[i].WithRole(EditorInspectorViewRoles.Stack).SemanticId(InspectorSemanticIds.FieldRow(component.Id, property.Key));
                details.Add(new HStack().WithRole(EditorInspectorViewRoles.Row).WithChildren(reset,
                    new Text().WithRole(EditorInspectorViewStyle.InspectorLabel).BindText(binding, p => p.DisplayLabel).Configure(x => x.VerticalAlignment = LayoutAlignment.Center), source));
                binding.Initialize(new(property, cell, input, null, reset, source), boxes[i]);
                fields.Add(binding);
            }
        }
    }

    internal sealed record Parts(TransformEditor Editor, VStack Details, IReadOnlyList<InspectorFieldBinding<TransformField>> Fields);
}
