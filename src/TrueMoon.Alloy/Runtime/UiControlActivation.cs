using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Views;

namespace TrueMoon.Alloy.Runtime;

internal sealed class UiControlActivation(Type control, ConstructorInvoker constructor,
    UiControlActivation.Parameter[] parameters, Type? argumentType, int explicitIndex)
{
    internal Element Create(IServiceProvider? services, object? argument)
    {
        var values = new object?[parameters.Length];
        var named = argumentType == typeof(UiArgument[]) ? BindNamed(values, (UiArgument[])argument!) : null;
        for (var index = 0; index < values.Length; index++)
        {
            if (named?[index] == true) continue;
            if (index == explicitIndex)
            {
                values[index] = argument;
                continue;
            }

            var parameter = parameters[index];
            values[index] = services?.GetService(parameter.Type) ??
                (parameter.IsOptional ? parameter.Default : throw Invalid(control, services is null
                    ? $"constructor parameter '{parameter.Name}' needs an explicit value."
                    : $"constructor parameter '{parameter.Name}' requires service '{parameter.Type}'."));
        }
        return (Element)constructor.Invoke(values.AsSpan());
    }

    private bool[] BindNamed(object?[] values, UiArgument[] arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var assigned = new bool[parameters.Length];
        foreach (var argument in arguments)
        {
            if (string.IsNullOrEmpty(argument.Name)) throw Invalid(control, "an explicit argument has no name.");
            var index = Array.FindIndex(parameters, parameter => parameter.Name == argument.Name);
            if (index < 0) throw Invalid(control, $"the selected constructor has no parameter named '{argument.Name}'.");
            if (assigned[index]) throw Invalid(control, $"constructor parameter '{argument.Name}' was supplied more than once.");

            var type = parameters[index].Type;
            var value = argument.Value;
            var compatible = value is null ? !type.IsValueType || Nullable.GetUnderlyingType(type) is not null : type.IsInstanceOfType(value);
            if (!compatible)
                throw Invalid(control, $"the value supplied for constructor parameter '{argument.Name}' is incompatible with '{type}'.");

            values[index] = value;
            assigned[index] = true;
        }
        return assigned;
    }

    internal static UiControlActivation For(Type control, Type? argumentType)
    {
        if (control.IsAbstract) throw Invalid(control, "the control type is abstract.");
        var constructors = control.GetConstructors()
            .Select(constructor => (Constructor: constructor, Parameters: constructor.GetParameters()))
            .OrderByDescending(candidate => candidate.Parameters.Length).Take(2).ToArray();
        if (constructors.Length == 0) throw Invalid(control, "the control has no public instance constructor.");
        var (selected, parameters) = constructors[0];
        if (constructors.Length > 1 && parameters.Length == constructors[1].Parameters.Length)
            throw Invalid(control, "the longest public instance constructor is ambiguous. Register an explicit factory.");
        if (!InitializesRequiredMembers(control, selected))
            throw Invalid(control, "the selected constructor must declare SetsRequiredMembers.");

        var explicitIndex = -1;
        if (argumentType != null && argumentType != typeof(UiArgument[]))
        {
            var matches = parameters.Where(parameter => parameter.ParameterType == argumentType).ToArray();
            if (matches.Length != 1)
                throw Invalid(control, $"the selected constructor must have exactly one parameter of the supplied argument type '{argumentType}'.");
            explicitIndex = matches[0].Position;
        }

        var nullability = new NullabilityInfoContext();
        var dependencies = new Parameter[parameters.Length];
        foreach (var parameter in parameters)
        {
            var type = parameter.ParameterType;
            if (type.IsByRef || type.IsByRefLike || type.IsPointer || type.IsFunctionPointer)
                throw Invalid(control, $"constructor parameter '{parameter.Name}' has unsupported type '{type}'.");

            var hasDefault = parameter.HasDefaultValue;
            dependencies[parameter.Position] = new(type, parameter.Name,
                hasDefault || nullability.Create(parameter).ReadState == NullabilityState.Nullable,
                hasDefault ? parameter.DefaultValue : null);
        }
        return new(control, ConstructorInvoker.Create(selected), dependencies, argumentType, explicitIndex);
    }

    internal static bool InitializesRequiredMembers(Type control, ConstructorInfo constructor)
    {
        if (constructor.IsDefined(typeof(SetsRequiredMembersAttribute))) return true;
        for (Type? type = control; type != null; type = type.BaseType)
            if (type.IsDefined(typeof(RequiredMemberAttribute))) return false;
        return true;
    }

    private static InvalidOperationException Invalid(Type control, string reason) =>
        new($"Cannot create UI control '{control}': {reason}");

    internal sealed record Parameter(Type Type, string? Name, bool IsOptional, object? Default);
}
