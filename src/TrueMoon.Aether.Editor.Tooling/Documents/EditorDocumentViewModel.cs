using System.ComponentModel;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Tooling.Documents;
using TrueMoon.Aether.Tooling.Editing;
using TrueMoon.Aether.Tooling.Projects;
using TrueMoon.Argentis.Bindings;

namespace TrueMoon.Aether.Editor.Tooling.Documents;

/// <summary>Exposes the shared document interaction to the document view.</summary>
public sealed class EditorDocumentViewModel : ViewModel, IDisposable, IEditorDocumentViewModel
{
    private readonly bool _ownsService;
    private bool _disposed;

    /// <summary>Creates a standalone model over a borrowed command coordinator.</summary>
    public EditorDocumentViewModel(EditorDocumentCommands commands) : this(commands, null, null) { }

    internal EditorDocumentViewModel(EditorDocumentCommands commands, EditorScenePlayback? playback, EditorInspectorViewModel? inspector)
        : this(new EditorDocumentService(commands, playback, inspector?.Editing), ownsService: true) { }

    internal EditorDocumentViewModel(EditorDocumentService service, bool ownsService = false)
    {
        ArgumentNullException.ThrowIfNull(service);
        Service = service;
        _ownsService = ownsService;
        Service.PropertyChanged += ForwardChange;
    }

    internal EditorDocumentService Service { get; }

    public string PathDraft
    {
        get => Service.PathDraft;
        set => ActiveService.PathDraft = value;
    }

    public string ProjectPathDraft
    {
        get => Service.ProjectPathDraft;
        set => ActiveService.ProjectPathDraft = value;
    }

    public string RequestedPath
    {
        get => Service.RequestedPath;
        set => ActiveService.RequestedPath = value;
    }

    public string SavePathDraft
    {
        get => Service.SavePathDraft;
        set => ActiveService.SavePathDraft = value;
    }

    public string PathInputLabel => Service.PathInputLabel;
    public string PathHint => Service.PathHint;
    public string ProjectName => Service.ProjectName;
    public string Title => Service.Title;
    public string ScenesRoot => Service.ScenesRoot;
    public string ErrorText => Service.ErrorText;
    public string PathPromptText => Service.PathPromptText;
    public string DecisionText => Service.DecisionText;
    public bool SupportsPublishedBuilds => Service.SupportsPublishedBuilds;
    public bool CanOpenBuild => Service.CanOpenBuild;
    public bool CanImportModel => Service.CanImportModel;
    public bool ProjectSwitchEnabled => Service.ProjectSwitchEnabled;
    public bool CanOpenProject => Service.CanOpenProject;
    public bool CanCloseProject => Service.CanCloseProject;
    public bool IsPathPromptOpen => Service.IsPathPromptOpen;
    public bool IsToolsVisible => Service.IsToolsVisible;
    public bool CanConfirmPath => Service.CanConfirmPath;
    public bool CanDismissTools => Service.CanDismissTools;
    public bool AwaitingDecision => Service.AwaitingDecision;
    public bool NeedsSavePath => Service.NeedsSavePath;
    public bool CanEditPath => Service.CanEditPath;
    public bool CanNew => Service.CanNew;
    public bool CanOpen => Service.CanOpen;
    public bool CanSave => Service.CanSave;
    public bool CanSaveAs => Service.CanSaveAs;
    public bool CanClose => Service.CanClose;
    public bool CanCancel => Service.CanCancel;
    public bool IsBusy => Service.IsBusy;
    public bool BlocksRuntime => Service.BlocksRuntime;
    public string? ActiveBuildId => Service.ActiveBuildId;
    public ProjectSession? Project => Service.Project;
    public SceneDocumentState? Document => Service.Document;
    public DocumentCommand? PathRequest => Service.PathRequest;
    public DocumentCommand? Operation => Service.Operation;
    public GameEditorOperation RuntimeOperation => Service.RuntimeOperation;

    public string GetWindowCaption(string baseTitle) => Service.GetWindowCaption(baseTitle);
    public string GetWindowCaptionDescription(string baseTitle) => Service.GetWindowCaptionDescription(baseTitle);

    public void Refresh() => ActiveService.Refresh();
    public void Request(DocumentCommand command) => ActiveService.Request(command);
    public void ConfirmPath() => ActiveService.ConfirmPath();
    public void CancelPath() => ActiveService.CancelPath();
    public void Execute(DocumentCommand command) => ActiveService.Execute(command);
    public void Choose(DocumentCloseChoice choice) => ActiveService.Choose(choice);
    public void Cancel() => ActiveService.Cancel();

    void IEditorDocumentViewModel.Choose(EditorDocumentCloseChoice choice)
    {
        if (!Enum.IsDefined(choice)) throw new ArgumentOutOfRangeException(nameof(choice));
        Choose(Enum.Parse<DocumentCloseChoice>(choice.ToString()));
    }

    private EditorDocumentService ActiveService
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return Service;
        }
    }

    private void ForwardChange(object? sender, PropertyChangedEventArgs args)
    {
        if (!_disposed) OnPropertyChanged(args.PropertyName);
    }

    /// <summary>Disconnects the model from the shared service.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Service.PropertyChanged -= ForwardChange;
        ClearPropertyChangedSubscribers();
        if (_ownsService) Service.Dispose();
    }
}
