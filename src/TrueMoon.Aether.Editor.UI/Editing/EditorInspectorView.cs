using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using System.ComponentModel;
using TrueMoon.Aether.Scenes;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI.Editing;

/// <summary>Contract for the editor inspector view.</summary>
public interface IEditorInspectorView : IView<IEditorInspectorViewModel>
{
    bool HandleShortcut(UiInput input);
}


/// <summary>Schema-driven retained inspector. Borrows one model/style and owns only its control tree and subscriptions.</summary>
public sealed partial class EditorInspectorView : View<IEditorInspectorViewModel>, IEditorInspectorView, IUiInputObserver, IUiFrameParticipant
{
    /// <summary>Component section appearance.</summary>
    public static ViewStyleRole<Border> SectionRole { get; } = new("InspectorSection");
    /// <summary>Stack spacing inside dynamic sections.</summary>
    public static ViewStyleRole<VStack> StackRole { get; } = new("InspectorStack");
    /// <summary>Compact action rows.</summary>
    public static ViewStyleRole<HStack> RowRole { get; } = new("InspectorRow");
    internal static ViewStyleRole<HStack> TransformGroupRole { get; } = new("InspectorTransformGroup");
    /// <summary>Component disclosure buttons.</summary>
    public static ViewStyleRole<Button> HeaderRole { get; } = new("InspectorHeader");
    /// <summary>Compact inspector actions, including dynamic schema and presence buttons.</summary>
    public static ViewStyleRole<Button> ActionRole { get; } = new("InspectorAction");
    /// <summary>Square icon-only actions, separate from labeled schema choices.</summary>
    public static ViewStyleRole<IconButton> IconRole { get; } = new("InspectorIcon");
    /// <summary>Scalar property labels.</summary>
    public static ViewStyleRole<Text> LabelRole { get; } = new("InspectorLabel");
    /// <summary>Numeric scalar inputs.</summary>
    public static ViewStyleRole<TextBox> InputRole { get; } = new("InspectorInput");
    /// <summary>Responsive three-column numeric rows.</summary>
    public static ViewStyleRole<Vector3Editor> VectorRole { get; } = new("InspectorVector");
    /// <summary>Vector labels and axis prefixes without the scalar label's fixed width.</summary>
    public static ViewStyleRole<Text> VectorLabelRole { get; } = new("InspectorVectorLabel");
    /// <summary>Responsive rows for all schema-defined scalar editors.</summary>
    public static ViewStyleRole<PropertyEditorRow> FieldRole { get; } = new("InspectorField");
    /// <summary>Compact explicit-null presentation.</summary>
    public static ViewStyleRole<Text> EmptyValueRole { get; } = new("InspectorEmptyValue");
    /// <summary>Opt-in numeric pointer and keyboard adjustment configuration.</summary>
    public static ViewStyleRole<NumberBox> NumberRole { get; } = new("InspectorNumber");
    /// <summary>Boolean scalar inputs.</summary>
    public static ViewStyleRole<CheckBox> BooleanRole { get; } = new("InspectorBoolean");
    /// <summary>Nullable switches.</summary>
    public static ViewStyleRole<CheckBox> NullRole { get; } = new("InspectorNull");
    /// <summary>Multiline string inputs.</summary>
    public static ViewStyleRole<RichTextEditor> StringRole { get; } = new("InspectorString");
    /// <summary>Reset action.</summary>
    public static ViewStyleRole<Button> ResetRole { get; } = new("InspectorReset");
    /// <summary>Metadata and provenance.</summary>
    public static ViewStyleRole<Text> MetadataRole { get; } = new("InspectorMetadata");
    /// <summary>Field validation diagnostics.</summary>
    public static ViewStyleRole<Text> ErrorRole { get; } = new("InspectorError");

