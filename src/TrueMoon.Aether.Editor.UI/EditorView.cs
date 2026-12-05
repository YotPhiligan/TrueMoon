using System.Globalization;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Contract for the editor view.</summary>
public interface IEditorView : IView<IEditorViewModel>
{
    EditorViewport Canvas { get; }
}


/// <summary>Fluent editor composition borrowing its presentation model and style declaration.</summary>
public sealed class EditorView : View<IEditorViewModel>, IEditorView
{
    /// <summary>The viewport borrowed by the host before attachment and retained by the editor tree.</summary>
    public EditorViewport Canvas { get; }

    /// <summary>Creates the editor with the configured panel sources and chrome.</summary>
    public EditorView(IEditorViewModel model, IViewStyle<EditorView> style, EditorViewOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(style);
        options ??= new EditorViewOptions();
        var compactHeader = options.CompactHeader;
        Canvas = OwnDraft(new EditorViewport());

        Content(model, ui =>
        {
            var canvas = ui.Adopt(Canvas).SemanticId("editor.viewport.canvas");

            var status = options.StatusBar?.Create(ui);
            var document = options.Documents?.Create(ui);
            var inspection = options.Inspector?.Create(ui);
            var form = inspection == null ? options.Transform?.Create(ui) : null;
            var hierarchy = options.Hierarchy?.Create(ui);
            var console = options.Diagnostics?.Create(ui);

            // Keep the contextual surface clipped to its slot, even without a toolbar.
            Element? tools = compactHeader && document is { } compactTools ? ui.VStack(compactTools.Element).Element : null;
            if (!compactHeader)
            {
                var toolbar = ui.HStack(
                    Command(EditorCommand.Build, "Собрать", "build"),
                    Command(EditorCommand.Start, "Запустить", "start").WithRole(EditorViewRoles.StartCommand),
                    Command(EditorCommand.Play, "Play", "play").WithRole(EditorViewRoles.PlayCommand),
                    Command(EditorCommand.Pause, "Пауза", "pause"),
                    Command(EditorCommand.Step, "Шаг", "step"),
                    Command(EditorCommand.Stop, "Стоп", "stop").WithRole(EditorViewRoles.StopCommand),
                    Command(EditorCommand.Replace, "Применить сборку", "replace"),
                    Command(EditorCommand.Cancel, "Отмена", "cancel"),
                    ui.Button("Тема").SemanticId("editor.toolbar.theme").WithThemeToggle())
                    .SemanticId("editor.toolbar").WithRole(EditorViewRoles.RuntimeToolbar);
                if (console != null)
                    toolbar.WithChildren(ui.Button("Диагностика")
                        .SemanticId("editor.toolbar.diagnostics")
                        .Bind(UiProperties.Visible, static data => data.ToggleDiagnosticsCommand, static command => command != null)
                        .WithCommand(static data => data.ToggleDiagnosticsCommand));
                tools = document is { } documentsView ? ui.VStack(toolbar, documentsView.Element).Element : toolbar.Element;
                UiControl<Button, IEditorViewModel> Command(EditorCommand command, string label, string id) =>
                    ui.Button(label).SemanticId("editor.toolbar." + id).WithCommand(data => data.GetToolbarCommand(command));
            }

            Element footer = (Element?)status?.Element ?? ui.Text().SemanticId("editor.status.summary")
                .BindText(static data => data.StatusText)
                .Bind(UiProperties.AccessibleName, static data => data.StatusText, fallback: "");
            Element explorer = (Element?)hierarchy?.Element ?? Pane(ui, "СЦЕНА",
                ui.Text().SemanticId("editor.scene.caption").WithRole(EditorViewRoles.LegacySceneCaption)
                    .BindText(static data => data.Scene, static scene => scene.Id, fallback: "")
                    .Bind(UiProperties.AccessibleName, static data => data.Scene, static scene => scene.Id, fallback: ""),
                ui.ScrollViewer(ui.VStack().WithRole(EditorViewRoles.LegacyEntityList)
                    .BindItems(static data => data.EntityIds, CreateEntityRow, static id => id)))
                .WithRole(EditorViewRoles.IslandSurface).Element;
            var left = ui.Create<EditorIsland>(UiArgument.Named("content", explorer), UiArgument.Named("fromRight", false))
                .SemanticId("editor.hierarchy.island").WithRole(EditorViewRoles.Island);

            var viewport = ui.Create<ContentControl>().SemanticId("editor.viewport.frame").WithRole(EditorViewRoles.ViewportFrame).Content(canvas);

            var selection = ui.Text().SemanticId("editor.inspector.selection").BindText(static data => data.SelectedName);
            var error = ui.Text().SemanticId("editor.inspector.error").WithRole(EditorViewStyle.ErrorText).BindText(static data => data.ErrorText);
            UiControl<Border, IEditorViewModel> inspectorSurface;
            if (inspection is { } inspectorView)
            {
                inspectorSurface = ui.Border(ui.VStack(
                    ui.Text("ИНСПЕКТОР").WithRole(EditorViewRoles.PaneTitle).WithRole(EditorViewStyle.InspectorHeading),
                    selection.WithRole(EditorViewStyle.InspectorHeading),
                    inspectorView.Element.Configure(view => view.Set(StackBase.FillProperty, true)),
                    error.WithRole(EditorViewStyle.InspectorError)
                        .Bind(UiProperties.Visible, static data => data.ErrorText, static value => value.Length != 0))).WithRole(EditorViewRoles.Pane);
            }
            else
            {
                var hint = ui.Text(form == null ? "Свойства сцены · только просмотр" : "Transform · Ctrl+Enter — применить")
                    .SemanticId("editor.inspector.hint").WithRole(EditorViewRoles.LegacyInspectorHint);
                var properties = ui.Create<ContentControl>().SemanticId("editor.properties")
                    .Content(ui.VStack().WithRole(EditorViewRoles.PropertyRows)
                        .BindItems(static data => data.Properties, ProjectProperties, CreatePropertyRow,
                            static property => (property.Name, property.Occurrence),
                            static (row, property) => ((PropertyRow)row).ValueEditor.Value = property.Value));
                inspectorSurface = form is { } transformView
                    ? Pane(ui, "ИНСПЕКТОР", ui.ScrollViewer(ui.VStack(selection, hint, transformView.Element, properties, error).WithRole(EditorViewRoles.PaneItems)))
                    : Pane(ui, "ИНСПЕКТОР", selection, hint, properties, error);
            }
            var right = ui.Create<EditorIsland>(
                    UiArgument.Named("content", inspectorSurface.WithRole(EditorViewRoles.IslandSurface).Element),
                    UiArgument.Named("fromRight", true))
                .SemanticId("editor.inspector.island").WithRole(EditorViewRoles.Island)
                .BindIsOpen(static data => data.IsInspectorVisible);

            var layout = ui.Create<EditorLayout>(
                UiArgument.Named("toolbar", tools),
                UiArgument.Named("hierarchy", left.Element),
                UiArgument.Named("viewport", viewport.Element),
                UiArgument.Named("inspector", right.Element),
                UiArgument.Named("status", footer),
                UiArgument.Named("diagnostics", console?.Element),
                UiArgument.Named("overlayChrome", compactHeader));
            var root = ui.OverlayHost(layout).SemanticId("editor.overlays").WithInputBlock(Canvas)
                .WithFocusShortcutAfterInput(Gestures.Undo, static data => data.SceneUndoCommand)
                .WithFocusShortcutAfterInput(Gestures.Redo, static data => data.SceneRedoCommand)
                .WithFocusShortcutAfterInput(Gestures.RedoAlternate, static data => data.SceneRedoCommand)
                .WithFocusShortcutAfterInput(EditorGestures.RedoWithShiftY, static data => data.SceneRedoCommand);
            if (document is { } documentView)
            {
                if (compactHeader) documentView.Element.WithInputBlock(Canvas, whileDismissalIsActive: true);
                DocumentShortcut(Gestures.Save, DocumentCommand.Save);
                DocumentShortcut(Gestures.SaveAs, DocumentCommand.SaveAs);
                DocumentShortcut(EditorGestures.CloseDocument, DocumentCommand.Close);
                DocumentShortcut(EditorGestures.CloseDocumentWithShift, DocumentCommand.Close);
            }
            return root;

            void DocumentShortcut(UiKeyGesture gesture, DocumentCommand command) =>
                root.WithWindowShortcut(gesture, data => () => data.DispatchDocumentShortcut(command, promptForPath: compactHeader),
                    closeMenus: true);
        });
        this.WithViewStyle(style);
    }

