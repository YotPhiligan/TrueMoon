using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Extensions.DependencyInjection;
using TrueMoon.Services;
using Xunit;

namespace TrueMoon.Alloy.Hosting.Tests;

public sealed class InterfaceViewCompositionTests
{
    [Theory]
    [InlineData(false, false, "standard", 7)]
    [InlineData(false, true, "alternate", 13)]
    [InlineData(true, false, "standard", 7)]
    [InlineData(true, true, "alternate", 13)]
    public async Task ContractAndModelComposition_IsolatesSessionsAndBorrowsTheExactModel(
        bool microsoftDi, bool alternate, string title, int padding)
    {
        var passed = new PanelModel { Caption = "caller" };
        PanelModel shared;
        await using (var app = Build(microsoftDi, services =>
        {
            if (alternate)
                services.View<IPanelView, AlternatePanel>(options => options.With<AlternateStyle>().With<IPanelModel, PanelModel>());
            else
                services.View<IPanelView, StandardPanel>(options => options.With<StandardStyle>().With<IPanelModel, PanelModel>());
            services.ViewFor<IPanelView, IPanelModel>();
        }))
        {
            shared = Assert.IsType<PanelModel>(Required<IPanelModel>(app));
            Assert.Null(app.Services.GetService(typeof(IPanelView)));
            var first = new Parent(passed);
            var second = new Parent(passed);
            using var firstSession = Attach(app, first);
            using var secondSession = Attach(app, second);
            firstSession.Update();
            secondSession.Update();

            var firstDefault = first.DefaultPanel!;
            var secondDefault = second.DefaultPanel!;
            var secondTree = Assert.IsType<HStack>(second.Child);
            var passedPanel = Assert.IsAssignableFrom<IPanelView>(secondTree.Items[1]);
            var passedRoot = Assert.IsAssignableFrom<View>(passedPanel);
            Assert.Equal(title, firstDefault.Variant);
            Assert.Equal(title, passedPanel.Variant);
            Assert.Same(shared, secondDefault.DataContext);
            Assert.Same(passed, passedPanel.DataContext);
            Assert.Equal(new Thickness(padding), passedRoot.Padding);
            Assert.Equal("caller", Assert.IsType<Text>(passedRoot.Child).Value);
            Assert.NotSame(firstDefault, secondDefault);

            firstSession.Dispose();
            Assert.True(Assert.IsAssignableFrom<View>(firstDefault).IsDisposed);
            shared.Caption = "still live";
            secondSession.Update();
            Assert.Equal("still live", Assert.IsType<Text>(Assert.IsAssignableFrom<View>(secondDefault).Child).Value);
            Assert.Equal(0, shared.Disposals);
            Assert.Equal(0, passed.Disposals);
        }
        Assert.Equal(1, shared.Disposals);
        Assert.Equal(0, passed.Disposals);
        passed.Dispose();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task DirectRegistration_TransfersViewOnceEvenWhenParentConstructionFails(bool microsoftDi, bool rejectParent)
    {
        var provided = new ProvidedPanel();
        var failure = new ParentFailure(rejectParent ? new InvalidOperationException("Parent refused creation.") : null);
        await using (var app = Build(microsoftDi, services => services
            .InjectView<IProvidedPanel>(provided)
            .Instance(failure)
            .View<InjectedRoot>()))
        {
            Assert.Same(provided, Required<IProvidedPanel>(app));
            var factory = Required<IFactory<InjectedRoot>>(app);
            if (rejectParent)
                Assert.Same(failure.Error, Assert.Throws<InvalidOperationException>(() => factory.Create()));
            else
            {
                using var session = Attach(app, factory.Create()!);
                session.Update();
                Assert.Same(provided, Assert.IsType<InjectedRoot>(session.Root).Child);
            }
            Assert.Equal(1, provided.Disposals);
            // Attempting to consume the same registration again must not release the stale instance again.
            Assert.ThrowsAny<InvalidOperationException>(() => factory.Create());
            Assert.Equal(1, provided.Disposals);
        }
        Assert.Equal(1, provided.Disposals);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DirectRegistration_RejectsSynchronousAdoptionAndReleasesTheUnpublishedChild(bool microsoftDi)
    {
        var provided = new ProvidedPanel();
        await using (var app = Build(microsoftDi, services => services
            .InjectView<IProvidedPanel>(provided)
            .View<EarlyAdoptingRoot>()))
        {
            var factory = Required<IFactory<EarlyAdoptingRoot>>(app);
            Assert.Throws<InvalidOperationException>(() => factory.Create());
            Assert.Null(provided.Parent);
            Assert.Equal(1, provided.Disposals);
        }
        Assert.Equal(1, provided.Disposals);
    }

    private static IApp Build(bool microsoftDi, Action<IServicesRegistrationContext> register) =>
        App.Builder(builder => { if (microsoftDi) builder.UseDI(); }).Setup(context =>
        {
            context.Services(register);
            context.UseAlloy(options => options.UseSkiaRaster().UseExternalHost());
        }).Build();

    private static T Required<T>(IApp app) => Assert.IsAssignableFrom<T>(app.Services.GetService(typeof(T)));

    private static IUiSession Attach(IApp app, View root) =>
        Required<IUiSessionFactory>(app).Create(root, new RasterUiTarget(), new UiViewport(240, 120));

    internal interface IPanelModel : IViewModel { string Caption { get; } }
    internal sealed class PanelModel : ViewModel, IPanelModel, IDisposable
    {
        private string _caption = "default";
        public string Caption { get => _caption; set => SetProperty(ref _caption, value); }
        public int Disposals { get; private set; }
        public void Dispose() => Disposals++;
    }

    internal interface IPanelView : IView<IPanelModel> { string Variant { get; } }

    internal sealed class StandardPanel : View<IPanelModel>, IPanelView
    {
        public StandardPanel(IPanelModel model) => Content(model, ui => ui.Text().BindText(data => data.Caption));
        public string Variant => "standard";
    }

    internal sealed class AlternatePanel : View<IPanelModel>, IPanelView
    {
        public AlternatePanel(IPanelModel model) => Content(model, ui => ui.Text().BindText(data => data.Caption));
        public string Variant => "alternate";
    }

    internal sealed class StandardStyle : IViewStyle<StandardPanel>
    {
        public void Configure(IViewStyleBuilder<StandardPanel> styles) => styles.Root().Padding(7);
    }

    internal sealed class AlternateStyle : IViewStyle<AlternatePanel>
    {
        public void Configure(IViewStyleBuilder<AlternatePanel> styles) => styles.Root().Padding(13);
    }

    private sealed class Parent : View
    {
        internal IPanelView? DefaultPanel { get; private set; }
        internal Parent(IPanelModel model) => Content(ui =>
        {
            var panel = ui.View<IPanelView>();
            DefaultPanel = panel.Contract;
            return ui.HStack(panel, ui.Content(model));
        });
    }

    internal interface IProvidedPanel : IView;

    private sealed class ProvidedPanel : View, IProvidedPanel
    {
        public ProvidedPanel() => Content(ui => ui.Text("explicit panel"));
        public int Disposals { get; private set; }
        public override void Dispose() { Disposals++; base.Dispose(); }
    }

    internal sealed record ParentFailure(Exception? Error);

    internal sealed class InjectedRoot : View
    {
        public InjectedRoot(IProvidedPanel child, ParentFailure failure)
        {
            if (failure.Error is { } error) throw error;
            Content(ui => ui.AdoptView(child));
        }
    }

    internal sealed class EarlyAdoptingRoot : View
    {
        public EarlyAdoptingRoot(IProvidedPanel child) => SetContent((View)child);
    }
}
