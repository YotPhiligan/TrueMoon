using TrueMoon.Alloy.Hosting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.UI.Diagnostics;
using TrueMoon.Aether.Runtime.Diagnostics;
using TrueMoon.Aether.Tooling.Diagnostics;
using TrueMoon.Argentis;
using TrueMoon.Diagnostics;

namespace TrueMoon.Aether.Editor.Tooling.Diagnostics;

/// <summary>Registers the App-owned presentation and parent-owned console factory without creating a collector.</summary>
public static class DiagnosticsConfigurationExtensions
{
    /// <summary>Registers an App-owned shell-free command hook. Configure before building the App; the user's editor process remains externally owned.</summary>
    /// <param name="context">Application composition root.</param><param name="options">Frozen executable/argument configuration.</param>
    /// <returns>The same configuration context.</returns>
    public static IAppConfigurationContext UseAetherEditorSourceNavigation(this IAppConfigurationContext context, SourceEditorOptions options)
    {
        ArgumentNullException.ThrowIfNull(context); ArgumentNullException.ThrowIfNull(options); var snapshot = options.Snapshot();
        context.Services(services =>
        {
            if (services.Exist<ISourceFileNavigator>()) throw new InvalidOperationException("Source navigation is already registered.");
            services.Singleton<ISourceFileNavigator>(_ => new CommandSourceFileNavigator(snapshot));
        });
        return context;
    }

    public static IAppConfigurationContext UseAetherEditorDiagnostics(this IAppConfigurationContext context, EditorDiagnosticsOptions? options = null)
        => Register(context, options, false);

    internal static void EnsureAetherEditorDiagnostics(this IAppConfigurationContext context) => Register(context, null, true);

    private static IAppConfigurationContext Register(IAppConfigurationContext context, EditorDiagnosticsOptions? options, bool useExisting)
    {
        ArgumentNullException.ThrowIfNull(context); var snapshot = (options ?? new()).Snapshot();
        context.Services(services =>
        {
            if (services.Exist<EditorDiagnosticsViewModel>())
            {
                if (useExisting) return;
                throw new InvalidOperationException("Editor diagnostics are already registered.");
            }
            if (!services.Exist<EditorDiagnosticReportWriter>()) services.Singleton<EditorDiagnosticReportWriter>(r => new(
                r.TryResolve<IDiagnosticArchiveReader>(), r.TryResolve<IDiagnosticConfigurationReader>()));
            if (!services.Exist<IViewStyle<EditorDiagnosticsView>>()) services.Singleton<IViewStyle<EditorDiagnosticsView>>(_ => new EditorDiagnosticsViewStyle());
            if (!services.Exist<IEditorDiagnosticsVisibility>()) services.Singleton<IEditorDiagnosticsVisibility>(_ => new EditorDiagnosticsVisibility());
            services.Singleton<EditorPresentationSource>(_ => new());
            services.Singleton<EditorDiagnosticsViewModel>(r => new(r.TryResolve<IDiagnosticRecordReader>(), snapshot, r.Resolve<EditorDiagnosticReportWriter>(),
                r.TryResolve<IDiagnosticHealthReader>(), r.TryResolve<IProcessDiagnosticsSource>(), r.TryResolve<ISourceFileNavigator>(),
                r.Resolve<IEditorDiagnosticsVisibility>()!)
                { ReadPresentation = r.Resolve<EditorPresentationSource>().Read });
            if (!services.Exist<IFactory<IEditorDiagnosticsView>>()) services.ViewFactory<IEditorDiagnosticsView>(r =>
                new Factory<IEditorDiagnosticsView>(() =>
                    new EditorDiagnosticsView(r.Resolve<EditorDiagnosticsViewModel>(), r.Resolve<IViewStyle<EditorDiagnosticsView>>())));
            services.Singleton<IStoppable>(r => new DiagnosticsLifetime(r.Resolve<EditorDiagnosticsViewModel>()));
        });
        return context;
    }
    // This alias is not disposable: DI owns the model exactly once; each UI parent owns its factory product.
    private sealed class DiagnosticsLifetime(EditorDiagnosticsViewModel model) : IStoppable
    { public Task StopAsync(CancellationToken cancellationToken = default) => model.StopAsync(); }
}
