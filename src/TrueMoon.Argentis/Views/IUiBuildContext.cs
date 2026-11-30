using TrueMoon.Argentis.Bindings;

namespace TrueMoon.Argentis.Views;

/// <summary>Creates or adopts controls for one invocation of a view's content factory.</summary>
public interface IUiBuildContext<TData>
{
    /// <summary>The borrowed view context, when the layout declares a data type.</summary>
    IDataContext<TData>? DataContext { get; }

    /// <summary>Creates a fresh child using the session's registration for its application contract.</summary>
    /// <typeparam name="TView">The registered view contract.</typeparam>
    /// <returns>A child to include in the returned tree.</returns>
    UiView<TView> View<TView>() where TView : class, IView;

    /// <summary>Creates a view through an explicit factory with arguments that belong to this composition.</summary>
    /// <typeparam name="TView">The application-facing view contract.</typeparam>
    /// <typeparam name="TArguments">The supplied creation arguments.</typeparam>
    /// <param name="factory">The borrowed factory.</param>
    /// <param name="arguments">The arguments for this view.</param>
    /// <returns>A child to include in the returned tree.</returns>
    UiView<TView> View<TView, TArguments>(IFactory<TView, TArguments> factory, TArguments arguments) where TView : class, IView;

    /// <summary>Transfers an already constructed view to the same build transaction as its other children.</summary>
    /// <typeparam name="TView">The application-facing view contract.</typeparam>
    /// <param name="view">A view that this build may adopt, such as a direct constructor dependency.</param>
    /// <returns>A child to include in the returned tree.</returns>
    UiView<TView> AdoptView<TView>(TView view) where TView : class, IView;

    /// <summary>Creates a child for the declared model contract and borrows the exact model instance.</summary>
    /// <typeparam name="TModel">The model contract registered for composition.</typeparam>
    /// <param name="model">The model to pass to the child view.</param>
    /// <returns>The child root to include in the returned tree.</returns>
    UiControl<View, TData> Content<TModel>(TModel model) where TModel : class, IViewModel;

    /// <summary>Creates a fresh control with access to the view's current data context.</summary>
    UiControl<TControl, TData> Create<TControl>() where TControl : Element;

    /// <summary>Creates a control through a factory with typed arguments.</summary>
    UiControl<TControl, TData> Create<TControl, TArguments>(TArguments arguments) where TControl : Element;

    /// <summary>Creates a control with explicit named constructor arguments.</summary>
    /// <remarks>The registry receives the arguments as a <see cref="UiArgument"/> array.</remarks>
    UiControl<TControl, TData> Create<TControl>(UiArgument argument, params UiArgument[] additionalArguments)
        where TControl : Element
    {
        ArgumentNullException.ThrowIfNull(additionalArguments);
        return Create<TControl, UiArgument[]>([argument, .. additionalArguments]);
    }

    /// <summary>Creates a fresh control through a local factory instead of the session registry.</summary>
    /// <param name="factory">Borrowed factory. The content builder owns its returned draft, not the factory.</param>
    /// <returns>The draft coupled to the current build context.</returns>
    UiControl<TControl, TData> Create<TControl>(IFactory<TControl> factory) where TControl : Element;

    /// <summary>Creates a fresh control through a local factory with typed arguments.</summary>
    /// <param name="factory">Borrowed factory. The content builder owns its returned draft, not the factory.</param>
    /// <param name="arguments">Arguments supplied only to this creation.</param>
    /// <returns>The draft coupled to the current build context.</returns>
    UiControl<TControl, TData> Create<TControl, TArguments>(IFactory<TControl, TArguments> factory, TArguments arguments)
        where TControl : Element;

    /// <summary>Transfers a precreated control to the content build.</summary>
    /// <param name="control">A live, unparented, unattached control on the UI owner thread.</param>
    /// <returns>The adopted draft coupled to the current build context.</returns>
    /// <remarks>Accepts a view-owned draft only in that view's own build. Like factory products, adopted controls
    /// must belong to the returned tree and are cleaned up if the build fails.</remarks>
    UiControl<TControl, TData> Adopt<TControl>(TControl control) where TControl : Element;
}
