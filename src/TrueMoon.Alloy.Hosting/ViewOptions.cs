using TrueMoon.Alloy.Hosting.Generation;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Services;

namespace TrueMoon.Alloy.Hosting;

/// <summary>Configures the application-owned dependencies of a registered View implementation.</summary>
/// <typeparam name="TImplementation">The View implementation to prepare.</typeparam>
public sealed class ViewOptions<TImplementation> where TImplementation : View
{
    private Action<IServicesRegistrationContext>? _registerStyle, _registerModel;

    internal ViewOptions() { }

    /// <summary>Registers a default style for the View implementation.</summary>
    /// <typeparam name="TStyle">The style created by App when no exact style registration exists.</typeparam>
    /// <returns>These options for chaining.</returns>
    public ViewOptions<TImplementation> With<TStyle>() where TStyle : class, IViewStyle<TImplementation>
    {
        if (_registerStyle is not null) throw new InvalidOperationException($"A style for '{typeof(TImplementation)}' is already configured.");
        _registerStyle = static services =>
        {
            if (!services.Exist<IViewStyle<TImplementation>>())
                services.Singleton<IViewStyle<TImplementation>>(ViewActivation<TStyle>.Required());
        };
        return this;
    }

    /// <summary>Registers a default model for parameterless factory creation unless its exact contract is already registered.</summary>
    /// <typeparam name="TModelContract">The model contract requested from App DI.</typeparam>
    /// <typeparam name="TModelImplementation">The App-owned singleton implementation for that contract.</typeparam>
    /// <returns>These options for chaining.</returns>
    /// <remarks>The tree borrows the model. No separate service is registered for the implementation type.</remarks>
    public ViewOptions<TImplementation> With<TModelContract, TModelImplementation>()
        where TModelContract : class, IViewModel where TModelImplementation : class, TModelContract
    {
        if (_registerModel is not null) throw new InvalidOperationException($"A default model for '{typeof(TImplementation)}' is already configured.");
        _registerModel = static services =>
        {
            if (!services.Exist<TModelContract>())
                services.Singleton<TModelContract>(ViewActivation<TModelImplementation>.Required());
        };
        return this;
    }

    internal void Register(IServicesRegistrationContext services)
    {
        _registerStyle?.Invoke(services);
        _registerModel?.Invoke(services);
    }
}
