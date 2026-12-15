using AlloyPackageConsumer;
using SessionForm;
using SkiaSharp;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Styling;
#if HOSTED_FORM
using TrueMoon;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Dependencies;
using TrueMoon.Extensions.DependencyInjection;
#endif

if (typeof(IUiSession).Assembly.GetType("TrueMoon.Alloy.Runtime.UiSession") is not { IsVisible: false })
    throw new InvalidOperationException("The concrete session must be internal to Alloy.");

if (args is ["--verify-language-restart", var settingsDirectory])
{
    await LanguagePreferenceScenario.RunAsync(ConsumerFonts.Load(), settingsDirectory, restarted: true);
    return;
}

if (args is ["--pa6-catalog", var reportDirectory])
{
    await CatalogScenario.RunAsync(ConsumerFonts.Load(), reportDirectory);
    return;
}

var saves = new SaveScenario(args.Single());
IUiSession? observed = null;
Task OnOwner(Action action) => observed!.InvokeAsync(action);
var model = new DocumentModel(saves.First.FileName, saves.First.WriteAsync, OnOwner);
var second = new DocumentModel(saves.Second.FileName, saves.Second.WriteAsync, OnOwner) { Name = "New submitted" };
var fonts = ConsumerFonts.Load();
DocumentForm? form;
#if HOSTED_FORM
form = null;
var builder = App.Builder(options => options.UseDI());
builder.Setup(context => context.UsePresentation(_ => form = new DocumentForm(model, second),
    options => options.UseSkiaOpenGL(fonts).UseSilkWindow(window =>
    {
        window.Width = 480; window.Height = 300; window.FrameMode = UiFrameMode.OnDemand;
    })));
await using (var app = builder.Build())
{
    var window = app.Services.Resolve<HostedUiWindow>() ?? throw new InvalidOperationException("Missing hosted window.");
    IEnumerator<bool>? exercise = null;
    window.FramePresented += session =>
    {
        observed = session;
        exercise ??= Exercise(session, form!, saves, second).GetEnumerator();
        if (!exercise.MoveNext()) window.Close();
    };
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
    await app.StartAsync(timeout.Token);
    await window.Completion.WaitAsync(timeout.Token);
    await app.StopAsync(timeout.Token);
}
#else
form = new DocumentForm(model, second);
var factory = IUiSessionFactory.ForBackend(new SkiaRasterRenderBackend(fonts));
using (var session = factory.Create(form, new RasterUiTarget(), new UiViewport(480, 300)))
{
    observed = session;
    using var signal = new AutoResetEvent(false);
    session.SetUpdateSignal(() => signal.Set());
    try
    {
        using var exercise = Exercise(session, form, saves, second).GetEnumerator();
        do
        {
            if (session.NeedsUpdate && session.Update() && !session.NeedsRender && !exercise.MoveNext()) break;
            if (!session.NeedsUpdate && !signal.WaitOne(TimeSpan.FromSeconds(5)))
                throw new TimeoutException("The direct host received no update signal.");
        } while (true);
    }
    finally { session.SetUpdateSignal(null); }
}
#endif
if (observed is not { IsDisposed: true } || form is not { IsDisposed: true, IsAttached: false })
    throw new InvalidOperationException("The form did not complete editing, save and owner cleanup.");
#if HOSTED_FORM
await TwoFormScenario.RunHostedAsync(fonts);
await TooltipDeadlineScenario.RunHostedAsync(fonts, HintStrip);
#else
TwoFormScenario.RunDirect(fonts);
TooltipDeadlineScenario.RunDirect(fonts, HintStrip);
#endif
await LanguagePreferenceScenario.RunAsync(fonts, args[0], restarted: false);
Console.WriteLine("SESSION_FORM_PASSED");

