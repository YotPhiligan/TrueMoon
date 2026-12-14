using TrueMoon;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Localization;
using TrueMoon.Argentis.Resources;
using TrueMoon.Argentis.Editors;
using TrueMoon.Configuration;
using TrueMoon.Dependencies;
#if HOSTED_FORM
using TrueMoon.Alloy.Hosting;
using TrueMoon.Extensions.DependencyInjection;
#endif

namespace SessionForm;

internal static class LanguagePreferenceScenario
{
    internal static async Task RunAsync(SkiaFontCatalog fonts, string directory, bool restarted)
    {
        const string source = "user-settings";
        var path = Path.Combine(directory, "settings.json");
        var builder = App.Builder(options =>
        {
#if HOSTED_FORM
            options.UseDI();
#endif
        });
        builder.Setup(context =>
        {
            context.UseConfiguration(ConfigurationProfiles.Create(profile =>
            {
                profile.AddSchema(UiLanguageSettings.Schema);
                profile.AddJsonFile(source, path, optional: true);
            }));
            context.UseUiLanguagePreference(source);
#if HOSTED_FORM
            context.UseAlloy(options => options.UseSkiaOpenGL(fonts).UseExternalHost().UseResources(ConfigureResources));
#endif
        });
        await using var app = builder.Build();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var token = timeout.Token;
        await app.StartAsync(token);
#if HOSTED_FORM
        await VerifyHosted(app.Services.Resolve<IUiSessionFactory>(), restarted, token);
#else
        var preference = app.Services.Resolve<IUiLanguagePreference>();
        var factory = IUiSessionFactory.ForBackendWithResources(new SkiaRasterRenderBackend(fonts),
            UiResourceCatalog.Create(resources =>
            {
                ConfigureResources(resources);
                resources.UseLanguagePreference(preference);
            }));
        using (var first = OpenDirect(factory))
        {
            VerifyLanguage(first, restarted ? "ru-RU" : "en");
            if (!restarted)
            {
                using var second = OpenDirect(factory);
                Switch(first, UiKey.D);
                using var third = OpenDirect(factory);
                VerifyLanguage(first, "ru-RU");
                VerifyLanguage(second, "en");
                VerifyLanguage(third, "ru-RU");
                VerifyReselect(first, second, () => OpenDirect(factory));
            }
        }
#endif
        await app.StopAsync(token);
        Console.WriteLine(restarted ? "LANGUAGE_PREFERENCE_PROCESS_RESTART_PASSED" : "LANGUAGE_PREFERENCE_NEW_WINDOWS_AND_ISOLATION_PASSED");
    }

    private static void ConfigureResources(UiResourceBuilder resources) => resources.UseLocalization(DocumentResources.LoadLocalization());

    private static DocumentForm CreateForm() => new(new DocumentModel("Untitled.txt", (_, _) => Task.CompletedTask,
        action => { action(); return Task.CompletedTask; }), showResources: true);

    private static void Switch(IUiSession session, UiKey key)
    {
        session.Focus(((DocumentForm)session.Root).GetRequiredPart<TextBox>("NameEditor"));
        var shortcut = new UiInput(InputKind.KeyDown, Key: key, Control: true, Shift: true);
        if (!session.HandleInput(shortcut).Handled) throw new InvalidOperationException("The language command did not run.");
        session.HandleInput(shortcut with { Kind = InputKind.KeyUp });
    }

    private static void VerifyLanguage(IUiSession session, string expected)
    {
        var label = ((DocumentForm)session.Root).GetRequiredPart<Button>("LocalizedSave");
        var caption = expected == "en" ? "Save" : "Сохранить";
        if (session.Language.Current.Name != expected || label.Value != caption)
            throw new InvalidOperationException($"Expected '{expected}' with '{caption}', got '{session.Language.Current.Name}' with '{label.Value}'.");
    }

#if HOSTED_FORM
    private static async Task VerifyHosted(IUiSessionFactory factory, bool restarted, CancellationToken token)
    {
        await using var dispatcher = new HostedUiDispatcher();
        HostedUiWindow CreateWindow() => new(new SilkUiWindowOptions
        {
            Title = "Document language", Width = 480, Height = 300,
            GraphicsApi = UiWindowGraphicsApi.OpenGL, FrameMode = UiFrameMode.OnDemand
        }, factory, CreateForm, null, dispatcher);
        async Task<IUiSession> Open(HostedUiWindow window)
        {
            var ready = new TaskCompletionSource<IUiSession>(TaskCreationOptions.RunContinuationsAsynchronously);
            void Presented(IUiSession session) => ready.TrySetResult(session);
            window.FramePresented += Presented;
            try { await window.StartAsync(token); return await ready.Task.WaitAsync(token); }
            finally { window.FramePresented -= Presented; }
        }
        await using var firstWindow = CreateWindow();
        var first = await Open(firstWindow);
        await first.InvokeAsync(() => VerifyLanguage(first, restarted ? "ru-RU" : "en"), token);
        if (restarted) return;

        await using var secondWindow = CreateWindow();
        var second = await Open(secondWindow);
        await first.InvokeAsync(() => Switch(first, UiKey.D), token);
        await using var thirdWindow = CreateWindow();
        var third = await Open(thirdWindow);
        await third.InvokeAsync(() =>
        {
            VerifyLanguage(first, "ru-RU");
            VerifyLanguage(second, "en");
            VerifyLanguage(third, "ru-RU");
            Switch(second, UiKey.E);
        }, token);
        await using var fourthWindow = CreateWindow();
        var fourth = await Open(fourthWindow);
        await fourth.InvokeAsync(() =>
        {
            VerifyLanguage(fourth, "en");
            VerifyLanguage(first, "ru-RU");
            Switch(first, UiKey.D);
        }, token);
    }
#else
    private static IUiSession OpenDirect(IUiSessionFactory factory)
    {
        var session = factory.Create(CreateForm(), new RasterUiTarget(), new UiViewport(480, 300));
        session.Update();
        return session;
    }

    private static void VerifyReselect(IUiSession first, IUiSession second, Func<IUiSession> open)
    {
        Switch(second, UiKey.E);
        using var fourth = open();
        VerifyLanguage(fourth, "en");
        VerifyLanguage(first, "ru-RU");
        Switch(first, UiKey.D);
    }
#endif
}
