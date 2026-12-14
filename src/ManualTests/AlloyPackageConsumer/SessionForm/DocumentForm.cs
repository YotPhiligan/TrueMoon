using System.ComponentModel;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Localization;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Resources;
using TrueMoon.Argentis.Views;

namespace SessionForm;

public class DocumentModel : ViewModel
{
    private readonly Func<string, CancellationToken, Task> _write;
    private readonly Func<Action, Task> _onOwner;
    private readonly DelegateUiCommand _save, _cancelSave;
    private CancellationTokenSource? _active;
    private string _name = "Untitled";
    private decimal _documentCount = 1;
    private int? _nameFieldRevision = 0;
    private string? _savedName;
    private string _saveStatus = "";
    private bool _confirmClose;
    private IReadOnlyList<DocumentAction> _actions = [];
    private DocumentDetails? _details;
    private UiImageKey? _previewKey;

    public DocumentModel(string fileName, Func<string, CancellationToken, Task> write, Func<Action, Task> onOwner)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        FileName = fileName;
        _write = write;
        _onOwner = onOwner;
        _save = new(StartSave, () => _active == null);
        _cancelSave = new(Cancel, () => _active is { IsCancellationRequested: false });
        MenuGroups = [new MenuGroup("document", "Document", [new MenuAction("save", "Save", Save)])];
    }
    public string FileName { get; }
    public string Name { get => _name; set => SetProperty(ref _name, value); }
    public decimal DocumentCount
    {
        get => _documentCount;
        set
        {
            if (_documentCount == value && _documentCount.Scale == value.Scale) return;
            _documentCount = value;
            OnPropertyChanged(nameof(DocumentCount));
        }
    }
    public int? NameFieldRevision { get => _nameFieldRevision; set => SetProperty(ref _nameFieldRevision, value); }
    public string? SavedName { get => _savedName; private set => SetProperty(ref _savedName, value); }
    public string SaveStatus { get => _saveStatus; private set => SetProperty(ref _saveStatus, value); }
    public bool ConfirmClose => _confirmClose;
    public void ShowConfirmation(bool visible) => SetProperty(ref _confirmClose, visible, nameof(ConfirmClose));
    public IUiCommand Save => _save;
    public IUiCommand CancelSave => _cancelSave;
    public Task PendingSave { get; private set; } = Task.CompletedTask;
    public IReadOnlyList<MenuGroup> MenuGroups { get; }
    public IReadOnlyList<DocumentAction> Actions { get => _actions; set => SetProperty(ref _actions, value); }
    public DocumentDetails? Details { get => _details; set => SetProperty(ref _details, value); }
    public UiImageKey? PreviewKey { get => _previewKey; set => SetProperty(ref _previewKey, value); }

    private void StartSave()
    {
        var submitted = Name;
        var attempt = new CancellationTokenSource();
        _active = attempt;
        SaveStatus = "Saving…";
        _save.Refresh();
        _cancelSave.Refresh();
        PendingSave = SaveAsync(submitted, attempt);
    }

    private void Cancel()
    {
        SaveStatus = "Cancelling…";
        _active!.Cancel();
        _cancelSave.Refresh();
    }

    private async Task SaveAsync(string submitted, CancellationTokenSource attempt)
    {
        using (attempt)
        {
            string status;
            bool committed = false;
            try
            {
                await _write(submitted, attempt.Token).ConfigureAwait(false);
                committed = true;
                status = "Saved";
            }
            catch (OperationCanceledException) when (attempt.IsCancellationRequested) { status = "Cancelled"; }
            catch (Exception error) { status = $"Save failed: {error.Message}"; }

            await _onOwner(() =>
            {
                _active = null;
                if (committed) SavedName = submitted;
                SaveStatus = status;
                _save.Refresh();
                _cancelSave.Refresh();
            }).ConfigureAwait(false);
        }
    }
}

public sealed record DocumentAction(string Id, string Title, Action Execute);

