using System.Collections.Immutable;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using System.ComponentModel;
using System.Linq.Expressions;
using TrueMoon.Aether.Editor.UI.Diagnostics;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Editor.UI.Hierarchy;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Contract for the editor view.</summary>
public interface IEditorView : IView<IEditorViewModel>
{
    EditorViewport Canvas { get; }
    OverlayHost Overlays { get; }
    void SetHeader(IEditorHeaderView header);
    IEditorViewportController? ViewportController { get; }
    void EnsureViewportController(IFactory<IEditorViewportController, EditorViewportArguments> factory);
    bool AreDocumentToolsVisible { get; }
    void SynchronizeDocumentFocus(IInputContext context);
}


/// <summary>Fluent editor composition borrowing its presentation model and style declaration.</summary>
public sealed class EditorView : View<IEditorViewModel>, IEditorView, IUiInputObserver
{
    public static ViewStyleRole<Border> PaneRole { get; } = new("Pane");
    /// <summary>Persistent floating panel surfaces; separate from ordinary content sections.</summary>
    public static ViewStyleRole<Border> IslandSurfaceRole { get; } = new("IslandSurface");
    /// <summary>Shadow gutters of the anchored island hosts.</summary>
    public static ViewStyleRole<EditorIsland> IslandRole { get; } = new("Island");
    public static ViewStyleRole<VStack> PaneContentRole { get; } = new("PaneContent");
    public static ViewStyleRole<VStack> PaneItemsRole { get; } = new("PaneItems");
    public static ViewStyleRole<Text> PaneTitleRole { get; } = new("PaneTitle");
    public static ViewStyleRole<Button> EntityButtonRole { get; } = new("EntityButton");
    public static ViewStyleRole<VStack> EntityListRole { get; } = new("LegacyEntityList");
    public static ViewStyleRole<Text> SceneCaptionRole { get; } = new("LegacySceneCaption");
    public static ViewStyleRole<PropertyRow> PropertyRowRole { get; } = new("PropertyRow");
    public static ViewStyleRole<Text> PropertyNameRole { get; } = new("PropertyName");
    public static ViewStyleRole<VStack> PropertyRowsRole { get; } = new("PropertyRows");
    private IEditorDocumentView? _documents;
    private IEditorInspectorView? _inspector;
    private IEditorTransformView? _transform;
    private IEditorStatusBarView? _statusBar;
    private IEditorHeaderView? _header;
    private readonly Dictionary<string, Button> _entities = new(StringComparer.Ordinal);

    /// <summary>The live summary in the prepared status bar or runtime footer.</summary>
    public Text Status => _statusBar?.Summary ?? this.FallbackStatus ?? throw new InvalidOperationException("Editor content is not prepared.");
    /// <summary>The live scene caption in the prepared hierarchy or runtime explorer.</summary>
    public Text SceneTitle => Hierarchy?.Caption ?? this.FallbackSceneTitle ?? throw new InvalidOperationException("Editor content is not prepared.");
    /// <summary>The viewport borrowed by the host before attachment and retained by the editor tree.</summary>
    public EditorViewport Canvas { get; }
    /// <summary>Parent-owned exclusive viewport controller, created lazily through the App factory on first presentation.</summary>
    public IEditorViewportController? ViewportController { get; private set; }
    void IEditorView.EnsureViewportController(IFactory<IEditorViewportController,EditorViewportArguments> factory)
    {
        if(ViewportController!=null)return;
        var controller=factory.Create(new(this))??throw new InvalidOperationException("Viewport controller factory returned null.");
        ViewportController=controller;Own(controller);
    }
    /// <summary>The project-document view, when configured and prepared.</summary>
    public EditorDocumentView? Documents => _documents as EditorDocumentView;
    /// <summary>The standalone Transform form, when configured and prepared.</summary>
    public EditorTransformView? Transform => _transform as EditorTransformView;
    /// <summary>The schema-driven inspector, when configured and prepared.</summary>
    public EditorInspectorView? Inspector => _inspector as EditorInspectorView;
    /// <summary>Retained inspector island above the full-area viewport, available after preparation.</summary>
    public Element InspectorPanel => this.InspectorIsland;
    /// <summary>Standalone toolbar buttons. Compact actions are provided by the window header.</summary>
    public IReadOnlyDictionary<EditorCommand, Button> Commands { get; private set; } = ImmutableDictionary<EditorCommand, Button>.Empty;
    public IReadOnlyDictionary<string, Button> Entities => _entities;
    /// <summary>Owns editor popups; the window title borrows it before the editor attaches.</summary>
    public OverlayHost Overlays { get; }
    /// <summary>Borrowed window-owned compact header, when configured by the application.</summary>
    public EditorHeaderView? Header { get => _header as EditorHeaderView; internal set => _header = value; }
    void IEditorView.SetHeader(IEditorHeaderView header) => _header = header;
    bool IEditorView.AreDocumentToolsVisible => _documents is Element { IsVisible: true };
    void IEditorView.SynchronizeDocumentFocus(IInputContext context) => _documents?.SynchronizeFocus(context);
    /// <summary>The compact footer, when configured and prepared.</summary>
    public EditorStatusBarView? StatusBar => _statusBar as EditorStatusBarView;
    /// <summary>The hierarchical explorer, when configured and prepared.</summary>
    public IEditorHierarchyView? Hierarchy { get; private set; }
    /// <summary>The diagnostics console, when configured and prepared; its model and collector remain App-owned.</summary>
    public EditorDiagnosticsView? Diagnostics { get; private set; }

