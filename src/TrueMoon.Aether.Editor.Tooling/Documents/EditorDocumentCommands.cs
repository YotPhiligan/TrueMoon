using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Scenes;
using TrueMoon.Aether.Tooling.Documents;
using TrueMoon.Aether.Tooling.Editing;
using TrueMoon.Aether.Tooling.Importing;
using TrueMoon.Aether.Tooling.Projects;
using TrueMoon.Aether.Tooling.Scenes.Authoring;

namespace TrueMoon.Aether.Editor.Tooling.Documents;

[Flags]
internal enum AssetDraftKind { None = 0, Material = 1, Texture = 2, Mesh = 4 }

/// <summary>Serializes document actions and user decisions, without holding controls or owning project sessions.</summary>
/// <remarks>The App owns this service. Window close calls RequestExitAsync; terminal shutdown calls StopAsync.
/// Snapshot refresh belongs to the UI owner. Recoverable errors veto close and remain available through Read.</remarks>
public sealed class EditorDocumentCommands : IDisposable, IAsyncDisposable
{
    private readonly Lock _gate = new();
    private readonly EditorProjects _projects;
    private readonly Func<bool> _canTransition;
    private readonly Func<bool>? _canReimportWhilePlaying;
    private readonly Func<Task> _stopRuntime;
    private readonly Func<Task> _stopPreview;
    private readonly CancellationToken _lifetime;
    private readonly Action<ProjectSession?>? _selectProject;
    private ProjectSession? _boundProject;
    private (ProjectSession Project, IReadOnlyList<ProjectModelCatalogItem> Items)? _modelCatalog;
    private ProjectSession? _assetDraftProject;
    private AssetDraftKind _assetDrafts;
    internal const string MaterialDraftWarning = "Сохраните или отмените правку материала.";
    internal const string TextureDraftWarning = "Сохраните или отмените правку текстуры.";
    internal const string MeshDraftWarning = "Сохраните или отмените правку меша.";
    private bool _projectReady = true;
    private Task _pending = Task.CompletedTask;
    private Task<bool>? _exit;
    private CancellationTokenSource? _cancellation;
    private TaskCompletionSource<(DocumentCloseChoice Choice, string? Path)>? _decision;
    private DocumentCommand _operation;
    private GameEditorOperation _runtimeOperation;
    private Exception? _error;
    private long _attemptId;
    private Exception? _cancellationError;
    private bool _busy, _exiting;
    private volatile bool _closed;
    private bool? _presentedSceneEditAdmission;

    internal event Action? SceneEditAdmissionChanged;

    /// <summary>Creates an initially idle coordinator borrowing project and runtime boundaries.</summary>
    /// <param name="projects">App-owned active project service.</param>
    /// <param name="canTransition">True only while runtime/compiler command work is stopped and idle.</param>
    /// <param name="stopRuntime">Closes runtime command admission and drains work before successful exit.</param>
    /// <param name="lifetime">Application cancellation.</param>
    /// <param name="stopPreview">Optional borrowed preview fence/drain before document replacement, close and exit.</param>
    public EditorDocumentCommands(EditorProjects projects, Func<bool> canTransition, Func<Task> stopRuntime,
        CancellationToken lifetime = default, Func<Task>? stopPreview = null)
        : this(projects, canTransition, stopRuntime, lifetime, stopPreview, null) { }

    /// <summary>Creates shared project/document admission with an explicit runtime context binding.</summary>
    /// <param name="projects">Borrowed project owner.</param><param name="canTransition">Fresh idle-runtime admission.</param>
    /// <param name="stopRuntime">Terminal runtime command drain.</param><param name="lifetime">App cancellation.</param>
    /// <param name="stopPreview">Reusable preview fence/drain.</param>
    /// <param name="selectProject">Binds or clears the actual committed project's build identity before admission reopens.</param>
    public EditorDocumentCommands(EditorProjects projects, Func<bool> canTransition, Func<Task> stopRuntime,
        CancellationToken lifetime, Func<Task>? stopPreview, Action<ProjectSession?>? selectProject)
        : this(projects, canTransition, stopRuntime, lifetime, stopPreview, selectProject, null) { }

    internal EditorDocumentCommands(EditorProjects projects, Func<bool> canTransition, Func<Task> stopRuntime,
        CancellationToken lifetime, Func<Task>? stopPreview, Action<ProjectSession?>? selectProject, Func<bool>? canReimportWhilePlaying)
    {
        ArgumentNullException.ThrowIfNull(projects); ArgumentNullException.ThrowIfNull(canTransition); ArgumentNullException.ThrowIfNull(stopRuntime);
        _projects = projects; _canTransition = canTransition; _stopRuntime = stopRuntime; _lifetime = lifetime;
        _stopPreview = stopPreview ?? (() => Task.CompletedTask);
        _selectProject = selectProject; _boundProject = projects.Active;
        _canReimportWhilePlaying = canReimportWhilePlaying;
    }

