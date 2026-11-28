using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis.Windows;
using System.Globalization;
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
    private UiSession? _widthSession;
    private Action<UiViewport>? _viewportChanged;

    private readonly IEditorViewModel _model;
    private readonly OverlayHost _overlays;
    private readonly IEditorDocumentViewModel _documentModel;
    private readonly IEditorInspectorViewModel _transformModel;
    private readonly IUiCommand _undo, _redo;
    private readonly string _baseTitle;
    private readonly List<DelegateUiCommand> _commands = [];
    private DelayedHoverHint _hint;
    private readonly Dictionary<EditorCommand, IUiCommand> _runtime = [];
    private readonly Dictionary<DocumentCommand, IUiCommand> _documents = [];
    /// <summary>Gets the command shared by the Run icon and simulation menu.</summary>
    public IUiCommand RunCommand { get; }
    /// <summary>Gets shared runtime commands by existing action identity.</summary>
    public IReadOnlyDictionary<EditorCommand, IUiCommand> RuntimeCommands => _runtime;
    /// <summary>Gets shared document commands by existing action identity.</summary>
    public IReadOnlyDictionary<DocumentCommand, IUiCommand> DocumentCommands => _documents;
    /// <inheritdoc />
    public bool NeedsFrame => _widthPending || _hint.IsPending ||
        _hint.Target != null && ReferenceEquals(_overlays.PopupOwner, this) && !HintIsCurrent();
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
        foreach (var command in Enum.GetValues<EditorCommand>())
        {
            var value = command;
            _runtime.Add(value, Command(() => model.Execute(value), () => value switch
            {
                EditorCommand.Build => model.CanBuild, EditorCommand.Start => model.CanStart,
                EditorCommand.Play => model.CanPlay, EditorCommand.Pause => model.CanPause,
                EditorCommand.Stop => model.CanStop, EditorCommand.Step => model.CanStep,
                EditorCommand.Replace => model.CanReplace, EditorCommand.Cancel => model.CanCancel, _ => false
            }));
        }
        foreach (var command in new[] { DocumentCommand.New, DocumentCommand.Open, DocumentCommand.Save, DocumentCommand.SaveAs, DocumentCommand.Close, DocumentCommand.OpenProject, DocumentCommand.CloseProject, DocumentCommand.OpenBuild, DocumentCommand.ImportModel })
        {
            var value = command;
            _documents.Add(value, Command(() => documents.Request(value), () => value switch
            {
                DocumentCommand.New => documents.CanNew, DocumentCommand.Open => documents.CanOpen,
                DocumentCommand.Save => documents.CanSave, DocumentCommand.SaveAs => documents.CanSaveAs,
                DocumentCommand.Close => documents.CanClose, DocumentCommand.OpenProject => documents.CanOpenProject,
                DocumentCommand.CloseProject => documents.CanCloseProject, DocumentCommand.OpenBuild => documents.CanOpenBuild,
                DocumentCommand.ImportModel => documents.CanImportModel, _ => false
            }));
        }
        RunCommand = Command(model.RunSimulation, () => model.CanRun);
        _undo = Command(transform.Undo, () => transform.CanUndo);
        _redo = Command(transform.Redo, () => transform.CanRedo);

        Content(model, ui => ui.Grid()
            .Configure(grid =>
            {
                grid.AddRow(GridLength.Auto, minimum: HeaderStripHeight);
                // The caption column absorbs every width change: the menu grows when revealed and the file group
                // enters or leaves its own column, while the brand and the simulation group stay at the edges.
                grid.SetColumns([GridLength.Auto, GridLength.Auto, GridLength.Star(), GridLength.Auto,
                    GridLength.Pixel(SimulationWidth)]);
            })
            .Cell(0, 0, ui.Create(Brands).Named("BrandIcon"))
            .Cell(0, 1, ui.Create(Menus, (_overlays, CreateGroups(arguments.RequestClose, diagnostics)))
                .Named("Menu").Height(MenuStripHeight)
                // The menu owns the room before the caption, so its reveal widens the column and moves the text
                // instead of overlapping it.
                .Configure(menu =>
                {
                    menu.VerticalAlignment = LayoutAlignment.Center;
                    menu.Margin = new Thickness(0, 0, CaptionGap, 0);
                }))
            .Cell(0, 2, ui.Create(Captions, _baseTitle).Named("Caption"))
            .Cell(0, 3, CreateFileGroup())
            .Cell(0, 4, ui.HStack(
                Action(ui, UiSymbol.Play, "Запустить / продолжить симуляцию", RunCommand).Named("RunButton"),
                Action(ui, UiSymbol.Pause, "Пауза симуляции", _runtime[EditorCommand.Pause]).Named("PauseButton"),
                Action(ui, UiSymbol.Stop, "Остановить симуляцию", _runtime[EditorCommand.Stop]).Named("StopButton")))
            .Element);
        this.WithViewStyle(style);
    }

    private MenuGroup[] CreateGroups(Action requestClose, IEditorDiagnosticsViewModel? diagnostics)
    {
        return
        [
            new("file", "Файл",
            [
                File(DocumentCommand.New, "Новая сцена", UiSymbol.File),
                File(DocumentCommand.Open, "Открыть сцену по пути", UiSymbol.Folder),
                File(DocumentCommand.Save, "Сохранить сцену", UiSymbol.Save, "Ctrl+S"),
                File(DocumentCommand.SaveAs, "Сохранить сцену как", UiSymbol.Save, "Ctrl+Shift+S"),
                File(DocumentCommand.Close, "Закрыть сцену", UiSymbol.Close, "Ctrl+W"),
                new("file.cancel", "Отменить операцию", Command(_documentModel.Cancel, () => _documentModel.CanCancel)),
                new("file.exit", "Выход", Command(requestClose), UiSymbol.Close)
            ]),
            new("edit", "Правка",
            [
                new("edit.undo", "Отменить изменение", _undo, UiSymbol.Undo, "Ctrl+Z"),
                new("edit.redo", "Повторить изменение", _redo, UiSymbol.Redo, "Ctrl+Y")
            ]),
            new("view", "Вид", diagnostics == null
                ? [new("view.theme", "Сменить тему", Command(ToggleTheme), UiSymbol.Theme)]
                : [new("view.theme", "Сменить тему", Command(ToggleTheme), UiSymbol.Theme),
                    new("view.diagnostics", "Диагностика", Command(diagnostics.Toggle), UiSymbol.Info)]),
            new("project", "Проект",
            [
                File(DocumentCommand.OpenProject, "Открыть проект по пути", UiSymbol.Folder),
                File(DocumentCommand.CloseProject, "Закрыть проект", UiSymbol.Close),
                File(DocumentCommand.ImportModel, "Импортировать модель", UiSymbol.File),
                Runtime(EditorCommand.Build, "Собрать проект", UiSymbol.Build),
                ..(_documentModel.SupportsPublishedBuilds ? new[] { File(DocumentCommand.OpenBuild, "Выбрать опубликованную сборку", UiSymbol.Folder) } : []),
                Runtime(EditorCommand.Replace, "Применить сборку", UiSymbol.Build),
                Runtime(EditorCommand.Cancel, "Отменить операцию", UiSymbol.Close)
            ]),
            new("simulation", "Симуляция",
            [
                new("simulation.run", "Запустить / продолжить", RunCommand, UiSymbol.Play),
                Runtime(EditorCommand.Start, "Запустить на паузе", UiSymbol.Pause),
                Runtime(EditorCommand.Pause, "Пауза симуляции", UiSymbol.Pause),
                Runtime(EditorCommand.Step, "Шаг", UiSymbol.Step),
                Runtime(EditorCommand.Stop, "Остановить симуляцию", UiSymbol.Stop)
            ])
        ];

        MenuAction Runtime(EditorCommand command, string label, UiSymbol icon) =>
            new("runtime." + command, label, _runtime[command], icon);
        MenuAction File(DocumentCommand command, string label, UiSymbol icon, string shortcut = "") =>
            new("document." + command, label, _documents[command], icon, shortcut);
    }

    private DelegateUiCommand Command(Action action, Func<bool>? available = null)
    {
        var command = new DelegateUiCommand(action, available); _commands.Add(command); return command;
    }

    private static UiControl<IconButton, IEditorViewModel> Action(IUiBuildContext<IEditorViewModel> ui,
        UiSymbol symbol, string name, IUiCommand command) =>
        ui.IconButton(symbol, name).Height(float.NaN).WithRole(EditorHeaderViewStyle.EditorHeaderAction).WithCommand(command);

    /// <summary>Opens the slot that owns the file actions, so a width change swaps one branch for the next.</summary>
    private ConditionalContent<HeaderWidth> CreateFileGroup() =>
        _fileGroup = new ConditionalContent<HeaderWidth>(_width, CreateFileActions);

    /// <summary>Builds the file group for a wide header, or leaves the slot empty when the header is narrow.</summary>
    /// <remarks>
    /// The menu offers these commands at every width, so a narrow header repeats nothing instead of squeezing the
    /// caption. The branch is built fresh on every state change and disposed by the slot when it is replaced.
    /// </remarks>
    private HStack? CreateFileActions(HeaderWidth width)
    {
        if (width == HeaderWidth.Narrow) return null;
        return new HStack().NamedOptional("FileActions")
            .Configure(actions => actions.Margin = new Thickness(CaptionGap, 0, SimulationGap, 0))
            .WithChildren(
                FileAction(UiSymbol.Folder, "Открыть сцену по пути", _documents[DocumentCommand.Open])
                    .SemanticId("editor.header.open-scene").NamedOptional("OpenButton"),
                FileAction(UiSymbol.Save, "Сохранить сцену · Ctrl+S", _documents[DocumentCommand.Save])
                    .SemanticId("editor.header.save-scene").NamedOptional("SaveButton"),
                FileAction(UiSymbol.Undo, "Отменить изменение · Ctrl+Z", _undo).NamedOptional("UndoButton"),
                FileAction(UiSymbol.Redo, "Повторить изменение · Ctrl+Y", _redo).NamedOptional("RedoButton"));
    }

    /// <summary>Creates one file action with the shared icon-action appearance and command admission.</summary>
    private static IconButton FileAction(UiSymbol symbol, string name, IUiCommand command) =>
        new IconButton(symbol, name).Height(float.NaN)
            .WithRole(EditorHeaderViewStyle.EditorHeaderAction).WithCommand(command);

    /// <inheritdoc />
    protected override void OnContentPrepared()
    {
        UpdateCaption();
        this.ObserveState(Refresh, _model, _documentModel, _transformModel);
        AttachmentChanged += ResetDetachedState;
        Own(new Subscription(() =>
        {
            AttachmentChanged -= ResetDetachedState;
            if (_widthSession is { } session) session.ViewportChanged -= _viewportChanged;
            _widthSession = null;
        }));
    }

    private void ResetDetachedState()
    {
        if (IsAttached) { _widthPending = true; return; }
        _hint.Reset();
        if (_widthSession is { } session) session.ViewportChanged -= _viewportChanged;
        _widthSession = null;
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
        if (!input.Control) return false;
        if (input.Key == UiKey.S)
        {
            if (_documentModel.AwaitingDecision) _documentModel.Choose(EditorDocumentCloseChoice.Save);
            else _documents[input.Shift ? DocumentCommand.SaveAs : DocumentCommand.Save].Execute();
            return true;
        }
        if (input.Key == UiKey.W) { if (!_documentModel.AwaitingDecision) _documents[DocumentCommand.Close].Execute(); return true; }
        if (input.Key == UiKey.Enter) { _transformModel.Apply(); return true; }
        if (input.Key == UiKey.Z) { (input.Shift ? _redo : _undo).Execute(); return true; }
        if (input.Key == UiKey.Y) { _redo.Execute(); return true; }
        return false;
    }
    /// <inheritdoc />
    public bool PreviewInput(UiInput input, IInputContext context)
    {
        if (input.Kind == InputKind.PointerMove)
        {
            var hint = HintAt(input.X, input.Y);
            if (!ReferenceEquals(hint, _hint.Target))
            {
                CloseHint();
                if (hint != null) _hint.Start(hint, input.X, input.Y,
                    this.Menu.IsMenuOpen ? TimeSpan.Zero : TimeSpan.FromMilliseconds(500));
            }
        }
        else if (input.Kind is InputKind.PointerDown or InputKind.KeyDown or InputKind.FocusLost) CloseHint();
        // Modified Enter is an application action, before title buttons interpret ordinary Enter.
        if (input.Kind == InputKind.KeyDown && input.Control && input.Key == UiKey.Enter && FocusWithin(this))
        { _transformModel.Apply(); return true; }
        return false;
    }
    private static bool FocusWithin(Element element) => element.IsFocused || element.Children.Any(FocusWithin);
    /// <inheritdoc />
    public void AdvanceFrame(TimeSpan elapsed, IInputContext context)
    {
        if (_widthPending) ObserveWidth(context);
        if (_hint.Target is not { } target) return;
        var layoutPending = context.HasPendingLayout;
        if (!layoutPending && !HintIsCurrent()) { CloseHint(); return; }
        if (!_hint.Advance(elapsed, layoutPending) || this.Menu.IsMenuOpen ||
            !_overlays.IsAttached || _overlays.Popup != null) return;
        var text = target.AccessibleName + (target.IsEnabled ? "" : " · сейчас недоступно");
        var popup = new HeaderHintSurface().Content(new HeaderHintText(text));
        try { _overlays.Open(this, popup, target.Bounds, context, tooltip: true); }
        catch { if (popup.Parent == null && !popup.IsDisposed) popup.Dispose(); throw; }
    }
    /// <summary>Chooses the action group the laid-out header can show; the caption column absorbs the rest.</summary>
    /// <remarks>
    /// The width is read from live bounds only after a completed layout, so a resize never compares the previous frame.
    /// A branch that is leaving hands its focus to the menu, which kept the same commands at every width.
    /// </remarks>
    private void ObserveWidth(IInputContext context)
    {
        if (context is UiSession session && !ReferenceEquals(_widthSession, session))
        {
            if (_widthSession is { } previous) previous.ViewportChanged -= _viewportChanged;
            _widthSession = session;
            session.ViewportChanged += _viewportChanged ??= OnViewportChanged;
        }
        // A session without a viewport lays nothing out; its next viewport change arms the observation again, so
        // this participant does not ask for frames forever.
        if (context is UiSession { Viewport.IsEmpty: true }) { _widthPending = false; return; }
        if (context.HasPendingLayout) return;
        // One observation per viewport change. An area with no width at all is a header nothing can reach, so it
        // takes the narrow branch instead of laying out actions that the strip would clip away.
        _widthPending = false;
        var next = Bounds.Width >= WideHeaderWidth ? HeaderWidth.Wide : HeaderWidth.Narrow;
        if (next == _width) return;
        if (_fileGroup is { } group)
        {
            // The branch is the only place these actions live, so focus and hints leave with it.
            if (this.FileActions is { } branch)
            {
                if (context.FocusedElement is { } focus && Within(branch, focus))
                    context.TryFocus(this.Menu.MoreButton);
                if (_hint.Target is { } hint && Within(branch, hint)) CloseHint();
            }
            group.State = next;
        }
        _width = next;
    }

    /// <summary>Whether a live element still hangs under this branch, so a part released with it is not reached.</summary>
    private static bool Within(Element branch, Element? node)
    {
        for (; node is not null; node = node.Parent)
            if (ReferenceEquals(node, branch)) return true;
        return false;
    }

    private void OnViewportChanged(UiViewport _) => _widthPending = true;

    /// <summary>Finds the header action or caption under the pointer, using the bounds the last layout produced.</summary>
    /// <remarks>
    /// A branch that left the tree is no longer a part of this view, so a hidden file action cannot be hinted after
    /// the header narrows. Each ancestor clip is checked here, so an action outside the visible strip loses its hint.
    /// </remarks>
    private Element? HintAt(float x, float y)
    {
        if (this.OpenButton is { } open && Reaches(open, x, y)) return open;
        if (this.SaveButton is { } save && Reaches(save, x, y)) return save;
        if (this.UndoButton is { } undo && Reaches(undo, x, y)) return undo;
        if (this.RedoButton is { } redo && Reaches(redo, x, y)) return redo;
        if (this.RunButton is { } run && Reaches(run, x, y)) return run;
        if (this.PauseButton is { } pause && Reaches(pause, x, y)) return pause;
        if (this.StopButton is { } stop && Reaches(stop, x, y)) return stop;
        return Reaches(this.Caption, x, y) ? this.Caption : null;
    }

    private bool Reaches(Element target, float x, float y)
    {
        if (!target.IsVisible || !target.Bounds.Contains(x, y)) return false;
        // An action the parent chain clips away is not reachable, even while its own bounds still match the pointer.
        for (Element? node = target.Parent; node is not null; node = node.Parent)
            if (!node.IsVisible || !node.ChildClipBounds.Contains(x, y)) return false;
        return true;
    }

    private bool HintIsCurrent() => _hint.IsCurrent(HintAt(_hint.X, _hint.Y));
    private void CloseHint()
    {
        _hint.Reset();
        if (ReferenceEquals(_overlays.PopupOwner, this)) _overlays.Close(false);
    }
    private sealed class Subscription(Action release) : IDisposable { public void Dispose() => release(); }

    private sealed class HeaderHintSurface : Border
    {
        public HeaderHintSurface() { Padding = new(7); BorderWidth = 1; CornerRadius = 4; }
        protected override Color ThemeBackground => Theme.MenuBackdrop == null ? Theme.Surface : Color.Transparent;
        protected override BackdropMaterial? ThemeBackdrop => Theme.MenuBackdrop;
    }
    internal sealed class HeaderHintText(string value) : Text(value)
    {
        private readonly List<string> _lines = [];
        private float _lineHeight;
        protected override Size MeasureCore(Size available, ITextLayoutService text)
        {
            var width = Math.Min(560, available.Width); var widest = 0f;
            _lineHeight = Math.Max(FontSize, text.Measure("Mg", FontSize, FontFamily, FontWeight, FontItalic).Height) + 2;
            _lines.Clear();
            foreach (var paragraph in Value.Replace("\r", "").Split('\n'))
            {
                var line = ""; var elements = StringInfo.GetTextElementEnumerator(paragraph);
                while (elements.MoveNext())
                {
                    var next = elements.GetTextElement();
                    if (line.Length != 0 && text.Measure(line + next, FontSize, FontFamily, FontWeight, FontItalic).Width > width)
                    { _lines.Add(line); widest = Math.Max(widest, text.Measure(line, FontSize, FontFamily, FontWeight, FontItalic).Width); line = next; }
                    else line += next;
                }
                _lines.Add(line); widest = Math.Max(widest, text.Measure(line, FontSize, FontFamily, FontWeight, FontItalic).Width);
            }
            return new(Math.Min(width, widest), _lines.Count * _lineHeight);
        }
        internal ReadOnlySpan<string> Lines => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_lines);
        internal float LineHeight => _lineHeight;
    }

    internal sealed class BrandMark : Element
    {
        public BrandMark() { AccessibleName = "TrueMoon"; WindowRegion = WindowRegionRole.Caption; }
        protected override Size MeasureCore(Size available, ITextLayoutService text) => new(28, 32);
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
