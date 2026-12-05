using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using System.ComponentModel;
using TrueMoon.Aether.Scenes;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI.Editing;

/// <summary>Contract for the editor inspector view.</summary>
public interface IEditorInspectorView : IView<IEditorInspectorViewModel> { }


/// <summary>Schema-driven retained inspector. Borrows one model/style and owns only its control tree and subscriptions.</summary>
public sealed partial class EditorInspectorView : View<IEditorInspectorViewModel>, IEditorInspectorView
{
    internal static ViewStyleRole<HStack> TransformGroupRole { get; } = new("InspectorTransformGroup");

    private IEditorInspectorViewModel? _presentedContext;
    private IEditorInspectorViewModel? _boundContext;
    private readonly DelegateUiCommand _applyDraft;
    private readonly DelegateUiCommand _cancelDraft;
    /// <summary>Stable mirror the component binding reads: a section survives while its occurrence id is presented.</summary>
    private readonly List<InspectorComponent> _componentRows = [];
    private InspectorRenderAssetSelection? _shownRenderAssets;
    private Guid? _openRenderSlot;
    private int _renderSnapshotVersion;
    internal static ViewStyleRole<ScrollViewer> RenderChoicesRole { get; } = new("InspectorRenderChoices");
    /// <summary>Stable mirrors the keyed bindings of the choice and restoration containers read.</summary>
    private readonly List<InspectorComponentType> _addableTypes = [];
    private readonly List<InspectorRemovedComponent> _removedComponents = [];
    private readonly HashSet<ComponentId> _collapsed = [];
    private readonly HashSet<ComponentId> _details = [];
    private long _presentationGeneration;
    /// <summary>Engine queue: model notifications fold into one structural pass, and its open window blocks input on the dynamic parts.</summary>
    private readonly DeferredTreeSync<InspectorUpdate> _tree;
    /// <summary>Builds a parent-owned inspector on the UI owner thread.</summary>
    /// <param name="model">Borrowed presentation.</param><param name="style">Borrowed scoped appearance.</param>
    public EditorInspectorView(IEditorInspectorViewModel model, IViewStyle<EditorInspectorView> style)
        : this(model)
    {
        ArgumentNullException.ThrowIfNull(style);
        ViewCreation.Prepare(this, style);
    }

    /// <summary>Creates and prepares a parent-owned inspector on the UI owner thread.</summary>
    public static EditorInspectorView Create(IEditorInspectorViewModel model, IViewStyle<EditorInspectorView> style)
    {
        ArgumentNullException.ThrowIfNull(style);
        return ViewCreation.Prepare(new EditorInspectorView(model), style);
    }

    private EditorInspectorView(IEditorInspectorViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        _tree = new(this, InspectorUpdate.None, static (left, right) => left | right, Synchronize);
        _applyDraft = new(ApplyDraft, () => DataContext != null);
        _cancelDraft = new(CancelDraft, CanCancelDraft);
        SemanticId = InspectorSemanticIds.Prefix;
        Content(model, ui => ui.ScrollViewer().Named("ScrollPart")
            .OnInput((input, _) => HandleHistoryShortcut(input))
            .WithFocusShortcut(EditorGestures.ApplyDraft, _applyDraft)
            .WithFocusShortcut(EditorGestures.ApplyDraftWithShift, _applyDraft)
            .WithFocusShortcut(new(UiKey.Escape), _cancelDraft)
            .WithFocusShortcut(new(UiKey.Escape, Shift: true), _cancelDraft)
            .WithFocusShortcut(new(UiKey.Escape, Control: true), _cancelDraft)
            .WithFocusShortcut(new(UiKey.Escape, Control: true, Shift: true), _cancelDraft)
            .Bind(UiProperties.TooltipContext, model => model.Selection, static selection => selection)
            .Content(
            ui.VStack(
                ui.Text().Named("EmptyPart")
                    .BindText(model => model.Selection, InspectorSelectionText.Describe)
                    .Bind(UiProperties.Visible, model => model.NoSelection),
                ui.HStack(
                    ui.IconButton(UiSymbol.Check, "Применить изменения · Ctrl+Enter").Configure(button => ConfigureAction(button)).Named("ApplyPart")
                        .SemanticId("editor.inspector.apply")
                        .Bind(UiProperties.Enabled, model => model.CanApply)
                        .OnClick(() => DataContext?.Apply()),
                    ui.IconButton(UiSymbol.Close, "Отменить правку · Esc").Configure(button => ConfigureAction(button)).Named("CancelPart")
                        .SemanticId("editor.inspector.cancel")
                        .Bind(UiProperties.Enabled, model => model.CanCancel)
                        .OnClick(() => DataContext?.Cancel()),
                    ui.IconButton(UiSymbol.Undo, "Отменить изменение сцены · Ctrl+Z вне текстового поля").Configure(button => ConfigureAction(button)).Named("UndoPart")
                        .SemanticId("editor.inspector.undo")
                        .Bind(UiProperties.Enabled, model => model.CanUndo)
                        .OnClick(() => DataContext?.Undo()),
                    ui.IconButton(UiSymbol.Redo, "Повторить изменение сцены · Ctrl+Y вне текстового поля").Configure(button => ConfigureAction(button)).Named("RedoPart")
                        .SemanticId("editor.inspector.redo")
                        .Bind(UiProperties.Enabled, model => model.CanRedo)
                        .OnClick(() => DataContext?.Redo()),
                    ui.IconButton(UiSymbol.Add, "Добавить компонент").Configure(button => ConfigureAction(button)).Named("AddComponentPart")
                        .SemanticId(InspectorSemanticIds.AddComponent)
                        .Bind(UiProperties.Enabled, model => model.CanChangeComponents)
                        .OnClick(() => this.AddChoicesPart.IsVisible = !this.AddChoicesPart.IsVisible))
                    .Named("ActionsPart").WithRole(EditorInspectorViewRoles.Row),
                ui.VStack().Named("AddChoicesPart").WithRole(EditorInspectorViewRoles.Stack).Configure(choices => choices.IsVisible = false),
                ui.RichTextEditor(new() { IsReadOnly = true, WordWrap = true }).Named("ErrorPart")
                    .Configure(error => { error.MinWidth = 0; error.MinHeight = 0; })
                    .Bind(RichTextEditor.TextProperty, model => model.DiagnosticsText)
                    .Bind(UiProperties.Visible, model => model.HasDiagnostics),
                BuildMaterials(ui),
                BuildTextures(ui),
                BuildMeshes(ui),
                ui.VStack().Named("ComponentListPart").WithRole(EditorInspectorViewRoles.Stack)
                    .WithFocusRecovery(() => this.AddComponentPart),
                ui.VStack().Named("RemovedPart").WithRole(EditorInspectorViewRoles.Stack))
                .Named("FormPart").WithRole(EditorInspectorViewRoles.Stack)));
    }

