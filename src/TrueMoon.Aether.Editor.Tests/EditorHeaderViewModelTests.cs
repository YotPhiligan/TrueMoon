using System.Runtime.CompilerServices;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.Tests.Editing;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Tooling.Editing;
using TrueMoon.Aether.Tooling.Preview;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Layout;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests;

public sealed class EditorHeaderViewModelTests
{
    [Fact]
    public void WithoutView_SourceBurstPublishesLatestCaptionAndSaveOnceOnUiThread()
    {
        using var owner = new DocumentUiFixture();
        using var documents = new EditorDocumentService(owner.Commands);
        documents.Refresh();
        var draft = new DraftSource();
        var workspace = new EditorWorkspace(EditorScene.Demo());
        var simulation = CreateSimulation(workspace);
        var window = new Panel();
        using var queue = window.CreateRefreshQueue();
        using var ui = DocumentUiFixture.Ui(window);
        var posts = 0;
        using var header = new EditorHeaderViewModel(simulation, documents, draft, new("Editor", () => { }) { Post = Post });
        var save = header.DocumentCommands[DocumentCommand.Save];
        var changes = new List<(int Thread, bool Available)>();
        save.CanExecuteChanged += () => changes.Add((Environment.CurrentManagedThreadId, save.CanExecute));
        Assert.False(save.CanExecute);
        var originalCaption = header.Caption;

        // The first signal comes from another thread. The owner publishes several more before Update.
        var publisher = new Thread(draft.Signal);
        publisher.Start();
        publisher.Join();
        owner.Run(DocumentCommand.Open, "room.aetherscene");
        documents.Refresh();
        workspace.Refresh(new(SessionState.Paused), EditorWorkspaceTests.Status(GameEditorOperation.Idle, false));
        simulation.RefreshAvailability();
        Assert.Equal(1, posts);
        Assert.Empty(changes);
        Assert.Equal(originalCaption, header.Caption);
        ui.Update();
        Assert.Equal((Environment.CurrentManagedThreadId, true), Assert.Single(changes));
        Assert.EndsWith(" · room.aetherscene", header.Caption);
        Assert.Equal(documents.GetWindowCaptionDescription("Editor"), header.CaptionDescription);

        documents.PathDraft = "changed.aetherscene";
        Assert.Equal(2, posts);
        ui.Update();
        Assert.True(save.CanExecute);
        Assert.Single(changes);

        owner.Run(DocumentCommand.Close);
        documents.Refresh();
        Assert.Equal(3, posts);
        Assert.Single(changes);
        ui.Update();
        Assert.Equal([(Environment.CurrentManagedThreadId, true), (Environment.CurrentManagedThreadId, false)], changes);
        Assert.Equal(originalCaption, header.Caption);

        owner.Run(DocumentCommand.Open, "room.aetherscene");
        documents.Refresh();
        Assert.Equal(4, posts);
        header.Dispose();
        ui.Update();
        draft.Signal();
        documents.PathDraft = "other.aetherscene";
        workspace.Refresh(new(SessionState.Playing), EditorWorkspaceTests.Status(GameEditorOperation.Idle, false));
        simulation.RefreshAvailability();
        Assert.Equal(4, posts);
        Assert.Equal(2, changes.Count);
        Assert.Equal(originalCaption, header.Caption);

        void Post(Action action)
        {
            Interlocked.Increment(ref posts);
            queue.Post(action);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DisposeInsideNotification_StopsTheActiveRefresh(bool disposeFromCommand)
    {
        using var owner = new DocumentUiFixture();
        using var documents = new EditorDocumentService(owner.Commands);
        documents.Refresh();
        using var preview = new EditorPreview((scene, _) => Task.FromResult(EditingFixture.Receipt(scene)), () => Task.CompletedTask);
        using var draft = new EditorSceneEditing(owner.Commands, preview);
        var workspace = new EditorWorkspace(EditorScene.Demo());
        var simulation = CreateSimulation(workspace);
        var pending = new Queue<Action>();
        using var header = new EditorHeaderViewModel(simulation, documents, draft, new("Editor", () => { }) { Post = pending.Enqueue });
        var originalCaption = header.Caption;
        var originalDescription = header.CaptionDescription;
        var notifications = new List<string?>();
        header.DocumentCommands[DocumentCommand.Save].CanExecuteChanged += () =>
        {
            notifications.Add(nameof(DocumentCommand.Save));
            if (disposeFromCommand) header.Dispose();
        };
        header.DocumentCommands[DocumentCommand.SaveAs].CanExecuteChanged += () => notifications.Add(nameof(DocumentCommand.SaveAs));
        header.PropertyChanged += (_, change) =>
        {
            notifications.Add(change.PropertyName);
            if (!disposeFromCommand && change.PropertyName == nameof(header.Caption)) header.Dispose();
        };

        owner.Run(DocumentCommand.Open, "room.aetherscene");
        documents.Refresh();
        Assert.True(header.DocumentCommands[DocumentCommand.SaveAs].CanExecute);
        pending.Dequeue()();

        if (disposeFromCommand)
        {
            Assert.Equal(nameof(DocumentCommand.Save), Assert.Single(notifications));
            Assert.Equal(originalCaption, header.Caption);
        }
        else
        {
            Assert.Equal([nameof(DocumentCommand.Save), nameof(DocumentCommand.SaveAs), nameof(header.Caption)], notifications);
            Assert.EndsWith(" · room.aetherscene", header.Caption);
        }
        Assert.Equal(originalDescription, header.CaptionDescription);
        workspace.Refresh(new(SessionState.Playing), EditorWorkspaceTests.Status(GameEditorOperation.Idle, false));
        simulation.RefreshAvailability();
        Assert.Empty(pending);
    }

    [Fact]
    public void DisposedModelCanBeCollectedWhileAllThreeSourcesAreAlive()
    {
        using var owner = new DocumentUiFixture();
        using var documents = new EditorDocumentService(owner.Commands);
        using var preview = new EditorPreview((scene, _) => Task.FromResult(EditingFixture.Receipt(scene)), () => Task.CompletedTask);
        using var draft = new EditorSceneEditing(owner.Commands, preview);
        var simulation = CreateSimulation(new(EditorScene.Demo()));
        var header = CreateAndDispose(simulation, documents, draft);
        GC.Collect();
        Assert.False(header.IsAlive);
        GC.KeepAlive(simulation);
    }

    private static IEditorSimulation CreateSimulation(EditorWorkspace workspace) =>
        new EditorSimulation(workspace, new((_, _) => Task.CompletedTask, CancellationToken.None), null, null, null);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateAndDispose(IEditorSimulation simulation, EditorDocumentService documents, IEditorDraftCommands draft)
    {
        using var header = new EditorHeaderViewModel(simulation, documents, draft,
            new("Editor", () => { }) { Post = _ => throw new InvalidOperationException("No refresh expected.") });
        return new WeakReference(header);
    }

    private sealed class DraftSource : Bindable, IEditorDraftCommands
    {
        public bool CanCancel => false;
        public bool CanUndo => false;
        public bool CanRedo => false;
        public void Apply() => throw new NotSupportedException();
        public void Cancel() => throw new NotSupportedException();
        public void Undo() => throw new NotSupportedException();
        public void Redo() => throw new NotSupportedException();
        internal void Signal() => OnPropertyChanged(nameof(CanUndo));
    }
}