public sealed class DocumentDetails(string draft, params DocumentAction[] actions) : Bindable, INotifyPropertyChanged
{
    private string _draft = draft;
    private PropertyChangedEventHandler? _subscribers;
    public int Subscribers => _subscribers?.GetInvocationList().Length ?? 0;
    public string Draft { get => _draft; set => SetProperty(ref _draft, value); }
    public IReadOnlyList<DocumentAction> Actions { get; } = actions;

    event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged
    {
        add => _subscribers += value;
        remove => _subscribers -= value;
    }

    protected override void OnPropertyChanged(string? propertyName = null) =>
        _subscribers?.Invoke(this, new(propertyName));
}

public static class DocumentResources
{
    // Sharing a name across kinds makes the typed key part of the proof.
    public static readonly UiIconKey Mark = new("form.mark");
    public static readonly UiImageKey Picture = new("form.mark");
    public static readonly UiImageKey ResponsivePicture = new("form.image.responsive");
    public static readonly UiImageKey DarkPicture = new("form.image.dark-only");
    public static readonly UiIconKey MissingIcon = new("form.icon.missing");
    public static readonly UiIconKey InvalidIcon = new("form.icon.invalid");
    public static readonly UiImageKey MissingImage = new("form.image.missing");
    public static readonly UiImageKey InvalidImage = new("form.image.invalid");

    public static readonly UiTextKey Save = new("form.locale.save");
    public static readonly UiTextKey SaveHint = new("form.locale.saveHint");
    public static readonly UiTextKey SaveAccessible = new("form.locale.saveAccessible");
    public static readonly UiTextKey Russian = new("form.locale.russian");
    public static readonly UiTextKey English = new("form.locale.english");
    public static readonly UiTextKey Documents = new("form.locale.documents");
    public static readonly UiTextKey Archived = new("form.locale.archived");
    public static readonly UiTextKey OpenDocument = new("form.locale.openDocument");
    public static readonly UiTextKey Fallback = new("form.locale.fallback");
    public static readonly UiTextKey MissingText = new("form.locale.missing");

    public static UiLocalizationCatalog LoadLocalization() =>
        UiLocalizationCatalog.FromJson("en", ("en", Read("en")), ("ru", Read("ru")));