    /// <summary>Gets actual completion of the last accepted UI action, including a pending decision.</summary>
    public Task Pending { get { lock (_gate) return _exiting ? _exit! : _pending; } }

    /// <summary>Reads current operation, document and error state without raising UI notifications.</summary>
    /// <returns>An immutable observation; previously returned document snapshots remain valid.</returns>
    public EditorDocumentCommandState Read()
    {
        lock (_gate)
        {
            var project = _projects.Active;
            return new(_operation, _busy, _decision != null, _exiting, _closed, project?.Documents?.Read(),
                project?.Project.ScenesDirectory, _error, !_closed && BindingReady && _canTransition())
                { AttemptId = _attemptId, Project = project, ProjectReady = BindingReady, ProjectSwitchEnabled = _selectProject != null, RuntimeOperation = _runtimeOperation,
                    ModelCatalog = _modelCatalog is { } catalog && ReferenceEquals(catalog.Project, project) ? catalog.Items : null };
        }
    }

    /// <summary>Notifies UI observers on the presentation owner when structural edits become available or blocked.</summary>
    internal void PublishSceneEditAdmission()
    {
        var available = Read().CanEditScene;
        if (_presentedSceneEditAdmission == available) return;
        _presentedSceneEditAdmission = available;
        SceneEditAdmissionChanged?.Invoke();
    }

    /// <summary>Checks the same admission rules used by Execute.</summary>
    /// <param name="command">Requested action.</param><returns>Whether it can start now.</returns>
    public bool CanExecute(DocumentCommand command)
    {
        Validate(command);
        lock (_gate) return Available(command);
    }

    private bool Available(DocumentCommand command)
    {
        if (_closed || _busy || _exiting || _lifetime.IsCancellationRequested) return false;
        if (!_canTransition() && (command != DocumentCommand.ReimportModel || _canReimportWhilePlaying?.Invoke() != true)) return false;
        if (command is DocumentCommand.OpenProject or DocumentCommand.CloseProject)
            return ActiveDrafts == AssetDraftKind.None && _selectProject != null && (command == DocumentCommand.OpenProject ? _projects.CanSelect : _projects.CanClose) &&
                _projects.Active?.Documents?.Read().Operation is null or DocumentOperation.None;
        if (!BindingReady) return false;
        var session = _projects.Active?.Documents;
        var document = session?.Read();
        if (document == null || document.IsClosed || document.Operation != DocumentOperation.None) return false;
        switch (command)
        {
            case DocumentCommand.ReadMaterialCatalog:
                return session!.HasMaterialCatalog && !ActiveDrafts.HasFlag(AssetDraftKind.Material);
            case DocumentCommand.WriteMaterial:
                return session!.HasMaterialCatalog;
            case DocumentCommand.ReadTextureCatalog:
                return session!.HasTextureCatalog && !ActiveDrafts.HasFlag(AssetDraftKind.Texture);
            case DocumentCommand.RenameTexture:
                return session!.HasTextureCatalog;
            case DocumentCommand.ImportTexture:
            case DocumentCommand.ReplaceTextureSource:
                return session!.CanEditTextureCatalog;
            case DocumentCommand.ReadMeshCatalog:
                return session!.HasMeshCatalog && !ActiveDrafts.HasFlag(AssetDraftKind.Mesh);
            case DocumentCommand.RenameMesh:
                return session!.HasMeshCatalog;
            case DocumentCommand.ReadMeshSource:
            case DocumentCommand.CreateMesh:
            case DocumentCommand.ReplaceMeshGeometry:
                return session!.CanEditMeshCatalog;
        }
        if (command is DocumentCommand.ReadModelCatalog or DocumentCommand.SelectModel or DocumentCommand.PlaceModel)
            return session!.HasModelCatalog && (command == DocumentCommand.ReadModelCatalog || document.Content != null);
        if (command == DocumentCommand.ImportModel)
            return session!.CanImportModel;
        if (command == DocumentCommand.ReimportModel)
            return session!.ReadModelImports(document.OpeningId).Any(model => model.CanReimport);
        return command is DocumentCommand.New or DocumentCommand.Open ||
            document.Content != null && command is DocumentCommand.Save or DocumentCommand.SaveAs or DocumentCommand.Close;
    }

    /// <summary>Starts one action; unavailable/concurrent actions leave state untouched.</summary>
    /// <param name="command">Document or project action.</param><param name="path">Source or destination path for the selected action.</param>
    /// <returns>True when accepted. Observe Pending and Read for completion/errors.</returns>
    public bool Execute(DocumentCommand command, string path = "")
        => Execute(command, path, null);

