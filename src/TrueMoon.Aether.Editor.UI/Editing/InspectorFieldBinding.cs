using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;

namespace TrueMoon.Aether.Editor.UI.Editing;

/// <summary>The replaceable draft and command target of a retained field editor.</summary>
internal sealed class InspectorFieldBinding<TProperty>(IEditorInspectorViewModel model, TProperty property) : IDataContext<TProperty>
    where TProperty : InspectorProperty
{
    internal IEditorInspectorViewModel? Model { get; private set; } = model;
    public TProperty? DataContext { get; private set; } = property;
    TProperty? IDataContext<TProperty>.DataContext
    {
        get => DataContext;
        set => throw new NotSupportedException("The inspector presents fields by component and property key.");
    }

    public event Action? DataContextChanged;
    internal InspectorPropertyControls Controls { get; private set; } = null!;
    internal NumberBox? Number { get; private set; }

    internal void Initialize(InspectorPropertyControls controls, NumberBox? number)
    {
        Controls = controls;
        Number = number;
    }

    internal void Present(IEditorInspectorViewModel? nextModel, TProperty? nextProperty)
    {
        var sameProperty = ReferenceEquals(DataContext, nextProperty);
        if (sameProperty && ReferenceEquals(Model, nextModel)) return;

        // Roll back the gesture through its original model before changing the two-way bindings.
        Number?.CancelGesture();
        Model = nextModel;
        if (sameProperty) return;
        DataContext = nextProperty;
        if (nextProperty != null) Controls = Controls with { Property = nextProperty };
        var unchangedText = nextProperty != null && Controls.Input is RichTextEditor text && text.Text == nextProperty.Value
            ? text : null;
        DataContextChanged?.Invoke();
        // A same-value text update does not clear the previous model's local undo history.
        if (unchangedText != null && ReferenceEquals(DataContext, nextProperty))
            unchangedText.Document = RichTextDocument.FromText(unchangedText.Text);
    }

    internal void Reset()
    {
        if (DataContext is { } current) Model?.ResetProperty(current);
    }
}