    private static string Read(string language)
    {
        using var stream = typeof(DocumentForm).Assembly.GetManifestResourceStream($"Form.Catalog.{language}.json")
            ?? throw new InvalidOperationException($"Missing embedded catalog '{language}'.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

public sealed class DocumentForm : View<DocumentModel>
{
    private readonly Dictionary<string, DocumentModel> _documents;
    public IOverlayHost PopupLayer => (IOverlayHost)Child!;

    public DocumentForm(DocumentModel first, params DocumentModel[] others) : this(first, false, others) { }

    public DocumentForm(DocumentModel first, bool showResources, params DocumentModel[] others)
    {
        DocumentModel[] documents = [first, .. others];
        _documents = documents.ToDictionary(document => document.FileName, StringComparer.Ordinal);
        Content(first, ui =>
        {
            var body = ui.VStack();
            var details = ui.Border().Named("DetailsPanel").IsVisible(false);
            var detailsContext = details.BindContext(static data => data.Details, blockInputUntilUpdated: true);
            details.Content(ui.VStack(
                ui.VStack().Named("DetailsActions").BindItems(detailsContext, static data => data.Actions,
                    static action => new ActionButton(action), static action => action.Id,
                    blockInputUntilUpdated: true, rebind: static (element, action) => ((ActionButton)element).Present(action)),
                ui.TextBox().Named("DetailsDraft").BindTwoWay(TextBox.ValueProperty, detailsContext, static data => data.Draft)));
            var drag = ui.Create<FormDragTarget>().Named("DragTarget").IsVisible(false);
            var prompt = ui.Text("Input prompt").Named("InputBlockPrompt").IsVisible(false)
                .WithInputBlock(drag.Element, whileDismissalIsActive: true);
            prompt.Element.WithDismissal(() => prompt.Element.IsVisible = false);
            var overlays = ui.OverlayHost(ui.Grid().WithColumns("Auto, *").WithRows("*")
                .Cell(0, 0, ui.ScrollViewer(ui.TreeView().Named("DocumentList").AccessibleName("Documents")
                    .Configure(tree => tree.SetItems(documents.Select(document =>
                        new TreeItem(document.FileName, null, document.FileName, UiSymbol.File))))
                    .OnSelectionChanged(id =>
                    {
                        if (id != null) DataContext = _documents[id];
                    })).Width(120).Named("DocumentScroll"))
                .Cell(0, 1, body)).WithInputBlock(drag.Element);
            body.WithChildren(
                ui.MenuBar().BindGroups(data => data.MenuGroups).Named("DocumentMenu")
                    .WithDisclosureAccessibleName(UiTextResources.MenuDisclosure)
                    .Configure(menu => menu.HorizontalAlignment = LayoutAlignment.Start),
                ui.Text("Document name"),
                ui.Create<ConditionalContent<int?>>(UiArgument.Named("state", 0),
                        UiArgument.Named("factory", (Func<int?, Element?>)CreateNameEditor))
                    .Bind(ConditionalContent<int?>.StateProperty, data => data.NameFieldRevision)
                    .WithFocusShortcut(new(UiKey.S, Control: true), static data => data.Save)
                    .WithFocusRecovery(() => this.CloseButton),
                ui.Button("Close").Named("CloseButton").OnClick(() => DataContext?.ShowConfirmation(true)),
                ui.HStack(ui.Button("Cancel save").Named("CancelSave").WithCommand(data => data.CancelSave),
                    ui.Text().Named("SaveStatus").Bind(Text.ValueProperty, data => data.SaveStatus)),
                ui.Button("Save").Named("SaveButton").Tooltip("Save the document name")
                    .WithCommand(data => data.Save),
                ui.HStack(
                    ui.Button("Details").Named("PopupTrigger").WithPopup(static _ =>
                    {
                        var action = new Button("Popup action");
                        return new VStack().WithChildren(action).WithPopupFocus(() => action);
                    }, () => this.PopupFallback),
                    ui.Button("Next").Named("PopupFallback"))
                    .Named("PopupScenario").SetValue(UiProperties.Visible, false),
                drag,
                prompt,
                ui.VStack(ui.VStack().Named("DocumentActions")
                    .BindItems(static data => data.Actions, static action => new ActionButton(action),
                        static action => action.Id, blockInputUntilUpdated: true,
                        rebind: static (element, action) => ((ActionButton)element).Present(action)))
                    .Named("DocumentActionArea").IsVisible(false),
                details,
                ui.HStack(ui.Button("Discard").Named("Discard").OnClick(() =>
                    {
                        if (DataContext is { } data) { data.Name = data.SavedName ?? ""; data.ShowConfirmation(false); }
                    }),
                    ui.Button("Cancel").Named("Cancel").OnClick(() => DataContext?.ShowConfirmation(false)))
                    .Bind(UiProperties.Visible, data => data.ConfirmClose)
                    .WithDialogFocus(() => this.GetRequiredPart<Button>("Cancel"), () => DataContext?.ShowConfirmation(false)));
            if (showResources)
            {
                body.Element.Add(ui.HStack(
                    ui.Icon(DocumentResources.Mark).Named("CustomIcon").Foreground(new Color(250, 12, 210)).Width(20).Height(20),
                    ui.Icon(DocumentResources.MissingIcon).Named("MissingIcon").Width(20).Height(20),
                    ui.Icon(DocumentResources.InvalidIcon, UiSymbol.Info).Named("InvalidIcon").Width(20).Height(20),
                    ui.Image(DocumentResources.Picture).Named("Picture").Width(20).Height(20),
                    ui.Image(DocumentResources.Picture).Named("SamePicture").Width(20).Height(20),
                    ui.Image(DocumentResources.MissingImage).Named("MissingImage").Width(20).Height(20),
                    ui.Image(DocumentResources.InvalidImage).Named("InvalidImage").Width(20).Height(20),
                    ui.Image(DocumentResources.MissingImage, DocumentResources.Picture).Named("AlternateImage").Width(20).Height(20),
                    ui.Image(DocumentResources.ResponsivePicture).Named("ResponsiveImage"),
                    ui.Image(DocumentResources.ResponsivePicture).Named("SameResponsiveImage"),
                    ui.Image().BindImageKey(static data => data.PreviewKey, fallback: DocumentResources.ResponsivePicture)
                        .Named("BoundImage"),
                    ui.Image(DocumentResources.DarkPicture, DocumentResources.ResponsivePicture).Named("ThemeFallbackImage").Width(20).Height(20)).Element);
                body.Element.Add(ui.VStack(
                    ui.HStack(
                        ui.Button(DocumentResources.Save).Named("LocalizedSave").SemanticId("document.localized-save")
                            .Tooltip(DocumentResources.SaveHint).AccessibleName(DocumentResources.SaveAccessible)
                            .WithCommand(data => data.Save),
                        ui.Button(DocumentResources.Russian).WithLanguage("ru-RU", new(UiKey.D, Control: true, Shift: true)),
                        ui.Button(DocumentResources.English).WithLanguage("en", new(UiKey.E, Control: true, Shift: true))),
                    ui.HStack(ui.Text().BindText(DocumentResources.Documents, data => data.DocumentCount).Named("DocumentCount"),
                        ui.Text().BindText(DocumentResources.Archived, data => data.DocumentCount).Named("ArchivedCount")),
                    ui.HStack(ui.Text(DocumentResources.Fallback).Named("FallbackText"),
                        ui.Text(DocumentResources.MissingText).Tooltip(DocumentResources.MissingText).Named("MissingText")),
                    ui.Text().BindMessage(DocumentResources.OpenDocument, static data => data.Name,
                        static name => new Dictionary<string, object?> { ["document"] = name, ["workspace"] = "Aether" })
                        .Named("OpenDocumentMessage"))
                    .Named("LocalizedControls").Element);
            }
            return overlays.Element;
        });
    }

    private sealed class ActionButton : Button
    {
        private DocumentAction _action;

        internal ActionButton(DocumentAction action) : base(action.Title)
        {
            _action = action;
            SemanticId = action.Id;
            this.OnClick(() => _action.Execute());
        }

        internal void Present(DocumentAction action)
        {
            _action = action;
            Value = action.Title;
        }
    }

    public void FocusNameAfterLayout() =>
        RequestFocusAfterLayout(this.GetRequiredPart<TextBox>("NameEditor"), onFocused: static editor => editor.SelectAll());

    protected override void OnContentPrepared()
    {
        SynchronizeSelection();
        DataContextChanged += SynchronizeSelection;
    }

    // A new revision rebuilds the field for the current document. A null revision removes it.
    private TextBox? CreateNameEditor(int? revision) => revision.HasValue
        ? new TextBox().NamedOptional("NameEditor").SemanticId("document.name")
            .BindTwoWay(TextBox.ValueProperty, this, (DocumentModel data) => data.Name)
        : null;

    private void SynchronizeSelection()
    {
        var id = DataContext is { } current && ReferenceEquals(_documents.GetValueOrDefault(current.FileName), current)
            ? current.FileName : null;
        var list = this.DocumentList;
        if (list.SelectedId != id) list.Select(id);
    }

    public override void Dispose()
    {
        base.Dispose();
        DataContextChanged -= SynchronizeSelection;
    }
}

public sealed class FormDragTarget() : Button("Drag target")
{
    private bool _dragging;
    public int Presses { get; private set; }
    public int Releases { get; private set; }
    public int Cancellations { get; private set; }

    public override bool HandleInput(UiInput input, IInputContext context)
    {
        if (input.Kind == InputKind.PointerDown)
        {
            context.Focus(this);
            context.Capture(this);
            _dragging = true;
            Presses++;
            return true;
        }
        if (input.Kind != InputKind.PointerUp || !_dragging) return false;
        _dragging = false;
        context.ReleaseCapture(this);
        Releases++;
        return true;
    }

    public override void OnInputCancelled()
    {
        Cancellations++;
        _dragging = false;
    }
}
