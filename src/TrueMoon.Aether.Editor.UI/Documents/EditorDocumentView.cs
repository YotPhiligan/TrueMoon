using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using System.Linq.Expressions;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI.Documents;

/// <summary>Contract for the editor document view.</summary>
public interface IEditorDocumentView : IView<IEditorDocumentViewModel>
{
    bool HandleShortcut(UiInput input);
    bool DispatchShortcut(DocumentCommand command);
    void SynchronizeFocus(IInputContext context);
}


/// <summary>Retained document path/actions and an inline Save/Discard/Cancel decision, borrowing model/style.</summary>
public sealed class EditorDocumentView : View<IEditorDocumentViewModel>, IEditorDocumentView, IUiInputObserver
{
    private bool _shown;
    private Element? _previousFocus;
    private bool _toolsShown, _pathShown;
    /// <summary>Whether idle tools collapse into the window header instead of reserving a document toolbar.</summary>
    public bool CompactHeader { get; }

    /// <summary>Creates the view on its UI owner thread. Parent/window owns the product.</summary>
    /// <param name="model">Borrowed UI model.</param><param name="style">Borrowed appearance declaration.</param>
    /// <param name="compactHeader">Hides standalone actions when the window provides their shared menu commands.</param>
    public EditorDocumentView(IEditorDocumentViewModel model, IViewStyle<EditorDocumentView> style, bool compactHeader = false)
    {
        ArgumentNullException.ThrowIfNull(model); ArgumentNullException.ThrowIfNull(style);
        CompactHeader = compactHeader;
        try
        {
            if (compactHeader) IsVisible = model.IsToolsVisible;

            Content(model, ui =>
            {
                var path = ui.TextBox().Named("PathInput").SemanticId("editor.document.path")
                    .BindValueTwoWay(x => x.RequestedPath)
                    .Bind(UiProperties.Enabled, x => x.CanEditPath)
                    .Bind(UiProperties.AccessibleName, x => x.PathInputLabel);
                var actions = (compactHeader
                    ? ui.HStack(path,
                        ui.Button("Продолжить").Named("ConfirmPath").SemanticId("editor.document.confirm-path")
                            .Bind(UiProperties.Enabled, x => x.CanConfirmPath).OnClick(() => DataContext?.ConfirmPath()),
                        ui.Button("Отмена").Named("CancelPath").OnClick(() => DataContext?.CancelPath()))
                        .Bind(UiProperties.Visible, x => x.IsPathPromptOpen)
                    : ui.HStack(ui.Text("Сцена:"), path,
                        Command(ui, DocumentCommand.New, "Новая", x => x.CanNew),
                        Command(ui, DocumentCommand.Open, "Открыть", x => x.CanOpen),
                        Command(ui, DocumentCommand.Save, "Сохранить", x => x.CanSave),
                        Command(ui, DocumentCommand.SaveAs, "Сохранить как", x => x.CanSaveAs),
                        Command(ui, DocumentCommand.Close, "Закрыть", x => x.CanClose),
                        ui.Button("Отмена").Bind(UiProperties.Enabled, x => x.CanCancel).OnClick(() => DataContext?.Cancel())))
                    .Named("Actions");
                var title = ui.Text().Named("Title")
                    .Bind(Text.ValueProperty, compactHeader ? x => x.PathPromptText : x => x.Title);
                var content = ui.VStack(
                    compactHeader ? title.Element : actions.Element,
                    compactHeader ? actions.Element : title.Element,
                    ui.Text().WithRole(EditorDocumentViewRoles.ScenesRoot).Bind(Text.ValueProperty, x => x.PathHint),
                    ui.Text().Named("Error").Bind(Text.ValueProperty, x => x.ErrorText),
                    ui.Border().Named("Decision").Content(ui.VStack(
                        ui.Text().Bind(Text.ValueProperty, x => x.DecisionText),
                        ui.HStack(ui.Text("Путь сохранения:"),
                            ui.TextBox().Named("SavePathInput").BindValueTwoWay(x => x.SavePathDraft)
                                .SetValue(UiProperties.AccessibleName, "Сохранить новую сцену как"))
                            .Bind(UiProperties.Visible, x => x.NeedsSavePath),
                        ui.HStack(
                            ui.Button("Сохранить").Named("SaveChoice").OnClick(() => DataContext?.Choose(EditorDocumentCloseChoice.Save)),
                            ui.Button("Не сохранять").Named("DiscardChoice").OnClick(() => DataContext?.Choose(EditorDocumentCloseChoice.Discard)),
                            ui.Button("Отмена").Named("CancelChoice").OnClick(() => DataContext?.Choose(EditorDocumentCloseChoice.Cancel)))
                            .WithRole(EditorDocumentViewRoles.Choices)))
                        .Bind(UiProperties.Visible, x => x.AwaitingDecision));
                if (compactHeader)
                    content.WithChildren(ui.Button("Закрыть").Named("DismissTools")
                        .Bind(UiProperties.Visible, x => x.CanDismissTools).OnClick(() => DataContext?.CancelPath()));
                return content;
            });
            this.WithViewStyle(style);
        }
        catch (Exception error)
        {
            try { Dispose(); } catch (Exception cleanup) { throw new AggregateException(error, cleanup); }
            throw;
        }

        Button Command(IUiBuildContext<IEditorDocumentViewModel> ui, DocumentCommand command, string label,
            Expression<Func<IEditorDocumentViewModel, bool>> enabled)
            => ui.Button(label).SemanticId($"editor.document.command.{command}")
                .Bind(UiProperties.Enabled, enabled).OnClick(() => DataContext?.Execute(command));
    }

