using System.ComponentModel;
using SessionForm;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Styling;
#if HOSTED_FORM
using TrueMoon;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Dependencies;
using TrueMoon.Extensions.DependencyInjection;
#endif

namespace AlloyPackageConsumer;

internal sealed class TwoFormScenario(IUiSession first, IUiSession second, DocumentForm closing, DocumentForm surviving)
{
    private readonly MenuBar _firstMenu = closing.GetRequiredPart<MenuBar>("DocumentMenu");
    private readonly MenuBar _secondMenu = surviving.GetRequiredPart<MenuBar>("DocumentMenu");
    private readonly TextBox _editor = surviving.GetRequiredPart<TextBox>("NameEditor");
    private readonly ObservedDocument _firstModel = (ObservedDocument)closing.DataContext!;
    private readonly ObservedDocument _secondModel = (ObservedDocument)surviving.DataContext!;
    private readonly Theme _paper = Theme.Light with { Id = "document", ReduceMotion = true };
    private readonly Theme _ink = Theme.Dark with { Id = "document", ReduceMotion = true };
    private readonly UiDiagnostics _diagnostics = first.EnableDiagnostics();
    private Element? _secondPopupFocus;
    private int _survivingSubscriptions;
    private bool _postedActionRan;
    private long _discardedBeforeClose;

