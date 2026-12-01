namespace TrueMoon.Argentis.Input;

/// <summary>Declares a scope of focusable semantic IDs. Nested scopes own their own IDs.</summary>
internal sealed record TreeFocus(Func<Element?> Fallback, Func<object?>? ContextKey)
{
    internal static readonly UiProperty<TreeFocus?> Property = new("TreeFocus", null, Invalidation.Tree);

    internal static Element? ScopeOf(Element element)
    {
        for (Element? node = element; node != null; node = node.Parent)
            if (node.Get(Property) != null) return node;
        return null;
    }
}