    /// <inheritdoc />
    protected override void OnContentPrepared()
    {
        this.ComponentListPart.BindItems(_componentRows, CreateComponentSection,
            component => SectionKey(component, DataContext),
            (element, component) =>
            {
                var section = (ComponentSection)element;
                section.Present(component);
                PresentSection(section);
            });
        this.AddChoicesPart.BindItems(_addableTypes, CreateAddChoice, static choice => (choice.Schema.TypeId, choice.Schema.Version), PresentAddChoice);
        this.RemovedPart.BindItems(_removedComponents, CreateRestoreRow, static removed => removed.Id, PresentRestoreRow);
        PrepareMaterials();
        PrepareTextures();
        PrepareMeshes();
        _tree.BlocksInput(this.ComponentListPart, this.AddChoicesPart, this.RemovedPart,
            this.MaterialsPanel, this.TexturesPanel, this.MeshesPanel);
        SynchronizeContext();
        this.ObservePropertyChanged(this, (_, change) => ModelChanged(change), SynchronizeContext);
    }

    private void SynchronizeContext()
    {
        // Bindings can switch immediately. Structural changes wait for the attachment-scoped queue.
        var model = DataContext;
        var rebind = IsAttached && !ReferenceEquals(_boundContext, model);
        RequestInspectorUpdate(InspectorUpdate.All, rebind);
        if (rebind)
        {
            var components = model?.Components.ToDictionary(component => component.Id);
            foreach (var section in Sections())
            {
                var component = components?.GetValueOrDefault(section.Address);
                if (component != null && SectionKey(component, model) != section.Key) component = null;
                PresentFields(section, model, component);
            }
            _boundContext = model;
        }
    }

    private void ModelChanged(PropertyChangedEventArgs change)
    {
        var update = change.PropertyName switch
        {
            null or "" => InspectorUpdate.All,
            nameof(IEditorInspectorViewModel.Components) or nameof(IEditorInspectorViewModel.AddableTypes) or
                nameof(IEditorInspectorViewModel.RemovedComponents) => InspectorUpdate.All,
            nameof(IEditorInspectorViewModel.CanChangeComponents) or nameof(IEditorInspectorViewModel.HasDraft) or
                nameof(IEditorInspectorViewModel.DiagnosticsText) or nameof(IEditorInspectorViewModel.CameraProjection) =>
                InspectorUpdate.EditorState,
            nameof(IEditorInspectorViewModel.RenderAssets) => InspectorUpdate.RenderAssets,
            nameof(IEditorInspectorViewModel.Materials) => InspectorUpdate.Materials,
            nameof(IEditorInspectorViewModel.Textures) => InspectorUpdate.Textures,
            nameof(IEditorInspectorViewModel.Meshes) => InspectorUpdate.Meshes,
            _ => InspectorUpdate.None
        };
        RequestInspectorUpdate(update);
    }

