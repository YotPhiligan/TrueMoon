using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Diagnostics;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Diagnostics;
using TrueMoon.Aether.Runtime.Diagnostics;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Dependencies;
using TrueMoon.Diagnostics;
using TrueMoon.Extensions.DependencyInjection;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests.Diagnostics;

public sealed class EditorDiagnosticsConfigurationTests
{
    [Fact]
    public void PublicConstructors_ExposeEditorOptionsAndLayoutContract()
    {
        var editor = Assert.Single(typeof(EditorView).GetConstructors());
        var parameters = editor.GetParameters();
        Assert.Equal([typeof(IEditorViewModel), typeof(IViewStyle<EditorView>), typeof(EditorViewOptions)],
            parameters.Select(parameter => parameter.ParameterType));
        Assert.True(parameters[^1].IsOptional);
        var header = Assert.Single(typeof(EditorHeaderView).GetConstructors());
        Assert.Equal(typeof(IEditorHeaderViewModel), Assert.Single(header.GetParameters()).ParameterType);
        Assert.NotNull(typeof(EditorLayout).GetConstructor([typeof(Element), typeof(Element), typeof(Element), typeof(Element), typeof(Element), typeof(bool), typeof(float)]));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothProviders_ResolveLateCollectorAndCreateParentOwnedIndependentViews(bool microsoft)
    {
        var processes = new EditorDiagnosticContextTests.Context();
        using var app = App.Builder(configuration => { if (microsoft) configuration.UseDI(); }).Setup(context =>
        {
            context.Services(services => services.Singleton<IProcessDiagnosticsSource>(_ => processes));
            Assert.Same(context, context.UseAetherEditorDiagnostics());
            context.UseDiagnostics(new DiagnosticPipelineOptions { MemoryCapacity = 16 });
        }).Build();
        var visibility = app.Services.Resolve<IEditorDiagnosticsVisibility>()!;
        visibility.IsOpen = true;
        var model = app.Services.Resolve<EditorDiagnosticsViewModel>()!; var factory = app.Services.Resolve<IFactory<IEditorDiagnosticsView>>()!;
        Assert.True(model.CollectorAvailable); Assert.True(model.IsOpen);
        var source = app.Services.Resolve<IEventsSourceFactory>()!.Create("TrueMoon.TestConsole");
        source.Write(DiagnosticLevel.Warning, 1202, "Console.Integrated", "live parent event"); model.Refresh();
        Assert.NotNull(model.CollectorHealth); Assert.True(model.Processes!.RuntimeAvailable); Assert.Single(model.Processes.Processes);
        Assert.Contains(model.Entries, entry => entry.Record.EventName == "Console.Integrated");
        var first = Assert.IsType<EditorDiagnosticsView>(factory.Create()); var second = Assert.IsType<EditorDiagnosticsView>(factory.Create()); Assert.NotSame(first, second); Assert.Same(model, first.DataContext);
        using var ui1 = IUiSessionFactory.Attach(first, new EditorDiagnosticsViewTests.Surface(), new(1280, 360));
        using var ui2 = IUiSessionFactory.Attach(second, new EditorDiagnosticsViewTests.Surface(), new(1280, 360)); ui1.Update(); ui2.Update();
        ui1.Dispose(); Assert.True(first.IsDisposed); Assert.False(second.IsDisposed);
        source.Write(DiagnosticLevel.Warning, 1203, "Console.StillLive", "after first close"); model.Refresh(); ui2.Update();
        Assert.Contains(second.Events.Items, item => item.Text.Contains("Console.StillLive"));
        app.Dispose(); Assert.False(second.IsDisposed); Assert.Throws<ObjectDisposedException>(model.Refresh);
        Assert.Equal(1, processes.Disposals);
        ui2.Dispose(); Assert.True(second.IsDisposed);
    }

    [Fact]
    public void MissingCollectorAndDuplicateRegistration_AreExplicitWithoutCreatingLogger()
    {
        Assert.Throws<InvalidOperationException>(() => App.Builder(_ => { }).Setup(context =>
        { context.UseAetherEditorDiagnostics(); context.UseAetherEditorDiagnostics(); }).Build());
        using var app = App.Builder(_ => { }).Setup(context => context.UseAetherEditorDiagnostics()).Build();
        var model = app.Services.Resolve<EditorDiagnosticsViewModel>()!; Assert.False(model.CollectorAvailable);
        Assert.Null(app.Services.GetService(typeof(IDiagnosticRecordReader))); model.Refresh(); Assert.Empty(model.Entries);
    }
}
