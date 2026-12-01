using System.ComponentModel;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;

namespace TrueMoon.Aether.Editor.UI.Editing;

public sealed partial class EditorInspectorView
{
    private void RequestInspectorUpdate(InspectorUpdate update, bool rebindComponents = false)
    {
        var model = DataContext;
        var rebindAssets = IsAttached && (update & InspectorUpdate.AssetPanels) != 0 &&
            (!ReferenceEquals(_materialContext.DataContext, model?.Materials) ||
             !ReferenceEquals(_textureContext.DataContext, model?.Textures) ||
             !ReferenceEquals(_meshContext.DataContext, model?.Meshes));
        if (rebindComponents || rebindAssets) _tree.BlockInput();
        _tree.Request(update);
        if (rebindAssets) BindAssetModels(model);
    }

    private void BindAssetModels(IEditorInspectorViewModel? model)
    {
        if (_materialContext.Set(model?.Materials))
        {
            _materialInputField = null;
            foreach (var field in _materialFields) field.Clear();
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
