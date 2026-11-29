using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Services;

namespace TrueMoon.Alloy.Hosting.Generation;

internal interface IGeneratedViewFactory<TView> where TView : class, IView
{
    IFactory<TView, TModel> ForModel<TModel>() where TModel : class, IViewModel;
}

internal sealed class GeneratedViewFactory<TView, TImplementation>(IServiceResolver resolver, Func<IServiceResolver, TImplementation> create)
    : IFactory<TView>, IGeneratedViewFactory<TView> where TView : class, IView where TImplementation : View
{
    public TView Create()
    {
        var style = resolver.TryResolve<IViewStyle<TImplementation>>();
        return (TView)(IView)ViewCreation.Prepare(create(resolver), style);
    }

    public TView Create<TData>(TData? data = default)
        => data is null ? Create() : throw new ArgumentException("This factory does not accept creation arguments.", nameof(data));

    public IFactory<TView, TModel> ForModel<TModel>() where TModel : class, IViewModel
    {
        var activate = ViewActivation<TImplementation, TModel>.Required();
        return new Factory<TView, TModel>(model =>
        {
            var style = resolver.TryResolve<IViewStyle<TImplementation>>();
            return (TView)(IView)ViewCreation.Prepare(activate(resolver, model), style);
        });
    }
}