    private void Synchronize(InspectorUpdate update)
    {
        VerifyAccess();

        var model = DataContext;
        if (!IsAttached) _boundContext = model;
        var replaced = !ReferenceEquals(_presentedContext, model);
        if (replaced)
        {
            _presentationGeneration++;
            update |= InspectorUpdate.All;
            this.AddChoicesPart.IsVisible = false;
        }
        if ((update & InspectorUpdate.RenderAssets) != 0)
            SynchronizeRenderAssets(model?.RenderAssets, replaced);
        if ((update & InspectorUpdate.Structure) != 0)
        {
            SynchronizeComponents(model);
            SynchronizeComponentChoices(model);
        }
        if ((update & InspectorUpdate.AssetPanels) != 0) BindAssetModels(model);
        if ((update & InspectorUpdate.Textures) != 0) SynchronizeTextures();
        if ((update & InspectorUpdate.Meshes) != 0) SynchronizeMeshes();
        _presentedContext = model;

        if (model == null)
        {
            foreach (var action in this.ActionsPart.Children) action.IsEnabled = false;
            this.EmptyPart.IsVisible = true;
            this.EmptyPart.Value = "Нет выбранного объекта";
            this.ErrorPart.IsVisible = false;
            return;
        }

        if ((update & InspectorUpdate.EditorState) != 0)
        {
            foreach (var box in NumericEditors())
                if (box.IsDragging && !(box.IsGestureCurrent?.Invoke() ?? true)) box.CancelGesture();
            SynchronizeComponentAvailability(model);
            SynchronizeEditors();
        }
        if ((update & InspectorUpdate.RenderAssets) != 0) SynchronizeRenderEditors();
    }

    /// <summary>
    /// Hands the component list to its keyed binding. Sections keep their subtree, disclosure state and focus across a
    /// model refresh, a context replacement and detach/reattach while the section layout is compatible.
    /// </summary>
    private void SynchronizeComponents(IEditorInspectorViewModel? model)
    {
        _componentRows.Clear();
        if (model != null) _componentRows.AddRange(model.Components);
        var presented = _componentRows.Select(component => component.Id).ToHashSet();
        _collapsed.RemoveWhere(id => !presented.Contains(id));
        _details.RemoveWhere(id => !presented.Contains(id));
        this.ComponentListPart.RefreshItems();
    }

    /// <summary>Builds one section and gives its field container a second keyed binding, so rows never overlap.</summary>
    private Element CreateComponentSection(InspectorComponent component) => BuildSubtree(ui =>
    {
        var key = SectionKey(component, DataContext);
        var fields = key.Transform ? null : ui.VStack().WithRole(EditorInspectorViewRoles.Stack)
            .BindItems(static model => model.Components,
                components => components.FirstOrDefault(candidate => candidate.Id == key.Id && SectionKey(candidate, DataContext) == key)?.Properties,
                property => CreatePropertyRow(key.Id, property), FieldKey,
                (element, property) => PresentPropertyRow((FieldRow)element, DataContext, CurrentComponent(key.Id), property)).Element;
        var section = ui.Create<ComponentSection>(UiArgument.Named("component", component), UiArgument.Named("key", key),
            UiArgument.Named("fields", fields)).Element;
        section.Header.SemanticId(InspectorSemanticIds.Component(component.Id));
        section.Header.OnClick(() => ToggleComponent(section));
        section.Remove.OnClick(() => DataContext?.RemoveComponent(section.Address));
        section.Details.SemanticId(InspectorSemanticIds.Details(component.Id)).OnClick(() => ToggleDetails(section));
        if (section.CameraButtons is { } buttons)
        {
            buttons.Perspective.OnClick(() =>
                DataContext?.SelectCameraProjection(section.Address, InspectorCameraProjection.Perspective));
            buttons.Orthographic.OnClick(() =>
                DataContext?.SelectCameraProjection(section.Address, InspectorCameraProjection.Orthographic));
        }
        section.Present(component);
        PresentSection(section);
        return section;
    });

    /// <summary>Brings one section to the live model: availability, disclosures, the specialized editor and the fields.</summary>
    private void PresentSection(ComponentSection section)
    {
        var id = section.Address;
        var model = DataContext;
        section.Remove.IsEnabled = model?.CanChangeComponents ?? false;
        PresentCameraProjection(section, model);
        section.Header.Expanded = section.Body.IsVisible = !_collapsed.Contains(id);
        var visible = _details.Contains(id);
        section.Metadata.IsVisible = visible;
        section.Details.Tone = visible ? ControlTone.Accent : ControlTone.Neutral;
        if (section.TransformPanel != null) section.TransformPanel.IsVisible = visible;
        if (section.Key.Transform && model != null && section.Transform == null) AddTransform(section, model);
        PresentFields(section, model, section.Component);
    }

    private static void PresentCameraProjection(ComponentSection section, IEditorInspectorViewModel? model)
    {
        if (section.CameraButtons is not { } buttons) return;
        var state = model?.CameraProjection(section.Address);
        var perspective = state?.Projection == InspectorCameraProjection.Perspective;
        var orthographic = state?.Projection == InspectorCameraProjection.Orthographic;
        var canSwitch = state?.CanSwitch == true;
        buttons.Perspective.Tone = perspective ? ControlTone.Accent : ControlTone.Neutral;
        buttons.Perspective.IsEnabled = canSwitch && orthographic;
        buttons.Orthographic.Tone = orthographic ? ControlTone.Accent : ControlTone.Neutral;
        buttons.Orthographic.IsEnabled = canSwitch && perspective;
    }

    private static bool IsSpecializedTransform(InspectorComponent component) =>
        component.TypeId == BuiltInComponents.TransformId && component.SchemaVersion == 1;

    private static (ComponentId Id, bool Transform, bool Camera) SectionKey(InspectorComponent component, IEditorInspectorViewModel? model) =>
        (component.Id, IsSpecializedTransform(component), model?.CameraProjection(component.Id) != null);

