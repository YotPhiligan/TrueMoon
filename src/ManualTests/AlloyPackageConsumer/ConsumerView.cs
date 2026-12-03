using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis.Windows;
using System.ComponentModel;
using System.Collections.ObjectModel;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis;

namespace AlloyPackageConsumer;

/// <summary>State owned by the application, independently of the UI session.</summary>
public sealed class ConsumerModel : IViewModel, IDisposable
{
    private string _name = "Package consumer";
    private ConsumerModel? _selected;
    private PropertyChangedEventHandler? _changed;

    internal ObservableCollection<ConsumerItem> Items { get; } = [new("First"), new("Second")];

    /// <summary>The text edited by the view.</summary>
    public string Name
    {
        get => _name;
        set
        {
            if (_name == value) return;
            _name = value;
            _changed?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
        }
    }

    /// <summary>The borrowed model for the optional details pane.</summary>
    public ConsumerModel? Selected
    {
        get => _selected;
        set
        {
            if (ReferenceEquals(_selected, value)) return;
            _selected = value;
            _changed?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
        }
    }

    /// <summary>Number of live UI binding subscriptions.</summary>
    public int SubscriptionCount => _changed?.GetInvocationList().Length ?? 0;

    /// <summary>Number of disposal calls made by the selected provider.</summary>
    public int DisposeCalls { get; private set; }

    /// <inheritdoc />
    public void Dispose()
    {
        DisposeCalls++;
        if (SubscriptionCount != 0) throw new InvalidOperationException("Model was disposed before UI bindings were released.");
    }

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged
    {
        add => _changed += value;
        remove => _changed -= value;
    }
}

internal sealed record ConsumerItem(string Caption);

internal interface IConsumerChild : IView<ConsumerModel>;

internal sealed class ConsumerChild : View<ConsumerModel>, IConsumerChild
{
    public ConsumerChild(ConsumerModel model) => Content(model, ui => ui.Text().Named("Heading").BindText(state => state.Name));
}

internal sealed class ConsumerChildStyle : IViewStyle<ConsumerChild>
{
    public void Configure(IViewStyleBuilder<ConsumerChild> styles) => styles.Root().Padding(3);
}

internal sealed class ConsumerRow : View<ConsumerItem>
{
    public ConsumerRow(ConsumerModel model, ConsumerItem item) =>
        Content(item, ui => ui.HStack(ui.Text(item.Caption), new Text().BindText(model, state => state.Name)));
}

internal sealed class ConsumerRowStyle : IViewStyle<ConsumerRow>
{
    public void Configure(IViewStyleBuilder<ConsumerRow> styles) => styles.Root().Padding(2);
}

internal interface IConsumerView : IView<ConsumerModel>
{
    int VerifyFrame();
    void VerifyClosed();
}

/// <summary>A view authored entirely in the consuming application.</summary>
internal sealed class ConsumerView : View<ConsumerModel>, IConsumerView
{
    private readonly ConsumerModel _model;
    private View _child = null!;
    private View _byModel = null!;
    private ContentControl _slot = null!;
    private ConsumerChild? _dynamic;
    private VStack _rows = null!;
    private ConsumerRow _first = null!;
    private ConsumerRow _second = null!;
    private TextBox _editor = null!;
    private RichTextEditor _richEditor = null!;
    private int _step;

    public ConsumerView(ConsumerModel model, TrueMoon.IFactory<ConsumerRow, ConsumerItem> rows)
    {
        ArgumentNullException.ThrowIfNull(model);
        _model = model;
        Content(model, ui => ui.VStack(
            ui.HStack(
                ui.Icon(UiSymbol.TrueMoon).Width(24).Height(24).MinWidth(24).IconSize(16)
                    .AccessibleName("TrueMoon").WindowRegion(WindowRegionRole.Caption).Named("PackageIcon"),
                ui.Text("TrueMoon from NuGet").Named("Heading")),
            ui.Text("First line\nSecond line").Wrap().LineSpacing(2).Named("WrappedLabel"),
            ui.TreeView().Named("TypedTree").Height(24).ReorderEnabled(true).Configure(tree =>
                tree.SetItems(new[] { ("root", "Root", 1) }, item => new TreeItem(item.Item1, null, item.Item2)
                    { Detail = new TreeRowDetail(item.Item3) })),
            _editor = ui.TextBox().BindValueTwoWay(state => state.Name),
            _richEditor = ui.RichTextEditor().Height(80).Configure(editor => editor.Text = "Rich text from NuGet"),
            ui.HStack(
                _child = ui.View<IConsumerChild>().Element,
                _byModel = ui.Content(model).Element,
                _slot = ui.BindContent(state => state.Selected).Element),
            (_rows = ui.VStack().BindItems(model.Items, rows.Create).Element),
            (ui.Grid().Named("TrackGrid")
                .WithRows("Auto, Auto")
                .WithColumns("Auto, 1*, 96")
                .RowSpacing(4)
                .ColumnSpacing(6)
                .Cell(0, 0, ui.Text("Grid label"))
                .Cell(0, 1, ui.Text("Grid value"))
                .Cell(0, 2, ui.Text("mm"))
                .Cell(1, 0, 1, 2, ui.Text("Grid span across two columns")).Element),
            ui.SharedSizeScope(ui.VStack(
                ui.Grid().Named("FirstSharedGrid").WithRows("Auto").WithColumns("Auto, *")
                    .Configure(grid => grid.Columns[0].SharedSizeGroup = "Label")
                    .Cell(0, 0, ui.Text("A")).Cell(0, 1, ui.Text("First")),
                ui.Grid().Named("SecondSharedGrid").WithRows("Auto").WithColumns("Auto, *")
                    .Configure(grid => grid.Columns[0].SharedSizeGroup = "Label")
                    .Cell(0, 0, ui.Text("Wider label")).Cell(0, 1, ui.Text("Second")))),
            ui.Button("Rename").WithRole(ConsumerViewRoles.PrimaryAction).Named("RenameButton").Tooltip("Rename the item")
                .OnClick(() => model.Name = "Button update"))
            .Padding(16));
    }

