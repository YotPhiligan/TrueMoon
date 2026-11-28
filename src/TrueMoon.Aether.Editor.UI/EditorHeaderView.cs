using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis.Windows;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Window-owned creation arguments; services are borrowed from the App graph.</summary>
public sealed record EditorHeaderArguments(OverlayHost Overlays, string Title, Action RequestClose);

/// <summary>Retained compact title content, borrowing presentation models and owning controls/subscriptions.</summary>
public sealed class EditorHeaderView : View<IEditorViewModel>, IUiFrameParticipant, IUiInputObserver, IWindowHeaderActivity
{
    private static readonly IFactory<Element> Brands = new Factory<Element>(static () => new BrandMark());
    private static readonly IFactory<Text, string> Captions = new Factory<Text, string>(static title => new CaptionText(title));
    private static readonly IFactory<MenuBar, (OverlayHost Host, MenuGroup[] Groups)> Menus =
        new Factory<MenuBar, (OverlayHost Host, MenuGroup[] Groups)>(static args => new MenuBar(args.Host, args.Groups));
    /// <summary>Smallest laid-out header that shows the file group beside the caption; a narrower header keeps those commands in the menu.</summary>
    private const float WideHeaderWidth = 368;
    /// <summary>Height of the caption band this header fills, matching the title bar that hosts it.</summary>
    private const float HeaderStripHeight = 36;
    /// <summary>Height of the collapsed menu, centered in the band instead of stretching to it.</summary>
    private const float MenuStripHeight = 32;
    /// <summary>Room the three simulation actions keep at the right edge at every width.</summary>
    private const float SimulationWidth = 96;
    /// <summary>Gap between the file group and the simulation group.</summary>
    private const float SimulationGap = 8;
    /// <summary>Room the caption keeps on each side, so a revealed menu never touches its text.</summary>
    private const float CaptionGap = 10;
    private const float BrandWidth = 28;

    /// <summary>Which action group the laid-out header can show.</summary>
    private enum HeaderWidth
    {
        /// <summary>Only the menu and the simulation actions fit.</summary>
        Narrow,
        /// <summary>The file group fits between the caption and the simulation actions.</summary>
        Wide,
    }

    private ConditionalContent<HeaderWidth>? _fileGroup;
    private HeaderWidth _width = HeaderWidth.Wide;
    private bool _widthPending;

    private readonly IEditorViewModel _model;
    private readonly OverlayHost _overlays;
    private readonly IEditorDocumentViewModel _documentModel;
    private readonly IEditorInspectorViewModel _transformModel;
    private readonly EditorUiAction _run, _undo, _redo;
    private static readonly UiKeyGesture ApplyGesture = new(UiKey.Enter, Control: true);
    private static readonly UiKeyGesture RedoAlternateGesture = new(UiKey.Z, Control: true, Shift: true);
    private readonly string _baseTitle;
    private readonly List<DelegateUiCommand> _commands = [];
    private readonly Dictionary<EditorCommand, EditorUiAction> _runtime = [];
    private readonly Dictionary<DocumentCommand, EditorUiAction> _documents = [];
    /// <summary>Gets the command shared by the Run icon and simulation menu.</summary>
    public IUiCommand RunCommand => _run.Command;
    /// <summary>Gets shared runtime commands by existing action identity.</summary>
    public IReadOnlyDictionary<EditorCommand, IUiCommand> RuntimeCommands { get; }
    /// <summary>Gets shared document commands by existing action identity.</summary>
    public IReadOnlyDictionary<DocumentCommand, IUiCommand> DocumentCommands { get; }
    /// <inheritdoc />
    public bool NeedsFrame => _widthPending;
    /// <inheritdoc />
    public bool KeepsTitleBarActive => IsAttached &&
        (this.Menu.IsExpanded || this.Menu.IsMenuOpen || ReferenceEquals(_overlays.PopupOwner, this));