    internal bool ReimportModel(EditorModelReimportAction action) => Execute(DocumentCommand.ReimportModel, "", action);
    internal bool SelectModel(EditorProjectModelRow row) => Execute(DocumentCommand.SelectModel, "", null, row);
    internal bool PlaceModel(EditorProjectModelRow row) => Execute(DocumentCommand.PlaceModel, "", null, row);
    internal bool ImportModel(string path, ProjectSession project) => Execute(DocumentCommand.ImportModel, path, null, importTarget: project);

    private AssetDraftKind ActiveDrafts => ReferenceEquals(_assetDraftProject, _projects.Active) ? _assetDrafts : AssetDraftKind.None;

    internal bool SetAssetDraft(ProjectSession project, AssetDraftKind kind, bool dirty)
    {
        lock (_gate)
        {
            if (dirty)
            {
                var command = kind switch
                {
                    AssetDraftKind.Material => DocumentCommand.WriteMaterial,
                    AssetDraftKind.Texture => DocumentCommand.RenameTexture,
                    AssetDraftKind.Mesh => DocumentCommand.RenameMesh,
                    _ => throw new ArgumentOutOfRangeException(nameof(kind))
                };
                if (!ReferenceEquals(project, _projects.Active) || !Available(command)) return false;
                if (!ReferenceEquals(project, _assetDraftProject))
                {
                    _assetDraftProject = project;
                    _assetDrafts = AssetDraftKind.None;
                }
                _assetDrafts |= kind;
            }
            else if (ReferenceEquals(_assetDraftProject, project))
            {
                _assetDrafts &= ~kind;
                if (_assetDrafts == AssetDraftKind.None) _assetDraftProject = null;
                if (_error is AssetDraftException) _error = DraftError(ActiveDrafts);
            }
            return true;
        }
    }

    private static Exception? DraftError(AssetDraftKind drafts) => drafts switch
    {
        AssetDraftKind.None => null,
        AssetDraftKind.Material => new AssetDraftException(MaterialDraftWarning),
        AssetDraftKind.Texture => new AssetDraftException(TextureDraftWarning),
        AssetDraftKind.Mesh => new AssetDraftException(MeshDraftWarning),
        _ => new AssetDraftException("Сохраните или отмените правки ресурсов проекта.")
    };

    private static bool IsAssetCatalogCommand(DocumentCommand command) =>
        command is DocumentCommand.ReadMaterialCatalog or DocumentCommand.WriteMaterial or
            DocumentCommand.ReadTextureCatalog or DocumentCommand.ImportTexture or DocumentCommand.ReplaceTextureSource or DocumentCommand.RenameTexture or
            DocumentCommand.ReadMeshCatalog or DocumentCommand.ReadMeshSource or DocumentCommand.CreateMesh or DocumentCommand.ReplaceMeshGeometry or DocumentCommand.RenameMesh;

    internal Task<ProjectMaterialCatalogSnapshot> ReadMaterialCatalogAsync(ProjectSession project) =>
        RunAssetCatalogAsync(project, DocumentCommand.ReadMaterialCatalog, static (document, token) => document.ReadMaterialCatalogAsync(token));

    internal Task<ProjectMaterialCatalogSnapshot> WriteMaterialAsync(ProjectSession project, ProjectMaterialCatalogSnapshot expected,
        ProjectMaterial material) =>
        RunAssetCatalogAsync(project, DocumentCommand.WriteMaterial, (document, token) => document.WriteMaterialAsync(expected, material, token));

    internal Task<ProjectTextureCatalogSnapshot> ReadTextureCatalogAsync(ProjectSession project) =>
        RunAssetCatalogAsync(project, DocumentCommand.ReadTextureCatalog, static (document, token) => document.Textures.ReadAsync(token));

    internal Task<ProjectTextureCatalogSnapshot> ImportTextureAsync(ProjectSession project, ProjectTextureCatalogSnapshot expected,
        string name, string path) =>
        RunAssetCatalogAsync(project, DocumentCommand.ImportTexture, (document, token) => document.Textures.ImportAsync(expected, name, path, token));

    internal Task<ProjectTextureCatalogSnapshot> ReplaceTextureSourceAsync(ProjectSession project, ProjectTextureCatalogSnapshot expected,
        Guid id, string path) =>
        RunAssetCatalogAsync(project, DocumentCommand.ReplaceTextureSource, (document, token) => document.Textures.ReplaceSourceAsync(expected, id, path, token));

    internal Task<ProjectTextureCatalogSnapshot> RenameTextureAsync(ProjectSession project, ProjectTextureCatalogSnapshot expected,
        Guid id, string name) =>
        RunAssetCatalogAsync(project, DocumentCommand.RenameTexture, (document, token) => document.Textures.RenameAsync(expected, id, name, token));

    internal Task<ProjectMeshCatalogSnapshot> ReadMeshCatalogAsync(ProjectSession project) =>
        RunAssetCatalogAsync(project, DocumentCommand.ReadMeshCatalog, static (document, token) => document.Meshes.ReadAsync(token));

