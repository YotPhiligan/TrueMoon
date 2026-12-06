using System.ComponentModel;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;

namespace TrueMoon.Aether.Editor.UI.Editing;

public sealed partial class EditorInspectorView
{
    private void RequestInspectorUpdate(InspectorUpdate update, bool contextChanged = false)
    {
        var model = DataContext;
        var rebindAssets = IsAttached && (update & InspectorUpdate.AssetPanels) != 0 &&
            (!ReferenceEquals(_materialContext.DataContext, model?.Materials) ||
             !ReferenceEquals(_textureContext.DataContext, model?.Textures) ||
             !ReferenceEquals(_meshContext.DataContext, model?.Meshes));
        if (contextChanged || rebindAssets) _tree.BlockInput();
        _tree.Request(update);
        if (rebindAssets) BindAssetModels(model);
    }

    private void BindAssetModels(IEditorInspectorViewModel? model)
    {
        if (_materialContext.Set(model?.Materials))
        {
            foreach (var field in _materialFields) field.ClearHistory();
            this.MaterialTextureList.IsVisible = false;
            ResetAssetTextHistory(this.MaterialName);
        }
        if (_textureContext.Set(model?.Textures))
        {
            ResetAssetTextHistory(this.TextureNamePart);
            ResetAssetTextHistory(this.TexturePathPart);
        }
        if (_meshContext.Set(model?.Meshes)) ResetAssetTextHistory(this.MeshName);
    }

    private static void ResetAssetTextHistory(RichTextEditor editor) =>
        editor.Document = RichTextDocument.FromText(editor.Text);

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

    private sealed class AssetPanelContext<TModel> : IDataContext<TModel> where TModel : class, INotifyPropertyChanged
    {
        public TModel? DataContext { get; private set; }
        TModel? IDataContext<TModel>.DataContext { get => DataContext; set => Set(value); }
        public event Action? DataContextChanged;

        internal bool Set(TModel? model)
        {
            if (ReferenceEquals(DataContext, model)) return false;
            DataContext = model;
            DataContextChanged?.Invoke();
            return true;
        }
    }
}
