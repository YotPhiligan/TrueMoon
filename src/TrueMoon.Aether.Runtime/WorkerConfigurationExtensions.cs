using TrueMoon.Aether.Runtime.Execution;
using TrueMoon.Configuration;

namespace TrueMoon.Aether.Runtime;

/// <summary>Application-owned execution budget, shared by local runtime systems.</summary>
public static class WorkerConfigurationExtensions
{
    /// <summary>Registers one executor with explicit startup options.</summary>
    /// <param name="context">App composition.</param><param name="configure">Explicit settings.</param>
    /// <returns>The same App context.</returns>
    public static IAppConfigurationContext UseAetherWorkers(this IAppConfigurationContext context, Action<AetherWorkerOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(configure);
        var options = new AetherWorkerOptions();
        configure(options);
        RegisterLifecycle(context);
        return Register(context, options);
    }

    /// <summary>Registers workers using the Aether:Workers schema.</summary>
    /// <param name="context">App composition.</param><param name="configure">Overrides after binding.</param>
    /// <returns>The same App context.</returns>
    public static IAppConfigurationContext UseConfiguredAetherWorkers(this IAppConfigurationContext context,
        Action<AetherWorkerOptions>? configure = null)
    {
        // The configuration stage appends registrations after immediate modules.
        // Reserve our lifecycle position now, before Player starts loading the scene.
        RegisterLifecycle(context);
        return ConfigurationModuleBinding.Configure(context, AetherWorkerOptions.Schema,
            (app, options) => Register(app, options), configure);
    }

    private static void RegisterLifecycle(IAppConfigurationContext context)
        => context.Services(services =>
        {
            services.Singleton<IStartable>(r => new AppServiceLifecycle(startable: r.Resolve<AetherWorkers>()));
            services.Singleton<IStoppable>(r => new AppServiceLifecycle(stoppable: r.Resolve<AetherWorkers>()));
        });

    private static IAppConfigurationContext Register(IAppConfigurationContext context, AetherWorkerOptions options)
    {
        var settings = options.Snapshot();
        return context.Services(services =>
        {
            if (services.Exist<AetherWorkers>()) throw new InvalidOperationException("Workers already configured.");
            services.Singleton<AetherWorkers>(_ => new(settings));
        });
    }
}
