using Microsoft.CodeAnalysis;
using Xunit;

namespace TrueMoon.Argentis.Generator.Tests;

public sealed class InterfaceRegistrationTests
{
    private const string Prelude = """
        namespace App;

        using TrueMoon;
        using TrueMoon.Alloy.Hosting;
        using TrueMoon.Argentis.Bindings;
        using TrueMoon.Argentis.Styling;
        using TrueMoon.Argentis.Views;
        using TrueMoon.Services;

        public interface IPanelModel : IViewModel { }
        public interface IPanel : IView<IPanelModel> { }
        public interface IChild : IView { }
        public interface IOptionalChild : IView { }

        internal sealed class PanelModel : ViewModel, IPanelModel { }
        internal sealed class Child : View, IChild { }

        """;

    [Theory]
    [InlineData("")]
    [InlineData(".View<IChild, Child>(_ => { })")]
    [InlineData(".ViewFactory<IChild>(_ => new Factory<IChild>(() => new Child()))")]
    [InlineData(".Instance<IChild>(new Child())")]
    public void RequiredInterfaceDependencyNeedsInjectView(string registration)
    {
        var (run, output) = TestHelper.Generate(Prelude + $$"""
            internal sealed class Parent : View
            {
                public Parent(IChild child) { }
            }

            internal static class Configure
            {
                public static void Register(IServicesRegistrationContext services) =>
                    services{{registration}}.View<Parent>();
            }
            """);
        TestHelper.AssertSingleDiagnostic(run, "ARG027", DiagnosticSeverity.Error,
            "Cannot generate View activation for 'App.Parent': View contract 'App.IChild' requires services.InjectView<>(); a View factory does not satisfy this dependency");
        TestHelper.AssertCompiles(output);
    }

    [Fact]
    public void InterfaceRegistrationEmitsModelStyleAndBothViewActivations()
    {
        var (run, output) = TestHelper.Generate(Prelude + """
            internal sealed class Panel : View<IPanelModel>, IPanel
            {
                public Panel(IPanelModel model, IChild child, IOptionalChild? optional = null) { }
            }

            internal sealed class PanelStyle : IViewStyle<Panel>
            {
                public void Configure(IViewStyleBuilder<Panel> styles) { }
            }

            internal sealed class FactoryConsumer : View
            {
                public FactoryConsumer(IFactory<IPanel> factory, IFactory<IPanel, IPanelModel> withModel) { }
            }

            internal static class Configure
            {
                public static void Register(IServicesRegistrationContext services, IChild child) => services
                    .InjectView(child)
                    .View<IPanel, Panel>(options => options.With<PanelStyle>().With<IPanelModel, PanelModel>())
                    .ViewFor<IPanel, IPanelModel>()
                    .View<FactoryConsumer>();
            }
            """);
        Assert.Empty(run.Diagnostics);
        TestHelper.AssertCompiles(output);
        var source = TestHelper.GeneratedFile(run, "ViewRegistrations.g.cs")!;
        Assert.Contains("ViewActivation<global::App.PanelModel>.Register(static context => new global::App.PanelModel())", source);
        Assert.Contains("ViewActivation<global::App.PanelStyle>.Register(static context => new global::App.PanelStyle())", source);
        Assert.Contains("new global::App.FactoryConsumer(context.Resolve<global::TrueMoon.IFactory<global::App.IPanel>>(), context.Resolve<global::TrueMoon.IFactory<global::App.IPanel, global::App.IPanelModel>>())", source);
        const string children = "children.Resolve<global::App.IChild>(), children.TryResolve<global::App.IOptionalChild>()";
        Assert.Contains("ViewActivation<global::App.Panel>.Register(static resolver => global::TrueMoon.Alloy.Hosting.Generation.ViewConstructor.Construct(resolver, 2, static (context, children) => new global::App.Panel(context.Resolve<global::App.IPanelModel>(), " + children + ")))", source);
        Assert.Contains("ViewActivation<global::App.Panel, global::App.IPanelModel>.Register(static (resolver, value) => global::TrueMoon.Alloy.Hosting.Generation.ViewConstructor.Construct(resolver, 2, value, static (context, children, argument) => new global::App.Panel(argument, " + children + ")))", source);
    }

    [Theory]
    [InlineData("PanelModel model", "no parameter of this type in the selected constructor")]
    [InlineData("IPanelModel first, IPanelModel second", "more than one parameter of this type in the selected constructor")]
    public void ViewForRequiresExactlyOneParameterOfDeclaredModelType(string parameters, string reason)
    {
        var (run, output) = TestHelper.Generate(Prelude + $$"""
            internal sealed class Panel : View<IPanelModel>, IPanel
            {
                public Panel({{parameters}}) { }
            }

            internal static class Configure
            {
                public static void Register(IServicesRegistrationContext services) => services
                    .Singleton<PanelModel>()
                    .View<IPanel, Panel>(options => options.With<IPanelModel, PanelModel>())
                    .ViewFor<IPanel, IPanelModel>();
            }
            """);
        TestHelper.AssertSingleDiagnostic(run, "ARG021", DiagnosticSeverity.Error,
            $"Cannot generate View activation for 'App.Panel' with argument 'App.IPanelModel': {reason}");
        TestHelper.AssertCompiles(output);
        var source = TestHelper.GeneratedFile(run, "ViewRegistrations.g.cs")!;
        Assert.Contains("ViewActivation<global::App.Panel>.Register", source);
        Assert.DoesNotContain("ViewActivation<global::App.Panel, global::App.IPanelModel>", source);
    }

