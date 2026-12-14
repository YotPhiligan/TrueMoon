using System.ComponentModel;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Localization;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Window-specific caption, menu and commands for an editor header.</summary>
public interface IEditorHeaderViewModel : IViewModel, IDisposable
{
    string Caption { get; }
    string CaptionDescription { get; }
    IReadOnlyList<MenuGroup> MenuGroups { get; }
    IUiCommand RunCommand { get; }
    IReadOnlyDictionary<EditorCommand, IUiCommand> RuntimeCommands { get; }
    IReadOnlyDictionary<DocumentCommand, IUiCommand> DocumentCommands { get; }
    /// <summary>Runs or resumes the simulation.</summary>
    EditorUiAction Run { get; }
    /// <summary>Pauses the simulation.</summary>
    EditorUiAction Pause { get; }
    /// <summary>Stops the simulation.</summary>
    EditorUiAction Stop { get; }
    /// <summary>Opens a document.</summary>
    EditorUiAction Open { get; }
    /// <summary>Saves the current document.</summary>
    EditorUiAction Save { get; }
    /// <summary>Undoes the latest edit.</summary>
    EditorUiAction Undo { get; }
    /// <summary>Redoes the latest undone edit.</summary>
    EditorUiAction Redo { get; }
    /// <summary>Tries to cancel the current decision or draft.</summary>
    bool TryCancel();
    /// <summary>Handles a document shortcut and reports whether it was consumed.</summary>
    bool DispatchDocumentShortcut(DocumentCommand command);
    /// <summary>Applies the current edit draft.</summary>
    IUiCommand ApplyCommand { get; }
}

/// <summary>Caption and close request associated with one editor window.</summary>
public sealed record EditorHeaderModelArguments(string Title, Action RequestClose)
{
    /// <summary>Queues work for the model's owner thread. Supply UiSession.Post or the host's equivalent
    /// when creating a model outside a UI synchronization context.</summary>
    public Action<Action>? Post { get; init; }
}

/// <summary>Owns the menu declarations, commands and caption of one editor window.</summary>
public sealed class EditorHeaderViewModel : ViewModel, IEditorHeaderViewModel
{
    private readonly IEditorSimulation _simulation;
    private readonly IEditorDocuments _documentService;
    private readonly IEditorDraftCommands _draft;
    private readonly string _baseTitle;
    private readonly List<(DelegateUiCommand Command, bool LastAvailability)> _commands = [];
    private readonly Dictionary<EditorCommand, EditorUiAction> _runtime = [];
    private readonly Dictionary<DocumentCommand, EditorUiAction> _documents = [];
    private string _caption, _captionDescription;
    private readonly Action<Action> _post;
    private readonly int _ownerThread = Environment.CurrentManagedThreadId;
    private const int Idle = 0, Pending = 1, Disposed = 2;
    private int _refreshState;
    private bool IsDisposed => Volatile.Read(ref _refreshState) == Disposed;

