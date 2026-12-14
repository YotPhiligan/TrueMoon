using System.Text.Json;
using TrueMoon.Argentis.Localization;
using TrueMoon.Configuration;

namespace TrueMoon.Alloy.Runtime;

/// <summary>App configuration for the language used when opening a new UI window.</summary>
public sealed record UiLanguageSettings
{
    private const string Section = "Alloy";
    private const string Key = Section + ":Language";

    /// <summary>The saved culture name. Null uses the window catalog's default.</summary>
    public string? Language { get; set; }

    /// <summary>Registers the language setting in a unified configuration profile.</summary>
    public static IConfigurationSchema<UiLanguageSettings> Schema { get; } =
        ConfigurationSchemaDefinitions.Create(Section, () => new UiLanguageSettings(), settings => settings with { },
            static _ => { }, fields => fields.Field(nameof(Language), settings => settings.Language,
                (settings, language) => settings.Language = language));

    internal sealed class Preference(IConfigurationReader reader, IConfigurationWriter writer, string sourceId) : IUiLanguagePreference
    {
        private readonly object _gate = new();
        private string? _cultureName = reader.Current.Read<string>(Key).Value;

        public string? CultureName => Volatile.Read(ref _cultureName);

        public void Save(string cultureName)
        {
            lock (_gate)
            {
                if (string.Equals(_cultureName, cultureName, StringComparison.Ordinal)) return;
                var edit = new ConfigurationEdit(Key, JsonSerializer.SerializeToElement(cultureName));
                // Commit an explicit choice before another window can observe it.
                writer.WriteAsync(sourceId, [edit]).AsTask().GetAwaiter().GetResult();
                Volatile.Write(ref _cultureName, cultureName);
            }
        }
    }
}
