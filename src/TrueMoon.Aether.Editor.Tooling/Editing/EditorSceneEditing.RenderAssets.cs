using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Scenes;
using TrueMoon.Aether.Tooling.Documents;

namespace TrueMoon.Aether.Editor.Tooling.Editing;

public sealed partial class EditorSceneEditing
{
    private InspectorProperty? _renderMesh, _renderBinding;
    private SceneRenderAssets? _sceneAssets, _renderDraftAssets;
    private string? _renderReferenceDiagnostic;
    private InspectorRenderAssetSelection? _renderAssets;
    private (SceneRenderAssets? Assets, ComponentId Component, EntityId Entity, Guid Opening, string Mesh, string Binding,
        bool Enabled, string? CatalogDiagnostic) _renderKey;
    private IReadOnlyList<InspectorRenderAssetChoice> _meshChoices = [], _materialChoices = [];

    /// <inheritdoc />
    internal InspectorRenderAssetSelection? RenderAssets => _renderAssets;

    private bool HasRenderDraft => _renderMesh?.HasDraft == true || _renderBinding?.HasDraft == true;

    private static int MeshRendererOrder(string key) => key switch
    {
        "mesh" => -4, "bindings" => -3, "enabled" => -2, "layers" => -1, _ => 0
    };

    private void RefreshRenderAssets()
    {
        if (_renderMesh == null || _renderBinding == null)
        {
            _renderKey = default;
            _renderReferenceDiagnostic = null;
            _meshChoices = _materialChoices = [];
            SetProperty(ref _renderAssets, null, nameof(RenderAssets));
            return;
        }

        var catalogDiagnostic = _materials.CatalogPending ? "Загрузка материалов…" :
            _materials.CatalogError ?? _textures.CatalogDiagnostic ?? _meshes.CatalogDiagnostic;
        var enabled = _available && !_conflict && _numericGesture == null && catalogDiagnostic == null &&
            _sceneAssets is { Collision: null, Meshes.Count: > 0 } &&
            (!HasRenderDraft || ReferenceEquals(_renderDraftAssets, _sceneAssets));
        var key = (_sceneAssets, _renderMesh.ComponentId, _entity, _openingId, _renderMesh.Value, _renderBinding.Value, enabled, catalogDiagnostic);
        if (_renderKey == key) return;
        if (!ReferenceEquals(_renderKey.Assets, _sceneAssets))
        {
            _meshChoices = Choices(_sceneAssets?.Meshes);
            _materialChoices = Choices(_sceneAssets?.Materials);
        }
        _renderKey = key;
        var references = SceneRenderAssets.ResolveReferences(_sceneAssets, _renderMesh.Value, _renderBinding.Value);
        _renderReferenceDiagnostic = catalogDiagnostic ?? references.Diagnostic;
        var mesh = references.Mesh;
        var imported = mesh.HasValue ? _sceneAssets!.DefaultDefinition(mesh.Value) : null;
        var resolved = references.Definition;
        var defaultBinding = mesh.HasValue ? _sceneAssets!.DefaultBinding(mesh.Value) : null;
        var sameMeshChoices = ReferenceEquals(_renderAssets?.Meshes, _meshChoices) && _renderAssets?.Mesh == mesh;
        var slots = imported is { Bindings.Length: > 1 }
            ? imported.Bindings.Select((slot, index) => new InspectorRenderSlot(slot.SlotId, _sceneAssets!.SlotName(slot.SlotId),
                resolved?.Bindings[index].Material.AssetId, enabled && resolved != null)
                {
                    Materials = sameMeshChoices ? _renderAssets!.Slots[index].Materials : MaterialChoices(mesh!.Value, slot.SlotId)
                }).ToArray()
            : [];
        var singleSlot = imported is { Bindings.Length: 1 } ? imported.Bindings[0].SlotId : (Guid?)null;
        var canRestore = enabled && defaultBinding.HasValue && defaultBinding != references.Binding;
        var transferMeshes = canRestore && mesh is { } source && resolved is { Bindings.Length: > 1 }
            ? _sceneAssets!.Meshes.Where(choice => _sceneAssets.BindingWithTransferredMaterials(source, resolved, choice.Id) != null)
                .Select(choice => choice.Id).ToArray()
            : [];
        var materials = mesh.HasValue ? _materialChoices : [];
        if (singleSlot is { } slotId)
            materials = sameMeshChoices ? _renderAssets!.Materials : MaterialChoices(mesh!.Value, slotId);
        var next = new InspectorRenderAssetSelection(_renderMesh.ComponentId, _meshChoices, materials,
            mesh, resolved is { Bindings.Length: 1 } ? resolved.Bindings[0].Material.AssetId : null, enabled)
        {
            CanRestoreMeshMaterial = canRestore,
            MeshesWithMaterialTransfer = Array.AsReadOnly(transferMeshes),
            SingleSlotId = singleSlot,
            Slots = Array.AsReadOnly(slots)
        };
        // Equivalent displayed values can still target a different entity, opening or import generation.
        _renderAssets = next;
        OnPropertyChanged(nameof(RenderAssets));

        static IReadOnlyList<InspectorRenderAssetChoice> Choices(IReadOnlyList<SceneRenderAssets.Choice>? source)
            => source == null ? [] : Array.AsReadOnly(source.Select(choice => new InspectorRenderAssetChoice(choice.Id, choice.Name)).ToArray());
    }