    /// <summary>Creates a window model that borrows the Editor presentation services.</summary>
    public EditorHeaderViewModel(IEditorSimulation simulation, IEditorDocuments documents,
        IEditorDraftCommands draft, EditorHeaderModelArguments arguments, IEditorDiagnosticsVisibility? diagnostics = null)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(arguments.Title);
        ArgumentNullException.ThrowIfNull(arguments.RequestClose);
        _simulation = simulation;
        _documentService = documents;
        _draft = draft;
        ApplyCommand = new DelegateUiCommand(draft.Apply);
        _baseTitle = arguments.Title;
        _caption = documents.GetWindowCaption(_baseTitle);
        _captionDescription = documents.GetWindowCaptionDescription(_baseTitle);
        _post = arguments.Post ?? CaptureOwnerContext();
        Runtime(EditorCommand.Build, "Собрать проект", UiSymbol.Build);
        Runtime(EditorCommand.Start, "Запустить на паузе", UiSymbol.Pause);
        Runtime(EditorCommand.Play, "Продолжить симуляцию", UiSymbol.Play);
        Runtime(EditorCommand.Pause, "Пауза симуляции", UiSymbol.Pause);
        Runtime(EditorCommand.Stop, "Остановить симуляцию", UiSymbol.Stop);
        Runtime(EditorCommand.Step, "Шаг", UiSymbol.Step);
        Runtime(EditorCommand.Replace, "Применить сборку", UiSymbol.Build);
        Runtime(EditorCommand.Cancel, "Отменить операцию", UiSymbol.Close);
        Document(DocumentCommand.New, "Новая сцена", UiSymbol.File);
        Document(DocumentCommand.Open, "Открыть сцену по пути", UiSymbol.Folder);
        _documents.Add(DocumentCommand.Save, CreateDocumentAction(DocumentCommand.Save, "Сохранить сцену", UiSymbol.Save, Gestures.Save) with
        {
            LabelKey = EditorUiResources.SaveScene,
            HintKey = EditorUiResources.SaveHint,
            DisabledHintKey = EditorUiResources.SaveDisabledHint
        });
        Document(DocumentCommand.SaveAs, "Сохранить сцену как", UiSymbol.Save, Gestures.SaveAs);
        Document(DocumentCommand.Close, "Закрыть сцену", UiSymbol.Close, EditorGestures.CloseDocument);
        Document(DocumentCommand.OpenProject, "Открыть проект по пути", UiSymbol.Folder);
        Document(DocumentCommand.CloseProject, "Закрыть проект", UiSymbol.Close);
        Document(DocumentCommand.OpenBuild, "Выбрать опубликованную сборку", UiSymbol.Folder);
        Document(DocumentCommand.ImportModel, "Импортировать модель", UiSymbol.File);
        Run = new("Запустить / продолжить", UiSymbol.Play, Command(simulation.RunSimulation,
            () => simulation.IsAvailable(EditorCommand.Start) || simulation.IsAvailable(EditorCommand.Play)),
            Description: "Запустить / продолжить симуляцию");
        Undo = new("Отменить изменение", UiSymbol.Undo, Command(draft.Undo, () => draft.CanUndo), Gestures.Undo);
        Redo = new("Повторить изменение", UiSymbol.Redo, Command(draft.Redo, () => draft.CanRedo), Gestures.Redo);
        RuntimeCommands = _runtime.ToDictionary(x => x.Key, x => x.Value.Command);
        DocumentCommands = _documents.ToDictionary(x => x.Key, x => x.Value.Command);
        MenuGroups = Array.AsReadOnly(CreateGroups(arguments.RequestClose, diagnostics));
        _simulation.AvailabilityChanged += QueueRefresh;
        try
        {
            _documentService.PropertyChanged += SourceChanged;
            try { _draft.PropertyChanged += SourceChanged; }
            catch { _documentService.PropertyChanged -= SourceChanged; throw; }
        }
        catch { _simulation.AvailabilityChanged -= QueueRefresh; throw; }

