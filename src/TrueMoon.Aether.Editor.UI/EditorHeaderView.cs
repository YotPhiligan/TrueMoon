using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis.Windows;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Argentis;
using System.Collections.ObjectModel;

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
public sealed class EditorHeaderView : View<IEditorHeaderViewModel>, IEditorHeaderView, IUiInputObserver, IWindowHeaderActivity
{
    private static readonly IUiCommand InactiveCommand = new DelegateUiCommand(static () => { }, static () => false);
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

    /// <summary>Gets the command shared by the Run icon and simulation menu.</summary>
    public IUiCommand RunCommand => DataContext?.RunCommand ?? InactiveCommand;
    /// <summary>Gets shared runtime commands by existing action identity.</summary>
    public IReadOnlyDictionary<EditorCommand, IUiCommand> RuntimeCommands =>
        DataContext?.RuntimeCommands ?? ReadOnlyDictionary<EditorCommand, IUiCommand>.Empty;
    /// <summary>Gets shared document commands by existing action identity.</summary>
    public IReadOnlyDictionary<DocumentCommand, IUiCommand> DocumentCommands =>
        DataContext?.DocumentCommands ?? ReadOnlyDictionary<DocumentCommand, IUiCommand>.Empty;
    /// <inheritdoc />
    public bool KeepsTitleBarActive => IsAttached && (this.Menu.IsExpanded || this.Menu.IsMenuOpen);

    /// <summary>Composes a header with a borrowed model and overlay host from the same window.</summary>
    public EditorHeaderView(IEditorHeaderViewModel model, OverlayHost overlays)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(overlays);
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
                ui.Create<BrandMark>().Element.Named<Element>("BrandIcon"),
                ui.MenuBar(overlays, DataContext?.MenuGroups ?? [])
                    .BindGroups(static data => data.MenuGroups)
                    .Named("Menu").Height(MenuStripHeight)
                    .Configure(menu =>
                    {
                        menu.VerticalAlignment = LayoutAlignment.Center;
                        menu.Margin = new Thickness(0, 0, CaptionGap, 0);
                    }),
                ui.Create<CaptionText, string>(DataContext?.Caption ?? "").Fill()
                    .Configure(ObserveCaption)
                    .Element.Named<Text>("Caption")))
            .Cell(0, 1, ui.WhenWidthAtLeast(this, WideHeaderWidth, CreateFileActions, () => this.Menu.MoreButton))
            .Cell(0, 2, ui.HStack(
                Action(ui, static data => data.Run).Named("RunButton"),
                Action(ui, static data => data.Pause).Named("PauseButton"),
                Action(ui, static data => data.Stop).Named("StopButton")))
            .Element);
    }

    private void ObserveCaption(CaptionText caption)
    {
        void Synchronize()
        {
            var model = DataContext;
            caption.Value = model?.Caption ?? "";
            caption.AccessibleName = model?.CaptionDescription ?? "";
            caption.Tooltip = caption.AccessibleName;
        }

        caption.ObservePropertyChanged(this, (_, _) => Synchronize(), Synchronize);
    }

    private static UiControl<IconButton, IEditorHeaderViewModel> Action(IUiBuildContext<IEditorHeaderViewModel> ui,
        Func<IEditorHeaderViewModel, EditorUiAction> select)
    {
        var context = ui.DataContext!;
        var initial = context.DataContext is { } model ? select(model) : null;
        var control = ui.IconButton(initial?.Icon ?? UiSymbol.Info, initial?.AccessibleLabel ?? "Действие редактора")
            .Height(float.NaN).WithRole(EditorHeaderViewStyle.EditorHeaderAction);
        var button = control.Element;
        return control.ObservePropertyChanged((_, _) => Synchronize(), Synchronize)
            .WithCommand(data => select(data).Command);

        void Synchronize()
        {
            var action = context.DataContext is { } data ? select(data) : null;
            if (action != null) button.Symbol = action.Icon;
            button.AccessibleName = action?.AccessibleLabel ?? "";
            button.Tooltip = action?.Hint ?? "";
            button.DisabledTooltip = action is null ? null : $"{button.Tooltip} · сейчас недоступно";
        }
    }

    private Element CreateFileActions() =>
        BuildSubtree(ui => ui.HStack(
                Action(ui, static data => data.Open)
                    .SemanticId("editor.header.open-scene").NamedOptional("OpenButton"),
                Action(ui, static data => data.Save)
                    .SemanticId("editor.header.save-scene").NamedOptional("SaveButton"),
                Action(ui, static data => data.Undo).NamedOptional("UndoButton"),
                Action(ui, static data => data.Redo).NamedOptional("RedoButton"))
            .NamedOptional("FileActions")
            .Configure(actions => actions.Margin = new Thickness(CaptionGap, 0, SimulationGap, 0))
            .Element);

    /// <inheritdoc />
    protected override void OnContentPrepared()
    {
        IEditorHeaderViewModel? subscribed = null;
        Action? handler = null;
        AttachmentChanged += Reconnect;
        DataContextChanged += Reconnect;
        Own(new DisposableAction(() =>
        {
            AttachmentChanged -= Reconnect;
            DataContextChanged -= Reconnect;
            Disconnect();
        }));

        void Disconnect()
        {
            if (subscribed is { } previous) previous.ThemeToggleRequested -= handler;
            subscribed = null;
            handler = null;
        }

        void Reconnect()
        {
            var next = IsAttached ? DataContext : null;
            if (ReferenceEquals(subscribed, next)) return;
            Disconnect();
            if (next == null) return;
            subscribed = next;
            handler = () =>
            {
                if (IsAttached && ReferenceEquals(DataContext, next)) ToggleTheme();
            };
            next.ThemeToggleRequested += handler;
        }
    }

    private void ToggleTheme()
    {
        Element root = this; while (root.Parent != null) root = root.Parent;
        root.ApplyTheme((Theme.Surface == Theme.Dark.Surface ? Theme.Light : Theme.Dark) with
        { FontFamily = Theme.FontFamily, FontSize = Theme.FontSize, FontWeight = Theme.FontWeight, FontItalic = Theme.FontItalic });
    }
    /// <summary>Routes shortcuts after the current focus owner has handled input.</summary>
    public override bool HandleInput(UiInput input, IInputContext context) => DataContext?.TryExecuteShortcut(input) == true;

    public bool DispatchDocumentShortcut(DocumentCommand command) => DataContext?.DispatchDocumentShortcut(command) == true;

    void IEditorHeaderView.CloseMenu() => this.Menu.CloseMenu();

    /// <inheritdoc />
    public bool PreviewInput(UiInput input, IInputContext context) =>
        Within(this, context.FocusedElement) && DataContext?.TryApplyShortcut(input) == true;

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
