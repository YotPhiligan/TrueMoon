namespace TrueMoon.Argentis.Views;

/// <summary>A fresh view created by the current content builder.</summary>
/// <typeparam name="TView">The registered interface used by the parent.</typeparam>
public readonly struct UiView<TView> where TView : class, IView
{
    internal UiView(TView contract, View element)
    {
        Contract = contract;
        Element = element;
    }

    /// <summary>The child view's application contract.</summary>
    public TView Contract { get; }

    /// <summary>The child root to include in the parent's tree.</summary>
    public View Element { get; }

    /// <summary>Unwraps the root for normal tree composition.</summary>
    /// <param name="view">The created view.</param>
    /// <returns>The underlying UI root.</returns>
    public static implicit operator View(UiView<TView> view) => view.Element;
}