static IEnumerable<bool> Exercise(IUiSession session, DocumentForm view, SaveScenario saves, DocumentModel second)
{
    var first = view.DataContext!;
    var editor = view.GetRequiredPart<TextBox>("NameEditor");
    var save = view.GetRequiredPart<Button>("SaveButton");
    var region = save.Bounds;
    // Sample the strip below the button, outside its focus and hover decorations.
    var baseline = HintStrip(session, region);
    if (editor.Value != "Untitled") throw new InvalidOperationException("Initial document name is missing.");
    Click(session, editor);
    if (!editor.IsFocused) throw new InvalidOperationException("Name editor did not receive focus.");
    session.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
    session.HandleInput(new(InputKind.Text, Text: "Chapter"));
    MoveToSave();
    do { yield return true; } while (HintStrip(session, region).SequenceEqual(baseline));
    if (!editor.IsFocused) throw new InvalidOperationException("The hint stole focus from the name editor.");
    session.HandleInput(new(InputKind.PointerLeave));
    yield return true;
    if (!HintStrip(session, region).SequenceEqual(baseline)) throw new InvalidOperationException("Hint survived pointer leave.");
    var saveShortcut = new UiInput(InputKind.KeyDown, Key: UiKey.S, Control: true);
    session.Focus(view.CloseButton);
    if (session.HandleInput(saveShortcut).Handled || saves.First.Attempts != 0)
        throw new InvalidOperationException("The name field intercepted Save with focus on Close.");
    session.HandleInput(saveShortcut with { Kind = InputKind.KeyUp });
    session.Focus(editor);
    if (!session.HandleInput(saveShortcut).Handled)
        throw new InvalidOperationException("The document name shortcut did not handle Save.");
    session.HandleInput(saveShortcut with { Kind = InputKind.KeyUp });
    var original = view.DataContext!;
    if (original.Save.CanExecute || original.SavedName != null || saves.First.Attempts != 1)
        throw new InvalidOperationException("Save was not admitted as one pending write.");
    Console.WriteLine("FOCUS_SCOPED_SAVE_SHORTCUT_PASSED");
    saves.First.Release();
    do { yield return true; } while (view.GetRequiredPart<Text>("SaveStatus").Value == "Saving…" || original.SavedName == null);
    if (editor.Value != "Chapter" || original.SavedName != "Chapter" || saves.First.Read() != "Chapter")
        throw new InvalidOperationException("Routed editing and save did not update the document.");
    Console.WriteLine("ASYNC_SAVE_SUCCESS_PASSED");
    MoveToSave();
    do { yield return true; } while (HintStrip(session, region).SequenceEqual(baseline));
    var buttons = (ElementList)save.Parent!;
    var saveIndex = buttons.Items.IndexOf(save);
    buttons.Items.Remove(save);
    try
    {
        yield return true;
        if (!HintStrip(session, region).SequenceEqual(baseline)) throw new InvalidOperationException("Hint survived target detach.");
    }
    finally { buttons.Items.Insert(saveIndex, save); }
    Console.WriteLine("TOOLTIP_SHOWN_LEAVE_DETACH_PASSED");

    Click(session, editor);
    session.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
    session.HandleInput(new(InputKind.Text, Text: "Unsaved"));
    session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Left, Shift: true));
    yield return true;
    var beforeTheme = EditorStrip();
    var paper = Theme.Light with { Id = "paper", FontSize = 17 };
    session.Themes.Register(paper);
    session.Themes.Select("paper");
    yield return true;
    if (view.Theme != paper || editor.Theme != paper || !ReferenceEquals(session.Themes.Current, paper) ||
        editor.Foreground != paper.Foreground || EditorStrip().SequenceEqual(beforeTheme))
        throw new InvalidOperationException("The selected theme did not reach the form, editor and rendered frame.");
    if (!ReferenceEquals(editor, view.GetRequiredPart<TextBox>("NameEditor")) || !editor.IsFocused ||
        editor.SelectionStart != 6 || editor.SelectionLength != 1 || editor.CaretIndex != 6 ||
        view.DataContext is not { Name: "Unsaved", SavedName: "Chapter" })
        throw new InvalidOperationException("Changing theme lost the editor, selection, focus or document draft.");
    Console.WriteLine("THEME_SELECTION_DRAFT_FRAME_PASSED");
    var close = view.GetRequiredPart<Button>("CloseButton");
    var cancel = view.GetRequiredPart<Button>("Cancel");
    var discard = view.GetRequiredPart<Button>("Discard");
    Tab(close, false);
    session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Space));
    session.HandleInput(new(InputKind.KeyUp, Key: UiKey.Space));
    yield return true;
    if (!cancel.IsFocused) throw new InvalidOperationException("The dialog must open on Cancel.");
    Tab(discard, false);
    Tab(cancel, false);
    Tab(discard, true);
    session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape));
    yield return true;
    if (!close.IsFocused || view.DataContext is not { ConfirmClose: false, Name: "Unsaved", SavedName: "Chapter" })
        throw new InvalidOperationException("Escape must return to Close and preserve the draft.");
    Console.WriteLine("DIALOG_FOCUS_TAB_ESCAPE_PASSED");

    var menu = view.GetRequiredPart<MenuBar>("DocumentMenu");
    var collapsed = menu.Bounds.Width;
    var trigger = menu.MoreButton.Bounds;
    menu.AnimationDuration = TimeSpan.FromMilliseconds(500);
    void HoverMenu() => session.HandleInput(new(InputKind.PointerMove, trigger.X + 4, trigger.Y + 4));
    HoverMenu();
    if (!menu.IsExpanded || menu.RevealProgress != 0) throw new InvalidOperationException("Expected an animated disclosure.");
    float? intermediateWidth = null;
    do
    {
        yield return true;
        if (menu.RevealProgress is > 0 and < 1 && menu.Bounds.Width > collapsed)
            intermediateWidth ??= menu.Bounds.Width;
    } while (menu.RevealProgress < 1);
    var expanded = menu.Bounds.Width;
    if (intermediateWidth is not { } intermediate || intermediate >= expanded || menu.NeedsFrame)
        throw new InvalidOperationException("Expected an intermediate menu width followed by a settled, expanded frame.");
    session.SetTheme(session.Themes.Current with { ReduceMotion = true });
    menu.CloseMenu();
    if (menu.RevealProgress != 0 || menu.NeedsFrame) throw new InvalidOperationException("Reduced collapse was deferred.");
    yield return true;
    if (menu.Bounds.Width != collapsed) throw new InvalidOperationException("Collapsed layout was not restored.");
    HoverMenu();
    if (menu.RevealProgress != 1 || menu.NeedsFrame) throw new InvalidOperationException("Reduced disclosure was deferred.");
    yield return true;
    if (menu.Bounds.Width != expanded || !close.IsFocused) throw new InvalidOperationException("Reduced disclosure changed layout or focus.");
    Console.WriteLine("MOTION_DISCLOSURE_REDUCED_PASSED");
    foreach (var frame in saves.Verify(session, view, second, target => Click(session, target))) yield return frame;
    foreach (var frame in VerifyDeferredFocus(session, view)) yield return frame;
    foreach (var frame in VerifyFocusRecovery(session, view)) yield return frame;
    foreach (var frame in VerifyScrollFollow(session, view)) yield return frame;
    foreach (var frame in VerifyModelessPopup(session, view)) yield return frame;
    foreach (var frame in VerifyBlockedItems(session, view, first, second)) yield return frame;
    foreach (var frame in VerifyNestedContext(session, view, first, second)) yield return frame;

    void Tab(Button expected, bool backward)
    {
        session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Tab, Shift: backward));
        if (!expected.IsFocused) throw new InvalidOperationException("Tab escaped the dialog or moved in the wrong direction.");
    }

    void MoveToSave() => session.HandleInput(new(InputKind.PointerMove, region.X + region.Width / 2, region.Y + region.Height / 2));
    SKColor[] EditorStrip() => ReadStrip(session, editor.Bounds.X + editor.Bounds.Width / 2,
        editor.Bounds.Y + editor.Bounds.Height / 2);
}

