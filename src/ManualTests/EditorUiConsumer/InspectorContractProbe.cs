using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Scenes;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Runtime.Semantics;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;

namespace TrueMoon.ManualTests.EditorUiConsumer;

internal static class InspectorContractProbe
{
    internal static void Run()
    {
        var model = new InspectorModel();
        var inspector = new EditorInspectorView(model, new EditorInspectorViewStyle());
        using var ui = UiSession.Create(inspector, new SkiaRasterRenderBackend(), new RasterUiTarget(),
            new UiViewport(620, 740, 1), clipboard: null, dispatchOptions: new UiDispatchOptions(),
            configurePresenters: EditorPresenters.Register);
        Drain(ui);

        var textId = $"editor.inspector.field.{model.Note.ComponentId.Value:N}.{model.Note.Key}";
        var transformId = $"editor.inspector.transform.{model.Position.ComponentId.Value:N}.{model.Position.Key}";
        var note = FindEditor<RichTextEditor>(inspector, textId);
        var position = FindEditor<TextBox>(inspector, transformId);
        Require(note.Text == "External note" && position.Value == "2.5" && !model.HasDraft,
            "The inspector did not render the clean initial values from the external model.");

        ChangeText(ui, textId, "Edited note");
        ChangeText(ui, transformId, "12.5");
        Require(model.Note.Value == "Edited note" && model.Note.HasDraft && note.Text == model.Note.Value,
            "Text input did not update the external component draft.");
        Require(model.Position.Value == "12.5" && model.Position.HasDraft && position.Value == model.Position.DisplayValue,
            "Numeric input did not update the external Transform draft.");
        Console.WriteLine("INSPECTOR_CONTRACT_VERIFIED");
    }

    private static void ChangeText(IUiSession ui, string id, string value)
    {
        var snapshot = ui.CaptureSemantics();
        var target = ui.FindSemanticTarget(snapshot, id);
        Require(target.Status == UiSemanticTargetStatus.Ready, $"Editor '{id}' is unavailable.");
        var bounds = target.Node!.VisibleBounds;
        var x = bounds.X + bounds.Width / 2;
        var y = bounds.Y + bounds.Height / 2;
        Require(ui.HandleSemanticInput(snapshot, id, new(InputKind.PointerDown, x, y)).Status == UiSemanticTargetStatus.Routed,
            $"Editor '{id}' did not receive focus input.");
        Drain(ui);
        ui.HandleSemanticInput(ui.CaptureSemantics(), id, new(InputKind.PointerUp, x, y));
        Drain(ui);
        Require(ui.FindSemanticTarget(ui.CaptureSemantics(), id).Node?.IsFocused == true, $"Editor '{id}' did not take focus.");
        Require(ui.HandleSemanticInput(ui.CaptureSemantics(), id, new(InputKind.KeyDown, Key: UiKey.A, Control: true)).Input.Handled,
            $"Editor '{id}' did not handle Select All.");
        Require(ui.HandleSemanticInput(ui.CaptureSemantics(), id, new(InputKind.Text, Text: value)).Input.Handled,
            $"Editor '{id}' did not handle text input.");
        Drain(ui);
    }

    private static T FindEditor<T>(Element root, string id) where T : Element =>
        Descendants(root).OfType<T>().Single(element => element.SemanticId == id);

    private static IEnumerable<Element> Descendants(Element root)
    {
        yield return root;
        foreach (var child in root.Children)
            foreach (var descendant in Descendants(child))
                yield return descendant;
    }

    private static void Drain(IUiSession ui)
    {
        for (var pass = 0; pass < 8 && ui.NeedsUpdate; pass++) ui.Update();
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class InspectorModel : ViewModel, IEditorInspectorViewModel
    {
        public InspectorModel()
        {
            var custom = new ComponentId(Guid.Parse("ff735914-0fb1-4f71-b97c-e554d6fddf01"));
            var transform = new ComponentId(Guid.Parse("ff735914-0fb1-4f71-b97c-e554d6fddf02"));
            var customType = new ComponentTypeId(Guid.Parse("ff735914-0fb1-4f71-b97c-e554d6fddf03"));
            var schema = new ComponentPropertySchema("note", PropertyValueKind.String, PropertyValue.From(""));
            Note = new InspectorProperty(custom, schema, "Note", PropertyValue.From("External note"));
            string[] keys = ["x", "y", "z", "pitch", "yaw", "roll", "sx", "sy", "sz"];
            Fields = keys.Select(key => new TransformField(transform, key, key, key switch
            {
                "x" => 2.5,
                "sx" or "sy" or "sz" => 1,
                _ => 0
            })).ToArray();
            Position = Fields[0];
            Components =
            [
                new(custom, customType, 1, "External component", "", [Note]),
                new(transform, BuiltInComponents.TransformId, 1, "Transform", "", Fields)
            ];
        }

        public InspectorProperty Note { get; }
        public TransformField Position { get; }
        public bool ScaleLinked { get; set; }
        public bool CanLinkScale => false;
        public bool CanResetPosition => false;
        public bool CanResetRotation => false;
        public bool CanResetScale => false;
        public bool AnglesInDegrees { get; set; }
        public bool CanChangeAngleUnits => false;
        public string RotationLabel => "Rotation";
        public double RotationStep => 0.1;
        public double RotationMaximum => float.MaxValue;
        public double RotationMinimum => -float.MaxValue;
        public IReadOnlyList<TransformField> Fields { get; }
        public bool CanEdit => true;
        public bool CanApply => false;
        public bool CanCancel => false;
        public bool CanUndo => false;
        public bool CanRedo => false;
        public bool CanPreview => false;
        public bool CanStopPreview => false;
        public bool HasDraft => Note.HasDraft || Fields.Any(item => item.HasDraft);
        public string ErrorText => "";
        public bool HasError => false;
        public string DiagnosticsText => "";
        public bool HasDiagnostics => false;
        public string PreviewText => "";
        public IReadOnlyList<InspectorComponent> Components { get; }
        public IReadOnlyList<InspectorComponentType> AddableTypes => [];
        public IReadOnlyList<InspectorRemovedComponent> RemovedComponents => [];
        public bool HasSelection => true;
        public bool NoSelection => false;
        public InspectorSelection Selection { get; } = new(new EntityId(Guid.Parse("ff735914-0fb1-4f71-b97c-e554d6fddf04")), true);
        public bool CanEditProperties => true;
        public bool CanChangeComponents => false;
        public bool CanAdjustNumeric(InspectorProperty property) => false;
        public bool IsNumericGestureCurrent(InspectorProperty property, long id) => false;
        public long BeginNumericGesture(InspectorProperty property) => 0;
        public void FinishNumericGesture(NumericGestureResult result, long id) { }
        public void Refresh(string? selectedId) { }
        public void Apply() { }
        public void ResetProperty(InspectorProperty property) { }
        public void ResetTransformGroup(TransformGroup group) { }
        public void AddComponent(ComponentTypeId type, int version) { }
        public void RemoveComponent(ComponentId component) { }
        public void RestoreComponent(ComponentId component) { }
        public void ResetRemoval(ComponentId component) { }
        public void Cancel() { }
        public void Undo() { }
        public void Redo() { }
        public void ShowPreview() { }
        public Task StopPreviewAsync() => Task.CompletedTask;
    }
}
