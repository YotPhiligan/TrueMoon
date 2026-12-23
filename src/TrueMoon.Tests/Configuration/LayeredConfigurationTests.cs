using System.Text.Json;
using TrueMoon.Cobalt;
using TrueMoon.Configuration;
using TrueMoon.Services;
using Xunit;
using MicrosoftBuilder = TrueMoon.Extensions.DependencyInjection.ServiceResolverBuilder;

namespace TrueMoon.Tests.Configuration;

public sealed class LayeredConfigurationTests
{
    private sealed record Settings
    {
        public int Count { get; set; }
        public string Title { get; set; } = "default";
        public string Secret { get; set; } = "hidden";
    }

    private static readonly IConfigurationSchema<Settings> Schema = ConfigurationSchemas.Create("Game:Graphics",
        () => new Settings(), x => x with { }, _ => { }, fields =>
        {
            fields.Field("Count", x => x.Count, (x, v) => x.Count = v, new(Change: ConfigurationChangeMode.Reloadable));
            fields.Field("Title", x => x.Title, (x, v) => x.Title = v);
            fields.Field("Secret", x => x.Secret, (x, v) => x.Secret = v, new(Sensitive: true));
        });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ClientOverridesArgumentsEnvironmentAndFileForTheSameKey(bool microsoft)
    {
        const string key = "Game:Graphics:Count";
        var file = Path.GetTempFileName();
        var prefix = $"TM{Guid.NewGuid():N}_";
        var variable = prefix + "GAME__GRAPHICS__COUNT";
        IServiceResolverBuilder Resolver() => microsoft ? new MicrosoftBuilder() : new CobaltServiceResolverBuilder();
        try
        {
            File.WriteAllText(file, """{"Game":{"Graphics":{"Count":1,"Title":"file"}}}""");
            Environment.SetEnvironmentVariable(variable, "2");
            var source = new ReloadMutableSource([new(key, JsonSerializer.SerializeToElement(4))]);
            using var bootstrap = new AppBuilder(Resolver()).Setup(app =>
                app.Services(services => services.Singleton<ReloadMutableSource>(_ => source))).Build();

            var profile = ConfigurationProfiles.Create(builder =>
            {
                builder.AddSchema(Schema);
                builder.AddClientSource<ReloadMutableSource>("client", bootstrap.Services);
                builder.AddArguments("cli", ["--Game:Graphics:Count=3"]);
                builder.AddEnvironment("env", prefix);
                builder.AddJsonFile("file", file);
            });

            using var app = new AppBuilder(Resolver()).Setup(context => context
                .UseLayeredConfiguration(profile)
                .ConfigureModule(Schema, (root, value) => root.Services(s => s.Instance(value))))
                .Build();
            var reader = Assert.IsAssignableFrom<IConfigurationReader>(app.Services.GetService(typeof(IConfigurationReader)));
            var reload = Assert.IsAssignableFrom<IConfigurationReloader>(app.Services.GetService(typeof(IConfigurationReloader)));
            var config = app.Configuration;
            var section = Assert.IsAssignableFrom<IConfigurationSection>(await config.GetSectionAsync("game:graphics"));
            Assert.Equal(4, Assert.IsType<Settings>(app.Services.GetService(typeof(Settings))).Count);
            Assert.Equal("file", config["Game:Graphics:Title"]);
            Assert.False(config.Exist("Count"));
            Assert.False(config.Exist("Game:Graphics:Secret"));
            Assert.False(section.Exist("Secret"));
            Assert.Throws<InvalidOperationException>(() => config[key] = 9);
            config.Set("marker", 42);
            Assert.Equal(42, config.Get<int>("marker"));

            void Check(int expected, string id)
            {
                Assert.Equal(expected, config[key]);
                Assert.Equal(expected, config.Get<int>("game:graphics:count"));
                Assert.Equal(expected, config["count", "Game:Graphics"]);
                Assert.True(section.TryGetValue<int>("Count", out var value));
                Assert.Equal(expected, value);
                Assert.Equal(expected, reader.Current.GetOptions(Schema).Count);
                Assert.Equal(id, reader.Current.Read<int>(key).Origin!.SourceId);
            }
            Check(4, "client");
            source.Replace(new ConfigurationEntry(key, JsonSerializer.SerializeToElement(5)),
                new ConfigurationEntry("Game:Graphics:Title", JsonSerializer.SerializeToElement("restart")));
            var pending = await reload.ReloadAsync();
            Assert.True(pending.RestartRequired);
            Check(4, "client");
            Assert.Equal("file", config["Game:Graphics:Title"]);
            source.Replace(new ConfigurationEntry(key, JsonSerializer.SerializeToElement("bad-value")));
            await Assert.ThrowsAsync<ConfigurationException>(() => reload.ReloadAsync().AsTask());
            Check(4, "client");
            source.Replace();
            await reload.ReloadAsync();
            Check(3, "cli");

            var lower = ConfigurationProfiles.Create(b =>
            {
                b.AddSchema(Schema);
                b.AddEnvironment("env", prefix);
                b.AddJsonFile("file", file);
            });
            Assert.Equal(2, (await lower.LoadAsync()).Read<int>(key).Value);
            Environment.SetEnvironmentVariable(variable, null);
            Assert.Equal(1, (await lower.LoadAsync()).Read<int>(key).Value);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, null);
            File.Delete(file);
        }
    }
}