    [Fact]
    public void ViewForMissingLocalRegistrationReportsContractAndModel()
    {
        var (run, output) = TestHelper.Generate(Prelude + """
            internal static class Configure
            {
                public static void Register(IServicesRegistrationContext services) => services.ViewFor<IPanel, IPanelModel>();
            }
            """);
        TestHelper.AssertSingleDiagnostic(run, "ARG028", DiagnosticSeverity.Error,
            "Cannot register View 'App.IPanel' for model 'App.IPanelModel': no matching services.View<>() or explicit factory registration is visible");
        TestHelper.AssertCompiles(output);
        Assert.Null(TestHelper.GeneratedFile(run, "ViewRegistrations.g.cs"));
    }

    [Fact]
    public void ViewForCanUseAnExplicitFactoryWithoutAViewActivation()
    {
        var (run, output) = TestHelper.Generate(Prelude + """
            internal sealed class Panel : View<IPanelModel>, IPanel { }
            internal sealed class FactoryConsumer : View
            {
                public FactoryConsumer(IFactory<IPanel> factory, IFactory<IPanel, IPanelModel> withModel) { }
            }

            internal static class Configure
            {
                public static void Register(IServicesRegistrationContext services) => services
                    .ViewFactory<IPanel>(_ => new Factory<IPanel>(() => new Panel()))
                    .Singleton<IFactory<IPanel, IPanelModel>>(_ => new Factory<IPanel, IPanelModel>(_ => new Panel()))
                    .ViewFor<IPanel, IPanelModel>()
                    .View<FactoryConsumer>();
            }
            """);
        Assert.Empty(run.Diagnostics);
        TestHelper.AssertCompiles(output);
        var source = TestHelper.GeneratedFile(run, "ViewRegistrations.g.cs")!;
        Assert.Contains("ViewActivation<global::App.FactoryConsumer>.Register", source);
        Assert.DoesNotContain("ViewActivation<global::App.Panel", source);
    }

    [Theory]
    [InlineData(".ViewFor<IPanel, IPanelModel>()", "the model already has a ViewFor registration in this chain")]
    [InlineData(".View<IPanel, OtherPanel>(_ => { })", "more than one View implementation is registered in this chain")]
    public void ViewForDiagnosesAmbiguityWithinTheSameChain(string previous, string reason)
    {
        var (run, output) = TestHelper.Generate(Prelude + $$"""
            internal sealed class Panel : View<IPanelModel>, IPanel
            {
                public Panel(IPanelModel model) { }
            }

            internal sealed class OtherPanel : View<IPanelModel>, IPanel
            {
                public OtherPanel(IPanelModel model) { }
            }

            internal static class Configure
            {
                public static void Register(IServicesRegistrationContext services) => services
                    .View<IPanel, Panel>(options => options.With<IPanelModel, PanelModel>())
                    {{previous}}
                    .ViewFor<IPanel, IPanelModel>();
            }
            """);
        TestHelper.AssertSingleDiagnostic(run, "ARG028", DiagnosticSeverity.Error,
            $"Cannot register View 'App.IPanel' for model 'App.IPanelModel': {reason}");
        TestHelper.AssertCompiles(output);
    }

    [Fact]
    public void AlternativeAppsCanRegisterDifferentImplementationsForTheSameModel()
    {
        var (run, output) = TestHelper.Generate(Prelude + """
            internal sealed class Panel : View<IPanelModel>, IPanel
            {
                public Panel(IPanelModel model) { }
            }

            internal sealed class OtherPanel : View<IPanelModel>, IPanel
            {
                public OtherPanel(IPanelModel model) { }
            }

            internal static class Configure
            {
                public static void First(IServicesRegistrationContext services) => services
                    .View<IPanel, Panel>(options => options.With<IPanelModel, PanelModel>())
                    .ViewFor<IPanel, IPanelModel>();

                public static void Second(IServicesRegistrationContext services) => services
                    .Singleton<IPanelModel, PanelModel>()
                    .View<IPanel, OtherPanel>(_ => { })
                    .ViewFor<IPanel, IPanelModel>();
            }
            """);
        Assert.Empty(run.Diagnostics);
        TestHelper.AssertCompiles(output);
        var source = TestHelper.GeneratedFile(run, "ViewRegistrations.g.cs")!;
        Assert.Contains("ViewActivation<global::App.Panel, global::App.IPanelModel>.Register", source);
        Assert.Contains("ViewActivation<global::App.OtherPanel, global::App.IPanelModel>.Register", source);
    }

    [Fact]
    public void ModelActivationIsContributedByTheImplementationAssemblyWithoutLocalViewFor()
    {
        var (libraryRun, library) = TestHelper.Generate(Prelude + """
            internal sealed class Panel : View<IPanelModel>, IPanel
            {
                public Panel(IPanelModel model) { }
            }

            public static class Configure
            {
                public static IServicesRegistrationContext Register(IServicesRegistrationContext services) => services
                    .View<IPanel, Panel>(options => options.With<IPanelModel, PanelModel>());
            }
            """);
        Assert.Empty(libraryRun.Diagnostics);
        TestHelper.AssertCompiles(library);
        Assert.Contains("ViewActivation<global::App.Panel, global::App.IPanelModel>.Register(static (context, argument) => new global::App.Panel(argument))",
            TestHelper.GeneratedFile(libraryRun, "ViewRegistrations.g.cs")!);

        var (appRun, app) = TestHelper.Generate("""
            using App;
            using TrueMoon.Alloy.Hosting;
            using TrueMoon.Services;

            internal static class Startup
            {
                public static void Register(IServicesRegistrationContext services) =>
                    Configure.Register(services).ViewFor<IPanel, IPanelModel>();
            }
            """, library.ToMetadataReference());
        Assert.Empty(appRun.Diagnostics);
        TestHelper.AssertCompiles(app);
        Assert.Null(TestHelper.GeneratedFile(appRun, "ViewRegistrations.g.cs"));
    }
}
