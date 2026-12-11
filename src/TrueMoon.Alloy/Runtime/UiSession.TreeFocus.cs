using TrueMoon.Argentis;
using TrueMoon.Argentis.Input;

namespace TrueMoon.Alloy.Runtime;

internal sealed partial class UiSession
{
    private sealed record FocusAddress(Element Scope, TreeFocus Policy, string Id, object? Context);
    private FocusAddress? _treeFocus;

    private void RememberTreeFocus(Element element)
    {
        _treeFocus = element.SemanticId is { Length: > 0 } id &&
            TreeFocus.ScopeOf(element) is { } scope && scope.Get(TreeFocus.Property) is { } policy
            ? new(scope, policy, id, policy.ContextKey?.Invoke())
            : null;
    }

    private void RestoreTreeFocus()
    {
        if (_treeFocus is not { } address) return;
        var (scope, policy, id, context) = address;
        if (scope.Get(TreeFocus.Property) != policy)
        {
            _treeFocus = null;
            return;
        }

        var sameContext = Equals(context, policy.ContextKey?.Invoke());
        if (sameContext && _focus?.SemanticId == id && TreeFocus.ScopeOf(_focus) == scope) return;
        if (WaitsForInputUnblock(scope)) return;

        Element? replacement = null;
        if (sameContext)
        {
            foreach (var candidate in Descendants(scope))
            {
                if (candidate.SemanticId != id || TreeFocus.ScopeOf(candidate) != scope) continue;
                if (replacement != null) { replacement = null; break; }
                replacement = candidate;
            }
        }
        if (replacement != null && WaitsForInputUnblock(replacement)) return;
        if (replacement != null && TryRestoreFocus(replacement)) return;

        _treeFocus = null;
        if (policy.Fallback() is { } fallback && TryRestoreFocus(fallback)) return;
        SetFocus(null);
    }

    private bool WithinFocusScope(Element target) =>
        !_dialogStack.TryPeek(out var dialog) || dialog.Policy.Cancel == null || Inside(target, dialog.Container);

    private bool TryRestoreFocus(Element target) => WithinFocusScope(target) && TryFocus(target);

    private static bool WaitsForInputUnblock(Element element)
    {
        var blocked = false;
        for (Element? node = element; node != null; node = node.Parent)
        {
            // A closing container ends focus recovery. Tree synchronization can still replace the focused field.
            if (node.Parent?.BlocksChildInput == true) return false;
            blocked |= node.IsInputBlocked;
        }
        return blocked;
    }
}
