using System.ComponentModel;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Input;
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
    internal IEditorViewModel RuntimeModel { get; }
    internal EditorUiAction Run { get; }
    internal EditorUiAction Pause { get; }
    internal EditorUiAction Stop { get; }
    internal EditorUiAction Open { get; }
    internal EditorUiAction Save { get; }
    internal EditorUiAction Undo { get; }
    internal EditorUiAction Redo { get; }
    internal event Action? ThemeToggleRequested;
    internal bool TryExecuteShortcut(UiInput input);
    internal bool DispatchDocumentShortcut(DocumentCommand command);
    internal bool TryApplyShortcut(UiInput input);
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
    private static readonly UiKeyGesture ApplyGesture = new(UiKey.Enter, Control: true);
    private static readonly UiKeyGesture RedoAlternateGesture = new(UiKey.Z, Control: true, Shift: true);
    private readonly IEditorDocumentViewModel _documentModel;
    private readonly IEditorInspectorViewModel _transformModel;
    private readonly string _baseTitle;
    private readonly List<DelegateUiCommand> _commands = [];
    private readonly Dictionary<EditorCommand, EditorUiAction> _runtime = [];
    private readonly Dictionary<DocumentCommand, EditorUiAction> _documents = [];
    private readonly EditorUiAction _run, _undo, _redo;
    private string _caption, _captionDescription;
    private readonly Action<Action> _post;
    private readonly int _ownerThread = Environment.CurrentManagedThreadId;
    private const int Idle = 0, Pending = 1, Disposed = 2;
    private int _refreshState;

    /// <summary>Creates a window model that borrows the Editor presentation services.</summary>
    public EditorHeaderViewModel(IEditorViewModel model, IEditorDocumentViewModel documents,
        IEditorInspectorViewModel transform, EditorHeaderModelArguments arguments, IEditorDiagnosticsViewModel? diagnostics = null)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(transform);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(arguments.Title);
        ArgumentNullException.ThrowIfNull(arguments.RequestClose);
        RuntimeModel = model;
        _documentModel = documents;
        _transformModel = transform;
        _baseTitle = arguments.Title;
        _caption = _documentModel.GetWindowCaption(_baseTitle);
        _captionDescription = _documentModel.GetWindowCaptionDescription(_baseTitle);
        _post = arguments.Post ?? CaptureOwnerContext();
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
        MenuGroups = Array.AsReadOnly(CreateGroups(arguments.RequestClose, diagnostics));
        RuntimeModel.PropertyChanged += SourceChanged;
        try
        {
            _documentModel.PropertyChanged += SourceChanged;
            try { _transformModel.PropertyChanged += SourceChanged; }
            catch { _documentModel.PropertyChanged -= SourceChanged; throw; }
        }
        catch { RuntimeModel.PropertyChanged -= SourceChanged; throw; }

        void Runtime(EditorCommand code, string label, UiSymbol icon, Func<bool> available) =>
            _runtime.Add(code, new(label, icon, Command(() => model.Execute(code), available)));
        void Document(DocumentCommand code, string label, UiSymbol icon, Func<bool> available, UiKeyGesture gesture = default) =>
            _documents.Add(code, new(label, icon, Command(() => documents.Request(code), available), gesture));
    }

    /// <summary>Current caption displayed in the window header.</summary>
    public string Caption => _caption;
    /// <summary>Full caption for accessibility and pointer hints.</summary>
    public string CaptionDescription => _captionDescription;
    /// <summary>Ordered menu declarations sharing commands with the header buttons.</summary>
    public IReadOnlyList<MenuGroup> MenuGroups { get; }
    /// <summary>Command shared by the Run button and the simulation menu.</summary>
    public IUiCommand RunCommand => _run.Command;
    /// <summary>Runtime commands keyed by action identity.</summary>
    public IReadOnlyDictionary<EditorCommand, IUiCommand> RuntimeCommands { get; }
    /// <summary>Document commands keyed by action identity.</summary>
    public IReadOnlyDictionary<DocumentCommand, IUiCommand> DocumentCommands { get; }

    internal IEditorViewModel RuntimeModel { get; }
    internal EditorUiAction Run => _run;
    internal EditorUiAction Pause => _runtime[EditorCommand.Pause];
    internal EditorUiAction Stop => _runtime[EditorCommand.Stop];
    internal EditorUiAction Open => _documents[DocumentCommand.Open];
    internal EditorUiAction Save => _documents[DocumentCommand.Save];
    internal EditorUiAction Undo => _undo;
    internal EditorUiAction Redo => _redo;

    internal event Action? ThemeToggleRequested;
    private void RequestThemeToggle() => ThemeToggleRequested?.Invoke();

    IEditorViewModel IEditorHeaderViewModel.RuntimeModel => RuntimeModel;
    EditorUiAction IEditorHeaderViewModel.Run => Run;
    EditorUiAction IEditorHeaderViewModel.Pause => Pause;
    EditorUiAction IEditorHeaderViewModel.Stop => Stop;
    EditorUiAction IEditorHeaderViewModel.Open => Open;
    EditorUiAction IEditorHeaderViewModel.Save => Save;
    EditorUiAction IEditorHeaderViewModel.Undo => Undo;
    EditorUiAction IEditorHeaderViewModel.Redo => Redo;
    event Action? IEditorHeaderViewModel.ThemeToggleRequested
    {
        add => ThemeToggleRequested += value;
        remove => ThemeToggleRequested -= value;
    }
    bool IEditorHeaderViewModel.TryExecuteShortcut(UiInput input) => TryExecuteShortcut(input);
    bool IEditorHeaderViewModel.DispatchDocumentShortcut(DocumentCommand command) => DispatchDocumentShortcut(command);
    bool IEditorHeaderViewModel.TryApplyShortcut(UiInput input) => TryApplyShortcut(input);

    private static Action<Action> CaptureOwnerContext()
    {
        var context = SynchronizationContext.Current;
        if (context == null || context.GetType() == typeof(SynchronizationContext))
            throw new InvalidOperationException("Provide EditorHeaderModelArguments.Post to queue work on the UI owner thread.");
        return action => context.Post(static state => ((Action)state!)(), action);
    }

    private void SourceChanged(object? sender, PropertyChangedEventArgs args)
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
        foreach (var command in _commands) command.Refresh();
        SetProperty(ref _caption, _documentModel.GetWindowCaption(_baseTitle), nameof(Caption));
        SetProperty(ref _captionDescription, _documentModel.GetWindowCaptionDescription(_baseTitle), nameof(CaptionDescription));
    }

    private void VerifyOwner()
    {
        if (Environment.CurrentManagedThreadId != _ownerThread)
            throw new InvalidOperationException("The editor header model requires its UI owner thread.");
    }

    /// <summary>Ends source observation on the owner thread and invalidates any queued refresh.</summary>
    public void Dispose()
    {
        VerifyOwner();
        if (Interlocked.Exchange(ref _refreshState, Disposed) == Disposed) return;
        RuntimeModel.PropertyChanged -= SourceChanged;
        _documentModel.PropertyChanged -= SourceChanged;
        _transformModel.PropertyChanged -= SourceChanged;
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
                ? [new("view.theme", "Сменить тему", Command(RequestThemeToggle), UiSymbol.Theme)]
                : [new("view.theme", "Сменить тему", Command(RequestThemeToggle), UiSymbol.Theme),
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

    internal bool TryExecuteShortcut(UiInput input)
    {
        if (input.Kind != InputKind.KeyDown) return false;
        if (input.Key == UiKey.Escape)
        {
            if (_documentModel.AwaitingDecision) { _documentModel.Choose(EditorDocumentCloseChoice.Cancel); return true; }
            if (_transformModel.CanCancel) { _transformModel.Cancel(); return true; }
        }
        if (EditorDocumentShortcuts.Find(input) is { } document)
            return DispatchDocumentShortcut(document);
        if (TryApplyShortcut(input)) return true;
        if (_undo.Shortcut.Matches(input)) { _undo.Command.Execute(); return true; }
        if (_redo.Shortcut.Matches(input with { Shift = false }) || RedoAlternateGesture.Matches(input))
        { _redo.Command.Execute(); return true; }
        return false;
    }

    internal bool DispatchDocumentShortcut(DocumentCommand command) =>
        EditorDocumentShortcuts.Dispatch(command, _documentModel, code => DocumentCommands[code].Execute());

    internal bool TryApplyShortcut(UiInput input)
    {
        if (!ApplyGesture.Matches(input with { Shift = false })) return false;
        _transformModel.Apply();
        return true;
    }
}
