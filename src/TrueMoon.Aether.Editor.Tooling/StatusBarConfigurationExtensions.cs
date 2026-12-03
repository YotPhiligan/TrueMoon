using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.Tooling;

/// <summary>App composition for status presentation and parent/overlay-owned view products.</summary>
public static class StatusBarConfigurationExtensions
{
    /// <summary>Registers borrowed models/styles and UI-owner factories after editor presentation/editing.</summary>
    /// <param name="context">App composition root.</param><returns>The same context.</returns>
    public static IAppConfigurationContext UseAetherEditorStatusBar(this IAppConfigurationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Services(services =>
        {
            if (services.Exist<EditorStatusBarViewModel>() || services.Exist<IFactory<IEditorStatusBarView>>() ||
                services.Exist<IFactory<IEditorStatusPopupView, EditorStatusPopupArguments>>())
                throw new InvalidOperationException("Editor status bar is already registered.");
            if (!services.Exist<EditorWorkspace>() || !services.Exist<IEditorSimulation>() ||
                !services.Exist<EditorDocumentService>() || !services.Exist<EditorSceneEditing>())
                throw new InvalidOperationException("Configure editor presentation and editing before the status bar.");
            services.Singleton<EditorStatusBarViewModel>(r => new(r.Resolve<EditorWorkspace>()!, r.Resolve<IEditorSimulation>()!,
                r.Resolve<EditorDocumentService>()!, r.Resolve<EditorSceneEditing>()!));
            if (!services.Exist<IViewStyle<EditorStatusBarView>>()) services.Singleton<IViewStyle<EditorStatusBarView>>(_ => new EditorStatusBarViewStyle());
            if (!services.Exist<IViewStyle<EditorStatusPopupView>>()) services.Singleton<IViewStyle<EditorStatusPopupView>>(_ => new EditorStatusPopupViewStyle());
            services.Singleton<IFactory<IEditorStatusPopupView, EditorStatusPopupArguments>>(r => new Factory<IEditorStatusPopupView, EditorStatusPopupArguments>(args =>
                new EditorStatusPopupView(r.Resolve<EditorStatusBarViewModel>()!, r.Resolve<IViewStyle<EditorStatusPopupView>>()!, args)));
            services.Singleton<IFactory<IEditorStatusBarView>>(r => new Factory<IEditorStatusBarView>(() =>
                new EditorStatusBarView(r.Resolve<EditorStatusBarViewModel>()!, r.Resolve<IViewStyle<EditorStatusBarView>>()!,
                    r.Resolve<IFactory<IEditorStatusPopupView, EditorStatusPopupArguments>>()!)));
        });
        return context;
    }
}
