using AlloyPackageConsumer;
using SessionForm;
using SkiaSharp;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
#if HOSTED_FORM
using TrueMoon;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Dependencies;
using TrueMoon.Extensions.DependencyInjection;
#endif

var model = new DocumentModel();
var fonts = ConsumerFonts.Load();
DocumentForm? form;
IUiSession? observed;
#if HOSTED_FORM
form = null;
observed = null;
var builder = App.Builder(options => options.UseDI());
builder.Setup(context => context.UsePresentation(_ => form = new DocumentForm(model),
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
        exercise ??= Exercise(session, form!).GetEnumerator();
        if (!exercise.MoveNext()) window.Close();
    };
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
    await app.StartAsync(timeout.Token);
    await window.Completion.WaitAsync(timeout.Token);
    await app.StopAsync(timeout.Token);
}
#else
form = new DocumentForm(model);
var factory = IUiSessionFactory.ForBackend(new SkiaRasterRenderBackend(fonts));
using (var session = factory.Create(form, new RasterUiTarget(), new UiViewport(480, 300)))
{
    observed = session;
    using var signal = new AutoResetEvent(false);
    session.SetUpdateSignal(() => signal.Set());
    try
    {
        using var exercise = Exercise(session, form).GetEnumerator();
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
if (observed is not { IsDisposed: true } || form is not { IsDisposed: true, IsAttached: false } || model.SavedName != "Chapter")
    throw new InvalidOperationException("The form did not complete editing, save and owner cleanup.");
Console.WriteLine("SESSION_FORM_PASSED");

static IEnumerable<bool> Exercise(IUiSession session, DocumentForm view)
{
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
    Click(session, save);
    if (editor.Value != "Chapter" || view.DataContext?.SavedName != "Chapter")
        throw new InvalidOperationException("Routed editing and save did not update the document.");
    MoveToSave();
    do { yield return true; } while (HintStrip(session, region).SequenceEqual(baseline));
    ((ElementList)save.Parent!).Items.Remove(save);
    try
    {
        yield return true;
        if (!HintStrip(session, region).SequenceEqual(baseline)) throw new InvalidOperationException("Hint survived target detach.");
    }
    finally { save.Dispose(); }
    Console.WriteLine("TOOLTIP_SHOWN_LEAVE_DETACH_PASSED");

    Click(session, editor);
    session.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
    session.HandleInput(new(InputKind.Text, Text: "Unsaved"));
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

    void Tab(Button expected, bool backward)
    {
        session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Tab, Shift: backward));
        if (!expected.IsFocused) throw new InvalidOperationException("Tab escaped the dialog or moved in the wrong direction.");
    }

    void MoveToSave() => session.HandleInput(new(InputKind.PointerMove, region.X + region.Width / 2, region.Y + region.Height / 2));
}

static SKColor[] HintStrip(IUiSession session, Rect anchor)
{
#if HOSTED_FORM
    using var image = session.ReadbackOpenGLImage();
#else
    using var image = session.SnapshotRasterImage();
#endif
    using var bitmap = SKBitmap.FromImage(image);
    var scale = session.Viewport.Scale;
    var x = (int)((anchor.X + 8) * scale);
    var y = (int)((anchor.Y + anchor.Height + 9) * scale);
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
