using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Contract for the editor status bar view.</summary>
public interface IEditorStatusBarView : IView<IEditorStatusBarViewModel>
{
    Text Summary { get; }
}


/// <summary>Compact retained status segments that open popups in the attached tree.</summary>
public sealed class EditorStatusBarView : View<IEditorStatusBarViewModel>, IEditorStatusBarView
{
    Text IEditorStatusBarView.Summary => this.SummaryButton;

    /// <summary>Creates a parent-owned view on its UI owner thread.</summary>
    public EditorStatusBarView(IEditorStatusBarViewModel model, IViewStyle<EditorStatusBarView> style,
        IFactory<IEditorStatusPopupView, EditorStatusPopupArguments> popups)
    {
        ArgumentNullException.ThrowIfNull(model); ArgumentNullException.ThrowIfNull(style); ArgumentNullException.ThrowIfNull(popups);
        this.SemanticId("editor.status");
        Content(model, ui =>
        {
            const string summaryAction = "Состояние редактора · открыть сведения";
            var summary = ui.Create<SegmentButton, (UiSymbol Symbol, string Name)>((UiSymbol.Check, summaryAction))
                .SemanticId("editor.status.summary")
                .BindText(static data => data.Summary)
                .Bind(UiProperties.AccessibleName, static data => data.Summary,
                    static value => value.Length == 0 ? summaryAction : summaryAction + " · " + value, fallback: summaryAction)
                .Bind(SegmentButton.KindProperty, x => x.Kind)
                .WithPopup(_ => CreatePopup(preview: false))
                .Element.Named<Button>("SummaryButton");
            const string cancelHint = "Отменить текущую операцию";
            var cancel = ui.Create<SegmentButton, (UiSymbol Symbol, string Name)>((UiSymbol.Close, cancelHint))
                .Value("Отмена").Tooltip(cancelHint)
                .Bind(UiProperties.Visible, x => x.CanCancel).WithCommand(static data => data.CancelCommand)
                .Element.Named<Button>("CancelButton");
            var entities = ui.Create<SegmentLabel, UiSymbol>(UiSymbol.Objects).SemanticId("editor.status.entities")
                .BindText(static data => data.EntityText)
                .Bind(UiProperties.AccessibleName, static data => data.EntityText, fallback: "")
                .Element.Named<Text>("Entities");
            var preview = ui.Create<SegmentButton, (UiSymbol Symbol, string Name)>((UiSymbol.Preview, "Управление Edit Preview"))
                .Bind(Text.ValueProperty, x => x.PreviewSummary)
                .WithPopup(_ => CreatePopup(preview: true))
                .SemanticId("editor.status.preview")
                .Element.Named<Button>("PreviewButton");
            var source = ui.Create<SegmentButton, (UiSymbol Symbol, string Name)>((UiSymbol.Build, "Состояние исходников"))
                .Bind(Text.ValueProperty, x => x.SourceSummary)
                .Bind(UiProperties.Visible, x => x.HasSource)
                .Bind(SegmentButton.KindProperty, x => x.SourceKind)
                .WithPopup(_ => CreatePopup(preview: false))
                .Element.Named<Button>("SourceButton");
            var details = ui.Create<DetailsAction>().WithPopup(_ => CreatePopup(preview: false))
                .SemanticId("editor.status.details")
                .Element.Named<IconButton>("DetailsButton");
            var bar = ui.Create<StatusBar>(
                UiArgument.Named("primary", summary),
                UiArgument.Named("action", cancel),
                UiArgument.Named("secondary", new Element[] { entities, preview, source }),
                UiArgument.Named("details", details)).Named("Bar");
            return bar.ObservePropertyChanged((_, change) =>
            {
                if (string.IsNullOrEmpty(change.PropertyName) || change.PropertyName is nameof(IEditorStatusBarViewModel.Kind) or
                    nameof(IEditorStatusBarViewModel.HasError) or nameof(IEditorStatusBarViewModel.SourceKind) or nameof(IEditorStatusBarViewModel.HasSource))
                    SynchronizeStatus();
            }, SynchronizeStatus);

            void SynchronizeStatus()
            {
                var data = DataContext;
                IsEnabled = data != null;
                bar.Element.KeepBackdropVisible = data != null &&
                    (data.HasError || data.Kind is EditorStatusKind.Busy or EditorStatusKind.Error or EditorStatusKind.Waiting ||
                    data.HasSource && data.SourceKind is EditorStatusKind.Busy or EditorStatusKind.Waiting);
            }
        });
        this.WithViewStyle(style);

        Element CreatePopup(bool preview) => popups.Create(new(preview)) is View popup
            ? popup : throw new InvalidOperationException("Status popup factory must return a View.");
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