    /// <summary>Declares the window-owned header. Injected models and style remain borrowed.</summary>
    /// <param name="model">Runtime presentation.</param><param name="documents">Document presentation.</param>
    /// <param name="transform">Shared editing/history presentation.</param><param name="style">Scoped appearance.</param>
    /// <param name="arguments">Window-specific popup host, caption and coordinated close callback.</param>
    public EditorHeaderView(IEditorViewModel model, IEditorDocumentViewModel documents,
        IEditorInspectorViewModel transform, IViewStyle<EditorHeaderView> style, EditorHeaderArguments arguments)
        : this(model, documents, transform, style, arguments, null) { }

    /// <summary>Creates a header with an optional borrowed diagnostics presentation and its menu command.</summary>
    public EditorHeaderView(IEditorViewModel model, IEditorDocumentViewModel documents,
        IEditorInspectorViewModel transform, IViewStyle<EditorHeaderView> style, EditorHeaderArguments arguments, IEditorDiagnosticsViewModel? diagnostics)
    {
        ArgumentNullException.ThrowIfNull(model); ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(transform); ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(arguments); ArgumentNullException.ThrowIfNull(arguments.Overlays);
        ArgumentNullException.ThrowIfNull(arguments.Title); ArgumentNullException.ThrowIfNull(arguments.RequestClose);
        _overlays = arguments.Overlays;
        _baseTitle = arguments.Title;
        _model = model;
        _documentModel = documents; _transformModel = transform;
        Runtime(EditorCommand.Build, "Собрать проект", UiSymbol.Build, () => model.CanBuild);
        Runtime(EditorCommand.Start, "Запустить на паузе", UiSymbol.Pause, () => model.CanStart);
        Runtime(EditorCommand.Play, "Продолжить симуляцию", UiSymbol.Play, () => model.CanPlay);
        Runtime(EditorCommand.Pause, "Пауза симуляции", UiSymbol.Pause, () => model.CanPause);
        Runtime(EditorCommand.Stop, "Остановить симуляцию", UiSymbol.Stop, () => model.CanStop);
        Runtime(EditorCommand.Step, "Шаг", UiSymbol.Step, () => model.CanStep);
        Runtime(EditorCommand.Replace, "Применить сборку", UiSymbol.Build, () => model.CanReplace);
        Runtime(EditorCommand.Cancel, "Отменить операцию", UiSymbol.Close, () => model.CanCancel);
        Document(DocumentCommand.New, "Новая сцена", UiSymbol.File, () => documents.CanNew);
        Document(DocumentCommand.Open, "Открыть сцену по пути", UiSymbol.Folder, () => documents.CanOpen);
        Document(DocumentCommand.Save, "Сохранить сцену", UiSymbol.Save, () => documents.CanSave, EditorDocumentShortcuts.Save);
        Document(DocumentCommand.SaveAs, "Сохранить сцену как", UiSymbol.Save, () => documents.CanSaveAs, EditorDocumentShortcuts.SaveAs);
        Document(DocumentCommand.Close, "Закрыть сцену", UiSymbol.Close, () => documents.CanClose, EditorDocumentShortcuts.Close);
        Document(DocumentCommand.OpenProject, "Открыть проект по пути", UiSymbol.Folder, () => documents.CanOpenProject);
        Document(DocumentCommand.CloseProject, "Закрыть проект", UiSymbol.Close, () => documents.CanCloseProject);
        Document(DocumentCommand.OpenBuild, "Выбрать опубликованную сборку", UiSymbol.Folder, () => documents.CanOpenBuild);
        Document(DocumentCommand.ImportModel, "Импортировать модель", UiSymbol.File, () => documents.CanImportModel);
        _run = new("Запустить / продолжить", UiSymbol.Play, Command(model.RunSimulation, () => model.CanRun),
            Description: "Запустить / продолжить симуляцию");
        _undo = new("Отменить изменение", UiSymbol.Undo, Command(transform.Undo, () => transform.CanUndo), new(UiKey.Z, Control: true));
        _redo = new("Повторить изменение", UiSymbol.Redo, Command(transform.Redo, () => transform.CanRedo), new(UiKey.Y, Control: true));
        RuntimeCommands = _runtime.ToDictionary(x => x.Key, x => (IUiCommand)x.Value.Command);
        DocumentCommands = _documents.ToDictionary(x => x.Key, x => (IUiCommand)x.Value.Command);

        Content(model, ui => ui.Grid()
            .Configure(grid =>
            {
                grid.AddRow(GridLength.Auto, minimum: HeaderStripHeight);
                // The left band receives the remainder after the file and simulation controls.
                grid.AddColumn(GridLength.Star(), minimum: BrandWidth + MenuStripHeight + CaptionGap);
                grid.AddColumn(GridLength.Auto);
                grid.AddColumn(GridLength.Pixel(SimulationWidth));
            })
            .Cell(0, 0, ui.HStack(
                ui.Create(Brands).Named("BrandIcon"),
                ui.Create(Menus, (_overlays, CreateGroups(arguments.RequestClose, diagnostics)))
                    .Named("Menu").Height(MenuStripHeight)
                    .Configure(menu =>
                    {
                        menu.VerticalAlignment = LayoutAlignment.Center;
                        menu.Margin = new Thickness(0, 0, CaptionGap, 0);
                    }),
                ui.Create(Captions, _baseTitle).Named("Caption").Fill()))
            .Cell(0, 1, ui.Adopt(CreateFileGroup()))
            .Cell(0, 2, ui.HStack(
                Action(ui, _run).Named("RunButton"),
                Action(ui, _runtime[EditorCommand.Pause]).Named("PauseButton"),
                Action(ui, _runtime[EditorCommand.Stop]).Named("StopButton")))
            .Element);
        this.WithViewStyle(style);

        void Runtime(EditorCommand code, string label, UiSymbol icon, Func<bool> available) =>
            _runtime.Add(code, new(label, icon, Command(() => model.Execute(code), available)));
        void Document(DocumentCommand code, string label, UiSymbol icon, Func<bool> available, UiKeyGesture gesture = default) =>
            _documents.Add(code, new(label, icon, Command(() => documents.Request(code), available), gesture));
    }