    private void Exercise()
    {
        Require(first.Id != second.Id && closing.IsAttached && surviving.IsAttached, "Expected two live forms.");
        VerifyInputBlock();
        first.Themes.Register(_paper);
        second.Themes.Register(_ink);
        second.Themes.Select("document");
        first.Themes.Select("document");
        Require(closing.Theme == _paper && surviving.Theme == _ink && _editor.Theme == _ink,
            "The same theme ID did not resolve independently in each form.");

        var closeButton = closing.GetRequiredPart<Button>("CloseButton");
        first.Focus(closeButton);
        second.Focus(_editor);
        OpenMenu(first);
        Require(_firstMenu.IsMenuOpen && !_secondMenu.IsMenuOpen && _editor.IsFocused,
            "Opening the first popup changed the second form.");
        var firstItem = first.FocusedElement;
        OpenMenu(second);
        _secondPopupFocus = second.FocusedElement;
        Require(firstItem != null && firstItem.Parent == ((OverlayHost)closing.Child!).Popup &&
            _secondPopupFocus != null && _secondPopupFocus.Parent == ((OverlayHost)surviving.Child!).Popup &&
            firstItem != _secondPopupFocus && first.FocusedElement == firstItem && firstItem.IsFocused,
            "The two menus did not keep separate popups and focused items.");
        first.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape));
        Require(firstItem!.IsDisposed && !_firstMenu.IsMenuOpen && _firstMenu.MoreButton.IsFocused,
            "Escape did not dismiss only the first popup and return its focus.");
        CheckSurvivingPopup();
        _survivingSubscriptions = _secondModel.Subscribers;
        Require(_firstModel.Subscribers > 0 && _survivingSubscriptions > 0, "Expected live form bindings.");
    }

    private void VerifyInputBlock()
    {
        var target = closing.GetRequiredPart<FormDragTarget>("DragTarget");
        var other = surviving.GetRequiredPart<FormDragTarget>("DragTarget");
        var overlay = closing.GetRequiredPart<OverlayHost>("PopupLayer");
        var owner = closing.GetRequiredPart<Button>("CloseButton");
        target.IsVisible = other.IsVisible = true;
        first.HandleInput(new(InputKind.PointerMove, -1, -1));
        second.HandleInput(new(InputKind.PointerMove, -1, -1));
        Require(target.Bounds.Width > 0 && other.Bounds.Width > 0, "Drag targets were not laid out.");

        Require(Send(first, target, InputKind.PointerDown).PointerCaptured, "The first drag did not capture input.");
        var hint = new Text("Hint");
        overlay.Open(owner, hint, owner.Bounds, first, tooltip: true);
        Require(Send(first, target, InputKind.PointerMove).PointerCaptured && ReferenceEquals(overlay.Popup, hint) &&
            target.Cancellations == 0, "A visible hint cancelled or blocked the drag.");
        Send(first, target, InputKind.PointerUp);
        Require(target.Releases == 1, "The drag did not finish through the hint.");

        Require(Send(first, target, InputKind.PointerDown).PointerCaptured, "The second drag did not capture input.");
        var popup = new Button("Popup") { Width = 70, Height = 24 };
        overlay.Open(owner, popup, new Rect(0, 0, 1, 1), first);
        Require(!Send(first, target, InputKind.PointerMove).PointerCaptured && target.Cancellations == 1,
            "An interactive popup did not cancel focused capture exactly once.");
        Require(!first.TryFocus(target) && Send(second, other, InputKind.PointerDown).PointerCaptured,
            "The blocker admitted focus or blocked the other session.");
        Send(second, other, InputKind.PointerUp);
        Require(other.Releases == 1 && other.Cancellations == 0, "The second form lost its gesture.");

        Require(Send(first, target, InputKind.PointerDown).Handled && popup.IsDisposed,
            "The outside press did not dismiss the popup.");
        Send(first, target, InputKind.PointerUp);
        Require(target.Presses == 2 && target.Releases == 1 && target.Cancellations == 1,
            "Dismissal passed input through to the blocked target.");
        Require(Send(first, target, InputKind.PointerDown).PointerCaptured, "The target remained blocked after dismissal.");
        Send(first, target, InputKind.PointerUp);
        Require(target.Releases == 2, "The next drag did not complete.");

        Require(Send(first, target, InputKind.PointerDown).PointerCaptured, "The drag before showing inline tools did not start.");
        var prompt = closing.GetRequiredPart<Text>("InputBlockPrompt");
        prompt.IsVisible = true;
        Require(!Send(first, target, InputKind.PointerMove).PointerCaptured && target.Cancellations == 2,
            "The inline prompt did not cancel its target's capture exactly once.");
        Require(Send(first, target, InputKind.PointerDown).Handled && !prompt.IsVisible && target.Presses == 4,
            "The inline prompt forwarded the outside press to the blocked target.");
        target.IsVisible = other.IsVisible = false;
        Console.WriteLine("INPUT_BLOCK_CAPTURE_DISMISSAL_TOOLTIP_ISOLATION_PASSED");

        static UiInputResult Send(IUiSession session, FormDragTarget element, InputKind kind) =>
            session.HandleInput(new(kind, element.Bounds.X + element.Bounds.Width / 2,
                element.Bounds.Y + element.Bounds.Height / 2));
    }

    private void PrepareClose()
    {
        var editor = closing.GetRequiredPart<TextBox>("NameEditor");
        first.Focus(editor);
        _firstMenu.CloseDelay = TimeSpan.FromMinutes(1);
        first.HandleInput(new(InputKind.PointerMove, _firstMenu.MoreButton.Bounds.X + 2, _firstMenu.MoreButton.Bounds.Y + 2));
        Require(_firstMenu.IsExpanded && !_firstMenu.NeedsFrame, "The menu should be idle before the pointer leaves.");
        first.HandleInput(new(InputKind.PointerMove, editor.Bounds.X + 2, editor.Bounds.Y + 2));
        Require(_firstMenu.IsExpanded && _firstMenu.RevealProgress == 1 && _firstMenu.NeedsFrame,
            "The delayed menu collapse was not armed before close.");

        _discardedBeforeClose = _diagnostics.Snapshot.Queue.Discarded;
        first.Post(() => _postedActionRan = true);
        Require(_diagnostics.Snapshot.Queue.Pending > 0, "No deferred UI work was queued before close.");
    }

    private void AfterClose()
    {
        var queue = _diagnostics.Snapshot.Queue;
        Require(first.IsDisposed && closing.IsDisposed && !closing.IsAttached && _firstMenu.IsDisposed &&
            !_firstMenu.NeedsFrame && !_postedActionRan && queue.Pending == 0 && queue.Discarded > _discardedBeforeClose,
            "Closing the first form did not cancel its delayed collapse and queued callback.");
        Require(_firstModel.Subscribers == 0 && _secondModel.Subscribers == _survivingSubscriptions,
            "Closing one form changed the wrong model subscriptions.");
        _firstModel.Name = "Closed document";
        CheckSurvivingPopup();
        second.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape));
        Require(!_secondMenu.IsMenuOpen && _secondMenu.MoreButton.IsFocused, "Escape did not work in the surviving form.");
        _secondModel.Name = "Survivor";
    }

    private void CheckNextFrame()
    {
        Require(_editor.Value == "Survivor", "The surviving model stopped updating its editor.");
        second.Focus(_editor);
        second.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        second.HandleInput(new(InputKind.Text, Text: "Still editing"));
        Require(_editor.IsFocused && _secondModel.Name == "Still editing" && _firstModel.Name == "Closed document",
            "Input after close did not reach only the surviving document.");
    }

    private void CheckSurvivingPopup() =>
        Require(!second.IsDisposed && surviving.IsAttached && surviving.Theme == _ink && _secondMenu.IsMenuOpen &&
            _secondPopupFocus is { IsFocused: true, IsAttached: true } && second.FocusedElement == _secondPopupFocus,
            "The surviving form lost its theme, popup or focused menu item.");

    private static void OpenMenu(IUiSession session)
    {
        session.HandleInput(new(InputKind.KeyDown, Key: UiKey.F10));
        session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Down));
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    // Count subscriptions made by the real bindings on this borrowed model.
    private sealed class ObservedDocument() : DocumentModel("Untitled.txt", (_, _) => Task.CompletedTask,
        action => { action(); return Task.CompletedTask; }), INotifyPropertyChanged
    {
        internal int Subscribers { get; private set; }
        event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged
        {
            add { PropertyChanged += value; Subscribers++; }
            remove { PropertyChanged -= value; Subscribers--; }
        }
    }