    private InspectorComponent? CurrentComponent(ComponentId id) => DataContext?.Components.FirstOrDefault(component => component.Id == id);

    private static (string Key, PropertyValueKind Kind, bool Nullable, bool RenderReference, bool LayerMask, bool Degrees) FieldKey(
        InspectorProperty property) => (property.Key, property.Kind, property.IsNullable, property.IsRenderReference,
        property.IsLayerMask, property.DisplayNumberInDegrees);

    private static void PresentFields(ComponentSection section, IEditorInspectorViewModel? model, InspectorComponent? component)
    {
        var properties = component?.Properties;
        foreach (var row in section.FieldContainer.Items.OfType<FieldRow>())
        {
            var key = FieldKey(row.Controls.Property);
            var property = properties?.FirstOrDefault(candidate => FieldKey(candidate) == key);
            PresentPropertyRow(row, model, component, property);
        }

        foreach (var binding in section.TransformFields)
        {
            var key = binding.Controls.Property.Key;
            var property = properties?.FirstOrDefault(candidate => candidate.Key == key) as TransformField;
            binding.Present(property != null ? model : null, property);
            if (property != null) ApplyEditorState(binding.Controls);
        }
    }

    private static void PresentPropertyRow(FieldRow row, IEditorInspectorViewModel? model,
        InspectorComponent? component, InspectorProperty? property)
    {
        row.Binding.Present(property != null ? model : null, property);
        if (property == null || component == null) return;
        InspectorPropertyEditorFactory.UpdateComponentNames(row, component.Title);
        ApplyEditorState(row.Controls);
        ApplyGenericState(row);
    }

    private FieldRow CreatePropertyRow(ComponentId componentId, InspectorProperty property)
    {
        var model = DataContext ?? throw new InvalidOperationException("A property row requires a presented inspector model.");
        var binding = new InspectorFieldBinding<InspectorProperty>(model, property);
        var component = CurrentComponent(componentId) ?? throw new InvalidOperationException("A property row requires a presented component.");
        var title = component.Title;
        var showDetails = _details.Contains(componentId);
        var row = property is { Kind: PropertyValueKind.String, IsRenderReference: false }
            ? (FieldRow)BuildSubtree(ui => InspectorPropertyEditorFactory.CreateString(ui, binding, title, showDetails))
            : InspectorPropertyEditorFactory.Create(binding, title, showDetails,
                (host, choicesSlot, id) =>
                {
                    if (binding.DataContext is { } current) ToggleRenderChoices(current, host, choicesSlot, id);
                },
                () =>
                {
                    if (binding.DataContext is { } current && binding.Model is { } owner &&
                        owner.RenderAssets is { CanRestoreMeshMaterial: true } selection && selection.Component == current.ComponentId)
                        owner.RestoreMeshMaterial(selection);
                },
                (state, host) => binding.DataContext is { } current ? CreateRenderChoices(current, state, host) : null);
        // A row created inside a reconcile must arrive fully presented: the later editor passes only refresh live rows.
        row.SemanticId = InspectorSemanticIds.FieldRow(property.ComponentId, property.Key);
        ApplyEditorState(row.Controls);
        ApplyGenericState(row);
        ApplyRenderEditor(row);
        return row;
    }

    private void ToggleComponent(ComponentSection section)
    {
        if (!_collapsed.Add(section.Address)) _collapsed.Remove(section.Address);
        section.Header.Expanded = section.Body.IsVisible = !_collapsed.Contains(section.Address);
    }

    /// <summary>
    /// Hands both choice lists to their keyed bindings. Rows of surviving keys keep their instance, so focus, hover
    /// and click state survive a model refresh or a replaced view model; only new keys build a row and removed keys
    /// release one. The containers reject manual child edits while the bindings own them.
    /// </summary>
    private void SynchronizeComponentChoices(IEditorInspectorViewModel? model)
    {
        _addableTypes.Clear();
        _removedComponents.Clear();
        if (model != null)
        {
            _addableTypes.AddRange(model.AddableTypes);
            _removedComponents.AddRange(model.RemovedComponents);
        }
        this.AddChoicesPart.RefreshItems();
        this.RemovedPart.RefreshItems();
    }

    private Element CreateAddChoice(InspectorComponentType choice)
    {
        var button = new AddChoiceButton(choice).WithRole(EditorInspectorViewRoles.Action)
            .SemanticId(InspectorSemanticIds.AddChoice(choice.Schema.TypeId, choice.Schema.Version));
        // Click reads the row's current choice and the live model, so a reused row never keeps a stale capture.
        button.OnClick(() =>
        {
            if (DataContext is { } model)
            {
                model.AddComponent(button.Choice.Schema.TypeId, button.Choice.Schema.Version);
                this.AddChoicesPart.IsVisible = false;
            }
        });
        PresentAddChoice(button, choice);
        return button;
    }

    private void PresentAddChoice(Element element, InspectorComponentType choice)
    {
        var model = DataContext;
        ((AddChoiceButton)element).Present(choice, model != null && model.CanChangeComponents && choice.CanAdd);
    }

    private Element CreateRestoreRow(InspectorRemovedComponent removed)
    {
        var row = new RestoreRow(removed);
        row.Restore.SemanticId(InspectorSemanticIds.Restore(removed.Id)).OnClick(() => DataContext?.RestoreComponent(row.Address));
        PresentRestoreRow(row, removed);
        return row;
    }