    private MenuGroup[] CreateGroups(Action requestClose, IEditorDiagnosticsViewModel? diagnostics)
    {
        return
        [
            new("file", "Файл",
            [
                File(DocumentCommand.New),
                File(DocumentCommand.Open),
                File(DocumentCommand.Save),
                File(DocumentCommand.SaveAs),
                File(DocumentCommand.Close),
                new("file.cancel", "Отменить операцию", Command(_documentModel.Cancel, () => _documentModel.CanCancel)),
                new("file.exit", "Выход", Command(requestClose), UiSymbol.Close)
            ]),
            new("edit", "Правка",
            [
                _undo.Menu("edit.undo"),
                _redo.Menu("edit.redo")
            ]),
            new("view", "Вид", diagnostics == null
                ? [new("view.theme", "Сменить тему", Command(ToggleTheme), UiSymbol.Theme)]
                : [new("view.theme", "Сменить тему", Command(ToggleTheme), UiSymbol.Theme),
                    new("view.diagnostics", "Диагностика", Command(diagnostics.Toggle), UiSymbol.Info)]),
            new("project", "Проект",
            [
                File(DocumentCommand.OpenProject),
                File(DocumentCommand.CloseProject),
                File(DocumentCommand.ImportModel),
                Runtime(EditorCommand.Build),
                ..(_documentModel.SupportsPublishedBuilds ? new[] { File(DocumentCommand.OpenBuild) } : []),
                Runtime(EditorCommand.Replace),
                Runtime(EditorCommand.Cancel)
            ]),
            new("simulation", "Симуляция",
            [
                _run.Menu("simulation.run"),
                Runtime(EditorCommand.Start),
                Runtime(EditorCommand.Pause),
                Runtime(EditorCommand.Step),
                Runtime(EditorCommand.Stop)
            ])
        ];

        MenuAction Runtime(EditorCommand command) => _runtime[command].Menu("runtime." + command);
        MenuAction File(DocumentCommand command) => _documents[command].Menu("document." + command);
    }

