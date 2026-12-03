using System.ComponentModel;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Translation;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Editor.UI.Translation;
using TrueMoon.Aether.Scenes;
using TrueMoon.Aether.Tooling.Preview;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;

namespace TrueMoon.Aether.Editor.Tooling.Editing;

/// <summary>Exposes scene editing state and actions to the inspector.</summary>
public class EditorInspectorViewModel : ViewModel, IDisposable, IEditorInspectorViewModel
{
    private readonly bool _ownsEditing;
    private bool _disposed;

    /// <summary>Creates a standalone inspector over borrowed document and preview services.</summary>
    public EditorInspectorViewModel(EditorDocumentCommands commands, EditorPreview preview) : this(commands, preview, null) { }

    /// <summary>Creates a standalone inspector with optional workspace synchronization.</summary>
    public EditorInspectorViewModel(EditorDocumentCommands commands, EditorPreview preview, EditorWorkspace? workspace)
    {
        Editing = new EditorSceneEditing(commands, preview, workspace, () => ReplaceWholeTransform);
        _ownsEditing = true;
        Editing.PropertyChanged += ForwardChange;
    }

    /// <summary>Creates an inspector that borrows the shared scene editing service.</summary>
    public EditorInspectorViewModel(EditorSceneEditing editing)
    {
        ArgumentNullException.ThrowIfNull(editing);
        Editing = editing;
        Editing.PropertyChanged += ForwardChange;
    }

    internal EditorSceneEditing Editing { get; }

    /// <summary>Compatibility policy for consumers that requested a full nine-value Transform replacement.</summary>
    protected virtual bool ReplaceWholeTransform => false;

    public bool ScaleLinked
    {
        get => Editing.ScaleLinked;
        set => ActiveEditing.ScaleLinked = value;
    }

    public bool AnglesInDegrees
    {
        get => Editing.AnglesInDegrees;
        set => ActiveEditing.AnglesInDegrees = value;
    }

    public bool CanLinkScale => Editing.CanLinkScale;
    public bool CanResetPosition => Editing.CanResetPosition;
    public bool CanResetRotation => Editing.CanResetRotation;
    public bool CanResetScale => Editing.CanResetScale;
    public bool CanChangeAngleUnits => Editing.CanChangeAngleUnits;
    public bool CanEdit => Editing.CanEdit;
    public bool CanApply => Editing.CanApply;
    public bool CanCancel => Editing.CanCancel;
    public bool CanUndo => Editing.CanUndo;
    public bool CanRedo => Editing.CanRedo;
    public bool CanPreview => Editing.CanPreview;
    public bool CanStopPreview => Editing.CanStopPreview;
    public bool HasDraft => Editing.HasDraft;
    public bool HasError => Editing.HasError;
    public bool HasDiagnostics => Editing.HasDiagnostics;
    public bool HasSelection => Editing.HasSelection;
    public bool NoSelection => Editing.NoSelection;
    public bool CanEditProperties => Editing.CanEditProperties;
    public bool CanChangeComponents => Editing.CanChangeComponents;
    public string RotationLabel => Editing.RotationLabel;
    public string ErrorText => Editing.ErrorText;
    public string DiagnosticsText => Editing.DiagnosticsText;
    public string PreviewText => Editing.PreviewText;
    public double RotationStep => Editing.RotationStep;
    public double RotationMaximum => Editing.RotationMaximum;
    public double RotationMinimum => Editing.RotationMinimum;
    public IReadOnlyList<TransformField> Fields => Editing.Fields;
    public EditorPreviewState PreviewState => Editing.PreviewState;
    public IReadOnlyList<InspectorComponent> Components => Editing.Components;
    public IReadOnlyList<InspectorComponentType> AddableTypes => Editing.AddableTypes;
    public IReadOnlyList<InspectorRemovedComponent> RemovedComponents => Editing.RemovedComponents;
    public InspectorSelection Selection => Editing.Selection;
    public InspectorRenderAssetSelection? RenderAssets => Editing.RenderAssets;
    public IEditorMaterialsModel Materials => Editing.Materials;
    public IEditorTexturesModel Textures => Editing.Textures;
    public IEditorMeshesModel Meshes => Editing.Meshes;

