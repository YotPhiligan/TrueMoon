using System.ComponentModel;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Views;

namespace TrueMoon.Aether.Editor.UI.Editing;

public sealed partial class EditorInspectorView
{
    private (Element Editor, Element Header, Guid? AssetId)? _assetFocusBeforeContextChange;

    private void RequestInspectorUpdate(InspectorUpdate update, bool rebindComponents = false)
    {
        var model = DataContext;
        var rebindAssets = IsAttached && (update & InspectorUpdate.AssetPanels) != 0 &&
            (!ReferenceEquals(_materialContext.DataContext, model?.Materials) ||
             !ReferenceEquals(_textureContext.DataContext, model?.Textures) ||
             !ReferenceEquals(_meshContext.DataContext, model?.Meshes));
        if (rebindComponents || rebindAssets)
        {
            _focusBeforeContextChange ??= AllFields().FirstOrDefault(controls => controls.Input.IsFocused)?.Input
                ?? FocusedCatalogButton();
            RememberAssetFocus();
            _tree.BlockInput();
        }
        _tree.Request(update);
        if (rebindAssets) BindAssetModels(model);
    }

    private Button? FocusedCatalogButton() => this.MaterialsItems.Children.Concat(this.TexturesItems.Children)
        .Concat(this.MeshesItems.Children).OfType<View>().Select(row => row.Child).OfType<Button>()
        .FirstOrDefault(button => button.IsFocused);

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

    private void RememberAssetFocus()
    {
        if (_assetFocusBeforeContextChange != null) return;
        Remember(this.MaterialsHeader, _materialContext.DataContext?.SelectedMaterialId, this.MaterialName,
            this.MaterialRed.Editor, this.MaterialGreen.Editor, this.MaterialBlue.Editor, this.MaterialTexture);
        Remember(this.TexturesHeader, _textureContext.DataContext?.Selected?.Id, this.TextureNamePart, this.TexturePathPart);
        Remember(this.MeshesHeader, _meshContext.DataContext?.Selected?.Id, this.MeshName);

        void Remember(Element header, Guid? id, params Element[] editors)
        {
            if (_assetFocusBeforeContextChange == null && editors.FirstOrDefault(editor => editor.IsFocused) is { } focused)
                _assetFocusBeforeContextChange = (focused, header, id);
        }
    }

    private void RestoreAssetFocus(IInputContext context)
    {
        if (_tree.IsPending || _assetFocusBeforeContextChange is not { } focus) return;
        _assetFocusBeforeContextChange = null;
        if (context.FocusedElement is { } current && !ReferenceEquals(current, focus.Editor)) return;
        var currentId = ReferenceEquals(focus.Header, this.MaterialsHeader) ? _materialContext.DataContext?.SelectedMaterialId :
            ReferenceEquals(focus.Header, this.TexturesHeader) ? _textureContext.DataContext?.Selected?.Id : _meshContext.DataContext?.Selected?.Id;
        if (focus.AssetId.HasValue && focus.AssetId == currentId && context.TryFocus(focus.Editor)) return;
        context.TryFocus(focus.Header);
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