    private void PresentRestoreRow(Element element, InspectorRemovedComponent removed)
    {
        var model = DataContext;
        ((RestoreRow)element).Present(removed, model != null && model.CanChangeComponents && removed.CanRestore);
    }

    private void SynchronizeComponentAvailability(IEditorInspectorViewModel model)
    {
        var canChange = model.CanChangeComponents;
        foreach (var section in Sections())
        {
            section.Remove.IsEnabled = canChange;
            PresentCameraProjection(section, model);
        }
        foreach (var button in this.AddChoicesPart.Items.OfType<AddChoiceButton>())
            button.IsEnabled = canChange && button.Choice.CanAdd;
        foreach (var row in this.RemovedPart.Items.OfType<RestoreRow>())
            row.Restore.IsEnabled = canChange && row.Removed.CanRestore;
    }

    private void SynchronizeRenderAssets(InspectorRenderAssetSelection? assets, bool contextChanged)
    {
        if (!contextChanged && ReferenceEquals(_shownRenderAssets, assets)) return;
        foreach (var list in RenderLists()) CloseRenderChoices(list);
        _shownRenderAssets = assets;
        _renderSnapshotVersion++;
        _openRenderSlot = null;
    }

    private void SynchronizeRenderEditors()
    {
        foreach (var row in PropertyRows()) ApplyRenderEditor(row);
    }

    private void ApplyRenderEditor(FieldRow row)
    {
        if (row.Choices == null) return;
        var controls = row.Controls;
        var picker = (Button)controls.Input;
        var choices = RenderChoices(controls.Property);
        picker.Value = choices.Items.FirstOrDefault(item => item.Id == choices.Selected)?.Name ?? "Выбрать";
        picker.IsEnabled = _shownRenderAssets?.Enabled == true && choices.Items.Count != 0;
        if (controls.Property.Key == "bindings")
        {
            controls.Reset.IsEnabled = _shownRenderAssets is { CanRestoreMeshMaterial: true } selection &&
                selection.Component == controls.Property.ComponentId;
            RefreshSlotPickers(row);
        }
    }

    private void SynchronizeEditors()
    {
        // Coalesce presentation updates instead of adding two dispatcher entries per field on every model reload.
        foreach (var section in Sections())
        {
            foreach (var row in section.FieldContainer.Items.OfType<FieldRow>())
            {
                ApplyEditorState(row.Controls);
                ApplyGenericState(row);
            }

            foreach (var field in section.TransformFields) ApplyEditorState(field.Controls);
        }
    }

    private static void ApplyEditorState(InspectorPropertyControls controls)
    {
        controls.Input.HasError = controls.Property.HasError;
        controls.Input.IsModified = controls.Property.HasDraft;
        controls.Input.ErrorMessage = controls.Property.Error;
        if (controls.Input is CheckBox boolean) boolean.Value = controls.Property.BooleanValue ? "Да" : "Нет";
    }

    private static void ApplyGenericState(FieldRow row)
    {
        row.Editor.ShowEmpty(row.Controls.Property.IsNull);
        row.Editor.Empty.IsModified = row.Controls.Property.HasDraft;
        row.Editor.Empty.HasError = row.Controls.Property.HasError;
        if (row.Controls.Null != null) row.Controls.Null.IsModified = row.Controls.Property.HasDraft;
    }

    private void AddTransform(ComponentSection section, IEditorInspectorViewModel model)
    {
        var parts = InspectorTransformEditorFactory.Create(this, model, section.Component);
        parts.Editor.SemanticId = InspectorSemanticIds.Component(section.Address) + ".transform";
        section.Transform = parts.Editor;
        section.TransformPanel = parts.Details;
        section.TransformFields.AddRange(parts.Fields);
        section.Body.Add(parts.Editor);
        section.Body.Add(parts.Details);
        parts.Details.IsVisible = _details.Contains(section.Address);
    }

    private (IReadOnlyList<InspectorRenderAssetChoice> Items, Guid? Selected) RenderChoices(InspectorProperty property)
    {
        if (_shownRenderAssets is not { } selection || selection.Component != property.ComponentId) return ([], null);
        return property.Key == "mesh" ? (selection.Meshes, selection.Mesh) : (selection.Materials, selection.Material);
    }

    private void RefreshSlotPickers(FieldRow row)
    {
        var controls = row.Controls;
        var property = controls.Property;
        if (controls.SlotPickers is not { } pickers) return;
        var selection = _shownRenderAssets;
        var slots = selection?.Component == property.ComponentId ? selection.Slots : [];
        controls.Input.SemanticId = slots.Count == 0 && selection?.Component == property.ComponentId &&
            selection.SingleSlotId is { } id ? $"editor.inspector.material.slot.{id:N}" : null;
        row.Editor.IsVisible = slots.Count == 0;
        pickers.Panel.IsVisible = slots.Count != 0;
        pickers.Items.Clear();
        foreach (var slot in slots)
            pickers.Items.Add(new(slot, slot.Materials ?? selection!.Materials));
        pickers.Panel.RefreshItems();
    }