static IEnumerable<bool> VerifyBlockedItems(IUiSession session, DocumentForm view, DocumentModel first, DocumentModel second)
{
    var firstActivations = 0;
    var secondActivations = 0;
    var reconnectActivations = 0;
    first.Actions = [new("action.keep", "First document action", () => firstActivations++)];
    second.Actions = [new("action.keep", "Second document action", () => secondActivations++)];
    view.DataContext = first;
    var area = view.DocumentActionArea;
    var actions = view.DocumentActions;
    area.IsVisible = true;
    yield return true;

    var row = (Button)actions.Items.Single();
    session.Focus(row);
    view.DataContext = second;
    view.DataContext = first;
    view.DataContext = second;
    if (!actions.IsInputBlocked || row.Value != "First document action")
        throw new InvalidOperationException("Replacing the model did not protect the old action while its row was still presented.");
    Click(session, row);
    session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter));
    session.HandleInput(new(InputKind.KeyUp, Key: UiKey.Enter));
    if (firstActivations != 0 || secondActivations != 0 || session.FocusedElement != row)
        throw new InvalidOperationException("Pending rows accepted input or the attempted click changed focus.");
    yield return true;

    if (actions.IsInputBlocked || actions.Items.Single() != row || session.FocusedElement != row ||
        row.Value != "Second document action")
        throw new InvalidOperationException("The updated keyed row did not retain focus and present the new action.");
    Click(session, row);
    if (firstActivations != 0 || secondActivations != 1)
        throw new InvalidOperationException("The retained row did not execute the current document's action exactly once.");

    view.DataContext = first;
    if (!actions.IsInputBlocked || !area.Items.Remove(actions) || actions.IsInputBlocked)
        throw new InvalidOperationException("Detaching did not release the pending input block.");
    first.Actions = [new("action.keep", "Reconnected document action", () => reconnectActivations++)];
    yield return true;
    if (row.Value != "Second document action" || actions.IsAttached)
        throw new InvalidOperationException("An obsolete update ran on the detached list.");
    area.Add(actions);
    yield return true;
    if (actions.IsInputBlocked || actions.Items.Single() != row || row.Value != "Reconnected document action")
        throw new InvalidOperationException("Reattachment did not present the latest model on the retained row.");
    Click(session, row);
    if (firstActivations != 0 || secondActivations != 1 || reconnectActivations != 1 || session.FocusedElement != row)
        throw new InvalidOperationException("The reattached row did not accept input exactly once.");
    Console.WriteLine("KEYED_ITEMS_BLOCK_STALE_INPUT_AND_RECONNECT_PASSED");
}

