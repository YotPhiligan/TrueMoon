using System.Runtime.CompilerServices;
using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.Tests.Editing;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Tooling.Preview;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Layout;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests;

public sealed class EditorHeaderViewModelTests
{
    [Fact]
    public void WithoutView_SourceBurstPublishesLatestCaptionAndSaveOnceOnUiThread()
    {
        using var owner = new DocumentUiFixture();
        using var documents = new EditorDocumentViewModel(owner.Commands);
        documents.Refresh();
        using var preview = new EditorPreview((scene, _) => Task.FromResult(EditingFixture.Receipt(scene)), () => Task.CompletedTask);
        using var inspector = new InspectorSource(owner, preview);
        using var runtime = new EditorViewModel(new(EditorScene.Demo()), new((_, _) => Task.CompletedTask, CancellationToken.None));
        var window = new Panel();
        using var queue = window.CreateRefreshQueue();
        using var ui = DocumentUiFixture.Ui(window);
        var posts = 0;
        using var header = new EditorHeaderViewModel(runtime, documents, inspector, new("Editor", () => { }) { Post = Post });
        var save = header.DocumentCommands[DocumentCommand.Save];
        var changes = new List<(int Thread, bool Available)>();
        save.CanExecuteChanged += () => changes.Add((Environment.CurrentManagedThreadId, save.CanExecute));
        Assert.False(save.CanExecute);
        var originalCaption = header.Caption;

        // The first signal comes from another thread. The owner publishes several more before Update.
        var publisher = new Thread(inspector.Signal);
        publisher.Start();
        publisher.Join();
        owner.Run(DocumentCommand.Open, "room.aetherscene");
        documents.Refresh();
        runtime.Select("green-cube");
        Assert.Equal(1, posts);
        Assert.Empty(changes);
        Assert.Equal(originalCaption, header.Caption);
        ui.Update();
        Assert.Equal((Environment.CurrentManagedThreadId, true), Assert.Single(changes));
        Assert.EndsWith(" · room.aetherscene", header.Caption);
        Assert.Equal(documents.GetWindowCaptionDescription("Editor"), header.CaptionDescription);

        owner.Run(DocumentCommand.Close);
        documents.Refresh();
        Assert.Equal(2, posts);
        header.Dispose();
        ui.Update();
        inspector.Signal();
        documents.PathDraft = "other.aetherscene";
        runtime.Select("red-cube");
        Assert.Equal(2, posts);
        Assert.Single(changes);
        Assert.EndsWith(" · room.aetherscene", header.Caption);

        void Post(Action action)
        {
            Interlocked.Increment(ref posts);
            queue.Post(action);
        }
    }

    [Fact]
    public void DisposedModelCanBeCollectedWhileAllThreeSourcesAreAlive()
    {
        using var owner = new DocumentUiFixture();
        using var documents = new EditorDocumentViewModel(owner.Commands);
        using var preview = new EditorPreview((scene, _) => Task.FromResult(EditingFixture.Receipt(scene)), () => Task.CompletedTask);
        using var inspector = new EditorInspectorViewModel(owner.Commands, preview);
        using var runtime = new EditorViewModel(new(EditorScene.Demo()), new((_, _) => Task.CompletedTask, CancellationToken.None));
        var header = CreateAndDispose(runtime, documents, inspector);
        GC.Collect();
        Assert.False(header.IsAlive);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateAndDispose(EditorViewModel runtime, EditorDocumentViewModel documents, EditorInspectorViewModel inspector)
    {
        using var header = new EditorHeaderViewModel(runtime, documents, inspector,
            new("Editor", () => { }) { Post = _ => throw new InvalidOperationException("No refresh expected.") });
        return new WeakReference(header);
    }

    private sealed class InspectorSource(DocumentUiFixture owner, EditorPreview preview) : EditorInspectorViewModel(owner.Commands, preview)
    {
        internal void Signal() => OnPropertyChanged(nameof(HasDraft));
    }
}
