using TrueMoon.Argentis;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;

namespace TrueMoon.Aether.Editor.UI.Editing;

public sealed partial class EditorInspectorView
{
    private static AssetActionRow CreateAssetRow(Guid id, string prefix, string label, Guid? selectedId, Action<Guid> select) =>
        new(label, $"{prefix}.{id:N}", () => select(id), selected: id == selectedId) { AssetId = id };

    private static void HighlightAssetRows(VStack list, Guid? selection)
    {
        foreach (var row in list.Items.OfType<AssetActionRow>())
            row.Highlight(row.AssetId == selection);
    }

    // A keyed row gets its button from the active UI registry when it is attached.
    private sealed class AssetActionRow : View
    {
        private string _label;
        private bool _selected;
        private Button? _button;
        internal Guid? AssetId { get; init; }

        internal AssetActionRow(string label, string id, Action action, Action<Button>? configure = null, bool selected = false)
        {
            _label = label;
            _selected = selected;
            Content(ui => ui.Button().SemanticId(id).OnClick(action).Configure(button =>
            {
                button.Style = EditorInspectorViewStyle.MaterialRowAction;
                _button = button;
                Present(_label, _selected);
                configure?.Invoke(button);
            }));
        }

        internal void Present(string label, bool selected)
        {
            _label = label;
            if (_button != null) _button.Value = _button.AccessibleName = label;
            Highlight(selected);
        }

        internal void Highlight(bool selected)
        {
            _selected = selected;
            if (_button != null) _button.Tone = selected ? ControlTone.Accent : ControlTone.Neutral;
        }
    }

}
