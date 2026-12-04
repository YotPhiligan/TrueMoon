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
    private VStack? _fieldRows;
    private readonly Dictionary<string, TextBox> _fields = new(StringComparer.Ordinal);
    private event Action? FieldSourcesChanged;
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
            var form = ui.VStack(ui.Text("Transform · десятичная точка")).WithRole(EditorTransformViewRoles.Form)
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
            _fieldRows = ui.VStack().WithRole(EditorTransformViewRoles.Form).Element;
            SynchronizeFields();
            form.Element.Add(_fieldRows);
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
        this.WithViewStyle(style);
    }

    protected override void OnContentPrepared() =>
        this.ObservePropertyChanged(this, (_, change) =>
        {
            if (string.IsNullOrEmpty(change.PropertyName) || change.PropertyName == nameof(IEditorInspectorViewModel.Fields))
            {
                FieldSourcesChanged?.Invoke();
                SynchronizeFields();
            }
        }, SynchronizeFields, UiSynchronization.AfterTreeChange);

    private void SynchronizeFields()
    {
        var model = DataContext;
        IsEnabled = model != null;
        var keys = (model?.Fields ?? []).Select(static source => source.Key).ToArray();
        var wanted = keys.ToHashSet(StringComparer.Ordinal);
        if (wanted.Count != keys.Length) throw new InvalidOperationException("Transform field keys must be unique.");

        var rows = _fieldRows!.Items;
        var drafts = new Dictionary<string, (HStack Row, TextBox Input)>(StringComparer.Ordinal);
        try
        {
            foreach (var key in keys)
                if (!_fields.ContainsKey(key)) drafts.Add(key, CreateField(key));

            foreach (var key in _fields.Keys.Where(key => !wanted.Contains(key)).ToArray())
            {
                var row = _fields[key].Parent!;
                try { rows.Remove(row); }
                finally
                {
                    if (row.Parent == null)
                    {
                        _fields.Remove(key);
                        row.Dispose();
                    }
                }
            }

            for (var index = 0; index < keys.Length; index++)
            {
                var key = keys[index];
                if (drafts.TryGetValue(key, out var draft))
                {
                    try { rows.Insert(index, draft.Row); }
                    finally
                    {
                        if (ReferenceEquals(draft.Row.Parent, _fieldRows)) _fields.Add(key, draft.Input);
                    }
                }
                else
                {
                    var currentIndex = rows.IndexOf(_fields[key].Parent!);
                    if (currentIndex != index) rows.Move(currentIndex, index);
                }
            }
        }
        finally
        {
            foreach (var (row, _) in drafts.Values)
                if (row.Parent == null) row.Dispose();
        }
    }

    private (HStack Row, TextBox Input) CreateField(string key)
    {
        var context = new FieldContext(this, key);
        TextBox? input = null;
        var row = (HStack)BuildSubtree(ui =>
        {
            input = ui.TextBox().WithRole(InputRole).BindValueTwoWay(context, x => x.DisplayValue)
                .Bind(UiProperties.Enabled, x => x.CanEdit)
                .Bind(UiProperties.AccessibleName, context, x => x.InputAccessibleName)
                .Bind(UiProperties.HasError, context, x => x.HasError)
                .Bind(UiProperties.ErrorMessage, context, x => x.Error);
            return ui.HStack(ui.Text().WithRole(LabelRole).Bind(Text.ValueProperty, context, x => x.DisplayLabel), input)
                .WithRole(FieldRole)
                .Bind(UiProperties.Enabled, x => x.Fields, current => current.Any(item => item.Key == key));
        });
        return (row, input!);
    }

    private sealed class FieldContext(EditorTransformView view, string key) : IDataContext<TransformField>
    {
        public TransformField? DataContext
        {
            get => view.DataContext?.Fields.FirstOrDefault(source => source.Key == key);
            set => throw new NotSupportedException("The field is selected by key from the current Transform model.");
        }

        public event Action? DataContextChanged
        {
            add { view.DataContextChanged += value; view.FieldSourcesChanged += value; }
            remove { view.DataContextChanged -= value; view.FieldSourcesChanged -= value; }
        }
    }

    private static async Task Observe(Task work) { try { await work.ConfigureAwait(false); } catch { /* Error is retained by the preview coordinator. */ } }
}
