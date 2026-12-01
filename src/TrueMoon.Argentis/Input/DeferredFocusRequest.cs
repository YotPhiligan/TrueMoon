namespace TrueMoon.Argentis.Input;

internal sealed class DeferredFocusRequest(Element owner, Element target, Func<bool>? when, Action? onFocused)
{
    internal Element Owner => owner;
    internal Element Target => target;
    internal Func<bool>? When => when;
    internal Action? OnFocused => onFocused;
    internal bool Ready { get; private set; }

    internal void AfterBindings()
    {
        if (owner.TreeRoot.PendingFocus != this) return;
        Ready = true;
        owner.Invalidate();
    }
}
