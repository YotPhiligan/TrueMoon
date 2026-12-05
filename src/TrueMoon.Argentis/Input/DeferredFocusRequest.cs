namespace TrueMoon.Argentis.Input;

internal sealed class DeferredFocusRequest(Element owner, Element target, Func<bool>? when, Action? onFocused)
{
    internal Element Owner => owner;
    internal Element Target => target;
    internal Func<bool>? When => when;
    internal Action? OnFocused => onFocused;
    internal bool Ready { get; private set; }

    internal static void Request(Element owner, Element target, Func<bool>? when, Action? onFocused)
    {
        owner.VerifyAccess();
        ArgumentNullException.ThrowIfNull(target);
        if (!owner.IsAttached) return;
        for (Element? node = target; node != owner; node = node.Parent)
            if (node == null) throw new ArgumentException("Focus target must belong to this view.", nameof(target));

        var root = owner.TreeRoot;
        var request = new DeferredFocusRequest(owner, target, when, onFocused);
        root.PendingFocus = request;
        try { owner.Dispatch(request.AfterBindings); }
        catch { if (ReferenceEquals(root.PendingFocus, request)) root.PendingFocus = null; throw; }
    }

    internal void AfterBindings()
    {
        if (owner.TreeRoot.PendingFocus != this) return;
        Ready = true;
        owner.Invalidate();
    }
}
