using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.Tooling.Diagnostics;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.Tooling;

/// <summary>App composition for compact window-owned editor headers.</summary>
public static class HeaderConfigurationExtensions
{
    /// <summary>Registers header style and typed factories for the window's header and its model.</summary>
    /// <param name="context">App composition after editor presentation and editing registration.</param>
    /// <returns>The same context.</returns>
    public static IAppConfigurationContext UseAetherEditorHeader(this IAppConfigurationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Services(services =>
        {
            if (services.Exist<IFactory<IEditorHeaderView, EditorHeaderArguments>>())
                throw new InvalidOperationException("Editor header is already registered.");
            if (!services.Exist<IEditorSimulation>() || !services.Exist<EditorDocumentService>() || !services.Exist<EditorSceneEditing>())
                throw new InvalidOperationException("Configure editor presentation and editing before the header.");
            if (!services.Exist<IViewStyle<EditorHeaderView>>()) services.Singleton<IViewStyle<EditorHeaderView>>(_ => new EditorHeaderViewStyle());
            if (!services.Exist<IFactory<IEditorHeaderViewModel, EditorHeaderModelArguments>>())
                services.Singleton<IFactory<IEditorHeaderViewModel, EditorHeaderModelArguments>>(r =>
                {
                    var simulation = r.Resolve<IEditorSimulation>()!;
                    var documents = r.Resolve<EditorDocumentService>()!;
                    var draft = r.Resolve<EditorSceneEditing>()!;
                    var diagnostics = r.TryResolve<EditorDiagnosticsViewModel>();
                    return new Factory<IEditorHeaderViewModel, EditorHeaderModelArguments>(args =>
                        new EditorHeaderViewModel(simulation, documents, draft, args, diagnostics));
                });
            services.Singleton<IFactory<IEditorHeaderView, EditorHeaderArguments>>(r =>
            {
                var models = r.Resolve<IFactory<IEditorHeaderViewModel, EditorHeaderModelArguments>>()!;
                var style = r.Resolve<IViewStyle<EditorHeaderView>>()!;
                return new EditorHeaderViewFactory(models, style);
            });
        });
        return context;
    }
}