static IEnumerable<bool> VerifyNestedContext(IUiSession session, DocumentForm view, DocumentModel first, DocumentModel second)
{
    var oldActions = 0;
    var newActions = 0;
    var original = new DocumentDetails("Original draft", new DocumentAction("detail.keep", "Original action", () => oldActions++));
    var replacement = new DocumentDetails("Replacement draft", new DocumentAction("detail.keep", "Replacement action", () => newActions++));
    var nested = new DocumentDetails("Nested draft", new DocumentAction("detail.keep", "Nested action", () => newActions++));
    first.Details = original;
    second.Details = replacement;
    view.DataContext = first;
    view.DocumentActionArea.IsVisible = false;
    var panel = view.DetailsPanel;
    var rows = view.DetailsActions;
    var editor = view.DetailsDraft;
    panel.IsVisible = true;
    yield return true;

    var row = (Button)rows.Items.Single();
    session.Focus(row);
    original.Draft = "Queued old draft";
    view.DataContext = second;
    if (!panel.IsInputBlocked || !rows.IsInputBlocked || original.Subscribers != 0 || replacement.Subscribers == 0)
        throw new InvalidOperationException("Replacing the parent did not disconnect the old details and protect its pending subtree.");
    Click(session, row);
    session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter));
    session.HandleInput(new(InputKind.KeyUp, Key: UiKey.Enter));
    if (oldActions != 0 || newActions != 0 || session.FocusedElement != row)
        throw new InvalidOperationException("A stale action received input or lost focus during parent replacement.");
    yield return true;

    if (panel.IsInputBlocked || rows.Items.Single() != row || session.FocusedElement != row ||
        row.Value != "Replacement action" || editor.Value != "Replacement draft")
        throw new InvalidOperationException("The retained row, editor or focus did not follow the new parent.");
    Click(session, row);
    if (oldActions != 0 || newActions != 1)
        throw new InvalidOperationException("The retained row did not execute the replacement action once.");

    session.Focus(editor);
    second.Details = nested;
    session.HandleInput(new(InputKind.Text, Text: "stale"));
    if (!panel.IsInputBlocked || replacement.Draft != "Replacement draft" || nested.Draft != "Nested draft")
        throw new InvalidOperationException("Typing before the nested update modified a draft.");
    yield return true;
    if (replacement.Subscribers != 0 || nested.Subscribers == 0 || view.DetailsDraft != editor ||
        session.FocusedElement != editor || editor.Value != "Nested draft" || rows.Items.Single() != row || row.Value != "Nested action")
        throw new InvalidOperationException("The nested property replacement did not retain the controls and focus or release the old subscriptions.");
    editor.SelectAll();
    session.HandleInput(new(InputKind.Text, Text: "Edited nested draft"));
    if (nested.Draft != "Edited nested draft" || replacement.Draft != "Replacement draft")
        throw new InvalidOperationException("The retained editor wrote to the wrong model.");

    second.Details = null;
    yield return true;
    if (nested.Subscribers != 0 || rows.Items.Count != 0 || panel.IsInputBlocked)
        throw new InvalidOperationException("A null nested context retained rows, subscriptions or the input block.");
    second.Details = nested;
    yield return true;
    if (nested.Subscribers == 0 || editor.Value != "Edited nested draft")
        throw new InvalidOperationException("The existing editor did not reconnect after an empty context.");
    var parent = (ElementList)panel.Parent!;
    second.Details = replacement;
    if (!panel.IsInputBlocked || !parent.Items.Remove(panel) || nested.Subscribers != 0 || panel.IsInputBlocked)
        throw new InvalidOperationException("Detaching the panel did not cancel its pending input block and release the details.");
    yield return true;
    if (replacement.Subscribers != 0)
        throw new InvalidOperationException("Queued work connected a detached panel.");
    parent.Add(panel);
    yield return true;
    if (replacement.Subscribers == 0 || editor.Value != "Replacement draft")
        throw new InvalidOperationException("Reattachment did not read the latest nested source.");
    Console.WriteLine("NESTED_CONTEXT_REBINDS_AND_PROTECTS_INPUT_PASSED");
}