        void Runtime(EditorCommand code, string label, UiSymbol icon) =>
            _runtime.Add(code, new(label, icon, Command(() => simulation.Execute(code), () => simulation.IsAvailable(code))));
        void Document(DocumentCommand code, string label, UiSymbol icon, UiKeyGesture gesture = default) =>
            _documents.Add(code, CreateDocumentAction(code, label, icon, gesture));
        EditorUiAction CreateDocumentAction(DocumentCommand code, string label, UiSymbol icon, UiKeyGesture gesture) =>
            new(label, icon, Command(() => documents.Request(code), () => documents.IsAvailable(code)), gesture);
    }

    /// <summary>Current caption displayed in the window header.</summary>
    public string Caption => _caption;
    /// <summary>Full caption for accessibility and pointer hints.</summary>
    public string CaptionDescription => _captionDescription;
    /// <summary>Ordered menu declarations sharing commands with the header buttons.</summary>
    public IReadOnlyList<MenuGroup> MenuGroups { get; }
    /// <summary>Command shared by the Run button and the simulation menu.</summary>
    public IUiCommand RunCommand => Run.Command;
    /// <summary>Runtime commands keyed by action identity.</summary>
    public IReadOnlyDictionary<EditorCommand, IUiCommand> RuntimeCommands { get; }
    /// <summary>Document commands keyed by action identity.</summary>
    public IReadOnlyDictionary<DocumentCommand, IUiCommand> DocumentCommands { get; }

    /// <inheritdoc />
    public EditorUiAction Run { get; }
    /// <inheritdoc />
    public EditorUiAction Pause => _runtime[EditorCommand.Pause];
    /// <inheritdoc />
    public EditorUiAction Stop => _runtime[EditorCommand.Stop];
    /// <inheritdoc />
    public EditorUiAction Open => _documents[DocumentCommand.Open];
    /// <inheritdoc />
    public EditorUiAction Save => _documents[DocumentCommand.Save];
    /// <inheritdoc />
    public EditorUiAction Undo { get; }
    /// <inheritdoc />
    public EditorUiAction Redo { get; }
    /// <inheritdoc />
    public IUiCommand ApplyCommand { get; }

    private static Action<Action> CaptureOwnerContext()
    {
        var context = SynchronizationContext.Current;
        if (context == null || context.GetType() == typeof(SynchronizationContext))
            throw new InvalidOperationException("Provide EditorHeaderModelArguments.Post to queue work on the UI owner thread.");
        return action => context.Post(static state => ((Action)state!)(), action);
    }

    private void SourceChanged(object? sender, PropertyChangedEventArgs args) => QueueRefresh();

    private void QueueRefresh()
    {
        if (Interlocked.CompareExchange(ref _refreshState, Pending, Idle) != Idle) return;
        try { _post(Refresh); }
        catch
        {
            Interlocked.CompareExchange(ref _refreshState, Idle, Pending);
            throw;
        }
    }

    private void Refresh()
    {
        VerifyOwner();
        if (Interlocked.CompareExchange(ref _refreshState, Idle, Pending) != Pending) return;
        // A subscriber can dispose the model while handling a notification on the owner thread.
        for (var index = 0; index < _commands.Count && !IsDisposed; index++)
        {
            var (command, previous) = _commands[index];
            var available = command.CanExecute;
            if (IsDisposed) return;
            if (available == previous) continue;
            _commands[index] = (command, available);
            command.Refresh();
        }

        if (IsDisposed) return;
        var caption = _documentService.GetWindowCaption(_baseTitle);
        if (IsDisposed) return;
        SetProperty(ref _caption, caption, nameof(Caption));
        if (IsDisposed) return;
        var description = _documentService.GetWindowCaptionDescription(_baseTitle);
        if (IsDisposed) return;
        SetProperty(ref _captionDescription, description, nameof(CaptionDescription));
    }

    private void VerifyOwner()
    {
        if (Environment.CurrentManagedThreadId != _ownerThread)
            throw new InvalidOperationException("The editor header model requires its UI owner thread.");
    }

    /// <summary>Ends source observation on the owner thread and stops further refresh notifications.</summary>
    public void Dispose()
    {
        VerifyOwner();
        if (Interlocked.Exchange(ref _refreshState, Disposed) == Disposed) return;
        _simulation.AvailabilityChanged -= QueueRefresh;
        _documentService.PropertyChanged -= SourceChanged;
        _draft.PropertyChanged -= SourceChanged;
    }

    private MenuGroup[] CreateGroups(Action requestClose, IEditorDiagnosticsVisibility? diagnostics)
    {
        var viewActions = new List<MenuAction> { MenuAction.ToggleTheme("view.theme", "Сменить тему") };
        if (diagnostics != null)
            viewActions.Add(new("view.diagnostics", "Диагностика", Command(diagnostics.Toggle), UiSymbol.Info));
        viewActions.Add(MenuAction.SelectLanguage("view.language.ru", "Русский", "ru"));
        viewActions.Add(MenuAction.SelectLanguage("view.language.en", "English", "en"));
        return
        [
            new("file", "Файл",
            [
                File(DocumentCommand.New, EditorUiResources.NewScene),
                File(DocumentCommand.Open, EditorUiResources.OpenScene),
                File(DocumentCommand.Save),
                File(DocumentCommand.SaveAs, EditorUiResources.SaveSceneAs),
                File(DocumentCommand.Close, EditorUiResources.CloseScene),
                new("file.cancel", "Отменить операцию", Command(_documentService.Cancel, () => _documentService.CanCancel))
                    { TextKey = EditorUiResources.CancelFileOperation },
                new("file.exit", "Выход", Command(requestClose), UiSymbol.Close) { TextKey = EditorUiResources.Exit }
            ]) { LabelKey = EditorUiResources.File },
            new("edit", "Правка",
            [
                Undo.Menu("edit.undo"),
                Redo.Menu("edit.redo")
            ]),
            new("view", "Вид", viewActions) { LabelKey = EditorUiResources.View },
            new("project", "Проект",
            [
                File(DocumentCommand.OpenProject),
                File(DocumentCommand.CloseProject),
                File(DocumentCommand.ImportModel),
                Runtime(EditorCommand.Build),
                ..(_documentService.SupportsPublishedBuilds ? new[] { File(DocumentCommand.OpenBuild) } : []),
                Runtime(EditorCommand.Replace),
                Runtime(EditorCommand.Cancel)
            ]),
            new("simulation", "Симуляция",
            [
                Run.Menu("simulation.run"),
                Runtime(EditorCommand.Start),
                Runtime(EditorCommand.Pause),
                Runtime(EditorCommand.Step),
                Runtime(EditorCommand.Stop)
            ])
        ];

        MenuAction Runtime(EditorCommand command) => _runtime[command].Menu("runtime." + command);
        MenuAction File(DocumentCommand command, UiTextKey? key = null)
        {
            var action = _documents[command].Menu("document." + command);
            return key is { } text ? action with { TextKey = text } : action;
        }
    }

    private DelegateUiCommand Command(Action action, Func<bool>? available = null)
    {
        var command = new DelegateUiCommand(action, available);
        if (available != null) _commands.Add((command, command.CanExecute));
        return command;
    }

    /// <inheritdoc />
    public bool TryCancel()
    {
        if (_documentService.TryCancelDecision()) return true;

        if (!_draft.CanCancel) return false;
        _draft.Cancel();
        return true;
    }

    /// <inheritdoc />
    public bool DispatchDocumentShortcut(DocumentCommand command) =>
        _documentService.DispatchShortcut(command, promptForPath: true);

}