    internal Task<IReadOnlyList<ProjectModelCatalogItem>> ReadMeshSourcesAsync(ProjectSession project) =>
        RunAssetCatalogAsync(project, DocumentCommand.ReadMeshSource, static (document, token) => document.Meshes.ReadSourcesAsync(token));

    internal Task<IReadOnlyList<ProjectMeshGeometryChoice>> ReadMeshSourceAsync(ProjectSession project, Guid sourceId) =>
        RunAssetCatalogAsync(project, DocumentCommand.ReadMeshSource, (document, token) => document.Meshes.ReadSourceAsync(sourceId, token));

    internal Task<ProjectMeshCatalogSnapshot> CreateMeshAsync(ProjectSession project, ProjectMeshCatalogSnapshot expected,
        MeshSourceChoice source, string name) =>
        RunAssetCatalogAsync(project, DocumentCommand.CreateMesh, (document, token) => document.Meshes.CreateAsync(expected, source, name, token));

    internal Task<ProjectMeshCatalogSnapshot> ReplaceMeshGeometryAsync(ProjectSession project, ProjectMeshCatalogSnapshot expected,
        Guid id, MeshSourceChoice source) =>
        RunAssetCatalogAsync(project, DocumentCommand.ReplaceMeshGeometry, (document, token) => document.Meshes.ReplaceGeometryAsync(expected, id, source, token));

    internal Task<ProjectMeshCatalogSnapshot> RenameMeshAsync(ProjectSession project, ProjectMeshCatalogSnapshot expected,
        Guid id, string name) =>
        RunAssetCatalogAsync(project, DocumentCommand.RenameMesh, (document, token) => document.Meshes.RenameAsync(expected, id, name, token));

    private Task<T> RunAssetCatalogAsync<T>(ProjectSession project, DocumentCommand command,
        Func<SceneDocumentSession, CancellationToken, Task<T>> action) where T : class
    {
        TaskCompletionSource drain;
        TaskCompletionSource<T> result;
        CancellationTokenSource cancellation;
        SceneDocumentSession document;
        lock (_gate)
        {
            if (!ReferenceEquals(project, _projects.Active) || !Available(command))
                return Task.FromException<T>(new InvalidOperationException("Операция с каталогом ресурсов сейчас недоступна."));
            document = project.Documents!;
            cancellation = CancellationTokenSource.CreateLinkedTokenSource(_lifetime);
            drain = new(TaskCreationOptions.RunContinuationsAsynchronously);
            result = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _cancellation = cancellation;
            _pending = drain.Task;
            _busy = true;
            _operation = command;
            _cancellationError = null;
        }
        _ = Task.Run(async () =>
        {
            T? snapshot = null;
            Exception? failure = null;
            try
            {
                cancellation.Token.ThrowIfCancellationRequested();
                snapshot = await action(document, cancellation.Token).ConfigureAwait(false);
            }
            catch (Exception error) { failure = error; }
            lock (_gate)
            {
                failure = Combine(failure, _cancellationError);
                _cancellationError = null;
                _cancellation = null;
                cancellation.Dispose();
                if (!_exiting) { _busy = false; _operation = DocumentCommand.None; }
                if (snapshot != null) result.SetResult(snapshot);
                else if (failure is OperationCanceledException cancelled) result.SetCanceled(cancelled.CancellationToken);
                else result.SetException(failure!);
                drain.SetResult();
            }
        });
        return result.Task;
    }