    private void ToggleRenderChoices(InspectorProperty property, ScrollViewer host, ConditionalContent<RenderChoicesState?> slot, Guid? slotId)
    {
        if (DataContext is not { } model || !ReferenceEquals(model, _presentedContext)) return;
        var open = !host.IsVisible || _openRenderSlot != slotId;
        foreach (var list in RenderLists()) if (!ReferenceEquals(list, host)) CloseRenderChoices(list);
        if (!open) { CloseRenderChoices(host); return; }
        var state = new RenderChoicesState(property.ComponentId, property.Key, slotId, _renderSnapshotVersion);
        if (RenderChoicesRequest(property, state).Selection is null) { CloseRenderChoices(host); return; }
        host.IsVisible = true;
        _openRenderSlot = slotId;
        // One state value for the whole list: clearing it releases the rows, so a settled reopen builds them again.
        slot.State = state;
    }

    /// <summary>Whether one choice request still addresses the presented model, the current snapshot and an open slot.</summary>
    private (InspectorRenderAssetSelection? Selection, InspectorRenderSlot? Slot) RenderChoicesRequest(
        InspectorProperty property, RenderChoicesState? state)
    {
        if (state is null || !ReferenceEquals(DataContext, _presentedContext) ||
            state.Component != property.ComponentId || state.PropertyKey != property.Key ||
            state.SnapshotVersion != _renderSnapshotVersion || _shownRenderAssets is not { Enabled: true } assets ||
            assets.Component != state.Component) return (null, null);
        var slot = state.SlotId.HasValue ? assets.Slots.FirstOrDefault(item => item.Id == state.SlotId) : null;
        if (state.SlotId.HasValue && slot is not { CanSelect: true }) return (null, null);
        return (assets, slot);
    }

    /// <summary>Builds the choice rows of one requested state; null releases the branch when the request is no longer current.</summary>
    private Element? CreateRenderChoices(InspectorProperty property, RenderChoicesState? state, ScrollViewer host)
    {
        var (selection, slot) = RenderChoicesRequest(property, state);
        if (selection is null || state is null) return null;
        var model = DataContext!;
        (IReadOnlyList<InspectorRenderAssetChoice> Items, Guid? Selected) choices =
            slot == null ? RenderChoices(property) : (slot.Materials ?? selection.Materials, slot.Material);
        var label = slot == null ? property.Label : "Материал слота " + slot.Name;
        var rows = new VStack().WithRole(EditorInspectorViewRoles.Stack);
        var materialSlotId = property.Key == "bindings" ? slot?.Id ?? selection.SingleSlotId : null;
        if (materialSlotId is { } currentSlot && choices.Selected is { } selectedMaterial)
            AddMaterialSlotActions(rows, model, selection, currentSlot, selectedMaterial, host);
        var authored = materialSlotId.HasValue && model.Materials is { Items.Count: > 0 } panel
            ? panel.Items.Select(static item => item.Id).ToHashSet()
            : null;
        foreach (var item in choices.Items)
        {
            var name = authored?.Contains(item.Id) == true ? MaterialDisplayName(item) : item.Name;
            var button = new Button(item.CanSelect ? name : $"{name} · недоступен").WithRole(EditorInspectorViewRoles.Action).OnClick(() =>
            {
                CloseRenderChoices(host);
                if (!item.CanSelect || !ReferenceEquals(DataContext, model)) return;
                if (slot == null) model.SelectRenderAsset(selection, property, item.Id);
                else model.SelectRenderSlotMaterial(selection, slot.Id, item.Id);
            });
            button.AccessibleName = label + " · " + button.Value;
            button.IsEnabled = item.CanSelect;
            if (materialSlotId is { } id)
                button.SemanticId = $"editor.inspector.material.choice.{id:N}.{item.Id:N}";
            else if (property.Key == "mesh")
                button.SemanticId = $"editor.inspector.mesh.choice.{item.Id:N}";
            button.Tone = item.Id == choices.Selected ? ControlTone.Accent : ControlTone.Neutral;
            rows.Add(button);
            if (slot == null && property.Key == "mesh" && selection.MeshesWithMaterialTransfer.Contains(item.Id))
            {
                var transfer = new Button("Выбрать с переносом материалов").WithRole(EditorInspectorViewRoles.Action).OnClick(() =>
                {
                    CloseRenderChoices(host);
                    if (ReferenceEquals(DataContext, model)) model.SelectMeshWithMaterialOverrides(selection, item.Id);
                });
                transfer.AccessibleName = "Выбрать с переносом материалов · " + item.Name;
                rows.Add(transfer);
            }
        }
        return rows;
    }

    private void CloseRenderChoices(ScrollViewer host)
    {
        if (!host.IsVisible) return;
        host.IsVisible = false;
        // The slot owns the branch: asking for no state releases its rows and their handlers.
        if (host.Child is ConditionalContent<RenderChoicesState?> slot) slot.State = null;
    }
    private IEnumerable<NumberBox> NumericEditors() => PropertyRows().Select(row => row.Number)
        .Concat(Sections().SelectMany(section => section.TransformFields.Select(field => field.Number))).OfType<NumberBox>();
    private IEnumerable<ComponentSection> Sections() =>
        IsDisposed ? [] : this.ComponentListPart.Items.OfType<ComponentSection>();
    private IEnumerable<FieldRow> PropertyRows() => Sections().SelectMany(section => section.FieldContainer.Items.OfType<FieldRow>());
    private IEnumerable<InspectorPropertyControls> AllFields() => PropertyRows().Select(row => row.Controls)
        .Concat(Sections().SelectMany(section => section.TransformFields.Select(field => field.Controls)));
    private IEnumerable<ScrollViewer> RenderLists() => PropertyRows().Select(row => row.Choices).OfType<ScrollViewer>();
    private static IEnumerable<InspectorPropertyControls> FieldsOf(ComponentSection section) =>
        section.FieldContainer.Items.OfType<FieldRow>().Select(row => row.Controls)
            .Concat(section.TransformFields.Select(field => field.Controls));

