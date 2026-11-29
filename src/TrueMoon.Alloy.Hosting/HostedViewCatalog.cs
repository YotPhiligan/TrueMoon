using TrueMoon.Argentis;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Views;
using TrueMoon.Services;

namespace TrueMoon.Alloy.Hosting;

// Exact view/model contracts are independent keys. Bind to App factories once; keep the resolver out of UI build contexts.
internal sealed class HostedViewCatalog(Dictionary<(Type Contract, bool IsModel), object> factories,
    IUiControlFactories controls) : IUiViewCatalog, IUiControlFactories
{
    internal static IUiControlFactories Bind(IServiceResolver resolver, IUiControlFactories controls)
    {
        var registrations = resolver.Resolve<IEnumerable<Registration>>();
        Dictionary<(Type Contract, bool IsModel), object>? result = null;
        foreach (var registration in registrations)
        {
            var key = (registration.Contract, registration.IsModel);
            if (!(result ??= []).TryAdd(key, registration))
                throw new InvalidOperationException(registration.IsModel
                    ? $"More than one hosted View is mapped to the model contract '{registration.Contract}'."
                    : $"More than one hosted View factory is registered for the contract '{registration.Contract}'.");
        }
        if (result is not null)
            foreach (var registration in registrations)
                result[(registration.Contract, registration.IsModel)] = registration.Resolve(resolver);
        return result is null ? controls : new HostedViewCatalog(result, controls);
    }

    public TControl Create<TControl>() where TControl : Element => controls.Create<TControl>();

    public TControl Create<TControl, TArguments>(TArguments arguments) where TControl : Element => controls.Create<TControl, TArguments>(arguments);

    public TView CreateView<TView>() where TView : class, IView
    {
        if (!factories.TryGetValue((typeof(TView), false), out var factory))
            throw new InvalidOperationException($"No hosted View factory is registered for the contract '{typeof(TView)}'.");
        return ((IFactory<TView>)factory).Create()
            ?? throw new InvalidOperationException($"The hosted View factory for '{typeof(TView)}' returned null.");
    }

    public IView CreateContent<TModel>(TModel model) where TModel : class, IViewModel
    {
        if (!factories.TryGetValue((typeof(TModel), true), out var factory))
            throw new InvalidOperationException($"No hosted View is mapped to the model contract '{typeof(TModel)}'.");
        return ((Func<IViewModel, IView>)factory)(model);
    }

    internal sealed class Registration(Type contract, bool isModel, Func<IServiceResolver, object> resolve)
    {
        internal Type Contract => contract;
        internal bool IsModel => isModel;
        internal object Resolve(IServiceResolver resolver) => resolve(resolver);
    }

    internal static class ViewRegistration<TView> where TView : class, IView
    {
        internal static readonly Registration Descriptor = new(typeof(TView), false, static resolver =>
            resolver.TryResolve<IFactory<TView>>()
            ?? throw new InvalidOperationException($"No hosted View factory is registered for the contract '{typeof(TView)}'."));
    }

    internal static class ModelRegistration<TView, TModel> where TView : class, IView<TModel> where TModel : class, IViewModel
    {
        internal static readonly Registration Descriptor = new(typeof(TModel), true, static resolver =>
        {
            var factory = resolver.TryResolve<IFactory<TView, TModel>>()
                ?? throw new InvalidOperationException($"No hosted View factory for '{typeof(TView)}' accepts the model contract '{typeof(TModel)}'.");
            return (Func<IViewModel, IView>)(model => factory.Create((TModel)model)
                ?? throw new InvalidOperationException($"The hosted View factory for '{typeof(TView)}' returned null for '{typeof(TModel)}'."));
        });
    }
}