    public static string ComponentName(ComponentTypeId type) => EditorSceneEditing.ComponentName(type);

    public void Refresh(string? selectedId) => ActiveEditing.Refresh(selectedId);
    public void Apply() => ActiveEditing.Apply();
    public void Cancel() => ActiveEditing.Cancel();
    public void Undo() => ActiveEditing.Undo();
    public void Redo() => ActiveEditing.Redo();
    public void ShowPreview() => ActiveEditing.ShowPreview();
    public Task StopPreviewAsync() => ActiveEditing.StopPreviewAsync();
    public void ResetProperty(InspectorProperty property) => ActiveEditing.ResetProperty(property);
    public void ResetTransformGroup(TransformGroup group) => ActiveEditing.ResetTransformGroup(group);
    public void AddComponent(ComponentTypeId type, int version) => ActiveEditing.AddComponent(type, version);
    public void RemoveComponent(ComponentId component) => ActiveEditing.RemoveComponent(component);
    public void RestoreComponent(ComponentId component) => ActiveEditing.RestoreComponent(component);
    public void ResetRemoval(ComponentId component) => ActiveEditing.ResetRemoval(component);
    public InspectorCameraProjectionState? CameraProjection(ComponentId component) => Editing.CameraProjection(component);
    public void SelectCameraProjection(ComponentId component, InspectorCameraProjection projection) =>
        ActiveEditing.SelectCameraProjection(component, projection);
    public void SelectRenderAsset(InspectorRenderAssetSelection selection, InspectorProperty property, Guid assetId) =>
        ActiveEditing.SelectRenderAsset(selection, property, assetId);
    public void SelectMeshWithMaterialOverrides(InspectorRenderAssetSelection selection, Guid mesh) =>
        ActiveEditing.SelectMeshWithMaterialOverrides(selection, mesh);
    public void SelectRenderSlotMaterial(InspectorRenderAssetSelection selection, Guid slot, Guid material) =>
        ActiveEditing.SelectRenderSlotMaterial(selection, slot, material);
    public void RestoreMeshMaterial(InspectorRenderAssetSelection selection) => ActiveEditing.RestoreMeshMaterial(selection);

    internal bool CanTranslateViewport => !_disposed && Editing.CanTranslateViewport;
    internal bool CommitViewportTranslation(TranslationTarget target, TranslationPosition position) =>
        ActiveEditing.CommitViewportTranslation(target, position);

    bool IEditorInspectorViewModel.CanAdjustNumeric(InspectorProperty property) => CanAdjustNumeric(property);
    bool IEditorInspectorViewModel.IsNumericGestureCurrent(InspectorProperty property, long id) => IsNumericGestureCurrent(property, id);
    long IEditorInspectorViewModel.BeginNumericGesture(InspectorProperty property) => BeginNumericGesture(property);
    void IEditorInspectorViewModel.FinishNumericGesture(NumericGestureResult result, long id) => FinishNumericGesture(result, id);

    internal bool CanAdjustNumeric(InspectorProperty property) => !_disposed && Editing.CanAdjustNumeric(property);
    internal bool IsNumericGestureCurrent(InspectorProperty property, long id) => !_disposed && Editing.IsNumericGestureCurrent(property, id);
    internal long BeginNumericGesture(InspectorProperty property) => _disposed ? 0 : Editing.BeginNumericGesture(property);
    internal void FinishNumericGesture(NumericGestureResult result, long id)
    {
        if (!_disposed) Editing.FinishNumericGesture(result, id);
    }

    private EditorSceneEditing ActiveEditing
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return Editing;
        }
    }

    private void ForwardChange(object? sender, PropertyChangedEventArgs args)
    {
        if (!_disposed) OnPropertyChanged(args.PropertyName);
    }

    /// <summary>Disconnects the inspector from the scene editing service.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Editing.PropertyChanged -= ForwardChange;
        ClearPropertyChangedSubscribers();
        if (_ownsEditing) Editing.Dispose();
    }
}
