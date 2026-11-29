using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.Tooling.Diagnostics;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI;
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
            if (!services.Exist<EditorViewModel>() || !services.Exist<EditorDocumentViewModel>() || !services.Exist<EditorInspectorViewModel>())
                throw new InvalidOperationException("Configure editor presentation and editing before the header.");
            if (!services.Exist<IViewStyle<EditorHeaderView>>()) services.Singleton<IViewStyle<EditorHeaderView>>(_ => new EditorHeaderViewStyle());
            if (!services.Exist<IFactory<IEditorHeaderViewModel, EditorHeaderModelArguments>>())
                services.Singleton<IFactory<IEditorHeaderViewModel, EditorHeaderModelArguments>>(r =>
                {
                    var model = r.Resolve<EditorViewModel>()!;
                    var documents = r.Resolve<EditorDocumentViewModel>()!;
                    var inspector = r.Resolve<EditorInspectorViewModel>()!;
                    var diagnostics = r.TryResolve<EditorDiagnosticsViewModel>();
                    return new Factory<IEditorHeaderViewModel, EditorHeaderModelArguments>(args =>
                        new EditorHeaderViewModel(model, documents, inspector, args, diagnostics));
                });
            services.Singleton<IFactory<IEditorHeaderView, EditorHeaderArguments>>(r =>
            {
                var models = r.Resolve<IFactory<IEditorHeaderViewModel, EditorHeaderModelArguments>>()!;
                var style = r.Resolve<IViewStyle<EditorHeaderView>>()!;
                return new Factory<IEditorHeaderView, EditorHeaderArguments>(args =>
                {
                    ArgumentNullException.ThrowIfNull(args);
                    ArgumentNullException.ThrowIfNull(args.Overlays);
                    var model = models.Create(new(args.Title, args.RequestClose));
                    return new EditorHeaderView(model, style, args.Overlays);
                });
            });
        });
        return context;
    }
}