    /// <summary>Exercises binding, layout, theme and queued changes on the UI owner thread.</summary>
    public int VerifyFrame()
    {
        switch (++_step)
        {
            case 1:
                Require(_editor.Value == "Package consumer", "Initial binding failed.");
                Require(this.WrappedLabel.WrappedLines.SequenceEqual(["First line", "Second line"]) &&
                    this.WrappedLabel.DesiredSize.Height == 2 * this.WrappedLabel.WrappedLineHeight,
                    "Packaged text did not use the measured wrapped lines.");
                Require(this.TypedTree.ReorderEnabled && this.TypedTree.Items.Count == 1 &&
                    this.TypedTree.Items[0].Detail == new TreeRowDetail(1),
                    "Packaged tree row projection did not preserve its typed count.");
                Require(this.PackageIcon is { IconSize: 16, AccessibleName: "TrueMoon", WindowRegion: WindowRegionRole.Caption } &&
                    this.PackageIcon.Bounds is { Width: 24, Height: 24 }, "Packaged Fluent icon setters did not apply.");
                Require(this.RenameButton.Tooltip == "Rename the item" &&
                    new UiKeyGesture(UiKey.S, Control: true).Matches(new(InputKind.KeyDown, Key: UiKey.S, Control: true)),
                    "Packaged tooltip or key gesture contract is missing.");
                Require(_editor.Bounds.Width > 0 && _editor.Bounds.Height > 0, "Editor was not laid out.");
                Require(_model.SubscriptionCount > 0, "Binding did not subscribe to the model.");
                Require(this.Heading.FontSize == 18 && this.RenameButton.Tone == ControlTone.Accent, "Generated parts or role styles were not applied.");
                Require(_editor.CornerRadius == 5 && _richEditor.CornerRadius == 5 && _editor.BorderWidth == 1 &&
                    _richEditor.Background == Theme.Dark.Input, "Packaged default appearance missing.");
                Require(_child.IsAttached && _child.Padding == new Thickness(3) &&
                    _child is IConsumerChild { DataContext: var defaultModel, Child: Text { Value: "Package consumer" } } &&
                    ReferenceEquals(defaultModel, _model), "Interface child factory, style or binding failed.");
                Require(!ReferenceEquals(_byModel, _child) && _byModel.Padding == new Thickness(3) &&
                    _byModel is IConsumerChild { DataContext: var byModel } && ReferenceEquals(byModel, _model),
                    "Model argument factory failed to create an independent styled child with the exact model instance.");
                Require(_slot.Child == null, "Null selection should leave the packaged slot empty.");
                Require(_rows.Items.Count == 2, "The collection did not create its initial rows.");
                var tracks = this.TrackGrid;
                Require(this.FirstSharedGrid.Items[0].Bounds.Width > 0 &&
                    this.FirstSharedGrid.Items[0].Bounds.Width == this.SecondSharedGrid.Items[0].Bounds.Width,
                    "The packaged scope did not agree on a shared label width.");
                Require(tracks.Rows.Count == 2 && tracks.Columns.Count == 3,
                    "The packaged track specification did not build rows and columns.");
                Require(tracks.Rows[0].Length.Kind == GridLengthKind.Auto && tracks.Columns[1].Length.Kind == GridLengthKind.Star &&
                    tracks.Columns[2].Length.Kind == GridLengthKind.Pixel,
                    "The packaged track specification lost a length kind.");
                Require(tracks.Items.Count == 4 && tracks.Items[1].Get(Grid.ColumnProperty) == 1 &&
                    tracks.Items[3].Get(Grid.RowProperty) == 1 && tracks.Items[3].Get(Grid.ColumnSpanProperty) == 2,
                    "The packaged cells or their attached placement are missing.");
                Require(tracks.Items[2].Bounds.Width == 96 && tracks.Items[0].Bounds.X < tracks.Items[1].Bounds.X &&
                    tracks.Items[1].Bounds.X + tracks.Items[1].Bounds.Width <= tracks.Items[2].Bounds.X + 0.5f,
                    "The packaged pixel and star columns were not laid out as specified.");
                Require(tracks.Items[3].Bounds.Width > tracks.Items[0].Bounds.Width &&
                    Math.Abs(tracks.Items[3].Bounds.X + tracks.Items[3].Bounds.Width -
                        (tracks.Items[1].Bounds.X + tracks.Items[1].Bounds.Width)) <= 0.5f,
                    "The packaged span cell did not cover the two columns it declares.");
                _first = (ConsumerRow)_rows.Items[0];
                _second = (ConsumerRow)_rows.Items[1];
                Require(ReferenceEquals(_first.DataContext, _model.Items[0]) && ReferenceEquals(_second.DataContext, _model.Items[1]) &&
                    _first.Padding == new Thickness(2) && _first.Child is HStack { Items: [Text { Value: "First" }, Text { Value: "Package consumer" }] },
                    "Typed row arguments, DI dependency or optional style were not applied.");
                using (var frame = WindowFrame.CreateDefault("Package frame", new Panel()))
                {
                    frame.ApplyWindowState(new(true, false, true, true, true));
                    Require(frame.DefaultTitleBar!.CloseButton.Symbol == UiSymbol.Close && frame.ResizeGrip!.IsVisible, "Packaged default frame API missing.");
                }
                break;
            case 2:
                _model.Name = "Model update";
                _model.Items.Move(0, 1);
                _model.Selected = _model;
                _richEditor.Select(0, 4);
                _richEditor.ApplyStyle(new() { Underline = true, Foreground = new(230, 80, 40) });
                Require(_richEditor.Document.Runs[0].Style.Underline == true, "Packaged RichTextKit formatting failed.");
                break;
            case 3:
                Require(_editor.Value == "Model update", "Model-to-view binding failed.");
                _dynamic = _slot.Child as ConsumerChild ?? throw new InvalidOperationException("The selected model did not create a slot branch.");
                Require(ReferenceEquals(_dynamic.DataContext, _model) && _dynamic.Padding == new Thickness(3) &&
                    _dynamic.Child is Text { Value: "Model update" }, "Dynamic model branch lost the originating model or style.");
                Require(ReferenceEquals(_rows.Items[0], _second) && ReferenceEquals(_rows.Items[1], _first) &&
                    _first.Child is HStack { Items: [_, Text { Value: "Model update" }] }, "Moving a typed row recreated it or severed its binding.");
                _model.Items.RemoveAt(0);
                _editor.Value = "Editor update";
                break;
            case 4:
                Require(_model.Name == "Editor update", "View-to-model binding failed.");
                Require(ReferenceEquals(_dynamic, _slot.Child), "An edit of the same model replaced the slot branch.");
                _model.Selected = null;
                Require(_second.IsDisposed && ReferenceEquals(_rows.Items.Single(), _first), "Removing a typed row retained its tree or disturbed its neighbor.");
                Require(_richEditor.Undo() && _richEditor.Text == "Rich text from NuGet", "Rich document undo failed.");
                break;
            case 5:
                Require(_slot.Child == null && _dynamic is { IsDisposed: true } && _model.DisposeCalls == 0,
                    "Clearing the slot did not release the branch or disposed its borrowed model.");
                break;
            case 6:
                Require(_editor.Value == "Queued update", "Queued change did not reach the view.");
                Require(_editor.Background == Theme.Light.Input && _editor.Value == "Queued update", "Packaged theme switch lost editor state.");
                break;
        }
        return _step;
    }

    /// <summary>Checks that this consumer completed its interaction sequence and released the tree.</summary>
    public void VerifyClosed()
    {
        Require(_step >= 6, "Interaction sequence did not complete.");
        Require(IsDisposed && !IsAttached && _editor.IsDisposed && _richEditor.IsDisposed, "UI tree was not disposed.");
        Require(_child.IsDisposed && _byModel.IsDisposed && _first.IsDisposed && _second.IsDisposed,
            "Generated factory products survived window disposal.");
        Require(_model.SubscriptionCount == 0, "Model subscriptions survived UI disposal.");
        Require(_model.Name == "Queued update", "Application model was not preserved.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

internal sealed class ConsumerStyle : IViewStyle<ConsumerView>
{
    public void Configure(IViewStyleBuilder<ConsumerView> styles)
    {
        styles.Part(view => view.Heading).FontSize(18);
        styles.Role(ConsumerViewRoles.PrimaryAction).Tone(ControlTone.Accent);
    }
}