    private void ToggleDetails(ComponentSection section)
    {
        if (!_details.Add(section.Address)) _details.Remove(section.Address);
        var visible = _details.Contains(section.Address);
        section.Metadata.IsVisible = visible;
        section.Details.Tone = visible ? ControlTone.Accent : ControlTone.Neutral;
        if (section.TransformPanel != null) section.TransformPanel.IsVisible = visible;
        foreach (var controls in FieldsOf(section))
        {
            if (!controls.Property.IsRenderReference) controls.Reset.IsVisible = visible;
            controls.Source.IsVisible = visible;
            controls.Source.Parent!.IsVisible = visible;
        }
    }
    private void ApplyDraft()
    {
        if (DataContext is not { } model || TextureTextHasFocus() || MeshTextHasFocus()) return;
        if (ReferenceEquals(model, _presentedContext))
            foreach (var box in NumericEditors()) box.CompleteGesture();
        model.Apply();
    }

    private bool CanCancelDraft() => DataContext is { } model &&
        (model.CanCancel || TextureTextHasFocus() || MeshTextHasFocus() || NumericEditors().Any(box => box.IsDragging));

    private void CancelDraft()
    {
        if (TextureTextHasFocus()) CurrentTextures?.Cancel();
        else if (MeshTextHasFocus()) CurrentMeshes?.Cancel();
        else if (NumericEditors().FirstOrDefault(box => box.IsDragging) is { } dragging) dragging.CancelGesture();
        else DataContext?.Cancel();
    }

    private bool HandleHistoryShortcut(UiInput input)
    {
        if (input is not { Kind: InputKind.KeyDown, Control: true, Key: UiKey.Z or UiKey.Y } ||
            DataContext is not { } model || TextureTextHasFocus() || MeshTextHasFocus() || MaterialTextHasFocus() ||
            AllFields().Any(controls => controls.Input is TextBox or RichTextEditor && controls.Input.IsFocused)) return false;
        if (input.Key == UiKey.Z && !input.Shift) model.Undo();
        else model.Redo();
        return true;
    }

    internal static IconButton Action(UiSymbol symbol, string name)
        => ConfigureAction(new IconButton(symbol, name));
    internal static void SetActionName(Button button, string name)
    {
        button.AccessibleName = name;
        button.Tooltip = name;
        button.DisabledTooltip = UnavailableAction(name);
    }
    internal static string UnavailableAction(string name) => name + " · сейчас недоступно";
    internal static IconButton ConfigureAction(IconButton button)
    {
        button.Clear(UiProperties.Width); button.Clear(UiProperties.Height); button.Clear(UiProperties.Padding);
        SetActionName(button, button.AccessibleName);
        return button.WithRole(EditorInspectorViewRoles.Action).WithRole(EditorInspectorViewStyle.InspectorIcon);
    }

    [Flags]
    private enum InspectorUpdate
    {
        None = 0,
        Structure = 1,
        EditorState = 2,
        RenderAssets = 4,
        Materials = 16,
        Textures = 32,
        Meshes = 64,
        AssetPanels = Materials | Textures | Meshes,
        All = Structure | EditorState | RenderAssets | AssetPanels
    }

    // Keep the existing public part handles inspectable after disposal.
    /// <summary>Addition choice row kept by its type and schema key; the label and availability follow the current record.</summary>
    private sealed class AddChoiceButton : Button
    {
        public AddChoiceButton(InspectorComponentType choice) : base(choice.Title) => Choice = choice;
        internal InspectorComponentType Choice { get; private set; }
        internal void Present(InspectorComponentType choice, bool enabled)
        {
            Choice = choice;
            Value = choice.Title;
            IsEnabled = enabled;
        }
    }

    /// <summary>Restoration row kept by the hidden occurrence key; action name and label follow the current record.</summary>
    private sealed class RestoreRow : HStack
    {
        public RestoreRow(InspectorRemovedComponent removed)
        {
            this.WithRole(EditorInspectorViewRoles.Row);
            Add(Restore = Action(UiSymbol.Redo, RestoreName(removed)));
            Add(Title = new Text(removed.Title).WithRole(EditorInspectorViewRoles.Metadata));
            Removed = removed;
        }
        internal IconButton Restore { get; }
        internal Text Title { get; }
        internal InspectorRemovedComponent Removed { get; private set; }
        internal ComponentId Address => Removed.Id;
        internal void Present(InspectorRemovedComponent removed, bool enabled)
        {
            Removed = removed;
            SetActionName(Restore, RestoreName(removed));
            Title.Value = removed.Title;
            Restore.IsEnabled = enabled;
        }
        private static string RestoreName(InspectorRemovedComponent removed) => "Восстановить компонент " + removed.Title;
    }

