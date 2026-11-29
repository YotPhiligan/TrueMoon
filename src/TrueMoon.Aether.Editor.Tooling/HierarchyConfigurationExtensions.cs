using TrueMoon.Alloy.Hosting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.Tooling.Hierarchy;
using TrueMoon.Aether.Editor.UI.Hierarchy;

namespace TrueMoon.Aether.Editor.Tooling;

/// <summary>App composition for the scene hierarchy over shared document and inspector owners.</summary>
public static class HierarchyConfigurationExtensions
{
    /// <summary>Registers App-owned presentation/style and a UI-owner factory with parent-owned products.</summary>
    /// <param name="context">Composition after workspace, document commands and Transform presentation.</param>
    /// <returns>The same context.</returns>
    public static IAppConfigurationContext UseAetherEditorHierarchy(this IAppConfigurationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Services(services =>
        {
            if (services.Exist<EditorHierarchyViewModel>() || services.Exist<IFactory<IEditorHierarchyView>>())
                throw new InvalidOperationException("Editor hierarchy is already registered.");
            if (!services.Exist<EditorWorkspace>() || !services.Exist<EditorDocumentCommands>() || !services.Exist<EditorInspectorViewModel>())
                throw new InvalidOperationException("Configure workspace, document commands and editor editing before hierarchy.");
            services.Singleton<EditorHierarchyViewModel>(resolver => new(resolver.Resolve<EditorWorkspace>()!,
                resolver.Resolve<EditorDocumentCommands>()!, resolver.Resolve<EditorInspectorViewModel>()!));
            if (!services.Exist<IViewStyle<EditorHierarchyView>>()) services.Singleton<IViewStyle<EditorHierarchyView>>(_ => new EditorHierarchyViewStyle());
            services.ViewFactory<IEditorHierarchyView>(resolver => new Factory<IEditorHierarchyView>(() =>
                EditorHierarchyView.Create(resolver.Resolve<EditorHierarchyViewModel>()!, resolver.Resolve<IViewStyle<EditorHierarchyView>>()!)));
        });
        return context;
    }
}