    private IReadOnlyList<InspectorRenderAssetChoice> MaterialChoices(Guid mesh, Guid slot)
    {
        InspectorRenderAssetChoice[]? filtered = null;
        for (var i = 0; i < _materialChoices.Count; i++)
        {
            var choice = _materialChoices[i];
            if (_sceneAssets!.MaterialDiagnostic(mesh, slot, choice.Id) != null)
            {
                filtered ??= _materialChoices.ToArray();
                filtered[i] = choice with { CanSelect = false };
            }
        }
        if (_sceneAssets!.AuthoredDefaultMaterialChoice(mesh, slot) is { } ownDefault)
        {
            var choices = new InspectorRenderAssetChoice[_materialChoices.Count + 1];
            if (filtered != null) filtered.CopyTo(choices, 0);
            else for (var i = 0; i < _materialChoices.Count; i++) choices[i] = _materialChoices[i];
            choices[^1] = new(ownDefault.Id, ownDefault.Name);
            return Array.AsReadOnly(choices);
        }
        return filtered == null ? _materialChoices : Array.AsReadOnly(filtered);
    }

    private IEnumerable<string> RenderDiagnostic()
    {
        if (_renderAssets == null) yield break;
        if (HasRenderDraft && !ReferenceEquals(_renderDraftAssets, _sceneAssets))
            yield return "Ресурсы сцены изменились. Отмените черновик и повторите выбор.";
        else if (_renderReferenceDiagnostic is { } diagnostic)
            yield return diagnostic;
        else if (_sceneAssets == null || _sceneAssets.Meshes.Count == 0)
            yield return "Создайте меш в каталоге проекта или отметьте импорт модели в каталоге сцены.";
    }

    /// <inheritdoc />
    internal void SelectRenderAsset(InspectorRenderAssetSelection selection, InspectorProperty property, Guid assetId)
    {
        VerifyOwner();
        Refresh(_selection);
        if (!ReferenceEquals(_renderAssets, selection) || !selection.Enabled || _sceneAssets is not { } assets ||
            _renderMesh == null || _renderBinding == null) return;

        Guid mesh;
        Guid? binding;
        if (ReferenceEquals(property, _renderMesh))
        {
            if (assetId == selection.Mesh) return;
            mesh = assetId;
            binding = assets.DefaultBinding(mesh);
        }
        else if (ReferenceEquals(property, _renderBinding) && selection.Mesh is { } currentMesh)
        {
            if (assetId == selection.Material || selection.SingleSlotId is not { } slot ||
                !selection.Materials.Any(choice => choice.Id == assetId && choice.CanSelect)) return;
            mesh = currentMesh;
            binding = assets.BindingForMaterial(mesh, slot, assetId);
        }
        else return;

        if (binding is { } id) StageMeshBinding(assets, mesh, id.ToString("D"));
    }

    /// <inheritdoc />
    internal void SelectMeshWithMaterialOverrides(InspectorRenderAssetSelection selection, Guid mesh)
    {
        VerifyOwner();
        Refresh(_selection);
        if (!ReferenceEquals(_renderAssets, selection) || !selection.Enabled || _sceneAssets is not { } assets ||
            _renderMesh == null || _renderBinding == null || selection.Mesh is not { } source ||
            !selection.MeshesWithMaterialTransfer.Contains(mesh) ||
            SceneRenderAssets.ResolveReferences(assets, _renderMesh.Value, _renderBinding.Value).Definition is not { } resolved ||
            assets.BindingWithTransferredMaterials(source, resolved, mesh) is not { } binding) return;

        StageMeshBinding(assets, mesh, binding);
    }

    private void StageMeshBinding(SceneRenderAssets assets, Guid mesh, string binding)
    {
        _renderDraftAssets = assets;
        _loading = true;
        try
        {
            _renderMesh!.Value = mesh.ToString("D");
            _renderBinding!.Value = binding;
        }
        finally { _loading = false; }
        DraftChanged();
    }

    /// <inheritdoc />
    internal void SelectRenderSlotMaterial(InspectorRenderAssetSelection selection, Guid slot, Guid material)
    {
        VerifyOwner();
        Refresh(_selection);
        TryStageSlotMaterial(selection, slot, material);
    }

    private bool TryStageSlotMaterial(InspectorRenderAssetSelection selection, Guid slot, Guid material)
    {
        if (!ReferenceEquals(_renderAssets, selection) || !selection.Enabled || selection.Mesh is not { } mesh ||
            _sceneAssets is not { } assets || _renderBinding == null) return false;
        string? binding;
        if (selection.SingleSlotId == slot && selection.Material != material)
            binding = assets.BindingForMaterial(mesh, slot, material)?.ToString("D");
        else if (selection.Slots.FirstOrDefault(item => item.Id == slot) is { CanSelect: true } named && named.Material != material)
            binding = assets.BindingWithSlotMaterial(mesh, _renderBinding.Value, slot, material);
        else return false;
        if (binding == null) return false;

        _renderDraftAssets = assets;
        _renderBinding.Value = binding;
        return true;
    }

    /// <inheritdoc />
    internal void RestoreMeshMaterial(InspectorRenderAssetSelection selection)
    {
        VerifyOwner();
        Refresh(_selection);
        if (!ReferenceEquals(_renderAssets, selection) || !selection.CanRestoreMeshMaterial ||
            selection.Mesh is not { } mesh || _sceneAssets is not { } assets || _renderBinding == null ||
            assets.DefaultBinding(mesh) is not { } binding) return;

        _renderDraftAssets = assets;
        _renderBinding.Value = binding.ToString("D");
    }
}
