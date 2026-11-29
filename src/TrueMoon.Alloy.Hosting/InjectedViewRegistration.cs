using System.Runtime.CompilerServices;
using TrueMoon.Argentis.Views;

namespace TrueMoon.Alloy.Hosting;

internal sealed class InjectedViewRegistration<TView>(View instance) : InjectedViewRegistration(instance) where TView : class, IView
{
}

// View ownership is one-shot per instance, even if that instance was supplied under different contracts.
internal class InjectedViewRegistration(View instance)
{
    private static readonly ConditionalWeakTable<View, object> Transferred = new();
    private static readonly object Claim = new();

    internal View Instance => instance;

    internal void TransferTo(ViewDependencyOwnership ownership, Type contract)
    {
        if (!Transferred.TryAdd(instance, Claim))
            throw new InvalidOperationException($"The injected View for '{contract}' has already transferred ownership.");
        try { ownership.Track(instance); }
        catch
        {
            Transferred.Remove(instance);
            throw;
        }
    }
}
