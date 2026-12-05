using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI.Editing;

/// <summary>Contract for the editor transform view.</summary>
public interface IEditorTransformView : IView<IEditorInspectorViewModel> { }


/// <summary>Retained numeric Transform form; borrows its UI model/style and never owns authoring sessions.</summary>
public sealed class EditorTransformView : View<IEditorInspectorViewModel>, IEditorTransformView
{
    private readonly Dictionary<string, TextBox> _fields = new(StringComparer.Ordinal);
    /// <summary>Gets numeric field containers for scoped styling.</summary>
    public static ViewStyleRole<HStack> FieldRole { get; } = new("TransformField");
    /// <summary>Gets field labels.</summary>
    public static ViewStyleRole<Text> LabelRole { get; } = new("TransformLabel");
    /// <summary>Gets numeric text boxes.</summary>
    public static ViewStyleRole<TextBox> InputRole { get; } = new("TransformInput");
    /// <summary>Gets retained numeric inputs by property key after the first attachment.</summary>
    public IReadOnlyDictionary<string, TextBox> Fields => _fields;
    /// <summary>Declares the retained form with inline preview controls.</summary>
    /// <param name="model">Borrowed model.</param><param name="style">Borrowed scoped style.</param>
    public EditorTransformView(IEditorInspectorViewModel model, IViewStyle<EditorTransformView> style)
        : this(model, style, true) { }

    /// <summary>Declares the retained form and its optional inline preview controls.</summary>
    /// <param name="model">Borrowed model.</param>
    /// <param name="style">Borrowed scoped style applied on first attachment.</param>
    /// <param name="showPreviewControls">Whether this form, rather than the host, exposes preview actions and status.</param>
    public EditorTransformView(IEditorInspectorViewModel model, IViewStyle<EditorTransformView> style, bool showPreviewControls)
    {
        ArgumentNullException.ThrowIfNull(model); ArgumentNullException.ThrowIfNull(style);
        this.SemanticId("editor.transform");
        var applyDraft = new DelegateUiCommand(() => DataContext?.Apply(), () => DataContext != null);
        Content(model, ui =>
        {
            var form = ui.VStack(
                    ui.Text("Transform · десятичная точка"),
                    ui.VStack().WithRole(EditorTransformViewRoles.Form)
                        .BindItems(static data => data.Fields, CreateField, static field => field.Key,
                            static (element, _) => ((FieldRow)element).RefreshBinding()))
                .WithRole(EditorTransformViewRoles.Form)
                .WithFocusShortcut(EditorGestures.ApplyDraft, applyDraft)
                .WithFocusShortcut(EditorGestures.ApplyDraftWithShift, applyDraft)
                .OnInput(static (input, context, data) =>
                {
                    if (data == null || input.Kind != InputKind.KeyDown) return false;
                    if (input.Key == UiKey.Escape && data.CanCancel)
                    {
                        data.Cancel();
                        return true;
                    }
                    if (context.FocusedElement is TextBox) return false;
                    if (Gestures.Undo.Matches(input)) data.Undo();
                    else if (EditorGestures.IsRedo(input)) data.Redo();
                    else return false;
                    return true;
                });
            form.WithChildren(
                ui.HStack(
                    ui.Button("Применить").Named("Apply").Bind(UiProperties.Enabled, x => x.CanApply).OnClick(() => DataContext?.Apply()),
                    ui.Button("Отменить").Named("Cancel").Bind(UiProperties.Enabled, x => x.CanCancel).OnClick(() => DataContext?.Cancel()))
                    .WithRole(EditorTransformViewRoles.ActionRow),
                ui.HStack(
                    ui.Button("Undo").Named("Undo").Bind(UiProperties.Enabled, x => x.CanUndo).OnClick(() => DataContext?.Undo()),
                    ui.Button("Redo").Named("Redo").Bind(UiProperties.Enabled, x => x.CanRedo).OnClick(() => DataContext?.Redo()))
                    .WithRole(EditorTransformViewRoles.ActionRow),
                ui.Text().Named("Error").Bind(Text.ValueProperty, x => x.ErrorText));
            if (showPreviewControls)
                form.WithChildren(
                    ui.HStack(
                        ui.Button("Preview").Named("ShowPreview").Bind(UiProperties.Enabled, x => x.CanPreview).OnClick(() => DataContext?.ShowPreview()),
                        ui.Button("Стоп").Named("StopPreview").Bind(UiProperties.Enabled, x => x.CanStopPreview)
                            .OnClick(() => { if (DataContext is { } data) _ = Observe(data.StopPreviewAsync()); }))
                        .Named("PreviewActions").WithRole(EditorTransformViewRoles.ActionRow),
                    ui.Text().Named("PreviewStatus").WithRole(EditorTransformViewRoles.PreviewStatus)
                        .Bind(Text.ValueProperty, x => x.PreviewText));
            return form;
        });
        this.BindComputed(UiProperties.Enabled, this, static data => data != null).WithViewStyle(style);
    }

    private Element CreateField(TransformField field)
    {
        var key = field.Key;
        return BuildSubtree(ui =>
        {
            var row = ui.Create<FieldRow>(UiArgument.Named("view", this), UiArgument.Named("key", key));
            var context = row.Element;
            var input = ui.TextBox().WithRole(InputRole).BindValueTwoWay(context, x => x.DisplayValue)
                .Bind(UiProperties.Enabled, x => x.CanEdit)
                .Bind(UiProperties.AccessibleName, context, x => x.InputAccessibleName)
                .Bind(UiProperties.HasError, context, x => x.HasError)
                .Bind(UiProperties.ErrorMessage, context, x => x.Error);
            _fields.Add(key, input.Element);
            row.Element.Own(new DisposableAction(() => _fields.Remove(key)));
            return row.WithChildren(ui.Text().WithRole(LabelRole).Bind(Text.ValueProperty, context, x => x.DisplayLabel), input)
                .WithRole(FieldRole)
                .Bind(UiProperties.Enabled, x => x.Fields, current => current.Any(item => item.Key == key));
        });
    }

    private sealed class FieldRow(EditorTransformView view, string key) : HStack, IDataContext<TransformField>
    {
        private event Action? FieldChanged;

        public TransformField? DataContext
        {
            get => view.DataContext?.Fields.FirstOrDefault(source => source.Key == key);
            set => throw new NotSupportedException("The field is selected by key from the current Transform model.");
        }

        public event Action? DataContextChanged
        {
            add { view.DataContextChanged += value; FieldChanged += value; }
            remove { view.DataContextChanged -= value; FieldChanged -= value; }
        }

        internal void RefreshBinding() => FieldChanged?.Invoke();
    }

    private static async Task Observe(Task work) { try { await work.ConfigureAwait(false); } catch { /* Error is retained by the preview coordinator. */ } }
}