    private sealed class ProjectionButton(string text) : Button(text)
    {
        // Stock buttons suppress the tone fill when disabled; keep the selected projection visible in the outline.
        protected override float ThemeBorderWidth => Math.Max(1, base.ThemeBorderWidth);
        protected override Color ThemeBorderColor => Tone == ControlTone.Accent ? Theme.Accent : base.ThemeBorderColor;
    }

    /// <summary>
    /// Component section kept by occurrence ID and compatible layout. Handlers read the occurrence it currently presents.
    /// </summary>
    private sealed class ComponentSection : Border
    {
        public ComponentSection(InspectorComponent component, (ComponentId Id, bool Transform, bool Camera) key, VStack? fields)
        {
            Component = component;
            Key = key;
            var address = InspectorSemanticIds.Component(component.Id);
            SemanticId = address + ".section";
            Header = new ComponentHeader().WithRole(EditorInspectorViewStyle.InspectorHeader);
            Details = Action(UiSymbol.More, DetailsName(component));
            Remove = Action(UiSymbol.Delete, RemoveName(component)).SemanticId(address + ".remove");
            Metadata = new Text().WithRole(EditorInspectorViewRoles.Metadata).SemanticId(address + ".metadata");
            Body = (key.Camera || fields == null ? new VStack().WithRole(EditorInspectorViewRoles.Stack) : fields)
                .SemanticId(address + ".body");
            FieldContainer = fields ?? (key.Camera ? new VStack().WithRole(EditorInspectorViewRoles.Stack) : Body);
            if (key.Camera)
            {
                var semanticId = $"editor.inspector.camera.{component.Id.Value:N}";
                var perspective = new ProjectionButton("Перспектива").WithRole(EditorInspectorViewRoles.Action).SemanticId(semanticId + ".perspective");
                var orthographic = new ProjectionButton("Ортографическая").WithRole(EditorInspectorViewRoles.Action).SemanticId(semanticId + ".orthographic");
                CameraButtons = (perspective, orthographic);
                Body.Add(new HStack().WithRole(EditorInspectorViewRoles.Row).WithChildren(perspective, orthographic));
                Body.Add(FieldContainer);
            }
            Header.Set(StackBase.FillProperty, true);
            var heading = new HStack { Spacing = 3 }.WithChildren(Header, Details, Remove);
            this.WithRole(EditorInspectorViewRoles.Section).Content(new VStack().WithRole(EditorInspectorViewRoles.Stack).WithChildren(heading, Metadata, Body));
        }

        internal InspectorComponent Component { get; private set; }
        internal (ComponentId Id, bool Transform, bool Camera) Key { get; }
        internal ComponentId Address => Component.Id;
        internal ComponentHeader Header { get; }
        internal IconButton Details { get; }
        internal Button Remove { get; }
        internal Text Metadata { get; }
        internal VStack Body { get; }
        internal VStack FieldContainer { get; }
        internal (Button Perspective, Button Orthographic)? CameraButtons { get; }
        internal TransformEditor? Transform { get; set; }
        internal VStack? TransformPanel { get; set; }
        internal readonly List<InspectorFieldBinding<TransformField>> TransformFields = [];
        internal void Present(InspectorComponent component)
        {
            Component = component;
            Header.Value = component.Title;
            Header.AccessibleName = component.Title + " · свернуть или раскрыть";
            Metadata.Value = component.SourceText + " · v" + component.SchemaVersion + " · " + component.Id.Value.ToString("D")[..8];
            Metadata.AccessibleName = $"Type {component.TypeId.Value:D}; component {component.Id.Value:D}; schema {component.SchemaVersion}";
            SetActionName(Details, DetailsName(component));
            SetActionName(Remove, RemoveName(component));
        }
        private static string DetailsName(InspectorComponent component) => "Сведения и сброс значений · " + component.Title;
        private static string RemoveName(InspectorComponent component) => "Удалить компонент " + component.Title;
    }

    /// <summary>One retained editor for a compatible property at a stable address.</summary>
    internal sealed class FieldRow : VStack
    {
        internal InspectorFieldBinding<InspectorProperty> Binding { get; private set; } = null!;
        internal InspectorPropertyControls Controls => Binding.Controls;
        internal PropertyEditorRow Editor { get; private set; } = null!;
        internal NumberBox? Number => Binding.Number;
        internal ScrollViewer? Choices { get; private set; }
        internal void Initialize(InspectorFieldBinding<InspectorProperty> binding, PropertyEditorRow editor, ScrollViewer? choices)
        {
            Binding = binding;
            Editor = editor;
            Choices = choices;
        }
    }

    /// <summary>One requested choice list: the field and slot it belongs to plus the asset snapshot it was opened against.</summary>
    internal sealed record RenderChoicesState(ComponentId Component, string PropertyKey, Guid? SlotId, int SnapshotVersion);




    internal sealed class ComponentHeader : Button
    {
        private bool _expanded = true;
        public bool Expanded { get => _expanded; set { if (_expanded == value) return; _expanded = value; Invalidate(Invalidation.Render); } }
        protected override bool CentersLabel => false;
    }

}
