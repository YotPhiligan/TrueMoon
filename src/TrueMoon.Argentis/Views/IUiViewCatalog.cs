using TrueMoon.Argentis.Bindings;

namespace TrueMoon.Argentis.Views;

// Installed by Hosting on the session's factory registry; view authors never see the resolver.
internal interface IUiViewCatalog
{
    TView CreateView<TView>() where TView : class, IView;
    IView CreateContent<TModel>(TModel model) where TModel : class, IViewModel;
}
