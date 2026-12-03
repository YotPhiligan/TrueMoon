using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Tooling.Documents;
using TrueMoon.Aether.Tooling.Editing;
using TrueMoon.Aether.Tooling.SourceTracking;

namespace TrueMoon.Aether.Editor.Tooling;

/// <summary>One UI-owner observation of the runtime, workspace and current scene imports.</summary>
internal readonly record struct EditorWorkspaceStatus(SessionState RuntimeState, GameEditorOperation Operation,
    ulong Tick, int? ProcessId, string? Error, int EntityCount, bool HasProject, bool HasSourceContext,
    EditorSourceSnapshot? Source, Guid OpeningId, IReadOnlyList<SceneModelImportStatus> ModelImports, string ModelImportDetails);