#if HOSTED_FORM
    internal static async Task RunHostedAsync(SkiaFontCatalog fonts)
    {
        var builder = App.Builder(options => options.UseDI());
        builder.Setup(context => context.UseAlloy(options => options.UseSkiaOpenGL(fonts).UseExternalHost()));
        await using var app = builder.Build();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var token = timeout.Token;
        await app.StartAsync(token);
        var factory = app.Services.Resolve<IUiSessionFactory>() ?? throw new InvalidOperationException("Missing hosted session factory.");
        await using var dispatcher = new HostedUiDispatcher();
        HostedUiWindow Window(string title) => new(new SilkUiWindowOptions
        {
            Title = title, Width = 480, Height = 300, GraphicsApi = UiWindowGraphicsApi.OpenGL, FrameMode = UiFrameMode.OnDemand
        }, factory, () => new DocumentForm(new ObservedDocument()), null, dispatcher);
        await using var firstWindow = Window("First document");
        await using var secondWindow = Window("Second document");
        async Task<IUiSession> Open(HostedUiWindow window)
        {
            var ready = new TaskCompletionSource<IUiSession>(TaskCreationOptions.RunContinuationsAsynchronously);
            void Presented(IUiSession session) => ready.TrySetResult(session);
            window.FramePresented += Presented;
            try { await window.StartAsync(token); return await ready.Task.WaitAsync(token); }
            finally { window.FramePresented -= Presented; }
        }
        var first = await Open(firstWindow);
        var second = await Open(secondWindow);
        TwoFormScenario? pair = null;
        await second.InvokeAsync(() =>
        {
            pair = new(first, second, (DocumentForm)first.Root, (DocumentForm)second.Root);
            pair.Exercise();
        }, token);
        Task<bool> PrepareClose(UiCloseReason reason) { pair!.PrepareClose(); return Task.FromResult(true); }
        firstWindow.Closing += PrepareClose;
        try { Require(await firstWindow.RequestCloseAsync(token), "The first window did not close."); }
        finally { firstWindow.Closing -= PrepareClose; }
        var frame = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void CheckFrame(IUiSession session)
        {
            secondWindow.FramePresented -= CheckFrame;
            try { pair!.CheckNextFrame(); frame.SetResult(); }
            catch (Exception error) { frame.SetException(error); }
        }
        await second.InvokeAsync(() => { pair!.AfterClose(); secondWindow.FramePresented += CheckFrame; }, token);
        await frame.Task.WaitAsync(token);
        Require(await secondWindow.RequestCloseAsync(token), "The surviving window did not close.");
        await app.StopAsync(token);
        Console.WriteLine("TWO_FORMS_ISOLATION_AND_CLOSE_PASSED");
    }
#else
    internal static void RunDirect(IUiSessionFactory factory)
    {
        var closing = new DocumentForm(new ObservedDocument());
        var surviving = new DocumentForm(new ObservedDocument());
        using var first = factory.Create(closing, new RasterUiTarget(), new UiViewport(480, 300));
        using var second = factory.Create(surviving, new RasterUiTarget(), new UiViewport(480, 300));
        Require(first.Update() && second.Update(), "Expected an initial frame from each raster session.");
        var pair = new TwoFormScenario(first, second, closing, surviving);
        pair.Exercise();
        pair.PrepareClose();
        first.Dispose();
        pair.AfterClose();
        Require(second.Update(), "The surviving form did not render after the first closed.");
        pair.CheckNextFrame();
        Console.WriteLine("TWO_FORMS_ISOLATION_AND_CLOSE_PASSED");
    }
#endif
}