    private IEditorInspectorViewModel? _presentedContext;
    private IEditorInspectorViewModel? _boundContext;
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
    /// <summary>Generic numeric, Boolean and string rows projected from the field rows the bindings retain.</summary>
    public IReadOnlyDictionary<(ComponentId, string), PropertyEditorRow> GenericEditors =>
        PropertyRows().ToDictionary(row => row.Address, row => row.Editor);
    private Element? _focusBeforeContextChange;
    private long _presentationGeneration;
    /// <summary>Engine queue: model notifications fold into one structural pass, and its open window blocks input on the dynamic parts.</summary>
    private readonly DeferredTreeSync<InspectorUpdate> _tree;
    /// <summary>Retained per-component details disclosures for provenance and inheritance resets.</summary>
    public IReadOnlyDictionary<ComponentId, IconButton> DetailsButtons =>
        Sections().ToDictionary(section => section.Address, section => section.Details);
    /// <summary>Specialized controls selected by exact built-in component type and schema.</summary>
    public IReadOnlyDictionary<ComponentId, TransformEditor> TransformEditors =>
        Sections().Where(section => section.Transform != null)
            .ToDictionary(section => section.Address, section => section.Transform!);
    private DelayedHoverHint _hint;
    private OverlayHost? _hintHost;
    private readonly List<Element> _hintAncestors = [];
    /// <summary>Gets retained component parts.</summary>
    public IReadOnlyDictionary<ComponentId, InspectorComponentControls> Components =>
        Sections().ToDictionary(section => section.Address, section => section.Controls);
    /// <summary>Gets property editors using stable addresses.</summary>
    public IReadOnlyDictionary<(ComponentId, string), InspectorPropertyControls> Properties =>
        AllFields().ToDictionary(controls => (controls.Property.ComponentId, controls.Property.Key));
    /// <summary>Gets addition choices projected from the rows the binding currently retains.</summary>
    public IReadOnlyDictionary<(ComponentTypeId, int), Button> AddButtons => IsDisposed
        ? new Dictionary<(ComponentTypeId, int), Button>()
        : this.AddChoicesPart.Items.OfType<AddChoiceButton>().ToDictionary(button => button.Address, button => (Button)button);
    /// <summary>Gets hidden occurrence restoration actions projected from the rows the binding currently retains.</summary>
    public IReadOnlyDictionary<ComponentId, Button> RestoreButtons => IsDisposed
        ? new Dictionary<ComponentId, Button>()
        : this.RemovedPart.Items.OfType<RestoreRow>().ToDictionary(row => row.Address, row => (Button)row.Restore);
    /// <inheritdoc />
    public bool NeedsFrame => (_focusBeforeContextChange != null || _assetFocusBeforeContextChange != null) && !_tree.IsPending ||
        _requestMaterialFocus || _hint.IsPending || _hint.Target != null && !HintIsCurrent();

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
        SemanticId = "editor.inspector";
        Content(model, ui => ui.ScrollViewer().Named("ScrollPart").Content(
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
                        .SemanticId("editor.inspector.add-component")
                        .Bind(UiProperties.Enabled, model => model.CanChangeComponents)
                        .OnClick(() => this.AddChoicesPart.IsVisible = !this.AddChoicesPart.IsVisible))
                    .Named("ActionsPart").WithRole(RowRole),
                ui.VStack().Named("AddChoicesPart").WithRole(StackRole).Configure(choices => choices.IsVisible = false),
                ui.RichTextEditor(new() { IsReadOnly = true, WordWrap = true }).Named("ErrorPart")
                    .Configure(error => { error.MinWidth = 0; error.MinHeight = 0; })
                    .Bind(RichTextEditor.TextProperty, model => model.DiagnosticsText)
                    .Bind(UiProperties.Visible, model => model.HasDiagnostics),
                BuildMaterials(ui),
                BuildTextures(ui),
                BuildMeshes(ui),
                ui.VStack().Named("ComponentListPart").WithRole(StackRole),
                ui.VStack().Named("RemovedPart").WithRole(StackRole))
                .Named("FormPart").WithRole(StackRole)));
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
        AttachmentChanged += Attachment;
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
        RequestInspectorUpdate(InspectorUpdate.All | InspectorUpdate.CloseHint, rebind);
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
            null or "" => InspectorUpdate.All | InspectorUpdate.CloseHint,
            nameof(IEditorInspectorViewModel.Components) or nameof(IEditorInspectorViewModel.AddableTypes) or
                nameof(IEditorInspectorViewModel.RemovedComponents) => InspectorUpdate.All,
            nameof(IEditorInspectorViewModel.CanChangeComponents) or nameof(IEditorInspectorViewModel.HasDraft) or
                nameof(IEditorInspectorViewModel.DiagnosticsText) or nameof(IEditorInspectorViewModel.CameraProjection) =>
                InspectorUpdate.EditorState,
            nameof(IEditorInspectorViewModel.RenderAssets) => InspectorUpdate.RenderAssets,
            nameof(IEditorInspectorViewModel.Materials) => InspectorUpdate.Materials,
            nameof(IEditorInspectorViewModel.Textures) => InspectorUpdate.Textures,
            nameof(IEditorInspectorViewModel.Meshes) => InspectorUpdate.Meshes,
            nameof(IEditorInspectorViewModel.HasSelection) => InspectorUpdate.CloseHint,
            _ => InspectorUpdate.None
        };
        RequestInspectorUpdate(update);
    }

    private void Synchronize(InspectorUpdate update)
    {
        VerifyAccess();
        if ((update & InspectorUpdate.CloseHint) != 0) CloseHint();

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
    private Element CreateComponentSection(InspectorComponent component)
    {
        var section = new ComponentSection(component, SectionKey(component, DataContext));
        section.Header.SemanticId($"editor.inspector.component.{component.Id.Value:N}");
        section.Header.OnClick(() => ToggleComponent(section));
        section.Remove.OnClick(() => DataContext?.RemoveComponent(section.Address));
        section.Details.OnClick(() => ToggleDetails(section));
        if (section.CameraButtons is { } buttons)
        {
            buttons.Perspective.OnClick(() =>
                DataContext?.SelectCameraProjection(section.Address, InspectorCameraProjection.Perspective));
            buttons.Orthographic.OnClick(() =>
                DataContext?.SelectCameraProjection(section.Address, InspectorCameraProjection.Orthographic));
        }
        // A specialized Transform section keeps its fields inside the compact editor instead of the bound body.
        if (!IsSpecializedTransform(component)) section.FieldContainer.BindItems(section.Fields,
            property => CreatePropertyRow(section, property),
            FieldKey);
        section.Present(component);
        PresentSection(section);
        return section;
    }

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
        if (section.Key.Transform)
        {
            if (model != null && section.Transform == null) AddTransform(section, model);
            PresentFields(section, model, section.Component);
            return;
        }

        PresentFields(section, model, section.Component);
        section.Fields.Clear();
        section.Fields.AddRange(section.Component.Properties);
        section.FieldContainer.RefreshItems();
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
            row.Binding.Present(property != null ? model : null, property);
            if (property == null) continue;
            InspectorPropertyEditorFactory.UpdateComponentNames(row, component!.Title);
            ApplyEditorState(row.Controls);
            ApplyGenericState(row);
        }

        foreach (var binding in section.TransformFields)
        {
            var key = binding.Controls.Property.Key;
            var property = properties?.FirstOrDefault(candidate => candidate.Key == key) as TransformField;
            binding.Present(property != null ? model : null, property);
            if (property != null) ApplyEditorState(binding.Controls);
        }
    }

    private FieldRow CreatePropertyRow(ComponentSection section, InspectorProperty property)
    {
        var model = DataContext ?? throw new InvalidOperationException("A property row requires a presented inspector model.");
        var binding = new InspectorFieldBinding<InspectorProperty>(model, property);
        var title = section.Component.Title;
        var showDetails = _details.Contains(section.Address);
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
        var button = new AddChoiceButton(choice).WithRole(ActionRole);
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
        row.Restore.OnClick(() => DataContext?.RestoreComponent(row.Address));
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
        var rows = new VStack().WithRole(StackRole);
        var materialSlotId = property.Key == "bindings" ? slot?.Id ?? selection.SingleSlotId : null;
        if (materialSlotId is { } currentSlot && choices.Selected is { } selectedMaterial)
            AddMaterialSlotActions(rows, model, selection, currentSlot, selectedMaterial, host);
        var authored = materialSlotId.HasValue && model.Materials is { Items.Count: > 0 } panel
            ? panel.Items.Select(static item => item.Id).ToHashSet()
            : null;
        foreach (var item in choices.Items)
        {
            var name = authored?.Contains(item.Id) == true ? MaterialDisplayName(item) : item.Name;
            var button = new Button(item.CanSelect ? name : $"{name} · недоступен").WithRole(ActionRole).OnClick(() =>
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
                var transfer = new Button("Выбрать с переносом материалов").WithRole(ActionRole).OnClick(() =>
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
    /// <summary>Routes shared actions while leaving text-edit undo to the focused scalar editor.</summary>
    /// <param name="input">Normalized input.</param><returns>Whether consumed.</returns>
    public bool HandleShortcut(UiInput input)
    {
        VerifyAccess(); if (input.Kind != InputKind.KeyDown || DataContext is not { } model) return false;
        if (TextureTextHasFocus())
        {
            if (input.Key == UiKey.Escape) { CurrentTextures?.Cancel(); return true; }
            return input.Control && input.Key == UiKey.Enter;
        }
        if (MeshTextHasFocus())
        {
            if (input.Key == UiKey.Escape) { CurrentMeshes?.Cancel(); return true; }
            return input.Control && input.Key == UiKey.Enter;
        }
        if (input.Key == UiKey.Escape && NumericEditors().FirstOrDefault(box => box.IsDragging) is { } dragging)
        { dragging.CancelGesture(); return true; }
        if (input.Control && input.Key == UiKey.Enter && ReferenceEquals(model, _presentedContext))
            foreach (var box in NumericEditors()) box.CompleteGesture();
        if (input.Key == UiKey.Escape && model.CanCancel) { model.Cancel(); return true; }
        if (!input.Control) return false;
        if (input.Key == UiKey.Enter) { model.Apply(); return true; }
        if (MaterialTextHasFocus() || AllFields().Any(controls => controls.Input is TextBox or RichTextEditor && controls.Input.IsFocused)) return false;
        if (input.Key == UiKey.Z) { if (input.Shift) model.Redo(); else model.Undo(); return true; }
        if (input.Key == UiKey.Y) { model.Redo(); return true; }
        return false;
    }
    /// <inheritdoc />
    public override bool HandleInput(UiInput input, IInputContext context) => HandleShortcut(input);
    /// <inheritdoc />
    public bool PreviewInput(UiInput input, IInputContext context)
    {
        if (input.Kind is InputKind.PointerDown or InputKind.FocusLost)
        {
            _focusBeforeContextChange = null;
            _assetFocusBeforeContextChange = null;
        }
        if (input.Kind == InputKind.PointerMove && !NumericEditors().Any(box => box.IsDragging))
        {
            var hint = IconAt(this, input.X, input.Y);
            if (!ReferenceEquals(hint, _hint.Target))
            {
                CloseHint();
                if (hint != null && FindOverlay() is { Popup: null } host)
                {
                    _hint.Start(hint, input.X, input.Y, TimeSpan.FromMilliseconds(500));
                    _hintHost = host;
                    host.Closed += HintClosed;
                    for (Element? node = this; node != null; node = node.Parent)
                    { _hintAncestors.Add(node); node.PropertyChanged += HintAncestorChanged; }
                }
            }
        }
        else if (input.Kind is InputKind.PointerDown or InputKind.KeyDown or InputKind.FocusLost or InputKind.Wheel) CloseHint();
        if (PreviewMaterialTextInput(input, context)) return true;
        if (input.Kind != InputKind.KeyDown || !(input.Control && input.Key == UiKey.Enter || input.Key == UiKey.Escape))
            return false;
        for (var focused = context.FocusedElement; focused != null; focused = focused.Parent)
            if (ReferenceEquals(this, focused)) return HandleShortcut(input);
        return false;
    }
    /// <inheritdoc />
    public void AdvanceFrame(TimeSpan elapsed, IInputContext context)
    {
        if (!_tree.IsPending && _focusBeforeContextChange is { } editor)
        {
            _focusBeforeContextChange = null;
            if (context.FocusedElement == null) context.TryFocus(editor);
        }
        RestoreAssetFocus(context);
        FocusRequestedMaterial(context);
        if (_hint.Target is not { } target) return;
        var layoutPending = context.HasPendingLayout;
        if (!layoutPending && !HintIsCurrent()) { CloseHint(); return; }
        if (!_hint.Advance(elapsed, layoutPending)) return;
        if (_hintHost!.Popup != null) { CloseHint(); return; }
        var popup = new HintSurface { Style = EditorInspectorViewStyle.HintBorder }.Content(
            new Text(target.AccessibleName + (target.IsEffectivelyEnabled ? "" : " · сейчас недоступно")) { Style = EditorInspectorViewStyle.HintText });
        try { _hintHost.Open(this, popup, target.Bounds, context, tooltip: true); }
        catch { if (popup.Parent == null && !popup.IsDisposed) popup.Dispose(); throw; }
    }
    private bool HintIsCurrent() => ReferenceEquals(FindOverlay(), _hintHost) &&
        _hint.IsCurrent(IconAt(this, _hint.X, _hint.Y));
    private OverlayHost? FindOverlay()
    { for (var node = Parent; node != null; node = node.Parent) if (node is OverlayHost host) return host; return null; }
    private static IconButton? IconAt(Element node, float x, float y)
    {
        if (!node.IsVisible || node.IsDisposed || !node.Bounds.Contains(x, y)) return null;
        if (node is IconButton icon) return icon;
        if (!node.ChildClipBounds.Contains(x, y)) return null;
        for (var i = node.Children.Count - 1; i >= 0; i--)
            if (IconAt(node.Children[i], x, y) is { } found) return found;
        return null;
    }
    private void CloseHint()
    {
        var host = _hintHost;
        ForgetHint();
        if (host is { IsDisposed: false } && ReferenceEquals(host.PopupOwner, this)) host.Close(false);
    }
    private void HintAncestorChanged(Element sender, object property)
    { if (ReferenceEquals(property, UiProperties.Visible) || ReferenceEquals(property, UiProperties.Enabled)) CloseHint(); }
    private void HintClosed() => ForgetHint();
    private void ForgetHint()
    {
        if (_hintHost != null) _hintHost.Closed -= HintClosed;
        foreach (var node in _hintAncestors) node.PropertyChanged -= HintAncestorChanged;
        _hintAncestors.Clear(); _hint.Reset(); _hintHost = null;
    }
    private void Attachment()
    {
        if (IsAttached) return;
        _focusBeforeContextChange = null;
        _assetFocusBeforeContextChange = null;
        _requestMaterialFocus = false;
        _focusMaterialModel = null;
        _materialInputField = null;
        _clearMaterialInputQueued = false;
        ForgetHint();
    }
    internal static IconButton Action(UiSymbol symbol, string name)
        => ConfigureAction(new IconButton(symbol, name));
    internal static IconButton ConfigureAction(IconButton button)
    {
        button.Clear(UiProperties.Width); button.Clear(UiProperties.Height); button.Clear(UiProperties.Padding);
        return button.WithRole(ActionRole).WithRole(IconRole);
    }
    /// <inheritdoc />
    public override void Dispose()
    {
        if (IsDisposed) return;
        AttachmentChanged -= Attachment;
        ForgetHint(); base.Dispose();
    }

    [Flags]
    private enum InspectorUpdate
    {
        None = 0,
        Structure = 1,
        EditorState = 2,
        RenderAssets = 4,
        CloseHint = 8,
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
        internal (ComponentTypeId, int) Address => (Choice.Schema.TypeId, Choice.Schema.Version);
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
            this.WithRole(RowRole);
            Add(Restore = Action(UiSymbol.Redo, RestoreName(removed)));
            Add(Title = new Text(removed.Title).WithRole(MetadataRole));
            Removed = removed;
        }
        internal IconButton Restore { get; }
        internal Text Title { get; }
        internal InspectorRemovedComponent Removed { get; private set; }
        internal ComponentId Address => Removed.Id;
        internal void Present(InspectorRemovedComponent removed, bool enabled)
        {
            Removed = removed;
            Restore.AccessibleName = RestoreName(removed);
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
        public ComponentSection(InspectorComponent component, (ComponentId Id, bool Transform, bool Camera) key)
        {
            Component = component;
            Key = key;
            Header = new ComponentHeader().WithRole(HeaderRole);
            Details = Action(UiSymbol.More, DetailsName(component));
            Remove = Action(UiSymbol.Delete, RemoveName(component));
            Metadata = new Text().WithRole(MetadataRole);
            Body = new VStack().WithRole(StackRole);
            FieldContainer = Body;
            if (key.Camera)
            {
                var semanticId = $"editor.inspector.camera.{component.Id.Value:N}";
                var perspective = new ProjectionButton("Перспектива").WithRole(ActionRole).SemanticId(semanticId + ".perspective");
                var orthographic = new ProjectionButton("Ортографическая").WithRole(ActionRole).SemanticId(semanticId + ".orthographic");
                CameraButtons = (perspective, orthographic);
                Body.Add(new HStack().WithRole(RowRole).WithChildren(perspective, orthographic));
                FieldContainer = new VStack().WithRole(StackRole);
                Body.Add(FieldContainer);
            }
            Header.Set(StackBase.FillProperty, true);
            var heading = new HStack { Spacing = 3 }.WithChildren(Header, Details, Remove);
            this.WithRole(SectionRole).Content(new VStack().WithRole(StackRole).WithChildren(heading, Metadata, Body));
            Controls = new InspectorComponentControls(this, Header, Body, Remove, Metadata);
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
        internal InspectorComponentControls Controls { get; }
        /// <summary>Source mirror of the field binding; a specialized Transform section keeps its body unbound.</summary>
        internal readonly List<InspectorProperty> Fields = [];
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
            Details.AccessibleName = DetailsName(component);
            Remove.AccessibleName = RemoveName(component);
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
        internal (ComponentId, string) Address => (Controls.Property.ComponentId, Controls.Property.Key);
        internal void Initialize(InspectorFieldBinding<InspectorProperty> binding, PropertyEditorRow editor, ScrollViewer? choices)
        {
            Binding = binding;
            Editor = editor;
            Choices = choices;
        }
    }

    /// <summary>One requested choice list: the field and slot it belongs to plus the asset snapshot it was opened against.</summary>
    internal sealed record RenderChoicesState(ComponentId Component, string PropertyKey, Guid? SlotId, int SnapshotVersion);



    private sealed class HintSurface : Border
    {
        protected override Color ThemeBackground => Theme.Control;
    }

    internal sealed class ComponentHeader : Button
    {
        private bool _expanded = true;
        public bool Expanded { get => _expanded; set { if (_expanded == value) return; _expanded = value; Invalidate(Invalidation.Render); } }
        protected override bool CentersLabel => false;
    }

}
