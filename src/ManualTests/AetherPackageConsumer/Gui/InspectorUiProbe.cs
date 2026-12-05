using System.Security.Cryptography;
using System.Text;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Scenes;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Layout;

namespace AetherGuiConsumer;

// Shared by source and package consumers. Each lookup observes the live tree or current ViewModel.
internal static class InspectorUiProbe
{
    private const string Prefix = "editor.inspector.";
    private const string ComponentPrefix = Prefix + "component.";
    private const string SectionSuffix = ".section";

    internal static string ComponentAddress(ComponentId id) => $"{ComponentPrefix}{id.Value:N}";

    internal static string FieldAddress(string section, ComponentId component, string key)
    {
        var address = $"{Prefix}{section}.{component.Value:N}.{key}";
        return address.Length <= 128 ? address
            : $"{Prefix}{section}.long.{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(address)))}";
    }

    internal static T? Find<T>(Element root, string id) where T : Element =>
        InspectorElements(root).OfType<T>().SingleOrDefault(element => element.SemanticId == id);

    internal static T Target<T>(Element root, string id) where T : Element =>
        Find<T>(root, id) ?? throw new InvalidOperationException($"Inspector target '{id}' is not a {typeof(T).Name}.");

    internal static ComponentId[] RenderedComponents(EditorInspectorView view) =>
        InspectorElements(view).Select(element => element.SemanticId)
            .OfType<string>()
            .Where(id => id.StartsWith(ComponentPrefix, StringComparison.Ordinal) && id.EndsWith(SectionSuffix, StringComparison.Ordinal))
            .Select(id => new ComponentId(Guid.ParseExact(id.AsSpan(ComponentPrefix.Length, 32), "N")))
            .ToArray();

    internal static IEnumerable<VStack> RenderedFieldRows(EditorInspectorView view) =>
        InspectorElements(view).OfType<VStack>().Where(row => row.SemanticId?.StartsWith(Prefix + "row.", StringComparison.Ordinal) == true);

    internal static IEnumerable<TransformEditor> RenderedTransforms(EditorInspectorView view) =>
        InspectorElements(view).OfType<TransformEditor>();

    internal static TransformEditor TransformControl(EditorInspectorView view, ComponentId component) =>
        Target<TransformEditor>(view, ComponentAddress(component) + ".transform");

    internal static TextBox? SelectedTransformInput(EditorInspectorView view, string key)
    {
        var component = view.DataContext?.Components.SingleOrDefault(item =>
            item.Properties.Any(property => property is TransformField && property.Key == key));
        return component == null ? null : Find<TextBox>(view, FieldAddress("transform", component.Id, key));
    }

    internal static SectionParts Section(EditorInspectorView view, ComponentId component) => new(view, ComponentAddress(component));

    internal static InspectorProperty FieldModel(IEditorInspectorViewModel model, ComponentId component, string key) =>
        model.Components.Single(item => item.Id == component).Properties.Single(property => property.Key == key);

    internal static FieldParts Field(EditorInspectorView view, (ComponentId Component, string Key) address) =>
        FindField(view, address) ?? throw new InvalidOperationException($"Inspector field '{address}' is missing.");

    internal static FieldParts? FindField(EditorInspectorView view, (ComponentId Component, string Key) address)
    {
        var row = Find<VStack>(view, FieldAddress("row", address.Component, address.Key));
        var property = view.DataContext?.Components.SingleOrDefault(component => component.Id == address.Component)?
            .Properties.SingleOrDefault(property => property.Key == address.Key);
        if (row == null || property == null) return null;
        var (component, key) = address;
        var input = Find<Element>(row, FieldAddress("field", component, key)) ??
            Find<Element>(row, FieldAddress("transform", component, key)) ??
            row.Children.OfType<PropertyEditorRow>().Single().Editor;
        return new(row, property, input, Find<CheckBox>(row, FieldAddress("null", component, key)),
            Target<Button>(view, FieldAddress("reset", component, key)),
            Target<Text>(view, FieldAddress("source", component, key)));
    }

    internal static IEnumerable<FieldParts> ModelFields(EditorInspectorView view) =>
        (view.DataContext?.Components ?? []).SelectMany(component =>
            component.Properties.Select(property => Field(view, (component.Id, property.Key))));

    private static IEnumerable<Element> InspectorElements(Element root)
    {
        yield return root;
        foreach (var child in root.Children)
            foreach (var element in InspectorElements(child))
                yield return element;
    }

    internal sealed record FieldParts(VStack Row, InspectorProperty Property, Element Input, CheckBox? Null, Button Reset, Text Source);

    internal sealed record SectionParts(EditorInspectorView View, string Id)
    {
        internal Border Section => Target<Border>(View, Id + SectionSuffix);
        internal Button Header => Target<Button>(View, Id);
        internal VStack Body => Target<VStack>(View, Id + ".body");
        internal Button Remove => Target<Button>(View, Id + ".remove");
        internal Text Metadata => Target<Text>(View, Id + ".metadata");
    }
}
