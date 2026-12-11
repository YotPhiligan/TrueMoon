using TrueMoon.Argentis;
using TrueMoon.Argentis.Input;

namespace TrueMoon.Alloy.Runtime;

internal sealed partial class UiSession
{
    private sealed record OpenDialog(Element Container, DialogFocus Policy, Element? Previous);
    private Element[] _dialogs = [];
    private readonly Stack<OpenDialog> _dialogStack = new();

    private void SynchronizeDialogs()
    {
        RefreshParticipants();
        if (_dialogs.Length == 0 && _dialogStack.Count == 0) return;
        var (container, policy) = ActiveFocusScope();
        if (_dialogStack.TryPeek(out var active) && active.Container == container && active.Policy == policy) return;
        var resuming = false;
        foreach (var entry in _dialogStack)
            if (entry.Container == container && entry.Policy == policy) { resuming = true; break; }
        while (_dialogStack.TryPeek(out var closing) &&
            (closing.Container != container || closing.Policy != policy))
        {
            if (!resuming && closing.Container.Get(DialogFocus.Property) == closing.Policy && ScopeActive(closing.Container, closing.Policy)) break;
            _dialogStack.Pop();
            if (_focus != null && CanFocus(_focus) && !Inside(_focus, closing.Container)) continue;
            if (closing.Previous != null && TryFocus(closing.Previous)) continue;
            if (closing.Policy.ReturnFallback?.Invoke() is { } fallback) TryFocus(fallback);
        }

        if (container == null || policy == null || resuming) return;
        _dialogStack.Push(new(container, policy, _focus));
        if (policy.Initial() is { } initial && Inside(initial, container) && TryFocus(initial)) return;
        if (Descendants(container).FirstOrDefault(CanFocus) is { } first) TryFocus(first);
    }

    private (Element?, DialogFocus?) ActiveFocusScope()
    {
        (Element? Container, DialogFocus? Policy) prompt = default;
        for (var index = _dialogs.Length - 1; index >= 0; index--)
        {
            var container = _dialogs[index];
            if (container.Get(DialogFocus.Property) is not { } policy || !ScopeActive(container, policy)) continue;
            if (policy.Cancel != null) return (container, policy);
            if (prompt.Container == null) prompt = (container, policy);
        }
        return prompt;
    }

    private bool ScopeActive(Element container, DialogFocus policy) =>
        Eligible(container, forInput: true) && (policy.Cancel != null ||
            policy.Initial() is { } target && Inside(target, container) && CanFocus(target));

    private bool HandleDismissal(Element element, UiInput input)
    {
        if (element.Get(InputHandlers.Dismissal) is not { } policy) return false;
        var outside = input.Kind == InputKind.PointerDown && !element.Bounds.Contains(input.X, input.Y);
        if ((!outside && input is not { Kind: InputKind.KeyDown, Key: UiKey.Escape }) ||
            policy.IsActive?.Invoke() == false)
            return false;

        if (_dialogStack.TryPeek(out var dialog) && dialog.Policy.Cancel != null)
            return outside && Inside(dialog.Container, element);
        if (policy.CanDismiss?.Invoke() == false) return outside;

        policy.Dismiss();
        return true;
    }

    private static bool Inside(Element element, Element container)
    {
        for (Element? node = element; node != null; node = node.Parent)
            if (node == container) return true;
        return false;
    }

    private bool MoveTabFocus(Element container, bool backward)
    {
        var items = Descendants(container).Where(CanFocus).ToArray();
        if (items.Length == 0) return false;
        var index = Array.IndexOf(items, _focus);
        if (backward && index < 0) index = 0;
        return TryFocus(items[(index + (backward ? -1 : 1) + items.Length) % items.Length]);
    }
}
