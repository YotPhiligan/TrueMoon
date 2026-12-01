using SessionForm;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;

namespace AlloyPackageConsumer;

internal sealed class SaveScenario(string directory)
{
    internal DocumentFile First { get; } = new(Path.Combine(directory, "first.txt"));
    internal DocumentFile Second { get; } = new(Path.Combine(directory, "second.txt"));

    internal IEnumerable<bool> Verify(IUiSession session, DocumentForm view, DocumentModel next, Action<Element> click)
    {
        var old = view.DataContext!;
        var editor = view.GetRequiredPart<TextBox>("NameEditor");
        var documents = view.GetRequiredPart<TreeView>("DocumentList");
        if (documents.SelectedId != old.FileName || !documents.VisibleItems.Select(row => row.Id).SequenceEqual([old.FileName, next.FileName]))
            throw new InvalidOperationException("The document list did not show both files with the first selected.");
        var save = view.GetRequiredPart<Button>("SaveButton");
        var cancel = view.GetRequiredPart<Button>("CancelSave");
        var status = view.GetRequiredPart<Text>("SaveStatus");
        view.GetRequiredPart<TrueMoon.Argentis.Menus.MenuBar>("DocumentMenu").CloseMenu();

        Edit("First draft");
        click(save);
        yield return true;
        CheckControls("Saving…", busy: true);
        // The menu and the button share admission even before bindings drain.
        old.MenuGroups[0].Actions[0].Command.Execute();
        if (First.Attempts != 2) throw new InvalidOperationException("A duplicate save reached storage.");
        First.Fail();
        do { yield return true; } while (status.Value == "Saving…");
        CheckControls("Save failed: Destination unavailable", busy: false);
        CheckOriginal();
        Console.WriteLine("ASYNC_SAVE_ERROR_PASSED");

        click(save);
        yield return true;
        CheckControls("Saving…", busy: true);
        click(cancel);
        do { yield return true; } while (status.Value is "Saving…" or "Cancelling…");
        CheckControls("Cancelled", busy: false);
        CheckOriginal();
        if (!First.LastToken.IsCancellationRequested || First.Attempts != 3)
            throw new InvalidOperationException("The writer did not receive cancellation of the retry.");
        Console.WriteLine("ASYNC_SAVE_CANCEL_PASSED");

        Edit("Old submitted");
        click(save);
        yield return true;
        CheckControls("Saving…", busy: true);
        SelectRow(next);
        yield return true;
        CheckControls("", busy: false);
        if (view.DataContext != next || !ReferenceEquals(editor, view.GetRequiredPart<TextBox>("NameEditor")) || editor.Value != next.Name)
            throw new InvalidOperationException("The editor did not adopt the new document.");
        click(save);
        Edit("New draft");
        yield return true;
        CheckControls("Saving…", busy: true);

        // A detached model has no visual subscriber to wake an on-demand host.
        // Request one observation after its completion has actually reached the UI thread.
        var oldSave = old.PendingSave;
        _ = oldSave.ContinueWith(_ => session.RequestFrame(), CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        First.Release();
        do { yield return true; } while (!oldSave.IsCompleted);
        oldSave.GetAwaiter().GetResult();
        CheckControls("Saving…", busy: true);
        if (old.SavedName != "Old submitted" || First.Read() != "Old submitted" || First.Attempts != 4 ||
            next.Name != "New draft" || editor.Value != next.Name || next.SavedName != null ||
            next.PendingSave.IsCompleted || Second.Read() != null || Second.Attempts != 1)
            throw new InvalidOperationException("The late save did not remain isolated to the original document.");

        Second.Release();
        do { yield return true; } while (status.Value == "Saving…");
        CheckControls("Saved", busy: false);
        if (next.SavedName != "New submitted" || Second.Read() != next.SavedName || next.Name != "New draft" ||
            editor.Value != next.Name || !editor.IsFocused || First.Read() != old.SavedName)
            throw new InvalidOperationException("The replacement did not commit its submitted name and retain its later edit.");
        Console.WriteLine("ASYNC_SAVE_REPLACEMENT_PASSED");

        SelectRow(old);
        yield return true;
        CheckSelected(old, "Old submitted");
        Edit("First unsaved draft");
        SelectRow(next);
        yield return true;
        CheckSelected(next, "New draft");
        Edit("Second unsaved draft");
        SelectRow(old);
        yield return true;
        CheckSelected(old, "First unsaved draft");
        // The list keeps focus after pointer selection. The next row must also activate by keyboard.
        session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Down));
        yield return true;
        CheckSelected(next, "Second unsaved draft");
        if (old.Name != "First unsaved draft" || First.Read() != "Old submitted" || Second.Read() != "New submitted" ||
            First.Attempts != 4 || Second.Attempts != 1)
            throw new InvalidOperationException("Switching documents changed the other draft or wrote a file.");
        Console.WriteLine("DOCUMENT_LIST_DRAFTS_PASSED");

        void SelectRow(DocumentModel document)
        {
            var row = documents.GetItemBounds(document.FileName) ?? throw new InvalidOperationException($"Missing row {document.FileName}.");
            var x = row.X + row.Width / 2;
            var y = row.Y + row.Height / 2;
            session.HandleInput(new(InputKind.PointerDown, x, y));
            session.HandleInput(new(InputKind.PointerUp, x, y));
        }

        void CheckSelected(DocumentModel expected, string draft)
        {
            if (documents.SelectedId != expected.FileName || view.DataContext != expected || expected.Name != draft || editor.Value != draft)
                throw new InvalidOperationException($"Expected {expected.FileName} to show '{draft}', got {documents.SelectedId} and '{editor.Value}'.");
        }

        void CheckControls(string expected, bool busy)
        {
            if (status.Value != expected || save.IsEnabled != !busy || cancel.IsEnabled != busy)
                throw new InvalidOperationException($"Expected '{expected}', got '{status.Value}', Save={save.IsEnabled}, Cancel={cancel.IsEnabled}.");
        }

        void CheckOriginal()
        {
            if (old.Name != "First draft" || editor.Value != old.Name || old.SavedName != "Chapter" || First.Read() != "Chapter")
                throw new InvalidOperationException("The failed or cancelled write changed the previous file or draft.");
        }

        void Edit(string value)
        {
            click(editor);
            session.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
            session.HandleInput(new(InputKind.Text, Text: value));
        }
    }

    internal sealed class DocumentFile(string path)
    {
        internal string FileName => Path.GetFileName(path);
        private TaskCompletionSource? _write;
        internal int Attempts { get; private set; }
        internal CancellationToken LastToken { get; private set; }
        internal void Fail() => _write!.SetException(new IOException("Destination unavailable"));
        internal void Release() => _write!.SetResult();
        internal string? Read() => File.Exists(path) ? File.ReadAllText(path) : null;

        internal async Task WriteAsync(string submitted, CancellationToken token)
        {
            Attempts++;
            LastToken = token;
            _write = new(TaskCreationOptions.RunContinuationsAsynchronously);
            await _write.Task.WaitAsync(token).ConfigureAwait(false);
            var staging = path + ".tmp";
            try
            {
                await File.WriteAllTextAsync(staging, submitted, token).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                File.Move(staging, path, overwrite: true);
            }
            finally { File.Delete(staging); }
        }
    }
}
