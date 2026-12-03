using System.Globalization;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Hierarchy;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Scenes;
using TrueMoon.Aether.Tooling.Documents;
using TrueMoon.Aether.Tooling.Editing;
using TrueMoon.Aether.Tooling.Importing;
using TrueMoon.Aether.Tooling.Projects;
using TrueMoon.Aether.Tooling.Scenes.Authoring;
using TrueMoon.Aether.Tooling.SourceTracking;

namespace TrueMoon.Aether.Editor.Tooling;

/// <summary>UI-owned scene selection and immutable runtime presentation; mutations still go through Aether commands.</summary>
public sealed class EditorWorkspace
{
    private SceneEntity[] _entities;
    private SceneSnapshot _initialScene;
    private bool _projectSynchronized;
    private SceneAuthoringState? _document;
    private string? _selected;
    private IReadOnlyList<HierarchyItem> _hierarchy = [];
    private IReadOnlyList<string> _entityIds = [];
    public EditorWorkspace(SceneSnapshot scene, bool hasProject = true)
    {
        ArgumentNullException.ThrowIfNull(scene); Scene = _initialScene = scene; HasProject = hasProject; _entities = scene.CopyEntities().ToArray();
        UpdateHierarchy(); _selected = _entityIds.FirstOrDefault();
        PublishStatus(Operation, null, []);
    }
    public SceneSnapshot Scene { get; private set; }
    /// <summary>Gets whether build/game actions have an explicitly selected project.</summary>
    public bool HasProject { get; private set; }
    /// <summary>Borrowed project identity last presented by the UI owner; null also supports legacy compositions.</summary>
    public ProjectSession? Project { get; private set; }
    /// <summary>Replaces project presentation on the UI owner, clearing selection and all previous scene data.</summary>
    /// <param name="project">Actual committed project, or null for an empty workspace.</param>
    public void SetProject(ProjectSession? project)
    {
        if (_projectSynchronized && ReferenceEquals(Project, project)) return;
        _projectSynchronized = true; Project = project; HasProject = project != null;
        DocumentEpoch = Guid.NewGuid(); ContentToken = Guid.NewGuid(); SelectionRevision = checked(SelectionRevision + 1);
        _document = null; _entities = []; _selected = null; HasCandidate = false;
        Scene = _initialScene = new(project == null ? "Проект не открыт" : "Сцена не открыта", 0, []);
        UpdateHierarchy(); SceneChanged?.Invoke(); PublishSelection(changed: true);
        PublishStatus(Operation, null, []);
    }
    public int EntityCount => _document?.Document.Entities.Length ?? _entities.Length;
    public IReadOnlyList<string> EntityIds => _entityIds;
    /// <summary>Gets stable immutable parent/name/role data for the current scene revision.</summary>
    public IReadOnlyList<HierarchyItem> HierarchyItems => _hierarchy;
    public string? SelectedId => _selected;
    /// <summary>Gets the current opening epoch, renewed even for same-ID/revision reopen.</summary>
    public Guid DocumentEpoch { get; private set; } = Guid.NewGuid();
    /// <summary>Gets the exact current committed payload token.</summary>
    public Guid ContentToken { get; private set; } = Guid.NewGuid();
    /// <summary>Gets the committed authoring observation; no control/theme dependencies are held.</summary>
    public SceneAuthoringState? Document => _document;
    /// <summary>Advances for every explicit selection/clear intent, including same-ID and already-clear requests.</summary>
    public ulong SelectionRevision { get; private set; }
    internal Guid ViewportGestureOwner { get; set; }
    public SessionState State { get; private set; } = SessionState.Stopped;
    public GameEditorOperation Operation { get; private set; }
    public bool HasCandidate { get; private set; }
    public bool Closed { get; private set; }
    public string? Error { get; private set; }
    public ulong Tick { get; private set; }
    public int? ProcessId { get; private set; }
    public event Action? SelectionChanged;
    /// <summary>Observes every selection intent and document transition, including repeated selection.</summary>
    internal event Action? SelectionRevisionChanged;
    /// <summary>Raised on the UI owner when the authoring document identity/content changes.</summary>
    public event Action? SceneChanged;
    internal EditorWorkspaceStatus Status { get; private set; }
    internal event Action? StatusChanged;
    /// <summary>Displays immutable authoring content without projecting into the legacy 64-entity runtime format.</summary>
    /// <param name="document">Current project-owned state, or null to return to the original workspace.</param>
    public void SetDocument(SceneAuthoringState? document) => SetDocument(document, Guid.Empty);
    /// <summary>Copies a coherent opening identity with committed content.</summary>
    /// <param name="document">Current immutable source.</param><param name="openingId">Actual document owner epoch, or empty for legacy observations.</param>
    public void SetDocument(SceneAuthoringState? document, Guid openingId)
    {
        var epoch = openingId != Guid.Empty ? openingId : document == null || _document?.Document.Id != document.Document.Id ? Guid.NewGuid() : DocumentEpoch;
        if (ReferenceEquals(_document?.Document, document?.Document) && (openingId == Guid.Empty || epoch == DocumentEpoch)) return;
        var previousScene = Scene.Id;
        var reopened = epoch != DocumentEpoch;
        DocumentEpoch = epoch; ContentToken = Guid.NewGuid(); SelectionRevision = checked(SelectionRevision + 1);
        _document = document;
        Scene = document == null ? _initialScene : new(document.Document.Id.Value.ToString("D"), document.Document.Revision, []);
        UpdateHierarchy();
        if (reopened || previousScene != Scene.Id || _selected != null && !EntityIds.Contains(_selected)) _selected = EntityIds.FirstOrDefault();
        SceneChanged?.Invoke(); PublishSelection(changed: true);
        PublishStatus(Status.Operation, Status.Source, reopened || document == null ? [] : Status.ModelImports);
    }
    private void UpdateHierarchy()
    {
        _hierarchy = Array.AsReadOnly(_document == null ? _entities.Select(entity => new HierarchyItem(entity.Id, null, EditorScene.Name(entity.Id),
            entity.Interactive ? HierarchyItemKind.Interactive : entity.Primitive != null ? HierarchyItemKind.Renderable : HierarchyItemKind.Entity)).ToArray() :
            _document.Resolved.HierarchyOrder.Select(id =>
            {
                var entity = _document.Resolved.Entities[id]; var key = id.Value.ToString("D");
                var kind = entity.Components.Values.Any(c => c.TypeId == BuiltInComponents.InteractionId) ? HierarchyItemKind.Interactive :
                    entity.Components.Values.Any(c => c.TypeId == BuiltInComponents.AppearanceId) ? HierarchyItemKind.Renderable : HierarchyItemKind.Entity;
                return new HierarchyItem(key, entity.ParentId?.Value.ToString("D"), entity.Name ?? EditorScene.Name(key), kind);
            }).ToArray());
        _entityIds = Array.AsReadOnly(_hierarchy.Select(item => item.Id).ToArray());
    }
    public void Select(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (!EntityIds.Contains(id)) throw new ArgumentException("Entity is not in this scene.", nameof(id));
        SelectionRevision = checked(SelectionRevision + 1);
        var changed = _selected != id;
        _selected = id;
        PublishSelection(changed);
    }
    /// <summary>Clears inspection while retaining the scene and all entities.</summary>
    public void ClearSelection()
    {
        SelectionRevision = checked(SelectionRevision + 1);
        var changed = _selected != null;
        _selected = null;
        PublishSelection(changed);
    }