static IEnumerable<bool> VerifyDeferredFocus(IUiSession session, DocumentForm view)
{
    var model = view.DataContext!;
    var editor = view.GetRequiredPart<TextBox>("NameEditor");
    session.Focus(view.CloseButton);
    model.Name = "Pending name";
    view.FocusNameAfterLayout();
    if (editor.IsFocused) throw new InvalidOperationException("The request moved focus before layout.");
    yield return true;
    if (!editor.IsFocused || editor.Value != model.Name || editor.SelectionLength != model.Name.Length)
        throw new InvalidOperationException("The current name was not selected after layout.");
    session.HandleInput(new(InputKind.Text, Text: "Replacement"));
    if (model.Name != "Replacement") throw new InvalidOperationException("Typing did not replace the selected name.");

    session.Focus(view.CloseButton);
    view.FocusNameAfterLayout();
    view.DataContext = null;
    view.DataContext = model;
    yield return true;
    if (!view.CloseButton.IsFocused) throw new InvalidOperationException("A previous model reclaimed focus.");
    view.FocusNameAfterLayout();
    session.Focus(view.DocumentList);
    yield return true;
    if (!view.DocumentList.IsFocused) throw new InvalidOperationException("The request overrode manual focus.");
    Console.WriteLine("DEFERRED_FOCUS_SELECTION_AND_CANCEL_PASSED");
}