    private DelegateUiCommand Command(Action action, Func<bool>? available = null)
    {
        var command = new DelegateUiCommand(action, available); _commands.Add(command); return command;
    }

    private static UiControl<IconButton, IEditorViewModel> Action(IUiBuildContext<IEditorViewModel> ui,
        EditorUiAction action) =>
        ui.IconButton(action.Icon, action.AccessibleLabel).Height(float.NaN).WithRole(EditorHeaderViewStyle.EditorHeaderAction)
            .TooltipText(action.Hint).WithCommand(action.Command);

    /// <summary>Opens the slot that owns the file actions, so a width change swaps one branch for the next.</summary>
    private ConditionalContent<HeaderWidth> CreateFileGroup() =>
        _fileGroup = new(_width, CreateFileActions);

    /// <summary>Builds the file group for a wide header, or leaves the slot empty when the header is narrow.</summary>
    /// <remarks>
    /// The menu offers these commands at every width, so a narrow header repeats nothing instead of squeezing the
    /// caption. The branch is built fresh on every state change and disposed by the slot when it is replaced.
    /// </remarks>
    private Element? CreateFileActions(HeaderWidth width) => width == HeaderWidth.Narrow ? null :
        BuildSubtree(ui => ui.HStack(
                Action(ui, _documents[DocumentCommand.Open])
                    .SemanticId("editor.header.open-scene").NamedOptional("OpenButton"),
                Action(ui, _documents[DocumentCommand.Save])
                    .SemanticId("editor.header.save-scene").NamedOptional("SaveButton"),
                Action(ui, _undo).NamedOptional("UndoButton"),
                Action(ui, _redo).NamedOptional("RedoButton"))
            .NamedOptional("FileActions")
            .Configure(actions => actions.Margin = new Thickness(CaptionGap, 0, SimulationGap, 0))
            .Element);

    /// <inheritdoc />
    protected override void OnContentPrepared()
    {
        UpdateCaption();
        this.ObserveState(Refresh, _model, _documentModel, _transformModel);
        Own(_overlays.RegisterTooltips(this, EditorHeaderHintView.Factory, static target =>
            target.TooltipText + (target.IsEffectivelyEnabled ? "" : " · сейчас недоступно")));
    }

    /// <inheritdoc />
    protected override void ArrangeCore(Rect area)
    {
        base.ArrangeCore(area);
        // Only mark the decision here; changing the branch or handing off focus waits for AdvanceFrame.
        _widthPending = LayoutWidth != _width;
    }

    private void Refresh()
    {
        foreach (var command in _commands) command.Refresh();
        UpdateCaption();
    }
    private void UpdateCaption()
    {
        var caption = this.Caption;
        caption.Value = _documentModel.GetWindowCaption(_baseTitle);
        caption.AccessibleName = _documentModel.GetWindowCaptionDescription(_baseTitle);
        caption.TooltipText = caption.AccessibleName;
    }
    private void ToggleTheme()
    {
        Element root = this; while (root.Parent != null) root = root.Parent;
        root.ApplyTheme((Theme.Surface == Theme.Dark.Surface ? Theme.Light : Theme.Dark) with
        { FontFamily = Theme.FontFamily, FontSize = Theme.FontSize, FontWeight = Theme.FontWeight, FontItalic = Theme.FontItalic });
    }
    /// <summary>Preserves application shortcuts when focus returns to title controls after menu dismissal.</summary>
    public override bool HandleInput(UiInput input, IInputContext context)
    {
        if (input.Kind != InputKind.KeyDown) return false;
        if (input.Key == UiKey.Escape)
        {
            if (_documentModel.AwaitingDecision) { _documentModel.Choose(EditorDocumentCloseChoice.Cancel); return true; }
            if (_transformModel.CanCancel) { _transformModel.Cancel(); return true; }
        }
        if (EditorDocumentShortcuts.Find(input) is { } document)
            return DispatchDocumentShortcut(document);
        if (ApplyGesture.Matches(input with { Shift = false })) { _transformModel.Apply(); return true; }
        if (_undo.Shortcut.Matches(input)) { _undo.Command.Execute(); return true; }
        if (_redo.Shortcut.Matches(input with { Shift = false }) || RedoAlternateGesture.Matches(input))
        { _redo.Command.Execute(); return true; }
        return false;
    }

