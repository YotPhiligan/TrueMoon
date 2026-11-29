using TrueMoon.Alloy.Hosting.Generation;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Services;

namespace TrueMoon.Alloy.Hosting;

/// <summary>Registers caller-owned views using provider-neutral, generated construction.</summary>
public static class ViewRegistrationExtensions
{
    /// <summary>Registers a factory that creates a fresh view and prepares it with an optional DI style.</summary>
    /// <typeparam name="TView">The concrete view to create.</typeparam>
    /// <param name="services">The application service registrations.</param>
    /// <returns>The same registration context.</returns>
    /// <remarks>A closed call requires the Argentis analyzer. Call the factory on the UI owner thread.
    /// Concrete View constructor parameters are created through their registered factories.
    /// The caller owns the view; application services and styles are borrowed from DI.</remarks>
    public static IServicesRegistrationContext View<TView>(this IServicesRegistrationContext services) where TView : View
    {
        ArgumentNullException.ThrowIfNull(services);
        return Register(services, ViewActivation<TView>.Required());
    }

    /// <summary>Registers a factory that creates a fresh view from one named activation contribution.</summary>
    /// <typeparam name="TView">The concrete view to create.</typeparam>
    /// <param name="services">The application service registrations.</param>
    /// <param name="contribution">The contribution published by the assembly that owns this View.</param>
    /// <returns>The same registration context.</returns>
    /// <remarks>Use it when more than one assembly contributed an activation for the same closed view; an
    /// unnamed registration then fails with the list of contributions instead of choosing one of them.</remarks>
    public static IServicesRegistrationContext View<TView>(this IServicesRegistrationContext services,
        string contribution) where TView : View
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(contribution);
        return Register(services, ViewActivation<TView>.Required(contribution));
    }

    /// <summary>Registers a view factory and its default application-owned style.</summary>
    /// <typeparam name="TView">The concrete view to create.</typeparam>
    /// <typeparam name="TViewStyle">The concrete style, constructed through DI.</typeparam>
    /// <param name="services">The application service registrations.</param>
    /// <returns>The same registration context.</returns>
    /// <remarks>An existing <see cref="IViewStyle{TView}"/> registration takes precedence.</remarks>
    public static IServicesRegistrationContext View<TView, TViewStyle>(this IServicesRegistrationContext services)
        where TView : View where TViewStyle : class, IViewStyle<TView>
    {
        ArgumentNullException.ThrowIfNull(services);
        var create = ViewActivation<TView>.Required();
        if (!services.Exist<IViewStyle<TView>>())
            services.Singleton<IViewStyle<TView>>(ViewActivation<TViewStyle>.Required());
        return Register(services, create);
    }

    /// <summary>Registers a named view activation contribution together with its default application-owned style.</summary>
    /// <typeparam name="TView">The concrete view to create.</typeparam>
    /// <typeparam name="TViewStyle">The concrete style, constructed through DI.</typeparam>
    /// <param name="services">The application service registrations.</param>
    /// <param name="contribution">The contribution published by the assembly that owns this View.</param>
    /// <returns>The same registration context.</returns>
    /// <remarks>Only the View contribution is selected here; the style stays a single activation contribution,
    /// so a project that owns its style registers it before this call and uses the style-free overload.
    /// An existing <see cref="IViewStyle{TView}"/> registration takes precedence.</remarks>
    public static IServicesRegistrationContext View<TView, TViewStyle>(this IServicesRegistrationContext services,
        string contribution) where TView : View where TViewStyle : class, IViewStyle<TView>
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(contribution);
        var create = ViewActivation<TView>.Required(contribution);
        if (!services.Exist<IViewStyle<TView>>())
            services.Singleton<IViewStyle<TView>>(ViewActivation<TViewStyle>.Required());
        return Register(services, create);
    }

    /// <summary>Registers a view factory that takes a runtime argument and applies an optional DI style.</summary>
    /// <typeparam name="TView">The concrete view to create.</typeparam>
    /// <typeparam name="TArguments">The type of exactly one constructor parameter.</typeparam>
    /// <param name="services">The application service registrations.</param>
    /// <returns>The same registration context.</returns>
    /// <remarks>A closed call requires the Argentis analyzer. Other parameters are supplied as in
    /// <see cref="View{TView}(IServicesRegistrationContext)"/>. Call the factory on the UI owner thread.
    /// The caller owns the view; the runtime argument is not resolved from DI.</remarks>
    public static IServicesRegistrationContext ViewWithArgs<TView, TArguments>(this IServicesRegistrationContext services)
        where TView : View
    {
        ArgumentNullException.ThrowIfNull(services);
        var create = ViewActivation<TView, TArguments>.Required();
        return services.Singleton<IFactory<TView, TArguments>>(resolver => new Factory<TView, TArguments>(argument =>
        {
            var style = resolver.TryResolve<IViewStyle<TView>>();
            return ViewCreation.Prepare(create(resolver, argument), style);
        }));
    }

    /// <summary>Registers a named view activation contribution for a factory that takes a runtime argument.</summary>
    /// <typeparam name="TView">The concrete view to create.</typeparam>
    /// <typeparam name="TArguments">The type of exactly one constructor parameter.</typeparam>
    /// <param name="services">The application service registrations.</param>
    /// <param name="contribution">The contribution published by the assembly that owns this View.</param>
    /// <returns>The same registration context.</returns>
    /// <remarks>Use it when more than one assembly contributed an activation for the same view and argument pair;
    /// an unnamed registration then fails with the list of contributions.</remarks>
    public static IServicesRegistrationContext ViewWithArgs<TView, TArguments>(this IServicesRegistrationContext services,
        string contribution) where TView : View
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(contribution);
        var create = ViewActivation<TView, TArguments>.Required(contribution);
        return services.Singleton<IFactory<TView, TArguments>>(resolver => new Factory<TView, TArguments>(argument =>
        {
            var style = resolver.TryResolve<IViewStyle<TView>>();
            return ViewCreation.Prepare(create(resolver, argument), style);
        }));
    }

    /// <summary>Registers a generated factory for fresh Views under an exact View contract.</summary>
    /// <typeparam name="TView">The contract exposed to the caller.</typeparam>
    /// <typeparam name="TImplementation">The concrete View that implements the contract.</typeparam>
    /// <param name="services">The application service registrations.</param>
    /// <param name="configure">Configures the optional App-owned View style and default model.</param>
    /// <returns>The same registration context.</returns>
    /// <remarks>Requires the Argentis analyzer. The caller owns each View; no direct <typeparamref name="TView"/> service is registered.</remarks>
    public static IServicesRegistrationContext View<TView, TImplementation>(this IServicesRegistrationContext services,
        Action<ViewOptions<TImplementation>> configure) where TView : class, IView where TImplementation : View
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        if (!typeof(TView).IsAssignableFrom(typeof(TImplementation)))
            throw new ArgumentException($"View '{typeof(TImplementation)}' does not implement '{typeof(TView)}'.", nameof(TImplementation));

        RequireNewFactory<TView>(services);
        var create = ViewActivation<TImplementation>.Required();
        var options = new ViewOptions<TImplementation>();
        configure(options);
        options.Register(services);
        return RegisterFactory<TView>(services, resolver => new GeneratedViewFactory<TView, TImplementation>(resolver, create));
    }

    /// <summary>Registers an explicit caller-owned View factory and makes it discoverable to hosted sessions.</summary>
    /// <typeparam name="TView">The exact View contract.</typeparam>
    /// <param name="services">The application service registrations.</param>
    /// <param name="factory">Creates the App-owned factory, which creates fresh, detached Views on the UI owner thread.</param>
    /// <returns>The same registration context.</returns>
    public static IServicesRegistrationContext ViewFactory<TView>(this IServicesRegistrationContext services,
        Func<IServiceResolver, IFactory<TView>> factory) where TView : class, IView
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(factory);
        RequireNewFactory<TView>(services);
        return RegisterFactory(services, factory);
    }

    /// <summary>Maps an exact model contract to a View for hosted content creation.</summary>
    /// <typeparam name="TView">The View contract for the model.</typeparam>
    /// <typeparam name="TModel">The exact model contract declared by the content caller.</typeparam>
    /// <param name="services">The application service registrations.</param>
    /// <returns>The same registration context.</returns>
    /// <remarks>Uses an explicit argument factory when registered; otherwise the generated View factory supplies it.
    /// The supplied model is borrowed by the View, not resolved from DI.</remarks>
    public static IServicesRegistrationContext ViewFor<TView, TModel>(this IServicesRegistrationContext services)
        where TView : class, IView<TModel> where TModel : class, IViewModel
    {
        ArgumentNullException.ThrowIfNull(services);
        if (!services.Exist<IFactory<TView, TModel>>())
            services.Singleton<IFactory<TView, TModel>>(static resolver =>
                resolver.TryResolve<IFactory<TView>>() is IGeneratedViewFactory<TView> generated
                    ? generated.ForModel<TModel>()
                    : throw new InvalidOperationException(
                        $"No generated or explicit View factory for '{typeof(TView)}' accepts the model contract '{typeof(TModel)}'."));
        return services.Instance(HostedViewCatalog.ModelRegistration<TView, TModel>.Descriptor);
    }

    /// <summary>Registers a supplied View for one-time ownership transfer to a generated parent constructor.</summary>
    /// <typeparam name="TView">The exact View contract requested by the constructor.</typeparam>
    /// <param name="services">The application service registrations.</param>
    /// <param name="instance">The View to transfer. Its provider retains ownership until a constructor takes it.</param>
    /// <returns>The same registration context.</returns>
    /// <remarks>The container borrows the instance and does not dispose it. Do not register the same View as a container-owned service.</remarks>
    public static IServicesRegistrationContext InjectView<TView>(this IServicesRegistrationContext services, TView instance)
        where TView : class, IView
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(instance);
        var view = ViewCreation.RequireView(instance);
        if (services.Exist<TView>() || services.Exist<InjectedViewRegistration<TView>>())
            throw new InvalidOperationException($"A service for the injected View contract '{typeof(TView)}' is already registered.");
        return services.Instance(instance).Instance(new InjectedViewRegistration<TView>(view));
    }

    private static void RequireNewFactory<TView>(IServicesRegistrationContext services) where TView : class, IView
    {
        if (services.Exist<IFactory<TView>>())
            throw new InvalidOperationException($"A hosted View factory for the contract '{typeof(TView)}' is already registered.");
    }

    private static IServicesRegistrationContext RegisterFactory<TView>(IServicesRegistrationContext services,
        Func<IServiceResolver, IFactory<TView>> factory) where TView : class, IView =>
        services.Singleton(factory).Instance(HostedViewCatalog.ViewRegistration<TView>.Descriptor);

    private static IServicesRegistrationContext Register<TView>(IServicesRegistrationContext services, Func<IServiceResolver, TView> create)
        where TView : View => services.ViewFactory<TView>(resolver => new Factory<TView>(() =>
        {
            var style = resolver.TryResolve<IViewStyle<TView>>();
            return ViewCreation.Prepare(create(resolver), style);
        }));
}
