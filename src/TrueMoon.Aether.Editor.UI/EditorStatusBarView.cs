using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using System.ComponentModel;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Contract for the editor status bar view.</summary>
public interface IEditorStatusBarView : IView<IEditorStatusBarViewModel>
{
    Text Summary { get; }
}


/// <summary>Compact retained status segments that open popups in the attached tree.</summary>
public sealed class EditorStatusBarView : View<IEditorStatusBarViewModel>, IEditorStatusBarView, IUiInputObserver, IUiFrameParticipant
{
    Text IEditorStatusBarView.Summary => this.SummaryButton;

    private readonly IFactory<IEditorStatusPopupView, EditorStatusPopupArguments> _popups;
    private IOverlayHost? _popupHost;
    private (Element Popup, Element Trigger)? _pendingOverflow;
    /// <inheritdoc />
    public bool NeedsFrame => IsAttached && (_pendingOverflow != null || _popupHost != ActivePopupHost ||
        this.Bar.KeepBackdropVisible != KeepsBackdropVisible);
    private IOverlayHost? ActivePopupHost => _popupHost?.PopupOwner is { } owner &&
        (ReferenceEquals(owner, this.SummaryButton) || ReferenceEquals(owner, this.PreviewButton) ||
         ReferenceEquals(owner, this.SourceButton) || ReferenceEquals(owner, this.DetailsButton)) ? _popupHost : null;
    private bool KeepsBackdropVisible => ActivePopupHost != null || DataContext is { } model &&
        (model.HasError || model.Kind is EditorStatusKind.Busy or EditorStatusKind.Error or EditorStatusKind.Waiting ||
        model.HasSource && model.SourceKind is EditorStatusKind.Busy or EditorStatusKind.Waiting);
    /// <inheritdoc />
    public int InputPriority => 10;
    /// <inheritdoc />
    public void AdvanceFrame(TimeSpan elapsed, IInputContext context)
    {
        var pending = _pendingOverflow;
        _pendingOverflow = null;
        if (pending is { } overflow && _popupHost is { } host && this.Bar.OverflowedItems.Contains(overflow.Trigger))
        {
            if (ReferenceEquals(host.Popup, overflow.Popup) && ReferenceEquals(host.PopupOwner, overflow.Trigger))
                host.Close(false);
            // The root overlay may already have dismissed the hidden trigger this frame.
            if (overflow.Popup.IsDisposed && host.PopupOwner == null && context.FocusedElement == null)
                context.TryFocus(this.DetailsButton);
        }
        _popupHost = ActivePopupHost;
        UpdateBackdrop();
    }
    /// <summary>Creates a parent-owned view on its UI owner thread.</summary>
    public EditorStatusBarView(IEditorStatusBarViewModel model, IViewStyle<EditorStatusBarView> style,
        IFactory<IEditorStatusPopupView, EditorStatusPopupArguments> popups)
    {
        ArgumentNullException.ThrowIfNull(model); ArgumentNullException.ThrowIfNull(style); ArgumentNullException.ThrowIfNull(popups);
        _popups = popups;
        Content(model, ui =>
        {
            var summary = ui.Create<SegmentButton, (UiSymbol Symbol, string Name)>((UiSymbol.Check, "Состояние редактора · открыть сведения"))
                .Bind(Text.ValueProperty, x => x.Summary)
                .Bind(SegmentButton.KindProperty, x => x.Kind)
                .OnActivated((button, input) => Open(input, button, preview: false))
                .Element.Named<Button>("SummaryButton");
            const string cancelHint = "Отменить текущую операцию";
            var cancel = ui.Create<SegmentButton, (UiSymbol Symbol, string Name)>((UiSymbol.Close, cancelHint))
                .Value("Отмена").Tooltip(cancelHint)
                .Bind(UiProperties.Visible, x => x.CanCancel).WithCommand(static data => data.CancelCommand)
                .Element.Named<Button>("CancelButton");
            var entities = ui.Create<SegmentLabel, UiSymbol>(UiSymbol.Objects).Bind(Text.ValueProperty, x => x.EntityText)
                .Element.Named<Text>("Entities");
            var preview = ui.Create<SegmentButton, (UiSymbol Symbol, string Name)>((UiSymbol.Preview, "Управление Edit Preview"))
                .Bind(Text.ValueProperty, x => x.PreviewSummary)
                .OnActivated((button, input) => Open(input, button, preview: true))
                .Element.Named<Button>("PreviewButton");
            var source = ui.Create<SegmentButton, (UiSymbol Symbol, string Name)>((UiSymbol.Build, "Состояние исходников"))
                .Bind(Text.ValueProperty, x => x.SourceSummary)
                .Bind(UiProperties.Visible, x => x.HasSource)
                .Bind(SegmentButton.KindProperty, x => x.SourceKind)
                .OnActivated((button, input) => Open(input, button, preview: false))
                .Element.Named<Button>("SourceButton");
            var details = ui.Create<DetailsAction>().OnActivated((button, input) => Open(input, button, preview: false))
                .Element.Named<IconButton>("DetailsButton");
            return ui.Create<StatusBar>(
                UiArgument.Named("primary", summary),
                UiArgument.Named("action", cancel),
                UiArgument.Named("secondary", new Element[] { entities, preview, source }),
                UiArgument.Named("details", details)).Named("Bar");
        });
        this.WithViewStyle(style);
    }