    private void PublishSelection(bool changed)
    {
        SelectionRevisionChanged?.Invoke();
        if (changed) SelectionChanged?.Invoke();
    }
    public void Refresh(SessionStatus runtime, GameEditorStatus editor, Exception? commandError = null)
        => Refresh(runtime, editor, commandError, GameEditorOperation.Idle);

    internal void Refresh(SessionStatus runtime, GameEditorStatus editor, Exception? commandError, GameEditorOperation sceneOperation)
    {
        ArgumentNullException.ThrowIfNull(runtime); ArgumentNullException.ThrowIfNull(editor);
        State = runtime.State; Operation = editor.Operation; HasCandidate = editor.Candidate != null; Closed = editor.Closed;
        Tick = runtime.Tick; ProcessId = runtime.ProcessId;
        Error = Visible(commandError)?.Message ?? Visible(editor.Error)?.Message ?? Visible(runtime.Failure?.Cause)?.Message;
        var source = Project is { IsClosed: false } project ? project.SourceWatch?.Read() : null;
        var imports = _document != null && Project is { IsClosed: false, Documents: { } session }
            ? session.ReadModelImports(DocumentEpoch) : [];
        PublishStatus(Operation == GameEditorOperation.Idle ? sceneOperation : Operation, source, imports);
        static Exception? Visible(Exception? error) => error is OperationCanceledException ? null : error;
    }

