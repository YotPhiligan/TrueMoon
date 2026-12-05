using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using TrueMoon.Aether.Scenes;

namespace TrueMoon.Aether.Editor.UI.Editing;

internal static class InspectorSemanticIds
{
    internal const string Prefix = "editor.inspector";
    internal const string AddComponent = Prefix + ".add-component";

    internal static string Component(ComponentId component) => $"{Prefix}.component.{component.Value:N}";

    internal static string Details(ComponentId component) => Component(component) + ".details";

    internal static string Restore(ComponentId component) => Component(component) + ".restore";

    internal static string AddChoice(ComponentTypeId type, int version) =>
        string.Create(CultureInfo.InvariantCulture, $"{AddComponent}.{type.Value:N}.{version}");

    internal static string Field(ComponentId component, string key) => FieldAddress("field", component, key);
    internal static string FieldRow(ComponentId component, string key) => FieldAddress("row", component, key);
    internal static string FieldNull(ComponentId component, string key) => FieldAddress("null", component, key);
    internal static string FieldSource(ComponentId component, string key) => FieldAddress("source", component, key);

    internal static string FieldReset(ComponentId component, string key) => FieldAddress("reset", component, key);

    internal static string GroupReset(ComponentId component, string group) => FieldAddress("reset-group", component, group);

    internal static string TransformField(ComponentId component, string key) => FieldAddress("transform", component, key);

    private static string FieldAddress(string section, ComponentId component, string key)
    {
        var address = $"{Prefix}.{section}.{component.Value:N}.{key}";
        if (address.Length <= 128) return address;

        // A schema key may itself occupy all 128 characters. Keep long addresses in a distinct range.
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(address));
        return $"{Prefix}.{section}.long.{Convert.ToHexString(hash)}";
    }
}