    /// <inheritdoc />
    protected override void OnContentPrepared()
    {
        var bar = this.Bar;
        var preview = this.PreviewButton;
        var source = this.SourceButton;
        void OverflowChanged()
        {
            if (_popupHost is { Popup: { } popup, PopupOwner: { } owner } &&
                (ReferenceEquals(owner, preview) || ReferenceEquals(owner, source)) && bar.OverflowedItems.Contains(owner))
                _pendingOverflow = (popup, owner);
        }
        void Attachment()
        {
            if (IsAttached) return;
            _pendingOverflow = null;
            _popupHost = null;
        }
        bar.OverflowChanged += OverflowChanged;
        AttachmentChanged += Attachment;
        Own(new DisposableAction(() =>
        {
            bar.OverflowChanged -= OverflowChanged;
            AttachmentChanged -= Attachment;
        }));
        this.ObservePropertyChanged(this, Changed, SynchronizeContext);
    }
    private void Changed(object? sender, PropertyChangedEventArgs args)
    {
        if (string.IsNullOrEmpty(args.PropertyName) || args.PropertyName is nameof(IEditorStatusBarViewModel.Kind) or
            nameof(IEditorStatusBarViewModel.HasError) or nameof(IEditorStatusBarViewModel.SourceKind) or nameof(IEditorStatusBarViewModel.HasSource))
            UpdateBackdrop();
    }
    private void UpdateBackdrop() => this.Bar.KeepBackdropVisible = KeepsBackdropVisible;
    private void SynchronizeContext()
    {
        IsEnabled = DataContext != null;
        if (ActivePopupHost?.Popup is IEditorStatusPopupView popup)
            popup.DataContext = DataContext;
        UpdateBackdrop();
    }

    private void Open(IInputContext context, Element trigger, bool preview)
    {
        if (OverlayHost.FindFor(trigger) is not { } host) return;
        if (ReferenceEquals(host.PopupOwner, trigger))
        {
            host.Close();
            _popupHost = null;
            UpdateBackdrop();
            return;
        }
        if (DataContext == null) return;
        var contract = _popups.Create(new(preview));
        if (contract is not View popup) throw new InvalidOperationException("Status popup factory must return a View.");
        var anchor = new Rect(trigger.Bounds.X, Bounds.Y, trigger.Bounds.Width, Bounds.Height);
        try
        {
            contract.DataContext = DataContext;
            host.Open(trigger, popup, anchor, context, trigger);
            _popupHost = host;
            contract.FocusFirst(context);
            UpdateBackdrop();
        }
        catch (Exception original)
        {
            if (popup.Parent == null && !popup.IsDisposed)
                try { popup.Dispose(); }
                catch (Exception cleanup) { throw new AggregateException(original, cleanup); }
            throw;
        }
    }
    /// <inheritdoc />
    public bool PreviewInput(UiInput input, IInputContext context)
    {
        if (ActivePopupHost is not { PopupOwner: { } owner } host) return false;
        if (input.Kind == InputKind.KeyDown && input.Key == UiKey.Tab) host.Close();
        else if (input.Kind == InputKind.PointerDown && Bounds.Contains(input.X, input.Y) && !owner.Bounds.Contains(input.X, input.Y))
            host.Close(false);
        return false;
    }

    internal sealed class DetailsAction : IconButton
    {
        public DetailsAction() : base(UiSymbol.Info, "Сведения о редакторе")
        { Clear(UiProperties.Width); Clear(UiProperties.Height); }
        protected override float ThemeBorderWidth => 0;
        protected override Color ThemeBackground => IsPressed ? Theme.ControlPressed : IsHovered ? Theme.ControlHover : Color.Transparent;
    }
    internal sealed class SegmentButton : Button
    {
        internal static readonly UiProperty<EditorStatusKind> KindProperty = new("Kind", EditorStatusKind.Ready);
        private readonly UiSymbol _symbol;
        public SegmentButton((UiSymbol Symbol, string Name) appearance)
        {
            _symbol = appearance.Symbol;
            AccessibleName = appearance.Name;
        }
        public UiSymbol Symbol => (_symbol, Get(KindProperty)) switch
        {
            (UiSymbol.Check or UiSymbol.Build, EditorStatusKind.Busy) => UiSymbol.Busy,
            (UiSymbol.Check, EditorStatusKind.Error or EditorStatusKind.Waiting) or
                (UiSymbol.Build, EditorStatusKind.Waiting) => UiSymbol.Warning,
            (UiSymbol.Check, EditorStatusKind.Paused) => UiSymbol.Pause,
            (UiSymbol.Check, EditorStatusKind.Running) => UiSymbol.Play,
            _ => _symbol
        };
        protected override Color ThemeForeground => EditorStatusBarViewStyle.StatusColor(Theme, Get(KindProperty));
        protected override float ThemeBorderWidth => 0;
        protected override Thickness ThemePadding => new(4, 2, 4, 2);
        protected override Color ThemeBackground => Color.Transparent;
        protected override Size MeasureCore(Size available, ITextLayoutService text)
        {
            _text = text;
            var size = base.MeasureCore(available, text);
            return new(size.Width + 20, Math.Max(14, size.Height));
        }
        private ITextLayoutService? _text;
        internal float LabelWidth => LabelSize.Width;
        internal string DisplayText { get; private set; } = "";
        protected override void ArrangeCore(Rect area) => DisplayText = FitSingleLine(_text, area.Width - 20);
    }
    internal sealed class SegmentLabel(UiSymbol symbol) : Text
    {
        private ITextLayoutService? _text;
        protected override Size MeasureCore(Size available, ITextLayoutService text)
        { _text = text; var size = base.MeasureCore(available, text); return new(size.Width + 20, Math.Max(14, size.Height)); }
        internal UiSymbol Symbol { get; } = symbol;
        internal string DisplayText { get; private set; } = "";
        protected override void ArrangeCore(Rect area) => DisplayText = FitSingleLine(_text, area.Width - 20);
    }
}
