using TrueMoon.Argentis.Localization;
using TrueMoon.Configuration;

namespace TrueMoon.Alloy.Runtime;

/// <summary>Connects UI language selection to the application's settings.</summary>
public static class UiLanguageConfigurationExtensions
{
    /// <summary>Registers the shared language preference. Hosting picks it up when creating each window.</summary>
    /// <remarks>Add <see cref="UiLanguageSettings.Schema"/> and an explicit writable JSON source
    /// to the application's configuration profile. The write completes on language selection.</remarks>
    public static IAppConfigurationContext UseUiLanguagePreference(this IAppConfigurationContext context, string sourceId)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceId);
        return ConfigurationModuleBinding.Configure(context, UiLanguageSettings.Schema, (app, _) =>
            app.Services(services => services.Singleton<IUiLanguagePreference>(resolver => new UiLanguageSettings.Preference(
                resolver.Resolve<IConfigurationReader>(), resolver.Resolve<IConfigurationWriter>(), sourceId))));
    }
}