    private static UiControl<Border, IEditorViewModel> Pane(IUiBuildContext<IEditorViewModel> ui, string title, params Element[] children) =>
        ui.Border(ui.VStack(ui.Text(title).WithRole(EditorViewRoles.PaneTitle), ui.VStack(children).WithRole(EditorViewRoles.PaneItems))
            .WithRole(EditorViewRoles.PaneContent)).WithRole(EditorViewRoles.Pane);

    private Element CreateEntityRow(string id) => BuildSubtree(ui =>
        ui.Button(EditorScene.Name(id)).WithRole(EditorViewStyle.EntityButton)
            .AccessibleName(id).SemanticId(UiSemanticId.Create("editor.scene.entity", id))
            .Bind(UiProperties.Tone, static data => data.SelectedId,
                selected => selected == id ? ControlTone.Accent : ControlTone.Neutral, fallback: ControlTone.Neutral)
            .WithCommand(data => data.GetSelectEntityCommand(id)).Element);

    private Element CreatePropertyRow(PropertyItem property) => BuildSubtree(ui =>
        ui.Create<PropertyRow>(UiArgument.Named("name", property.Name), UiArgument.Named("value", property.Value))
            .WithRole(EditorViewStyle.PropertyRow)
            .Configure(row => row.ValueEditor.SemanticId = UiSemanticId.Create("editor.properties.value",
                string.Create(CultureInfo.InvariantCulture, $"{property.Occurrence}.{property.Name}")))
            .Element);

    private static IReadOnlyList<PropertyItem> ProjectProperties(IReadOnlyList<KeyValuePair<string, string>> properties)
    {
        var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
        var items = new PropertyItem[properties.Count];
        for (var index = 0; index < properties.Count; index++)
        {
            var (name, value) = properties[index];
            var occurrence = occurrences.GetValueOrDefault(name);
            items[index] = new(name, value, occurrence);
            occurrences[name] = occurrence + 1;
        }
        return items;
    }

    private sealed record PropertyItem(string Name, string Value, int Occurrence);

}
