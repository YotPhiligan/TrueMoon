using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Tooling.Hosting;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Windows;

namespace TrueMoon.Aether.Editor.Tooling;

/// <summary>Optional standard Windows/OpenGL editor window integration.</summary>
public static class EditorWindowConfigurationExtensions
{
    /// <summary>Registers an App-owned window and connects presentation and Save/Discard/Cancel close policy.</summary>
    /// <param name="context">Consumer composition after UseAetherEditor.</param>
    /// <param name="fonts">Host-selected immutable font catalog. The editor package performs no font file lookup.</param>
    /// <param name="configure">Optional overrides for the standard window settings.</param>
    /// <returns>The same context.</returns>
    /// <remarks>Window creation is deferred to App startup. Custom/embedded hosts instead use IFactory&lt;IEditorView&gt;
    /// and EditorSession.Present/RequestCloseAsync on their UI owner. They own the view and UI session.
    /// Standard roots use IFactory&lt;IEditorMainWindow, EditorMainWindowArguments&gt; and own one EditorView.
    /// Caption/client settings are copied after configure; later mutation of the options object has no effect.
    /// ConfigureDefaultTitleBar callbacks still receive EditorView as content, including when chaining the default callback.</remarks>
    public static IAppConfigurationContext UseAetherEditorWindow(this IAppConfigurationContext context,
        SkiaFontCatalog fonts, Action<SilkUiWindowOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(context); ArgumentNullException.ThrowIfNull(fonts);
        context.Services(services =>
        {
            if (!services.Exist<EditorSession>()) throw new InvalidOperationException("Call UseAetherEditor before UseAetherEditorWindow.");
            if (services.Exist<EditorWindow>()) throw new InvalidOperationException("Editor window is already registered.");
            if (!services.Exist<IViewStyle<EditorMainWindow>>())
                services.Singleton<IViewStyle<EditorMainWindow>>(_ => new EditorMainWindowStyle());
            if (!services.Exist<IFactory<IEditorMainWindow, EditorMainWindowArguments>>())
                services.Singleton<IFactory<IEditorMainWindow, EditorMainWindowArguments>>(resolver =>
                {
                    var editorModel = resolver.Resolve<EditorViewModel>(); var documents = resolver.Resolve<IEditorDocuments>();
                    var views = resolver.Resolve<IFactory<IEditorView>>(); var style = resolver.Resolve<IViewStyle<EditorMainWindow>>();
                    return new Factory<IEditorMainWindow, EditorMainWindowArguments>(arguments =>
                    {
                        ArgumentNullException.ThrowIfNull(arguments);
                        var model = new EditorMainWindowViewModel(editorModel, documents, arguments.Title);
                        return new EditorMainWindow(model, views, style, arguments);
                    });
                });
            services.Singleton<EditorWindow>(r => new(r.Resolve<HostedUiWindow>(), r.Resolve<EditorSession>(),
                    r.Resolve<EditorWorkspace>(), r.Resolve<RuntimeViewportBinding>(), r.Resolve<AetherHost>()))
                .Singleton<WindowLifetime>(r => new(r.Resolve<EditorWindow>()))
                .Singleton<IStartable>(r => r.Resolve<WindowLifetime>())
                .Singleton<IStoppable>(r => r.Resolve<WindowLifetime>());
        });
        IFactory<IEditorHeaderView, EditorHeaderArguments>? headers = null;
        EditorMainWindowArguments arguments = null!;
        context.UsePresentation(resolver =>
        {
            headers = resolver.Resolve<IFactory<IEditorHeaderView, EditorHeaderArguments>>();
            var contract = resolver.Resolve<IFactory<IEditorMainWindow, EditorMainWindowArguments>>().Create(arguments)
                ?? throw new InvalidOperationException("Editor window factory returned null.");
            return contract is Window root ? root : throw new InvalidOperationException("Editor window factory must return a Window.");
        }, presentation => presentation.ConfigurePresenters(EditorPresenters.Register)
            .UseResources(resources => resources.UseLocalization(EditorUiResources.WindowLocalization)).UseSkiaOpenGL(fonts).UseSilkWindow(window =>
        {
            window.Width = 1280; window.Height = 800; window.Title = "TrueMoon Aether Editor";
            window.Appearance = new WindowAppearance { Decorated = false };
            window.TitleBarOverContent = true; window.UseSystemAccentBorder = true;
            window.Chrome = new WindowChromeOptions { NativeDrag = true, NativeSnapLayouts = true, MinimumSize = new Size(1100, 700) };
            window.FrameMode = UiFrameMode.Continuous;
            window.ConfigureDefaultTitleBar = (title, _, requestClose) =>
            {
                var contract = headers!.Create(new(title, arguments.Title, requestClose));
                if (contract is not Element header) throw new InvalidOperationException("Editor header factory must return an Element.");
                try { title.SetHeader(header); }
                catch { if (header.Parent == null && !header.IsDisposed) header.Dispose(); throw; }
            };
            configure?.Invoke(window);
            arguments = new(window.Title, new(window.Width, window.Height));
            // Preserve the pre-Window callback contract, including callbacks chaining the default implementation.
            var configureHeader = window.ConfigureDefaultTitleBar;
            if (configureHeader != null)
                window.ConfigureDefaultTitleBar = (title, content, requestClose) =>
                {
                    var root = (IEditorMainWindow)content;
                    configureHeader(title, (Element)root.Editor, requestClose);
                };
        }));
        // Wait only after HostedUiWindow starts. App rollback also runs WindowLifetime
        // when readiness fails after native window creation.
        context.Services(services => services.Singleton<IStartable>(r => new ReadyLifetime(r.Resolve<EditorWindow>())));
        return context;
    }

    // Neither alias is disposable: EditorWindow alone owns the subscriptions.
    private sealed class WindowLifetime(EditorWindow window) : IStartable, IStoppable
    {
        public Task StartAsync(CancellationToken cancellationToken = default) => window.StartAsync(cancellationToken);
        public Task StopAsync(CancellationToken cancellationToken = default) => window.StopAsync();
    }

    private sealed class ReadyLifetime(EditorWindow window) : IStartable
    { public Task StartAsync(CancellationToken cancellationToken = default) => window.WaitReadyAsync(cancellationToken); }
}
