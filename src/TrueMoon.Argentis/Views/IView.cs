namespace TrueMoon.Argentis.Views;

/// <summary>The application-facing contract for a composable UI view.</summary>
public interface IView : IElement, IContent;

/// <summary>A view whose bindings use the specified data context.</summary>
/// <typeparam name="TData">The data or presentation model borrowed by the view.</typeparam>
public interface IView<TData> : IView, IContent<TData>;