    private void PublishStatus(GameEditorOperation operation, EditorSourceSnapshot? source, IReadOnlyList<SceneModelImportStatus> imports)
    {
        var hasSourceContext = Project is { IsClosed: false };
        if (!hasSourceContext || source?.OwnerKey != Project?.OwnerKey) source = null;
        var importDetails = ReferenceEquals(imports, Status.ModelImports) ? Status.ModelImportDetails :
            string.Join("\n", imports.Select(item => item.Name + " · " + (item.Status switch
            {
                ModelImportFreshnessStatus.Current => "Актуальна",
                ModelImportFreshnessStatus.Stale => "Импорт устарел",
                ModelImportFreshnessStatus.Unavailable => "Исходники недоступны",
                _ => "Проверяется"
            })));
        var next = new EditorWorkspaceStatus(State, operation, Tick, ProcessId, Error, EntityCount, HasProject, hasSourceContext,
            source, _document == null ? Guid.Empty : DocumentEpoch, imports, importDetails);
        if (next == Status) return;
        Status = next;
        StatusChanged?.Invoke();
    }
    public bool CanExecute(EditorCommand command)
    {
        if (!Enum.IsDefined(command)) throw new ArgumentOutOfRangeException(nameof(command));
        if (Closed || !HasProject) return false;
        var idle = Operation == GameEditorOperation.Idle;
        return command switch
        {
            EditorCommand.Stop => State != SessionState.Stopped || !idle,
            EditorCommand.Cancel => !idle && Operation != GameEditorOperation.Stop,
            EditorCommand.Build => idle && State is not (SessionState.Starting or SessionState.Stopping or SessionState.CleanupFailed),
            EditorCommand.Start => idle && HasCandidate && State is SessionState.Stopped or SessionState.Faulted,
            EditorCommand.Play => idle && State == SessionState.Paused,
            EditorCommand.Pause => idle && State == SessionState.Playing,
            EditorCommand.Step => idle && State == SessionState.Paused,
            EditorCommand.Replace => idle && HasCandidate && State is SessionState.Paused or SessionState.Playing,
            _ => false
        };
    }
    public IReadOnlyList<KeyValuePair<string, string>> Properties()
    {
        if (_document != null)
        {
            if (!Guid.TryParse(_selected, out var selected) || !_document.Resolved.Entities.TryGetValue(new(selected), out var item)) return [];
            var values = new List<KeyValuePair<string, string>>
            {
                new("ID", item.Id.Value.ToString("D")), new("Родитель", item.ParentId?.Value.ToString("D") ?? "—"),
                new("Определение", item.DefinitionId.Value.ToString("D"))
            };
            foreach (var component in item.Components.Values.OrderBy(x => x.TypeId.Value).ThenBy(x => x.Id.Value))
            {
                var role = component.TypeId == BuiltInComponents.TransformId ? "Transform" :
                    component.TypeId == BuiltInComponents.AppearanceId ? "Appearance" :
                    component.TypeId == BuiltInComponents.InteractionId ? "Interaction" : component.TypeId.Value.ToString("D");
                values.Add(new(role, component.Id.Value.ToString("D")));
                foreach (var property in component.Properties.OrderBy(x => x.Key, StringComparer.Ordinal))
                    values.Add(new(property.Key, Format(property.Value.Value)));
            }
            return values.AsReadOnly();
        }
        var entity = _entities.FirstOrDefault(x => x.Id == _selected); if (entity == null) return [];
        static string N(float x) => x.ToString("0.###", CultureInfo.InvariantCulture);
        var rows = new List<KeyValuePair<string, string>> { new("ID", entity.Id), new("X", N(entity.X)), new("Y", N(entity.Y)), new("Z", N(entity.Z)),
            new("Интерактивен", entity.Interactive ? "Да" : "Нет"), new("Геометрия", entity.Primitive == null ? "Группа" : "Cube") };
        if (entity.Primitive is { } p) { rows.Add(new("Красный", N(p.Red))); rows.Add(new("Зелёный", N(p.Green))); rows.Add(new("Синий", N(p.Blue))); }
        return rows.AsReadOnly();
    }
    private static string Format(PropertyValue value) => value.Kind switch
    {
        PropertyValueKind.Null => "null", PropertyValueKind.Boolean => value.GetBoolean() ? "true" : "false",
        PropertyValueKind.Integer => value.GetInteger().ToString(CultureInfo.InvariantCulture),
        PropertyValueKind.Number => value.GetNumber().ToString("R", CultureInfo.InvariantCulture),
        _ => "\"" + System.Text.Json.JsonEncodedText.Encode(value.GetString(),
            System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping).ToString() + "\""
    };
}