    private bool Execute(DocumentCommand command, string path, EditorModelReimportAction? reimport,
        EditorProjectModelRow? catalogChoice = null, ProjectSession? importTarget = null)
    {
        Validate(command); ArgumentNullException.ThrowIfNull(path);
        if (IsAssetCatalogCommand(command)) return false;
        TaskCompletionSource completion; CancellationTokenSource cancellation; SceneDocumentSession? document;
        ProjectSession? owner;
        SceneDocument? placementDocument = null;
        lock (_gate)
        {
            if (!Available(command)) return false;
            owner = _projects.Active;
            if (importTarget != null && !ReferenceEquals(importTarget, owner)) return false;
            document = owner?.Documents;
            if (command == DocumentCommand.ReimportModel && (reimport == null || document == null ||
                document.Read().OpeningId != reimport.OpeningId || !document.ReadModelImports(reimport.OpeningId).Any(model =>
                    model.CanReimport && model.SourceId == reimport.SourceId && model.Generation == reimport.Generation))) return false;
            if (command == DocumentCommand.SelectModel && (catalogChoice == null || document == null ||
                document.Read().OpeningId != catalogChoice.OpeningId || document.ReadModelImports(catalogChoice.OpeningId)
                    .Any(item => item.SourceId == catalogChoice.SourceId) != catalogChoice.Selected)) return false;
            if (command == DocumentCommand.PlaceModel)
            {
                var state = document?.Read();
                if (catalogChoice?.SelectedGeneration is not { } generation || state?.OpeningId != catalogChoice.OpeningId ||
                    state.Content?.Document is not { } expected || !document!.ReadModelImports(state.OpeningId)
                        .Any(item => item.SourceId == catalogChoice.SourceId && item.Generation == generation)) return false;
                placementDocument = expected;
            }
            cancellation = CancellationTokenSource.CreateLinkedTokenSource(_lifetime);
            completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _cancellation = cancellation; _pending = completion.Task; _busy = true; _operation = command; _cancellationError = null;
            ClearErrorForNewAttempt();
        }
        _ = Task.Run(async () =>
        {
            Exception? failure = null;
            try
            {
                var token = cancellation.Token; token.ThrowIfCancellationRequested();
                if (command is DocumentCommand.OpenProject or DocumentCommand.CloseProject)
                {
                    var previous = _projects.Active;
                    Exception? transitionFailure = null;
                    try
                    {
                        if (command == DocumentCommand.OpenProject)
                            await _projects.SwitchAsync(path, prepare, token).ConfigureAwait(false);
                        else
                        {
                            var decision = await prepare(token).ConfigureAwait(false);
                            await _projects.CloseAsync(decision.Choice, decision.Path, token).ConfigureAwait(false);
                        }
                    }
                    catch (Exception error) { transitionFailure = error; throw; }
                    finally
                    {
                        if (!ReferenceEquals(previous, _projects.Active) || !BindingReady)
                        {
                            lock (_gate) _projectReady = false;
                            try
                            {
                                var actual = _projects.Active; _selectProject!(actual);
                                lock (_gate)
                                {
                                    if (!ReferenceEquals(previous, actual)) _modelCatalog = null;
                                    _boundProject = actual; _projectReady = true;
                                }
                            }
                            catch (Exception binding) when (transitionFailure != null) { throw new AggregateException(transitionFailure, binding); }
                        }
                    }
                    return;

                    async Task<(DocumentCloseChoice Choice, string? Path)> prepare(CancellationToken preparing)
                    {
                        var decision = document?.Read().IsDirty == true ? await DecideAsync(preparing).ConfigureAwait(false) : (DocumentCloseChoice.Discard, (string?)null);
                        if (decision.Item1 == DocumentCloseChoice.Cancel) throw new OperationCanceledException(preparing);
                        preparing.ThrowIfCancellationRequested();
                        await _stopPreview().ConfigureAwait(false);
                        preparing.ThrowIfCancellationRequested();
                        return decision;
                    }
                }
                if (document == null) throw new InvalidOperationException("No project document session is available.");
                var choice = DocumentCloseChoice.Cancel; string? saveAs = null;
                if (command is DocumentCommand.New or DocumentCommand.Open or DocumentCommand.Close && document.Read().IsDirty)
                    (choice, saveAs) = await DecideAsync(token).ConfigureAwait(false);
                if (choice == DocumentCloseChoice.Cancel && document.Read().IsDirty &&
                    command is DocumentCommand.New or DocumentCommand.Open or DocumentCommand.Close) return;
                if (command is DocumentCommand.New or DocumentCommand.Open or DocumentCommand.Close)
                    await _stopPreview().ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                switch (command)
                {
                    case DocumentCommand.New:
                        await document.NewAsync(new(new(Guid.NewGuid()), 0, [], [], []), choice, saveAs, token).ConfigureAwait(false); break;
                    case DocumentCommand.Open: await document.LoadAsync(path, choice, saveAs, token).ConfigureAwait(false); break;
                    case DocumentCommand.Save:
                        if (document.Read().Path == null) await document.SaveAsAsync(path, token).ConfigureAwait(false);
                        else await document.SaveAsync(token).ConfigureAwait(false);
                        break;
                    case DocumentCommand.SaveAs: await document.SaveAsAsync(path, token).ConfigureAwait(false); break;
                    case DocumentCommand.Close: await document.CloseAsync(choice, saveAs, token).ConfigureAwait(false); break;
                    case DocumentCommand.ReimportModel:
                        await document.ReimportModelAsync(reimport!.OpeningId, reimport.SourceId, reimport.Generation, token).ConfigureAwait(false); break;
                    case DocumentCommand.ImportModel:
                    case DocumentCommand.ReadModelCatalog:
                        var catalogToken = token;
                        if (command == DocumentCommand.ImportModel)
                        {
                            await document.ImportModelAsync(path, token).ConfigureAwait(false);
                            catalogToken = CancellationToken.None; // Refresh the committed entry even if cancel arrived after registration.
                        }
                        var catalog = await document.ReadModelCatalogAsync(catalogToken).ConfigureAwait(false);
                        lock (_gate)
                        {
                            catalogToken.ThrowIfCancellationRequested();
                            if (ReferenceEquals(_projects.Active, owner)) _modelCatalog = (owner!, catalog);
                        }
                        break;
                    case DocumentCommand.SelectModel:
                        await document.SetCatalogModelSelectedAsync(catalogChoice!.OpeningId, catalogChoice.SourceId, !catalogChoice.Selected, token).ConfigureAwait(false);
                        break;
                    case DocumentCommand.PlaceModel:
                        var placement = document.PlaceSelectedModel(placementDocument!, catalogChoice!.OpeningId,
                            catalogChoice.SourceId, catalogChoice.SelectedGeneration!.Value, token);
                        if (!placement.Succeeded) throw new InvalidOperationException($"{placement.Error}: {placement.Message}");
                        break;
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { failure = error; }
            finally
            {
                lock (_gate)
                {
                    _decision = null; _cancellation = null; cancellation.Dispose(); _error = Combine(failure, _cancellationError); _cancellationError = null;
                    if (!_exiting) { _busy = false; _operation = DocumentCommand.None; }
                }
                completion.TrySetResult();
            }
        });
        return true;
    }

    // Runtime preparation and controls use the same gate and tracked completion as file/edit/exit operations.
    // Starting a game or building from Edit mode requires idle runtime admission.
    internal Task RunRuntimeAsync(GameEditorOperation operation, bool entering,
        Func<ProjectSession, SceneAuthoringState, Guid, CancellationToken, Task> action, CancellationToken caller)
    {
        ProjectSession project; SceneAuthoringState content; Guid opening; TaskCompletionSource completion; CancellationTokenSource cancellation;
        var result = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            caller.ThrowIfCancellationRequested();
            if (_closed || _exiting || _busy || !BindingReady || _lifetime.IsCancellationRequested || entering && !_canTransition())
                throw new InvalidOperationException("Finish the current project/document/runtime operation first.");
            project = _projects.Active ?? throw new InvalidOperationException("Open a project first.");
            var state = project.Documents?.Read();
            if (state == null || state.IsClosed || state.Operation != DocumentOperation.None || state.Content == null)
                throw new InvalidOperationException("Open an idle scene document first.");
            content = state.Content;
            opening = state.OpeningId;
            cancellation = CancellationTokenSource.CreateLinkedTokenSource(caller, _lifetime);
            completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _pending = completion.Task; _cancellation = cancellation; _busy = true; _operation = DocumentCommand.None;
            _runtimeOperation = operation; _cancellationError = null;
            ClearErrorForNewAttempt();
        }
        _ = Task.Run(async () =>
        {
            Exception? failure = null;
            try { cancellation.Token.ThrowIfCancellationRequested(); await action(project, content, opening, cancellation.Token).ConfigureAwait(false); }
            catch (Exception error) { failure = error; }
            lock (_gate)
            {
                _error = Combine(failure is OperationCanceledException ? null : failure, _cancellationError);
                _cancellationError = null; _cancellation = null; cancellation.Dispose();
                _runtimeOperation = GameEditorOperation.Idle;
                if (!_exiting) { _busy = false; _operation = DocumentCommand.None; }
            }
            // Exit awaits a drain barrier, just as it does for normal document commands; the operation caller owns its failure.
            completion.TrySetResult();
            if (failure is OperationCanceledException cancelled) result.TrySetCanceled(cancelled.CancellationToken);
            else if (failure != null) result.TrySetException(failure); else result.TrySetResult();
        });
        return result.Task;
    }

    internal Task RunCapturedRuntime(ProjectSession project, SceneAuthoringState content, Guid openingId,
        Func<CancellationToken, Task> start, CancellationToken token)
    {
        lock (_gate)
        {
            token.ThrowIfCancellationRequested();
            if (_closed || _exiting || !BindingReady || !ReferenceEquals(_projects.Active, project))
                throw new OperationCanceledException("Project startup was superseded.", token);
            return project.Documents!.RunCapturedAsync(content, start, token, openingId);
        }
    }

    /// <summary>Commits a Transform gesture through the active document under the same admission gate as file transitions.</summary>
    /// <param name="expected">Exact captured document; a replaced document cannot receive an old draft.</param>
    /// <param name="batch">Engine operation and expected revision.</param><returns>Engine receipt.</returns>
    public SceneAuthoringResult Apply(SceneDocument expected, TransformEditBatch batch)
    { ArgumentNullException.ThrowIfNull(batch); return Edit(expected, document => document.Apply(batch, _lifetime)); }
    /// <summary>Changes scene parents under the same admission and document-identity gate as all edits.</summary>
    /// <param name="expected">Captured document identity.</param><param name="batch">Revision and atomic changes.</param><returns>Engine receipt.</returns>
    public SceneAuthoringResult Reparent(SceneDocument expected, ReparentBatch batch)
    { ArgumentNullException.ThrowIfNull(batch); return Edit(expected, document => document.Reparent(batch, _lifetime)); }
    /// <summary>Edits components under the shared admission and exact-document identity gate.</summary>
    /// <param name="expected">Captured document instance.</param><param name="batch">Atomic component edits.</param>
    /// <returns>The engine receipt.</returns>
    public SceneAuthoringResult EditComponents(SceneDocument expected, ComponentEditBatch batch)
    { ArgumentNullException.ThrowIfNull(batch); return Edit(expected, document => document.EditComponents(batch, _lifetime)); }
    internal SceneAuthoringResult EditRenderComponents(SceneDocument expected, SceneRenderAssets assets, ComponentEditBatch batch,
        Guid openingId, ProjectSession? capturedProject)
        => Edit(expected, document => document.EditRenderComponents(assets, batch, _lifetime), openingId, capturedProject);
    /// <summary>Edits name/placement metadata under the existing document/runtime/IO admission gate.</summary>
    /// <param name="expected">Exact captured document.</param><param name="batch">Atomic metadata request.</param><returns>Engine receipt.</returns>
    public SceneAuthoringResult EditHierarchy(SceneDocument expected, HierarchyEditBatch batch)
    { ArgumentNullException.ThrowIfNull(batch); return Edit(expected, document => document.EditHierarchy(batch, _lifetime)); }
    /// <summary>Changes scene instances under the existing document/runtime/IO gate and shared history.</summary>
    /// <param name="expected">Exact captured document.</param><param name="batch">Frozen entity request.</param><returns>Engine receipt.</returns>
    public SceneAuthoringResult EditEntities(SceneDocument expected, EntityEditBatch batch)
    { ArgumentNullException.ThrowIfNull(batch); return Edit(expected, document => document.EditEntities(batch, _lifetime)); }
    /// <summary>Uses the active document's shared history.</summary>
    /// <param name="expected">Exact captured document.</param><param name="operation">Engine identity/revision.</param><returns>Engine receipt.</returns>
    public SceneAuthoringResult Undo(SceneDocument expected, AuthoringOperation operation)
    { ArgumentNullException.ThrowIfNull(operation); return Edit(expected, document => document.Undo(operation, _lifetime)); }
    /// <summary>Uses the active document's shared redo branch.</summary>
    /// <param name="expected">Exact captured document.</param><param name="operation">Engine identity/revision.</param><returns>Engine receipt.</returns>
    public SceneAuthoringResult Redo(SceneDocument expected, AuthoringOperation operation)
    { ArgumentNullException.ThrowIfNull(operation); return Edit(expected, document => document.Redo(operation, _lifetime)); }
    private SceneAuthoringResult Edit(SceneDocument expected, Func<SceneDocumentSession, SceneAuthoringResult> action,
        Guid? openingId = null, ProjectSession? capturedProject = null)
    {
        ArgumentNullException.ThrowIfNull(expected);
        lock (_gate)
        {
            if (!Available(DocumentCommand.Save)) throw new InvalidOperationException("Finish the current document/runtime transition before editing.");
            var document = _projects.Active!.Documents!;
            if ((capturedProject != null && !ReferenceEquals(capturedProject, _projects.Active)) ||
                (openingId is { } capturedOpening && document.Read().OpeningId != capturedOpening))
                throw new InvalidOperationException("Сцена изменилась. Повторите правку.");
            return document.Edit(expected, action);
        }
    }

    private async Task<(DocumentCloseChoice Choice, string? Path)> DecideAsync(CancellationToken token)
    {
        TaskCompletionSource<(DocumentCloseChoice, string?)> decision;
        lock (_gate)
        {
            token.ThrowIfCancellationRequested();
            if (_closed) return (DocumentCloseChoice.Discard, null);
            decision = new(TaskCreationOptions.RunContinuationsAsynchronously); _decision = decision;
        }
        try { return await decision.Task.WaitAsync(token).ConfigureAwait(false); }
        finally { lock (_gate) if (ReferenceEquals(_decision, decision)) _decision = null; }
    }

    /// <summary>Resolves the current decision once. Save uses saveAsPath only for an untitled document.</summary>
    /// <param name="choice">Save/Discard/Cancel.</param><param name="saveAsPath">Explicit target for untitled content.</param>
    /// <returns>True when a pending decision accepted the choice.</returns>
    public bool Choose(DocumentCloseChoice choice, string? saveAsPath = null)
    {
        if (!Enum.IsDefined(choice)) throw new ArgumentOutOfRangeException(nameof(choice));
        lock (_gate)
        {
            if (_decision == null) return false;
            var accepted = _decision.TrySetResult((choice, _projects.Active?.Documents?.Read().Path == null ? saveAsPath : null));
            if (accepted) _decision = null;
            return accepted;
        }
    }

    /// <summary>Cancels accepted work or resolves a decision as Cancel; actual IO still drains.</summary>
    public void Cancel()
    {
        lock (_gate)
        {
            _decision?.TrySetResult((DocumentCloseChoice.Cancel, null));
            _cancellationError = Combine(_cancellationError, CancelWork());
            if (!IsAssetCatalogCommand(_operation))
                _error = Combine(_error, _cancellationError);
        }
    }

    /// <summary>Requests a user-vetoable exit. Concurrent requests share completion; failed Save leaves the window usable.</summary>
    /// <returns>True only after document close and runtime drain; false for cancel or a recoverable failure.</returns>
    public Task<bool> RequestExitAsync() => ExitAsync(force: false);

    /// <summary>Terminal shutdown, cancelling decisions and draining IO before forced discard and runtime stop.</summary>
    /// <returns>Actual shared cleanup completion. Failures retain owners for explicit retry.</returns>
    public async Task StopAsync() { await ExitAsync(force: true).ConfigureAwait(false); }

    private Task<bool> ExitAsync(bool force)
    {
        Task work; TaskCompletionSource<bool> completion; Exception? cancellationFailure; Task? replacementStop = null;
        lock (_gate)
        {
            if (_exit is { IsCompleted: false })
            {
                if (force)
                {
                    _closed = true; _decision?.TrySetResult((DocumentCloseChoice.Discard, null));
                    _cancellationError = Combine(_cancellationError, CancelWork());
                }
                return _exit;
            }
            if (_closed && !force) return Task.FromResult(true);
            if (_closed && _exit?.IsCompletedSuccessfully == true && _exit.Result) return _exit;
            if (!force && DraftError(ActiveDrafts) is { } draftError)
            {
                _error = draftError;
                return Task.FromResult(false);
            }
            if (force) _closed = true;
            _exiting = true; _busy = true; work = _pending; _operation = DocumentCommand.Exit;
            ClearErrorForNewAttempt();
            completion = new(TaskCreationOptions.RunContinuationsAsynchronously); _exit = completion.Task;
            if (_runtimeOperation == GameEditorOperation.Replace && !work.IsCompleted)
            {
                // Fence recovery before cancelling Replace. Keep its parent document alive
                // until both the accepted operation and runtime cleanup actually drain.
                try { replacementStop = _stopRuntime(); }
                catch (Exception error) { replacementStop = Task.FromException(error); }
            }
            _decision?.TrySetResult((DocumentCloseChoice.Cancel, null)); cancellationFailure = CancelWork();
        }
        _ = Task.Run(async () =>
        {
            var success = false; Exception? failure = null;
            try
            {
                await work.ConfigureAwait(false);
                if (replacementStop != null) await replacementStop.ConfigureAwait(false);
                if (cancellationFailure != null) throw cancellationFailure;
                var document = _projects.Active?.Documents;
                var choice = DocumentCloseChoice.Discard; string? path = null;
                if (!_closed && document?.Read().IsDirty == true)
                    (choice, path) = await DecideAsync(CancellationToken.None).ConfigureAwait(false);
                if (_closed) choice = DocumentCloseChoice.Discard;
                if (choice == DocumentCloseChoice.Cancel) return;
                await _stopPreview().ConfigureAwait(false);
                if (document != null && !await document.CloseAsync(choice, path).ConfigureAwait(false)) return;
                if (replacementStop == null) await _stopRuntime().ConfigureAwait(false);
                success = true;
            }
            catch (Exception error) { failure = error; }
            finally
            {
                lock (_gate)
                {
                    _decision = null; _exiting = false; _busy = false; _operation = DocumentCommand.None;
                    _error = failure; if (success) _closed = true;
                }
                if (_closed && failure != null) completion.TrySetException(failure); else completion.TrySetResult(success);
            }
        });
        return completion.Task;
    }

    private sealed class AssetDraftException(string message) : InvalidOperationException(message) { }

    private static void Validate(DocumentCommand command)
    {
        if (!Enum.IsDefined(command) || command is DocumentCommand.None or DocumentCommand.Exit)
            throw new ArgumentOutOfRangeException(nameof(command));
    }

    private bool BindingReady => _projectReady && (_selectProject == null || ReferenceEquals(_boundProject, _projects.Active));

    private void ClearErrorForNewAttempt()
    {
        _error = null;
        _attemptId++;
    }

    private Exception? CancelWork()
    { try { _cancellation?.Cancel(); return null; } catch (Exception error) { return error; } }
    private static Exception? Combine(Exception? first, Exception? second) => first == null ? second :
        second == null || ReferenceEquals(first, second) ? first : new AggregateException(first, second);

    /// <inheritdoc />
    public ValueTask DisposeAsync() => new(StopAsync());
    /// <inheritdoc />
    public void Dispose() => StopAsync().GetAwaiter().GetResult();
}
