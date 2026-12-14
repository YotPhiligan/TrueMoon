using System.ComponentModel;
using System.Globalization;
using SessionForm;
using SkiaSharp;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Localization;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Resources;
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
    private readonly Image _closingPicture = closing.GetRequiredPart<Image>("Picture");
    private readonly Image _survivingPicture = surviving.GetRequiredPart<Image>("Picture");
    private IImageSource? _releasedPicture;
    private IImageSource? _livePicture;
    private Element? _secondPopupFocus;
    private int _survivingSubscriptions;
    private bool _postedActionRan;
    private long _discardedBeforeClose;

    private void Exercise()
    {
        Require(first.Id != second.Id && closing.IsAttached && surviving.IsAttached, "Expected two live forms.");
        _releasedPicture = CheckResources(first, closing);
        _livePicture = CheckResources(second, surviving);
        Require(!ReferenceEquals(_releasedPicture, _livePicture), "Two windows shared a decoded resource.");
        VerifyLocalization();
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
        Require(firstItem != null && firstItem.Parent == closing.PopupLayer.Popup &&
            _secondPopupFocus != null && _secondPopupFocus.Parent == surviving.PopupLayer.Popup &&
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
        var overlay = closing.PopupLayer;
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

    private void VerifyLocalization()
    {
        var ambient = CultureInfo.CurrentCulture;
        var ambientUi = CultureInfo.CurrentUICulture;
        var firstEditor = closing.GetRequiredPart<TextBox>("NameEditor");
        var save = closing.GetRequiredPart<Button>("LocalizedSave");
        var otherSave = surviving.GetRequiredPart<Button>("LocalizedSave");
        var message = closing.GetRequiredPart<Text>("OpenDocumentMessage");
        const string firstDraft = "Черновик 1";
        const string secondDraft = "Other draft";
        Require(first.Language.Current.Name == "en" && second.Language.Current.Name == "en" &&
            save.Value == "Save" && otherSave.Value == "Save" &&
            _firstMenu.MoreButton.AccessibleName == "Menu · F10" && _secondMenu.MoreButton.AccessibleName == "Menu · F10",
            "The application and framework catalogs did not start in the configured default language.");
        Require(message.Value == $"Open {_firstModel.Name} in Aether.", "The English message did not format both named arguments.");

        first.Focus(firstEditor);
        firstEditor.SelectAll();
        first.HandleInput(new(InputKind.Text, Text: firstDraft));
        first.HandleInput(new(InputKind.KeyDown, Key: UiKey.Left, Shift: true));
        var selection = (firstEditor.SelectionStart, firstEditor.SelectionLength);
        second.Focus(_editor);
        _editor.SelectAll();
        second.HandleInput(new(InputKind.Text, Text: secondDraft));

        Switch(UiKey.D);
        Require(first.Language.Current.Name == "ru-RU" && save.Value == "Сохранить" &&
            save.Tooltip == "Сохранить имя документа" && _firstMenu.MoreButton.AccessibleName == "Меню · F10",
            "The window did not resolve Russian in both catalogs using its parent culture.");
        Require(message.Value == "В Aether откройте документ Черновик 1.", "The Russian message did not reorder the named arguments.");
        first.HandleInput(new(InputKind.PointerMove, -1, -1));
        var semanticSave = first.CaptureSemantics(includeAccessibleNames: true).Nodes.Single(node => node.Id == "document.localized-save");
        Require(semanticSave.AccessibleName == "Сохранить документ" &&
            ReferenceEquals(save, closing.GetRequiredPart<Button>("LocalizedSave")), "Accessible text did not update on the retained control.");
        Require(ReferenceEquals(first.FocusedElement, firstEditor) && _firstModel.Name == firstDraft &&
            firstEditor.Value == firstDraft && selection == (firstEditor.SelectionStart, firstEditor.SelectionLength),
            "Changing language displaced the editor, focus, selection or draft.");
        Require(ReferenceEquals(second.FocusedElement, _editor) && _secondModel.Name == secondDraft &&
            _editor.Value == secondDraft && otherSave.Value == "Save" && second.Language.Current.Name == "en" &&
            _secondMenu.MoreButton.AccessibleName == "Menu · F10",
            "Changing the first window touched the second window.");
        Require(CultureInfo.CurrentCulture == ambient && CultureInfo.CurrentUICulture == ambientUi,
            "Changing a window language changed the shared UI thread culture.");

        var fallback = closing.GetRequiredPart<Text>("FallbackText");
        var missing = closing.GetRequiredPart<Text>("MissingText");
        Require(fallback.Value == "Available in English" && missing.Value == "⟦form.locale.missing⟧" &&
            missing.Tooltip == missing.Value, "The default-language fallback or missing-key placeholder was not applied.");
        var issues = first.Language.CaptureMissingKeys();
        Require(issues.Count == 2 && issues.Contains(("en", DocumentResources.MissingText)) &&
            issues.Contains(("ru-RU", DocumentResources.MissingText)) && second.Language.CaptureMissingKeys().Count == 1,
            "The missing-key diagnostics were not deduplicated and scoped to each window.");

        var count = closing.GetRequiredPart<Text>("DocumentCount");
        var archived = closing.GetRequiredPart<Text>("ArchivedCount");
        foreach (var (quantity, expected) in new (decimal, string)[]
        {
            (0, "0 документов"), (1, "1 документ"), (2, "2 документа"), (5, "5 документов"),
            (11, "11 документов"), (12, "12 документов"), (21, "21 документ"),
            (24, "24 документа"), (1.5m, "1,5 документа"), (1.0m, "1,0 документа")
        })
        {
            closing.DataContext = new ObservedDocument { DocumentCount = quantity };
            Require(count.Value == expected, $"Unexpected Russian plural for {quantity}: '{count.Value}'.");
            if (quantity == 21)
                Require(archived.Value == "21 archived documents", "An English fallback used Russian plural rules.");
        }
        closing.DataContext = _firstModel;
        Require(count.Value == "1 документ", "The original quantity was not restored after rebinding.");

        var saveRow = (HStack)save.Parent!;
        saveRow.Items.Remove(save);
        Switch(UiKey.E);
        Require(save.Value == "Сохранить", "The detached control kept receiving window language changes.");
        saveRow.Items.Insert(0, save);
        Require(save.Value == "Save" && count.Value == "1 document" && first.Language.Current.Name == "en" &&
            issues.Count == first.Language.CaptureMissingKeys().Count,
            "Switching back or reattaching a control did not restore English.");
        Require(message.Value == "Open Черновик 1 in Aether." &&
            ReferenceEquals(message, closing.GetRequiredPart<Text>("OpenDocumentMessage")),
            "Switching back did not format the same draft in English on the retained control.");
        first.Focus(firstEditor);
        firstEditor.SelectAll();
        first.HandleInput(new(InputKind.Text, Text: "After switch"));
        Require(ReferenceEquals(first.FocusedElement, firstEditor) && _firstModel.Name == "After switch" &&
            _secondModel.Name == secondDraft, "Input after switching language reached the wrong document.");

        first.Language.Select("fr-CA");
        Require(_firstMenu.MoreButton.AccessibleName == "Menu · F10" && save.Value == "Save" &&
            fallback.Value == "Available in English" && message.Value == "Open After switch in Aether.",
            "The combined catalog did not fall back for both sources.");
        Switch(UiKey.E);
        Console.WriteLine("LOCALIZATION_FALLBACK_PLURALS_AND_WINDOW_FOCUS_PASSED");
        Console.WriteLine("LOCALIZATION_CATALOG_COMPOSITION_PASSED");
        Console.WriteLine("LOCALIZATION_NAMED_ARGUMENTS_PASSED");

        void Switch(UiKey key) =>
            Require(first.HandleInput(new(InputKind.KeyDown, Key: key, Control: true, Shift: true)).Handled,
                "The Fluent window language shortcut did not activate.");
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
        Require(_closingPicture.Source == null, "The closed image control retained the decoded resource.");
        CheckReleased(_releasedPicture!);
        Require(ReferenceEquals(_livePicture, _survivingPicture.Source) && _livePicture!.Size == new Size(2, 2),
            "Closing the first window changed or freed the surviving image.");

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
        _secondModel.DocumentCount = 2;
    }

    private void CheckNextFrame()
    {
        CheckResourcePixels(second, surviving);
        Require(surviving.GetRequiredPart<Text>("DocumentCount").Value == "2 documents",
            "A quantity edit did not update the surviving form in English.");
        Require(surviving.GetRequiredPart<Text>("OpenDocumentMessage").Value == "Open Survivor in Aether.",
            "A document name edit did not update the surviving localized message.");
        Require(_editor.Value == "Survivor", "The surviving model stopped updating its editor.");
        second.Focus(_editor);
        second.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
        second.HandleInput(new(InputKind.Text, Text: "Still editing"));
        Require(_editor.IsFocused && _secondModel.Name == "Still editing" && _firstModel.Name == "Closed document",
            "Input after close did not reach only the surviving document.");
    }

    private static void ConfigureResources(UiResourceBuilder resources)
    {
        VerifyCatalogConflict();
        VerifyNamedTemplateDiagnostics();
        using var bitmap = new SKBitmap(2, 2);
        bitmap.Erase(new SKColor(61, 190, 35));
        using var encoded = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        var buffer = encoded.ToArray();
        resources.AddIcon(DocumentResources.Mark, VectorIcon.FromPath("M2 2H22V22H2Z"))
            .AddIcon(DocumentResources.InvalidIcon, VectorIcon.FromPath("invalid"))
            .AddImage(DocumentResources.Picture, buffer)
            .AddImage(DocumentResources.InvalidImage, [1, 2, 3])
            .UseLocalization(UiLocalizationCatalog.Compose("en", ("Argentis", UiTextResources.Framework),
                ("DocumentForm", DocumentResources.LoadLocalization())));
        Array.Clear(buffer);
    }

    private static void VerifyCatalogConflict()
    {
        var conflict = UiLocalizationCatalog.FromJson("en",
            ("en", """{ "argentis.menu.disclosure": "Conflict" }"""));
        try
        {
            UiLocalizationCatalog.Compose("en", ("Argentis", UiTextResources.Framework), ("ConflictingModule", conflict));
        }
        catch (ArgumentException error)
        {
            Require(error.Message.Contains("'argentis.menu.disclosure'", StringComparison.Ordinal) &&
                error.Message.Contains("'en'", StringComparison.Ordinal) &&
                error.Message.Contains("'Argentis'", StringComparison.Ordinal) &&
                error.Message.Contains("'ConflictingModule'", StringComparison.Ordinal),
                "The conflict diagnostic did not identify the key, culture and both sources.");
            return;
        }
        throw new InvalidOperationException("The combined catalog accepted the same key and culture from two sources.");
    }

    private static void VerifyNamedTemplateDiagnostics()
    {
        const string english = """{ "form.locale.openDocument": { "template": "Open {document} in {workspace}." } }""";
        const string wrongNames = """{ "form.locale.openDocument": { "template": "В {workspace} откройте {doc}." } }""";
        ExpectFormatError(() => UiLocalizationCatalog.FromJson("en",
            ("en", """{ "form.locale.openDocument": { "template": "Open {document" } }""")),
            "'en'", "Unclosed argument at position 6");
        ExpectFormatError(() => UiLocalizationCatalog.FromJson("en", ("en", english), ("ru", wrongNames)),
            "'ru'", "Expected named arguments [document, workspace], found [workspace, doc]");

        static void ExpectFormatError(Action load, string culture, string detail)
        {
            try { load(); }
            catch (FormatException error)
            {
                Require(error.Message.Contains("'form.locale.openDocument'", StringComparison.Ordinal) &&
                    error.Message.Contains(culture, StringComparison.Ordinal) &&
                    error.Message.Contains(detail, StringComparison.Ordinal),
                    $"The named message diagnostic lacked its key, culture or detail. Actual: {error.Message}");
                return;
            }
            throw new InvalidOperationException("The catalog accepted an invalid named message.");
        }
    }

    private static IImageSource CheckResources(IUiSession session, DocumentForm view)
    {
        var picture = view.GetRequiredPart<Image>("Picture").Source;
        Require(picture?.Size == new Size(2, 2) &&
            ReferenceEquals(picture, view.GetRequiredPart<Image>("SamePicture").Source) &&
            ReferenceEquals(picture, view.GetRequiredPart<Image>("AlternateImage").Source),
            "A registered image was not decoded, shared within a window or used as fallback.");
        Require(view.GetRequiredPart<Icon>("MissingIcon").Symbol == UiSymbol.Warning &&
            view.GetRequiredPart<Icon>("InvalidIcon").Symbol == UiSymbol.Info &&
            view.GetRequiredPart<Image>("MissingImage").Source == null &&
            view.GetRequiredPart<Image>("InvalidImage").Source == null, "Expected icon and image placeholders.");
        UiResourceIssue[] expected =
        [
            new(UiResourceKind.Icon, DocumentResources.MissingIcon.Name, UiResourceFailure.Missing),
            new(UiResourceKind.Icon, DocumentResources.InvalidIcon.Name, UiResourceFailure.InvalidData),
            new(UiResourceKind.Image, DocumentResources.MissingImage.Name, UiResourceFailure.Missing),
            new(UiResourceKind.Image, DocumentResources.InvalidImage.Name, UiResourceFailure.InvalidData)
        ];
        var issues = session.ResourceIssues;
        Require(issues.Count == expected.Length && expected.All(issues.Contains),
            "Expected one resolution issue per missing or invalid typed key.");
        return picture!;
    }

    private static void CheckResourcePixels(IUiSession session, DocumentForm view)
    {
        using var frame = session.Rendering is SkiaOpenGLSurface openGl
            ? openGl.ReadbackImage() : session.SnapshotRasterImage();
        using var bitmap = SKBitmap.FromImage(frame);
        var scale = session.Viewport.Scale;
        SKColor At(float x, float y) => bitmap.GetPixel((int)(x * scale), (int)(y * scale));
        SKColor Center(Rect bounds) => At(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        var vector = view.GetRequiredPart<Icon>("CustomIcon").Bounds;
        var missing = view.GetRequiredPart<Image>("MissingImage").Bounds;
        Require(Center(vector) == new SKColor(250, 12, 210), "The custom vector was not drawn into the surviving window.");
        Require(Center(view.GetRequiredPart<Image>("Picture").Bounds) == new SKColor(61, 190, 35) &&
            Center(view.GetRequiredPart<Image>("AlternateImage").Bounds) == new SKColor(61, 190, 35),
            "The primary or fallback image was not drawn into the surviving window.");
        Require(missing.Width == 20 && missing.Height == 20 &&
            At(missing.X + .5f, missing.Y + 10) != Center(missing),
            "The missing image did not draw a placeholder in its declared bounds.");
    }

    private static void CheckReleased(IImageSource picture)
    {
        try { _ = picture.Size; }
        catch (ObjectDisposedException) { return; }
        throw new InvalidOperationException("Closing a window left its decoded image alive.");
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
        builder.Setup(context => context.UseAlloy(options => options.UseSkiaOpenGL(fonts).UseExternalHost()
            .UseResources(ConfigureResources)));
        await using var app = builder.Build();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var token = timeout.Token;
        await app.StartAsync(token);
        var factory = app.Services.Resolve<IUiSessionFactory>() ?? throw new InvalidOperationException("Missing hosted session factory.");
        await using var dispatcher = new HostedUiDispatcher();
        HostedUiWindow Window(string title) => new(new SilkUiWindowOptions
        {
            Title = title, Width = 480, Height = 300, GraphicsApi = UiWindowGraphicsApi.OpenGL, FrameMode = UiFrameMode.OnDemand
        }, factory, () => new DocumentForm(new ObservedDocument(), showResources: true), null, dispatcher);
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
        Require(pair!._survivingPicture.Source == null, "The surviving image retained the decoded resource on close.");
        CheckReleased(pair!._livePicture!);
        await app.StopAsync(token);
        Console.WriteLine("RESOURCES_FALLBACK_AND_WINDOW_RELEASE_PASSED");
        Console.WriteLine("TWO_FORMS_ISOLATION_AND_CLOSE_PASSED");
    }
#else
    internal static void RunDirect(SkiaFontCatalog fonts)
    {
        var factory = IUiSessionFactory.ForBackendWithResources(new SkiaRasterRenderBackend(fonts),
            UiResourceCatalog.Create(ConfigureResources));
        var closing = new DocumentForm(new ObservedDocument(), showResources: true);
        var surviving = new DocumentForm(new ObservedDocument(), showResources: true);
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
        second.Dispose();
        Require(pair._survivingPicture.Source == null, "The surviving image retained the decoded resource on close.");
        CheckReleased(pair._livePicture!);
        Console.WriteLine("RESOURCES_FALLBACK_AND_WINDOW_RELEASE_PASSED");
        Console.WriteLine("TWO_FORMS_ISOLATION_AND_CLOSE_PASSED");
    }
#endif
}