    protected override void OnContentPrepared() =>
        this.ObservePropertyChanged(this, (_, change) =>
        {
            if (string.IsNullOrEmpty(change.PropertyName) || change.PropertyName == nameof(IEditorDocumentViewModel.IsToolsVisible))
                SynchronizePresentation();
        }, SynchronizePresentation);

    private void SynchronizePresentation()
    {
        IsEnabled = DataContext != null;
        if (CompactHeader) IsVisible = DataContext?.IsToolsVisible == true;
    }

    /// <summary>Routes document shortcuts through the same model actions as buttons.</summary>
    /// <param name="input">Normalized owner-thread input.</param><returns>Whether a document shortcut was consumed.</returns>
    public bool HandleShortcut(UiInput input)
    {
        VerifyAccess();
        if (input.Kind != InputKind.KeyDown || DataContext is not { } model) return false;
        if (CompactHeader && model.IsPathPromptOpen && input.Key == UiKey.Enter && !input.Control)
        { model.ConfirmPath(); return true; }
        if (input.Key == UiKey.Escape)
        {
            if (model.AwaitingDecision) { model.Choose(EditorDocumentCloseChoice.Cancel); return true; }
            if (CompactHeader && model.IsToolsVisible) { model.CancelPath(); return true; }
        }
        return EditorDocumentShortcuts.Find(input) is { } command && DispatchShortcut(command);
    }

    public bool DispatchShortcut(DocumentCommand command) =>
        DataContext is { } model && EditorDocumentShortcuts.Dispatch(command, model, code =>
        {
            if (CompactHeader && code != DocumentCommand.Close) model.Request(code);
            else model.Execute(code);
        });

    /// <inheritdoc />
    public override bool HandleInput(UiInput input, IInputContext context) => HandleShortcut(input);
    /// <inheritdoc />
    public bool PreviewInput(UiInput input, IInputContext context)
    {
        if (!CompactHeader || DataContext is not { IsToolsVisible: true } model || !IsVisible) return false;
        if (input.Kind == InputKind.KeyDown && input.Key == UiKey.Escape) return HandleShortcut(input);
        if (input.Kind == InputKind.PointerDown && !Bounds.Contains(input.X, input.Y))
        {
            if (!model.AwaitingDecision) model.CancelPath();
            return true;
        }
        return false;
    }

    /// <summary>Moves focus to safe Cancel after bindings show a decision and restores live prior focus on completion.</summary>
    /// <param name="context">Borrowed current session's focus service, used only for this call.</param>
    public void SynchronizeFocus(IInputContext context)
    {
        VerifyAccess(); ArgumentNullException.ThrowIfNull(context);
        if (!IsAttached) return;
        var model = DataContext;
        if (CompactHeader)
        {
            var visible = model?.IsToolsVisible == true;
            if (IsVisible != visible) return;
            if (visible && !_toolsShown) { _previousFocus = context.FocusedElement; _toolsShown = true; }
            if (model?.AwaitingDecision == true && !_shown && context.TryFocus(this.CancelChoice))
            { _shown = true; _pathShown = false; }
            else if (model?.IsPathPromptOpen == true && !_pathShown && context.TryFocus(this.PathInput))
            { _pathShown = true; _shown = false; }
            else if (!visible && _toolsShown)
            {
                var target = _previousFocus; _previousFocus = null; _toolsShown = _pathShown = _shown = false;
                if (target != null) context.TryFocus(target);
            }
            return;
        }
        if (model == null) { _shown = false; _previousFocus = null; return; }
        if (this.Decision.IsVisible != model.AwaitingDecision) return; // Wait for queued visibility binding.
        if (model.AwaitingDecision && !_shown) _shown = context.TryFocus(this.CancelChoice);
        else if (!model.AwaitingDecision && _shown)
        {
            if (!(_previousFocus is { } target && context.TryFocus(target)) && !context.TryFocus(this.PathInput)) return;
            _shown = false;
            _previousFocus = null;
        }
        if (!_shown) _previousFocus = context.FocusedElement ?? _previousFocus;
    }
}