static IEnumerable<bool> VerifyScrollFollow(IUiSession session, DocumentForm view)
{
    var scroll = view.GetRequiredPart<ScrollViewer>("DocumentScroll");
    var tree = view.GetRequiredPart<TreeView>("DocumentList");
    var original = tree.Items.ToArray();
    var rows = original.ToList();
    for (var i = 0; i < 30; i++) rows.Add(new($"row-{i}", null, $"Row {i}"));
    var viewport = session.Viewport;
    var diagnostics = session.EnableDiagnostics();
    foreach (var mode in new[] { ScrollFollow.End, ScrollFollow.Start, ScrollFollow.None })
    {
        scroll.Follow = mode;
        scroll.Height = 120;
        tree.SetItems(rows);
        yield return true;
        scroll.Offset = 40;
        yield return true;
        Check(40);
        var oldExtent = scroll.Extent;
        rows.Add(new($"added-{mode}", null, $"Added {mode}"));
        tree.SetItems(rows);
        yield return true;
        if (scroll.Extent <= oldExtent) throw new InvalidOperationException("The appended row did not enlarge the list.");
        CheckPositionAndIdle();
        scroll.Offset = 40;
        // A paused field already has this offset, so resize in the same step.
        scroll.Height = 80;
        yield return true;
        if (scroll.Bounds.Height != 80 || session.Viewport != viewport)
            throw new InvalidOperationException("Expected only the list panel to resize.");
        CheckPositionAndIdle();

        void CheckPositionAndIdle()
        {
            Check(mode switch
            {
                ScrollFollow.Start => 0,
                ScrollFollow.End => scroll.Extent - scroll.ViewportHeight,
                _ => 40
            });
            var before = diagnostics.Snapshot;
            if (session.NeedsUpdate || session.Update() || session.Update() ||
                diagnostics.Snapshot.Render.Completed != before.Render.Completed ||
                diagnostics.Snapshot.Present.Completed != before.Present.Completed)
                throw new InvalidOperationException($"Idle {mode} requested another frame.");
        }
    }
    scroll.Follow = ScrollFollow.None;
    scroll.Clear(UiProperties.Height);
    tree.SetItems(original);
    yield return true;
    Console.WriteLine("SCROLL_FOLLOW_START_END_PAUSE_IDLE_PASSED");

    void Check(float expected)
    {
        if (Math.Abs(scroll.Offset - expected) > 0.01f)
            throw new InvalidOperationException($"Expected {scroll.Follow} offset {expected}, got {scroll.Offset}.");
    }
}