    public EditorView(IEditorViewModel model, IViewStyle<EditorView> style, IFactory<IEditorDocumentView>? documents = null,
        IFactory<IEditorTransformView>? transform = null, bool compactHeader = false)
        : this(model, style, documents, transform, compactHeader, null) { }

    /// <summary>Creates a retained editor and its optional factory-owned status footer.</summary>
    public EditorView(IEditorViewModel model, IViewStyle<EditorView> style, IFactory<IEditorDocumentView>? documents,
        IFactory<IEditorTransformView>? transform, bool compactHeader,
        IFactory<IEditorStatusBarView, EditorStatusBarArguments>? statusBar)
        : this(model, style, documents, transform, compactHeader, statusBar, useHierarchy: false) { }

    /// <summary>Creates an editor with an optional parent-owned hierarchical explorer.</summary>
    public EditorView(IEditorViewModel model, IViewStyle<EditorView> style, IFactory<IEditorDocumentView>? documents,
        IFactory<IEditorTransformView>? transform, bool compactHeader,
        IFactory<IEditorStatusBarView, EditorStatusBarArguments>? statusBar, bool useHierarchy)
        : this(model, style, documents, transform, compactHeader, statusBar, useHierarchy, null) { }

    /// <summary>Creates the editor with a schema-driven inspector instead of the original fixed form.</summary>
    public EditorView(IEditorViewModel model, IViewStyle<EditorView> style, IFactory<IEditorDocumentView>? documents,
        IFactory<IEditorTransformView>? transform, bool compactHeader,
        IFactory<IEditorStatusBarView, EditorStatusBarArguments>? statusBar, bool useHierarchy,
        IFactory<IEditorInspectorView>? inspector)
        : this(model, style, documents, transform, compactHeader, statusBar, useHierarchy, inspector, null) { }

    /// <summary>Creates the editor with a parent-owned diagnostics console in addition to its authoring panels.</summary>
    public EditorView(IEditorViewModel model, IViewStyle<EditorView> style, IFactory<IEditorDocumentView>? documents,
        IFactory<IEditorTransformView>? transform, bool compactHeader,
        IFactory<IEditorStatusBarView, EditorStatusBarArguments>? statusBar, bool useHierarchy,
        IFactory<IEditorInspectorView>? inspector, IFactory<IEditorDiagnosticsView>? diagnostics,
        IEditorDiagnosticsViewModel? diagnosticsModel = null, bool useRegisteredPanels = false)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(style);
        var shell = new Panel();
        Canvas = OwnDraft(new EditorViewport());
        Overlays = OwnDraft(new OverlayHost(shell));
        if (compactHeader) Overlays.PopupInsets = new(0, 36, 0, 0);