    internal bool DispatchDocumentShortcut(DocumentCommand command) =>
        EditorDocumentShortcuts.Dispatch(command, _documentModel, code => _documents[code].Command.Execute());
    /// <inheritdoc />
    public bool PreviewInput(UiInput input, IInputContext context)
    {
        // Modified Enter is an application action, before title buttons interpret ordinary Enter.
        if (ApplyGesture.Matches(input with { Shift = false }) && Within(this, context.FocusedElement))
        { _transformModel.Apply(); return true; }
        return false;
    }
    /// <inheritdoc />
    public void AdvanceFrame(TimeSpan elapsed, IInputContext context)
    {
        if (_widthPending) ObserveWidth(context);
    }
    /// <summary>Chooses the action group the laid-out header can show; the caption column absorbs the rest.</summary>
    /// <remarks>
    /// The width is read from live bounds only after a completed layout, so a resize never compares the previous frame.
    /// A branch that is leaving hands its focus to the menu, which kept the same commands at every width.
    /// </remarks>
    private void ObserveWidth(IInputContext context)
    {
        if (context is UiSession { Viewport.IsEmpty: true })
        {
            _widthPending = false;
            Invalidate(Invalidation.Layout);
            return;
        }
        if (context.HasPendingLayout) return;
        _widthPending = false;
        var next = LayoutWidth;
        if (next == _width) return;
        if (_fileGroup is { } group)
        {
            if (this.FileActions is { } branch && Within(branch, context.FocusedElement))
                context.TryFocus(this.Menu.MoreButton);
            group.State = next;
        }
        _width = next;
    }

    private HeaderWidth LayoutWidth => Bounds.Width >= WideHeaderWidth ? HeaderWidth.Wide : HeaderWidth.Narrow;

    /// <summary>Whether a live element still hangs under this branch, so a part released with it is not reached.</summary>
    private static bool Within(Element branch, Element? node)
    {
        for (; node is not null; node = node.Parent)
            if (ReferenceEquals(node, branch)) return true;
        return false;
    }

    internal sealed class BrandMark : Element
    {
        public BrandMark() { AccessibleName = "TrueMoon"; WindowRegion = WindowRegionRole.Caption; }
        protected override Size MeasureCore(Size available, ITextLayoutService text) => new(BrandWidth, 32);
    }

    internal sealed class CaptionText(string value) : Text(value)
    {
        private ITextLayoutService? _text;
        private string _display = value;
        private float? _inkCenter;
        protected override Size MeasureCore(Size available, ITextLayoutService text)
        {
            _text = text;
            // Use a capital and a descender so editing or eliding the caption leaves its baseline stable.
            var ink = text.MeasureInkBounds("Hg", FontSize, FontFamily, FontWeight, FontItalic);
            _inkCenter = ink.Y + ink.Height / 2;
            return base.MeasureCore(available, text);
        }
        protected override void ArrangeCore(Rect area) => _display = FitSingleLine(_text, area.Width);
        internal string DisplayText => _display;
        internal float InkCenter => _inkCenter ?? FontSize / 2;
    }
}
