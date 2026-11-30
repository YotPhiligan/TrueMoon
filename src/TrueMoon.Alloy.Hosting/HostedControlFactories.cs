using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Views;
using TrueMoon.Services;

namespace TrueMoon.Alloy.Hosting;

internal sealed class HostedControlFactories(
    IReadOnlyDictionary<(Type Control, Type? Arguments), object> factories,
    IUiControlFactories fallback,
    IServiceResolver resolver) : IUiControlFactories
{
    private readonly ConcurrentDictionary<(Type Control, Type? Arguments), UiControlActivation> _activations = new();

    public TControl Create<TControl>() where TControl : Element
    {
        var key = (typeof(TControl), (Type?)null);
        if (TryGetFactory(key, out var factory))
            return UiControlFactories.Require(((IFactory<TControl>)factory).Create());
        if (fallback is not UiControlFactories) return fallback.Create<TControl>();
        return (TControl)Activate(key, null);
    }

    public TControl Create<TControl, TArguments>(TArguments arguments) where TControl : Element
    {
        var key = (typeof(TControl), typeof(TArguments));
        if (TryGetFactory(key, out var factory))
            return UiControlFactories.Require(((IFactory<TControl, TArguments>)factory).Create(arguments));
        if (fallback is not UiControlFactories) return fallback.Create<TControl, TArguments>(arguments);
        return (TControl)Activate(key, arguments);
    }

    private bool TryGetFactory((Type Control, Type? Arguments) key, [NotNullWhen(true)] out object? factory) =>
        factories.TryGetValue(key, out factory) ||
        fallback is UiControlFactories registry && registry.TryGetFactory(key, out factory);

    private Element Activate((Type Control, Type? Arguments) key, object? argument) =>
        _activations.GetOrAdd(key, static key => UiControlActivation.For(key.Control, key.Arguments)).Create(resolver, argument);
}