        Content(model, ui =>
        {
            var root = ui.Adopt(Overlays);
            var canvas = ui.Adopt(Canvas);

            UiView<IEditorStatusBarView>? status = statusBar == null ? null : ui.View(statusBar, new EditorStatusBarArguments(Overlays));
            var document = Panel(documents, useRegisteredPanels);
            var inspection = Panel(inspector, useRegisteredPanels);
            var form = inspection == null ? Panel(transform, false) : null;
            UiView<IEditorHierarchyView>? hierarchy = useHierarchy ? ui.View<IEditorHierarchyView>() : null;
            var console = Panel(diagnostics, useRegisteredPanels && diagnosticsModel != null);
            _statusBar = status?.Contract;
            _documents = document?.Contract;
            _inspector = inspection?.Contract;
            _transform = form?.Contract;
            Hierarchy = hierarchy?.Contract;
            Diagnostics = console?.Contract as EditorDiagnosticsView;

            UiView<TPanel>? Panel<TPanel>(IFactory<TPanel>? factory, bool registered) where TPanel : class, IView =>
                registered ? ui.View<TPanel>() : factory == null ? null : ui.AdoptView(factory.Create()!);

            // Keep the contextual surface clipped to its slot, even without a toolbar.
            Element? tools = compactHeader && document is { } compactTools ? ui.VStack(compactTools.Element).Element : null;
            if (!compactHeader)
            {
                var commands = new Dictionary<EditorCommand, Button>();
                var toolbar = ui.HStack(
                    Command(EditorCommand.Build, "Собрать", x => x.CanBuild),
                    Command(EditorCommand.Start, "Запустить", x => x.CanStart).WithRole(EditorViewRoles.StartCommand),
                    Command(EditorCommand.Play, "Play", x => x.CanPlay).WithRole(EditorViewRoles.PlayCommand),
                    Command(EditorCommand.Pause, "Пауза", x => x.CanPause),
                    Command(EditorCommand.Step, "Шаг", x => x.CanStep),
                    Command(EditorCommand.Stop, "Стоп", x => x.CanStop).WithRole(EditorViewRoles.StopCommand),
                    Command(EditorCommand.Replace, "Применить сборку", x => x.CanReplace),
                    Command(EditorCommand.Cancel, "Отмена", x => x.CanCancel),
                    ui.Button("Тема").OnClick(ToggleTheme)).NamedOptional("Toolbar").WithRole(EditorViewRoles.RuntimeToolbar);
                if (console is { } diagnosticPanel && diagnosticsModel != null)
                    toolbar.WithChildren(ui.Button("Диагностика").OnClick(() => diagnosticPanel.Contract.DataContext?.Toggle()));
                tools = document is { } documentsView ? ui.VStack(toolbar, documentsView.Element).Element : toolbar.Element;
                Commands = commands;

                UiControl<Button, IEditorViewModel> Command(EditorCommand command, string label, Expression<Func<IEditorViewModel, bool>> enabled)
                {
                    var button = ui.Button(label).Bind(UiProperties.Enabled, enabled).OnClick(() => DataContext?.Execute(command));
                    commands.Add(command, button.Element);
                    return button;
                }
            }

            Element footer = (Element?)status?.Element ?? ui.Text().NamedOptional("FallbackStatus").Bind(Text.ValueProperty, x => x.StatusText);
            Element explorer = (Element?)hierarchy?.Element ?? Pane(ui, "СЦЕНА",
                ui.Text(DataContext?.Scene.Id ?? "").NamedOptional("FallbackSceneTitle").WithRole(SceneCaptionRole),
                ui.ScrollViewer(ui.VStack().NamedOptional("EntityList").WithRole(EntityListRole)))
                .WithRole(IslandSurfaceRole).Element;
            var left = ui.Create<EditorIsland>(UiArgument.Named("content", explorer), UiArgument.Named("fromRight", false))
                .Named("HierarchyIsland").WithRole(IslandRole);

            var viewport = ui.Create<ContentControl>().Named("ViewportFrame").Content(
                ui.Grid().WithRows("Auto, *").WithColumns("*")
                    .Cell(1, 0, canvas)
                    .Cell(0, 0, ui.Text("VIEWPORT · Предпросмотр сцены").Named("ViewportTitle")
                        .SetValue(UiProperties.Visible, false)));

            var selection = ui.Text().Named("Selection").Bind(Text.ValueProperty, x => x.SelectedName);
            var error = ui.Text().Named("Error").Bind(Text.ValueProperty, x => x.ErrorText);
            UiControl<Border, IEditorViewModel> inspectorSurface;
            if (inspection is { } inspectorView)
            {
                inspectorSurface = ui.Border(ui.VStack(
                    ui.Text("ИНСПЕКТОР").WithRole(PaneTitleRole).Configure(title => title.Margin = new(0, 0, 0, 6)),
                    selection.Configure(label => label.Margin = new(0, 0, 0, 6)),
                    inspectorView.Element.Configure(view => view.Set(StackBase.FillProperty, true)),
                    error.Configure(label => label.MaxHeight = 60)
                        .Bind(UiProperties.Visible, data => data.ErrorText, static value => value.Length != 0))).WithRole(PaneRole);
            }
            else
            {
                var hint = ui.Text(form == null ? "Свойства сцены · только просмотр" : "Transform · Ctrl+Enter — применить")
                    .NamedOptional("InspectorHint").WithRole(EditorViewRoles.LegacyInspectorHint);
                var properties = ui.Create<ContentControl>().NamedOptional("PropertiesPanel");
                properties.Element.SetContent(_propertySlot = CreatePropertySlot());
                inspectorSurface = form is { } transformView
                    ? Pane(ui, "ИНСПЕКТОР", ui.ScrollViewer(ui.VStack(selection, hint, transformView.Element, properties, error).WithRole(PaneItemsRole)))
                    : Pane(ui, "ИНСПЕКТОР", selection, hint, properties, error);
            }
            var right = ui.Create<EditorIsland>(
                    UiArgument.Named("content", inspectorSurface.WithRole(IslandSurfaceRole).Element),
                    UiArgument.Named("fromRight", true))
                .Named("InspectorIsland").WithRole(IslandRole)
                .SetValue(EditorIsland.IsOpenProperty, DataContext?.IsInspectorVisible == true)
                .Bind(EditorIsland.IsOpenProperty, x => x.IsInspectorVisible);

            shell.Add(ui.Create<EditorLayout>(
                UiArgument.Named("toolbar", tools),
                UiArgument.Named("hierarchy", left.Element),
                UiArgument.Named("viewport", viewport.Element),
                UiArgument.Named("inspector", right.Element),
                UiArgument.Named("status", footer),
                UiArgument.Named("diagnostics", console?.Element),
                UiArgument.Named("overlayChrome", compactHeader),
                UiArgument.Named("chromeInset", EditorLayout.DefaultChromeInset)));
            return root;
        });
        this.WithViewStyle(style);
    }

    private static UiControl<Border, IEditorViewModel> Pane(IUiBuildContext<IEditorViewModel> ui, string title, params Element[] children) =>
        ui.Border(ui.VStack(ui.Text(title).WithRole(PaneTitleRole), ui.VStack(children).WithRole(PaneItemsRole))
            .WithRole(PaneContentRole)).WithRole(PaneRole);

    /// <inheritdoc />
    protected override void OnContentPrepared()
    {
        if (Hierarchy != null && _inspector != null) return;
        this.ObservePropertyChanged(this, ModelChanged, SynchronizeLegacyParts, UiSynchronization.AfterTreeChange);
    }

    private void SynchronizeLegacyParts()
    {
        if (this.FallbackSceneTitle is { } title)
        {
            title.Value = DataContext?.Scene.Id ?? "";
            UpdateEntities();
        }
        if (_inspector == null) UpdateProperties();
    }

    private void ModelChanged(object? sender, PropertyChangedEventArgs change)
    {
        switch (change.PropertyName)
        {
            case null or "": SynchronizeLegacyParts(); break;
            case nameof(IEditorViewModel.Scene) when this.FallbackSceneTitle is { } title: title.Value = DataContext?.Scene.Id ?? ""; break;
            case nameof(IEditorViewModel.EntityIds) when Hierarchy == null: UpdateEntities(); break;
            case nameof(IEditorViewModel.SelectedId) when Hierarchy == null: UpdateSelection(); break;
            case nameof(IEditorViewModel.Properties) when _inspector == null: UpdateProperties(); break;
        }
    }

    /// <inheritdoc />
    public override bool HandleInput(UiInput input, IInputContext context) => _documents?.HandleShortcut(input) == true ||
        _inspector?.HandleShortcut(input) == true || _transform?.HandleShortcut(input) == true;
    /// <summary>Routes document shortcuts even when an exposed scene has no focused UI element.</summary>
    public bool PreviewInput(UiInput input, IInputContext context)
    {
        if(ViewportController?.PreviewInput(input,context)==true)return true;
        if (Hierarchy?.IsInlineRenameFocused == true) return false;
        if (_documents == null || EditorDocumentShortcuts.Find(input) is not { } command) return false;
        if (_header is { } header && header is Element { IsAttached: true })
        {
            header.CloseMenu();
            return header.DispatchDocumentShortcut(command);
        }
        return _documents.DispatchShortcut(command);
    }

    private void UpdateEntities()
    {
        VerifyAccess();
        if (this.EntityList is not { } list) return;
        var ids = DataContext?.EntityIds ?? [];
        var wanted = ids.ToHashSet(StringComparer.Ordinal);
        foreach (var id in _entities.Keys.Where(id => !wanted.Contains(id)).ToArray())
        {
            var old = _entities[id]; list.Items.Remove(old); old.Dispose(); _entities.Remove(id);
        }
        foreach (var id in ids)
        {
            if (_entities.ContainsKey(id)) continue;
            var button = new Button(EditorScene.Name(id)).WithRole(EntityButtonRole)
                .SetValue(UiProperties.AccessibleName, id).OnClick(() => { if (DataContext is { } data && data.EntityIds.Contains(id)) data.Select(id); });
            _entities.Add(id, button); list.Add(button);
        }
        for (var index = 0; index < ids.Count; index++)
        {
            var button = _entities[ids[index]];
            if (ReferenceEquals(list.Children[index], button)) continue;
            list.Items.Move(list.Items.IndexOf(button), index);
        }
        UpdateSelection();
    }

    private void UpdateSelection()
    {
        VerifyAccess();
        foreach (var (id, button) in _entities)
            button.Tone = id == DataContext?.SelectedId ? ControlTone.Accent : ControlTone.Neutral;
    }

    private void UpdateProperties()
    {
        VerifyAccess();
        if (_propertySlot is not { } slot) return;
        // The model publishes a fresh property list on every refresh: the token compares keys and values by content,
        // so a notification that changes nothing keeps the installed rows, their drafts and focus.
        slot.State = DataContext is { } data ? Token(data.Properties) : null;
    }

    private ConditionalContent<PropertySetToken?>? _propertySlot;

    /// <summary>The identity of a presented property block: equal keys and equal values keep the installed rows.</summary>
    /// <param name="Keys">Property names in display order.</param>
    /// <param name="Values">Property values in the same order.</param>
    /// <remarks><c>ImmutableArray</c> itself compares by reference, so the token compares its own contents.</remarks>
    public sealed record PropertySetToken(ImmutableArray<string> Keys, ImmutableArray<string> Values)
    {
        /// <inheritdoc />
        public bool Equals(PropertySetToken? other) => other != null &&
            Keys.AsSpan().SequenceEqual(other.Keys.AsSpan()) && Values.AsSpan().SequenceEqual(other.Values.AsSpan());

        /// <inheritdoc />
        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (var key in Keys) hash.Add(key);
            foreach (var value in Values) hash.Add(value);
            return hash.ToHashCode();
        }
    }

    private ConditionalContent<PropertySetToken?> CreatePropertySlot() => new(null, CreatePropertyRows);

    private static VStack? CreatePropertyRows(PropertySetToken? token)
    {
        if (token == null) return null;
        var rows = new VStack().WithRole(PropertyRowsRole);
        for (var index = 0; index < token.Keys.Length; index++)
            rows.Add(new PropertyRow(token.Keys[index], token.Values[index]).WithRole(PropertyRowRole));
        return rows;
    }

    private static PropertySetToken Token(IReadOnlyList<KeyValuePair<string, string>> properties)
    {
        var keys = ImmutableArray.CreateBuilder<string>(properties.Count);
        var values = ImmutableArray.CreateBuilder<string>(properties.Count);
        foreach (var property in properties)
        {
            keys.Add(property.Key);
            values.Add(property.Value);
        }

        return new PropertySetToken(keys.ToImmutable(), values.ToImmutable());
    }

    private void ToggleTheme()
    {
        Element root = this;
        while (root.Parent != null) root = root.Parent;
        root.ApplyTheme((Theme.Surface == Theme.Dark.Surface ? Theme.Light : Theme.Dark) with
        {
            FontFamily = Theme.FontFamily, FontSize = Theme.FontSize, FontWeight = Theme.FontWeight, FontItalic = Theme.FontItalic
        });
    }

}
