using System.ComponentModel;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Views;
using Xunit;

namespace TrueMoon.Alloy.Hosting.Tests;

public sealed class BoundViewSlotTests
{
    [Fact]
    public async Task Slot_UsesReferenceIdentityAndIgnoresNotificationsFromThePreviousAttachment()
    {
        using var probe = new SlotProbe();
        await using var app = Build(probe);
        var initial = new Detail("initial");
        var first = new Source { Selected = initial };
        var root = new Shell(first);
        var container = new VStack();
        container.Add(root);
        using var ui = Open(app, container);
        ui.Update();
        var old = Assert.IsType<DetailPanel>(root.Slot.Child);
        ui.Focus(old.Editor);
        first.NotifySelection();
        ui.Update();
        Assert.Same(old, root.Slot.Child);
        Assert.Same(old.Editor, ui.FocusedElement);

        var equalButNew = new Detail("initial");
        Assert.Equal(initial, equalButNew);
        first.Selected = equalButNew;
        ui.Update();
        var current = Assert.IsType<DetailPanel>(root.Slot.Child);
        Assert.Equal(1, old.Disposals);
        Assert.Same(equalButNew, current.DataContext);
        Assert.Same(current.Editor, ui.FocusedElement);

        first.Selected = new("stale");
        container.Items.Remove(root);
        root.DataContext = new Source { Selected = equalButNew };
        container.Add(root);
        ui.Update();
        Assert.Same(current, root.Slot.Child);
        Assert.Equal(new[] { initial, equalButNew }, probe.Requests);

        ui.Focus(current.Editor);
        root.DataContext = null;
        ui.Update();
        Assert.Null(root.Slot.Child);
        Assert.Equal(1, current.Disposals);
        Assert.Same(root.Sibling, ui.FocusedElement);

        var hiddenSource = new Source { Selected = new("hidden") };
        root.DataContext = hiddenSource;
        ui.Update();
        var hidden = Assert.IsType<DetailPanel>(root.Slot.Child);
        root.Slot.IsVisible = false;
        hiddenSource.Selected = null;
        ui.Update();
        Assert.Null(root.Slot.Child);
        Assert.Equal(1, hidden.Disposals);
        Assert.Same(root.Sibling, ui.FocusedElement);
    }

    [Theory]
    [InlineData("factory")]
    [InlineData("prepare")]
    [InlineData("attach")]
    public async Task Slot_FaultsLocallyAndReleasesFailedDraftBeforeRecovery(string mode)
    {
        using var probe = new SlotProbe();
        await using var app = Build(probe);
        var source = new Source { Selected = new("initial") };
        var root = new Shell(source);
        using var ui = Open(app, root);
        ui.Update();
        var previous = Assert.IsType<DetailPanel>(root.Slot.Child);
        ui.Focus(root.Sibling);

        source.Selected = new("not visible", mode);
        ui.Update();
        Assert.Equal("Не удалось отобразить панель", Assert.IsAssignableFrom<Text>(root.Slot.Child).Value);
        Assert.Same(root.Sibling, ui.FocusedElement);
        Assert.Equal(1, previous.Disposals);
        if (mode != "factory")
        {
            Assert.Equal(1, probe.Products[^1].Disposals);
            Assert.True(probe.Products[^1].Editor.IsDisposed);
        }
        else Assert.Single(probe.Products);

        source.Selected = new("recovered");
        ui.Update();
        var recovered = Assert.IsType<DetailPanel>(root.Slot.Child);
        Assert.Same(source.Selected, recovered.DataContext);
        Assert.Equal("recovered", recovered.Editor.Value);
        Assert.Same(root.Sibling, ui.FocusedElement);
        Assert.Equal(1, previous.Disposals);
    }

    private static IApp Build(SlotProbe probe) => App.Build(context =>
    {
        context.Services(services => services.Instance<IFactory<IDetailPanel, Detail>>(new Factory<IDetailPanel, Detail>(probe.Create))
            .ViewFor<IDetailPanel, Detail>());
        context.UseAlloy(options => options.UseSkiaRaster().UseExternalHost());
    });

    private static IUiSession Open(IApp app, Element root) =>
        Assert.IsAssignableFrom<IUiSessionFactory>(app.Services.GetService(typeof(IUiSessionFactory)))
            .Create(root, new RasterUiTarget(), new UiViewport(240, 120));

    internal interface IDetailPanel : IView<Detail>;

    internal sealed record Detail(string Label, string? Failure = null) : IViewModel
    {
        public event PropertyChangedEventHandler? PropertyChanged { add { } remove { } }
    }

    private sealed class Source : ViewModel
    {
        private Detail? _selected;
        public Detail? Selected
        {
            get => _selected;
            set { _selected = value; NotifySelection(); }
        }
        internal void NotifySelection() => OnPropertyChanged(nameof(Selected));
    }

    private sealed class Shell : View<Source>
    {
        internal ContentControl Slot { get; private set; } = null!;
        internal Button Sibling { get; private set; } = null!;
        internal Shell(Source source) => Content(source, ui => ui.VStack(
            Slot = ui.BindContent(model => model.Selected).Element,
            Sibling = ui.Button("Outside").Element));
    }

    private sealed class SlotProbe : IDisposable
    {
        internal List<Detail> Requests { get; } = [];
        internal List<DetailPanel> Products { get; } = [];
        internal IDetailPanel Create(Detail detail)
        {
            Requests.Add(detail);
            if (detail.Failure == "factory") throw new InvalidOperationException("Factory rejected the selected model.");
            var product = new DetailPanel(detail);
            Products.Add(product);
            return product;
        }
        public void Dispose()
        {
            foreach (var panel in Products)
                if (!panel.IsDisposed && panel.Parent == null && !panel.IsAttached) panel.Dispose();
        }
    }

    private sealed class DetailPanel : View<Detail>, IDetailPanel
    {
        internal int Disposals { get; private set; }
        internal TextBox Editor { get; }
        internal DetailPanel(Detail detail)
        {
            Editor = OwnDraft(new TextBox { Value = detail.Label });
            Content(detail, ui =>
            {
                var entry = ui.Adopt(Editor);
                if (detail.Failure == "prepare") throw new InvalidOperationException("Content preparation failed.");
                return entry;
            });
            if (detail.Failure == "attach")
                AttachmentChanged += () => { if (IsAttached) throw new InvalidOperationException("Attach callback failed."); };
        }
        public override void Dispose() { Disposals++; base.Dispose(); }
    }
}
