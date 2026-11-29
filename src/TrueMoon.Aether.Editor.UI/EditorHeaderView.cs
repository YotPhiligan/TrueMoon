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

/// <summary>Contract for the editor header view.</summary>
public interface IEditorHeaderView : IView<IEditorHeaderViewModel>
{
    bool DispatchDocumentShortcut(DocumentCommand command);
    void CloseMenu();
}


/// <summary>Window-owned creation arguments; services are borrowed from the App graph.</summary>
public sealed record EditorHeaderArguments(OverlayHost Overlays, string Title, Action RequestClose);

/// <summary>Retained compact title content, borrowing presentation models and owning controls/subscriptions.</summary>
public sealed class EditorHeaderView : View<IEditorHeaderViewModel>, IEditorHeaderView, IUiFrameParticipant, IUiInputObserver, IWindowHeaderActivity
{
    private static readonly IFactory<Element> Brands = new Factory<Element>(static () => new BrandMark());
    private static readonly IFactory<Text, string> Captions = new Factory<Text, string>(static title => new CaptionText(title));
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

    private readonly IEditorHeaderViewModel _model;
    private readonly OverlayHost _overlays;

    /// <summary>Gets the command shared by the Run icon and simulation menu.</summary>
    public IUiCommand RunCommand => _model.RunCommand;
    /// <summary>Gets shared runtime commands by existing action identity.</summary>
    public IReadOnlyDictionary<EditorCommand, IUiCommand> RuntimeCommands => _model.RuntimeCommands;
    /// <summary>Gets shared document commands by existing action identity.</summary>
    public IReadOnlyDictionary<DocumentCommand, IUiCommand> DocumentCommands => _model.DocumentCommands;
    /// <inheritdoc />
    public bool NeedsFrame => _widthPending;
    /// <inheritdoc />
    public bool KeepsTitleBarActive => IsAttached &&
        (this.Menu.IsExpanded || this.Menu.IsMenuOpen || ReferenceEquals(_overlays.PopupOwner, this));

    /// <summary>Compatibility constructor for direct composition with borrowed presentation services.</summary>
    public EditorHeaderView(IEditorViewModel model, IEditorDocumentViewModel documents,
        IEditorInspectorViewModel transform, IViewStyle<EditorHeaderView> style, EditorHeaderArguments arguments)
        : this(model, documents, transform, style, arguments, null) { }

    /// <summary>Compatibility constructor for direct composition including diagnostics.</summary>
    public EditorHeaderView(IEditorViewModel model, IEditorDocumentViewModel documents,
        IEditorInspectorViewModel transform, IViewStyle<EditorHeaderView> style, EditorHeaderArguments arguments,
        IEditorDiagnosticsViewModel? diagnostics)
        : this(CreateDirectModel(model, documents, transform, arguments, diagnostics), style, arguments.Overlays) { }

    /// <summary>Composes a header with the model created for this window.</summary>
    /// <remarks>The menu and command identities belong to this model for the lifetime of the header.</remarks>
    public EditorHeaderView(IEditorHeaderViewModel model, IViewStyle<EditorHeaderView> style, OverlayHost overlays)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(overlays);
        _model = model;
        _overlays = overlays;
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
                ui.MenuBar(overlays, model.MenuGroups)
                    .Named("Menu").Height(MenuStripHeight)
                    .Configure(menu =>
                    {
                        menu.VerticalAlignment = LayoutAlignment.Center;
                        menu.Margin = new Thickness(0, 0, CaptionGap, 0);
                    }),
                ui.Create(Captions, model.Caption).Named("Caption").Fill()
                    .Bind(Text.ValueProperty, model, data => data.Caption)
                    .Bind(UiProperties.AccessibleName, model, data => data.CaptionDescription)
                    .Bind(UiProperties.TooltipText, model, data => data.CaptionDescription)))
            .Cell(0, 1, ui.Adopt(CreateFileGroup()))
            .Cell(0, 2, ui.HStack(
                Action(ui, model.Run).Named("RunButton"),
                Action(ui, model.Pause).Named("PauseButton"),
                Action(ui, model.Stop).Named("StopButton")))
            .Element);
        this.WithViewStyle(style);
    }

    private static EditorHeaderViewModel CreateDirectModel(IEditorViewModel model, IEditorDocumentViewModel documents,
        IEditorInspectorViewModel transform, EditorHeaderArguments arguments, IEditorDiagnosticsViewModel? diagnostics)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(arguments.Overlays);
        return new(model, documents, transform, new(arguments.Title, arguments.RequestClose), diagnostics);
    }

    private static UiControl<IconButton, IEditorHeaderViewModel> Action(IUiBuildContext<IEditorHeaderViewModel> ui,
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
                Action(ui, _model.Open)
                    .SemanticId("editor.header.open-scene").NamedOptional("OpenButton"),
                Action(ui, _model.Save)
                    .SemanticId("editor.header.save-scene").NamedOptional("SaveButton"),
                Action(ui, _model.Undo).NamedOptional("UndoButton"),
                Action(ui, _model.Redo).NamedOptional("RedoButton"))
            .NamedOptional("FileActions")
            .Configure(actions => actions.Margin = new Thickness(CaptionGap, 0, SimulationGap, 0))
            .Element);

    /// <inheritdoc />
    protected override void OnContentPrepared()
    {
        this.ObserveState(_model.Refresh, _model.Sources);
        AttachmentChanged += UpdateThemeSubscription;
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

    private void UpdateThemeSubscription()
    {
        if (IsAttached) _model.ThemeToggleRequested += ToggleTheme;
        else _model.ThemeToggleRequested -= ToggleTheme;
    }

    private void ToggleTheme()
    {
        Element root = this; while (root.Parent != null) root = root.Parent;
        root.ApplyTheme((Theme.Surface == Theme.Dark.Surface ? Theme.Light : Theme.Dark) with
        { FontFamily = Theme.FontFamily, FontSize = Theme.FontSize, FontWeight = Theme.FontWeight, FontItalic = Theme.FontItalic });
    }
    /// <summary>Routes shortcuts after the current focus owner has handled input.</summary>
    public override bool HandleInput(UiInput input, IInputContext context) => _model.TryExecuteShortcut(input);

    public bool DispatchDocumentShortcut(DocumentCommand command) => _model.DispatchDocumentShortcut(command);

    void IEditorHeaderView.CloseMenu() => this.Menu.CloseMenu();

    /// <inheritdoc />
    public bool PreviewInput(UiInput input, IInputContext context) =>
        Within(this, context.FocusedElement) && _model.TryApplyShortcut(input);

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
