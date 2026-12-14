using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Localization;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Resources;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis.Windows;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Argentis;
using System.Linq.Expressions;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Contract for the editor header view.</summary>
public interface IEditorHeaderView : IView<IEditorHeaderViewModel>;


/// <summary>Creates a header bound to the window element's UI thread and close action.</summary>
/// <param name="Window">Borrowed attachment owner that stays in the window when the header is removed.</param>
/// <param name="Title">Base caption of the window.</param>
/// <param name="RequestClose">Window action to request close.</param>
public sealed record EditorHeaderArguments(Element Window, string Title, Action RequestClose);

/// <summary>Retained compact title content, borrowing presentation models and owning controls/subscriptions.</summary>
public sealed class EditorHeaderView : View<IEditorHeaderViewModel>, IEditorHeaderView
{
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
    private const float BrandHeight = 32;

    /// <summary>Composes a header using the overlay host of its attached window.</summary>
    public EditorHeaderView(IEditorHeaderViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        Content(model, ui => ui.Grid()
            .OnInput(static (input, _, data) =>
            {
                if (data == null || input.Kind != InputKind.KeyDown) return false;
                if (input.Key == UiKey.Escape) return data.TryCancel();
                return EditorDocumentShortcuts.Find(input) is { } command && data.DispatchDocumentShortcut(command);
            })
            .WithFocusShortcut(EditorGestures.ApplyDraft, static data => data.ApplyCommand)
            .WithFocusShortcut(EditorGestures.ApplyDraftWithShift, static data => data.ApplyCommand)
            .WithFocusShortcut(Gestures.Undo, static data => data.Undo.Command)
            .WithFocusShortcut(Gestures.Redo, static data => data.Redo.Command)
            .WithFocusShortcut(Gestures.RedoAlternate, static data => data.Redo.Command)
            .WithFocusShortcut(EditorGestures.RedoWithShiftY, static data => data.Redo.Command)
            .Configure(grid =>
            {
                grid.AddRow(GridLength.Auto, minimum: HeaderStripHeight);
                // The left band receives the remainder after the file and simulation controls.
                grid.AddColumn(GridLength.Star(), minimum: BrandWidth + MenuStripHeight + CaptionGap);
                grid.AddColumn(GridLength.Auto);
                grid.AddColumn(GridLength.Pixel(SimulationWidth));
            })
            .Cell(0, 0, ui.HStack(
                ui.Icon(UiResourceKeys.TrueMoon).Width(BrandWidth).Height(BrandHeight)
                    .IconSize(20f)
                    .AccessibleName("TrueMoon")
                    .WindowRegion(WindowRegionRole.Caption)
                    .Configure(static icon => icon.VerticalAlignment = LayoutAlignment.Center)
                    .Element.Named<Element>("BrandIcon"),
                ui.MenuBar()
                    .BindGroups(static data => data.MenuGroups)
                    .WithDisclosureAccessibleName(UiTextResources.MenuDisclosure)
                    .WithTitleBarActivity()
                    .Named("Menu").Height(MenuStripHeight)
                    .Configure(static menu =>
                    {
                        menu.MoreButton.SemanticId("editor.header.menu.more");
                        menu.VerticalAlignment = LayoutAlignment.Center;
                        menu.Margin = new Thickness(0, 0, CaptionGap, 0);
                    }),
                ui.Text(DataContext?.Caption ?? "").Ellipsis().CenterTextVertically().Fill()
                    .Bind(Text.ValueProperty, static data => data.Caption, fallback: "")
                    .Bind(UiProperties.AccessibleName, static data => data.CaptionDescription, fallback: "")
                    .Bind(UiProperties.Tooltip, static data => data.CaptionDescription, fallback: "")
                    .Named("Caption")))
            .Cell(0, 1, ui.WhenWidthAtLeast(this, WideHeaderWidth, CreateFileActions, () => this.Menu.MoreButton))
            .Cell(0, 2, ui.HStack(
                Action(ui, static data => data.Run).Named("RunButton"),
                Action(ui, static data => data.Pause).Named("PauseButton"),
                Action(ui, static data => data.Stop).Named("StopButton")))
            .Element);
    }

    private static UiControl<IconButton, IEditorHeaderViewModel> Action(IUiBuildContext<IEditorHeaderViewModel> ui,
        Expression<Func<IEditorHeaderViewModel, EditorUiAction>> select)
    {
        var readAction = select.Compile(preferInterpretation: true);
        var initial = ui.DataContext?.DataContext is { } model ? readAction(model) : null;
        return ui.IconButton(initial?.Icon ?? UiSymbol.Info, initial?.AccessibleLabel ?? "Действие редактора")
            .Height(float.NaN).WithRole(EditorHeaderViewStyle.EditorHeaderAction)
            .Bind(IconButton.SymbolProperty, select, static action => action.Icon)
            .BindLocalizedText(UiProperties.AccessibleName, select, static action => (action.AccessibleLabelKey, action.AccessibleLabel))
            .BindLocalizedText(UiProperties.Tooltip, select, static action => (action.HintKey, action.Hint))
            .BindOptionalLocalizedText(UiProperties.DisabledTooltip, select,
                static action => (action.DisabledHintKey, $"{action.Hint} · сейчас недоступно"))
            .WithCommand(data => readAction(data).Command);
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
}
