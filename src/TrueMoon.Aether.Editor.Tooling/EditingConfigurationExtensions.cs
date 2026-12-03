using TrueMoon.Alloy.Hosting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Tooling.Preview;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.Tooling;

/// <summary>App composition for schema-driven drafts and parent-owned inspector/form products.</summary>
public static class EditingConfigurationExtensions
{
    /// <summary>Registers shared presentation/style and a factory whose view products belong to their UI parent.</summary>
    /// <param name="context">App composition; EditorDocumentCommands and EditorPreview must already be configured.</param>
    /// <returns>The same context.</returns>
    public static IAppConfigurationContext UseAetherEditorEditing(this IAppConfigurationContext context)
        => UseAetherEditorEditing(context, false);

    /// <summary>Registers the form with preview controls hosted separately in the status bar when requested.</summary>
    public static IAppConfigurationContext UseAetherEditorEditing(this IAppConfigurationContext context, bool previewInStatusBar)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Services(services =>
        {
            if (services.Exist<EditorInspectorViewModel>() || services.Exist<IFactory<IEditorInspectorView>>() || services.Exist<IFactory<IEditorTransformView>>())
                throw new InvalidOperationException("Editor editing is already registered.");
            if (!services.Exist<EditorDocumentCommands>() || !services.Exist<EditorPreview>())
                throw new InvalidOperationException("Configure document commands and preview before editor editing.");
            var workspace = services.Exist<EditorWorkspace>();
            if (!services.Exist<EditorSceneEditing>()) services.Singleton<EditorSceneEditing>(r =>
                new(r.Resolve<EditorDocumentCommands>()!, r.Resolve<EditorPreview>()!, workspace ? r.Resolve<EditorWorkspace>() : null));
            services.Singleton<EditorInspectorViewModel>(r => new(r.Resolve<EditorSceneEditing>()!));
            if (!services.Exist<IViewStyle<EditorInspectorView>>()) services.Singleton<IViewStyle<EditorInspectorView>>(_ => new EditorInspectorViewStyle());
            services.ViewFactory<IEditorInspectorView>(r => new Factory<IEditorInspectorView>(() =>
                EditorInspectorView.Create(r.Resolve<EditorInspectorViewModel>()!, r.Resolve<IViewStyle<EditorInspectorView>>()!)));
            if (!services.Exist<IViewStyle<EditorTransformView>>()) services.Singleton<IViewStyle<EditorTransformView>>(_ => new EditorTransformViewStyle());
            services.ViewFactory<IEditorTransformView>(r => new Factory<IEditorTransformView>(() =>
                new EditorTransformView(r.Resolve<EditorInspectorViewModel>()!, r.Resolve<IViewStyle<EditorTransformView>>()!, !previewInStatusBar)));
        });
        return context;
    }
}