static IEnumerable<bool> VerifyFocusRecovery(IUiSession session, DocumentForm view)
{
    var model = view.DataContext!;
    var draft = model.Name;
    var oldEditor = view.GetRequiredPart<TextBox>("NameEditor");
    Click(session, oldEditor);
    if (session.FocusedElement != oldEditor || oldEditor.SemanticId != "document.name")
        throw new InvalidOperationException("The original name field did not receive focus.");

    model.NameFieldRevision = 1;
    yield return true;
    var replacement = view.GetRequiredPart<TextBox>("NameEditor");
    if (!oldEditor.IsDisposed || replacement == oldEditor || !replacement.IsAttached ||
        replacement.SemanticId != oldEditor.SemanticId || session.FocusedElement != replacement || replacement.Value != draft)
        throw new InvalidOperationException("The recreated name field did not recover focus and the current draft.");

    session.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
    const string edited = "Edited after rebuild";
    if (!session.HandleInput(new(InputKind.Text, Text: edited)).Handled || replacement.Value != edited || model.Name != edited)
        throw new InvalidOperationException("Routed text did not reach the replacement editor and its document.");

    model.NameFieldRevision = null;
    yield return true;
    if (view.TryGetPart<TextBox>("NameEditor", out _) || !replacement.IsDisposed ||
        session.FocusedElement != view.CloseButton || model.ConfirmClose)
        throw new InvalidOperationException("Removing the name field did not move focus to Close.");
    session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter));
    session.HandleInput(new(InputKind.KeyUp, Key: UiKey.Enter));
    yield return true;
    if (!model.ConfirmClose || session.FocusedElement != view.Cancel || model.Name != edited)
        throw new InvalidOperationException("Enter on the fallback did not open the confirmation with the edited draft.");
    Console.WriteLine("FOCUS_RECOVERY_REPLACEMENT_INPUT_AND_FALLBACK_PASSED");
}

static IEnumerable<bool> VerifyModelessPopup(IUiSession session, DocumentForm view)
{
    view.DataContext!.ShowConfirmation(false);
    var scenario = view.PopupScenario;
    var trigger = view.PopupTrigger;
    var fallback = view.PopupFallback;
    var host = view.PopupLayer;
    scenario.IsVisible = true;
    yield return true;

    foreach (var key in new[] { UiKey.Escape, UiKey.Tab })
    {
        var popup = Open();
        if (!session.HandleInput(new(InputKind.KeyDown, Key: key)).Handled ||
            host.Popup != null || !popup.IsDisposed || session.FocusedElement != (key == UiKey.Escape ? trigger : fallback))
            throw new InvalidOperationException($"{key} did not close the popup and route focus correctly.");
        yield return true;
    }

    var hidden = Open();
    trigger.IsVisible = false;
    yield return true;
    if (host.Popup != null || !hidden.IsDisposed || session.FocusedElement != fallback)
        throw new InvalidOperationException("Hiding the trigger did not dispose the popup and focus the fallback.");

    trigger.IsVisible = true;
    yield return true;
    var detached = Open();
    scenario.Items.Remove(trigger);
    using (trigger)
    {
        yield return true;
        if (host.Popup != null || host.PopupOwner != null || !detached.IsDisposed || trigger.IsAttached ||
            session.FocusedElement != null)
            throw new InvalidOperationException("Detaching the trigger did not clean up the popup without restoring focus.");
    }
    Console.WriteLine("MODELESS_POPUP_ESCAPE_TAB_FALLBACK_DETACH_PASSED");

    Element Open()
    {
        Click(session, trigger);
        if (host.Popup is not { } popup || host.PopupOwner != trigger ||
            session.FocusedElement != popup.Children.Single())
            throw new InvalidOperationException("The trigger did not open an owned popup with its initial focus.");
        return popup;
    }
}

static SKColor[] HintStrip(IUiSession session, Rect anchor) =>
    ReadStrip(session, anchor.X + 8, anchor.Y + anchor.Height + 9);

static SKColor[] ReadStrip(IUiSession session, float left, float top)
{
#if HOSTED_FORM
    using var image = session.ReadbackOpenGLImage();
#else
    using var image = session.SnapshotRasterImage();
#endif
    using var bitmap = SKBitmap.FromImage(image);
    var scale = session.Viewport.Scale;
    var x = (int)(left * scale);
    var y = (int)(top * scale);
    return Enumerable.Range(x, 64).Select(column => bitmap.GetPixel(column, y)).ToArray();
}

static void Click(IUiSession session, Element target)
{
    var bounds = target.Bounds;
    var x = bounds.X + bounds.Width / 2;
    var y = bounds.Y + bounds.Height / 2;
    session.HandleInput(new(InputKind.PointerDown, x, y));
    session.HandleInput(new(InputKind.PointerUp, x, y));
}
