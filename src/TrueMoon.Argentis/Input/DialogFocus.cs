namespace TrueMoon.Argentis.Input;

/// <summary>Focus policy of an inline dialog while its container is visible.</summary>
internal sealed record DialogFocus(Func<Element?> Initial, Action? Cancel, Func<Element?>? ReturnFallback)
{
    internal static readonly UiProperty<DialogFocus?> Property = new("DialogFocus", null, Invalidation.Tree);
}
