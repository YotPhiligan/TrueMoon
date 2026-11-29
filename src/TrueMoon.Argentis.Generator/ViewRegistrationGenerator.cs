using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using TrueMoon.CodeGeneration;

namespace TrueMoon.Argentis.Generator;

/// <summary>Generates constructor delegates for closed Hosting view registrations.</summary>
[Generator(LanguageNames.CSharp)]
public sealed class ViewRegistrationGenerator : IIncrementalGenerator
{
    private const string RegistrationType = "TrueMoon.Alloy.Hosting.ViewRegistrationExtensions";
    private const string ViewType = "TrueMoon.Argentis.Views.View";
    private const string ViewContractType = "TrueMoon.Argentis.Views.IView";
    private const string ViewModelType = "TrueMoon.Argentis.Bindings.IViewModel";
    private const string OptionsType = "TrueMoon.Alloy.Hosting.ViewOptions`1";
    private static readonly DiagnosticDescriptor InvalidActivation = new(
        "ARG020", "Unsupported generated view activation",
        "Cannot generate View activation for '{0}': {1}. Use a closed registration with a suitable constructor or register an explicit factory",
        "Argentis.Generation", DiagnosticSeverity.Error, isEnabledByDefault: true);
    private static readonly DiagnosticDescriptor InvalidArgument = new(
        "ARG021", "Unsupported runtime view argument",
        "Cannot generate View activation for '{0}' with argument '{1}': {2}",
        "Argentis.Generation", DiagnosticSeverity.Error, isEnabledByDefault: true);
    private static readonly DiagnosticDescriptor AmbiguousConstructor = new(
        "ARG024", "Ambiguous view constructor",
        "View '{0}' has more than one longest public constructor; mark exactly one with [ViewConstructor] or register an explicit factory",
        "Argentis.Generation", DiagnosticSeverity.Error, isEnabledByDefault: true);
    private static readonly DiagnosticDescriptor MissingChildRegistration = new(
        "ARG025", "Missing child View registration",
        "Cannot generate View activation for '{0}': child View '{1}' is never registered with services.View<>() in this compilation",
        "Argentis.Generation", DiagnosticSeverity.Error, isEnabledByDefault: true);
    private static readonly DiagnosticDescriptor MissingServiceRegistration = new(
        "ARG026", "Missing service registration",
        "Cannot generate View activation for '{0}': dependency '{1}' is not registered in this compilation",
        "Argentis.Generation", DiagnosticSeverity.Error, isEnabledByDefault: true);
    private static readonly DiagnosticDescriptor MissingInjectedView = new(
        "ARG027", "Missing directly injected View registration",
        "Cannot generate View activation for '{0}': View contract '{1}' requires services.InjectView<>(); a View factory does not satisfy this dependency",
        "Argentis.Generation", DiagnosticSeverity.Error, isEnabledByDefault: true);
    private static readonly DiagnosticDescriptor InvalidViewFor = new(
        "ARG028", "Invalid model-to-View registration",
        "Cannot register View '{0}' for model '{1}': {2}",
        "Argentis.Generation", DiagnosticSeverity.Error, isEnabledByDefault: true);

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var registrations = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is InvocationExpressionSyntax { Expression: var expression } &&
                (expression switch
                {
                    MemberAccessExpressionSyntax access => access.Name,
                    MemberBindingExpressionSyntax binding => binding.Name,
                    SimpleNameSyntax name => name,
                    _ => null
                })?.Identifier.ValueText is "View" or "ViewWithArgs" or "ViewFor" or "ViewFactory" or "InjectView"
                    or "Singleton" or "Transient" or "Instance",
            static (input, cancellation) => ReadRegistration(input, cancellation))
            .Where(static registration => registration is not null).Collect();
        context.RegisterSourceOutput(registrations, static (output, input) => Generate(output, input));
    }

    private static Registration? ReadRegistration(GeneratorSyntaxContext input, CancellationToken cancellation)
    {
        if (input.SemanticModel.GetOperation(input.Node, cancellation) is not IInvocationOperation call) return null;
        var method = call.TargetMethod;
        var definition = (method.ReducedFrom ?? method).OriginalDefinition;
        var types = method.TypeArguments;
        if (types.IsEmpty || types.Any(static type => type.TypeKind is TypeKind.Error or TypeKind.TypeParameter)) return null;
        var name = ConstructorActivation.TypeName(types[0]);
        var compilation = input.SemanticModel.Compilation;
        if (definition.Name is "Singleton" or "Transient" or "Instance" &&
            definition.ContainingType is { Name: "IServicesRegistrationContext" } serviceContext &&
            serviceContext.ContainingNamespace.ToDisplayString() == "TrueMoon.Services")
            return new([name], [], []);
        var registrationType = compilation.GetTypeByMetadataName(RegistrationType);
        if (!SymbolEqualityComparer.Default.Equals(definition.ContainingType, registrationType)) return null;

        if (method.Name == "InjectView") return new([name], [name], []);
        if (method.Name == "ViewFactory") return new([FactoryName(types)], [], []);
        if (method.Name == "ViewFor")
            return new([], [], [], Request: ReadViewFor(compilation, call, registrationType));

        var location = input.Node.GetLocation();
        if (method.Name == "ViewWithArgs")
            return new([FactoryName(types)], [], [ReadActivation(compilation, types[0], types[1], location, true, out _)]);

        var optionsType = compilation.GetTypeByMetadataName(OptionsType);
        if (UsesViewOptions(definition, optionsType))
            return ReadInterfaceRegistration(compilation, call, types, optionsType!, location);

        var view = ReadActivation(compilation, types[0], null, location, true, out _);
        var factory = FactoryName([types[0]]);
        return types.Length == 1 ? new([factory], [], [view]) :
            new([factory, StyleName(types[0])], [], [view, ReadActivation(compilation, types[1], null, location, false, out _)]);
    }

    private static bool UsesViewOptions(IMethodSymbol definition, INamedTypeSymbol? optionsType) =>
        optionsType is not null && definition.Name == "View" && definition.TypeArguments.Length == 2 &&
        definition.Parameters[^1].Type is INamedTypeSymbol { Name: "Action", Arity: 1 } action &&
        action.ContainingNamespace.ToDisplayString() == "System" &&
        action.TypeArguments[0] is INamedTypeSymbol options &&
        SymbolEqualityComparer.Default.Equals(options.OriginalDefinition, optionsType);

    private static Registration ReadInterfaceRegistration(Compilation compilation, IInvocationOperation call,
        ImmutableArray<ITypeSymbol> types, INamedTypeSymbol optionsType, Location location)
    {
        var implementation = types[1];
        var services = ImmutableArray.CreateBuilder<string>();
        services.Add(FactoryName([types[0]]));
        var activations = ImmutableArray.CreateBuilder<Activation>();
        activations.Add(ReadActivation(compilation, implementation, null, location, true, out var constructor));

        var configure = call.Arguments.FirstOrDefault(argument => argument.Parameter?.Ordinal == call.TargetMethod.Parameters[^1].Ordinal);
        foreach (var option in (configure?.Value).Descendants().OfType<IInvocationOperation>())
        {
            var method = option.TargetMethod;
            if (method.Name != "With" ||
                !SymbolEqualityComparer.Default.Equals(method.ContainingType.OriginalDefinition, optionsType) ||
                !SymbolEqualityComparer.Default.Equals(method.ContainingType.TypeArguments[0], implementation)) continue;
            var arguments = method.TypeArguments;
            if (arguments.Length is not (1 or 2)) continue;
            var style = arguments.Length == 1;
            services.Add(style ? StyleName(implementation) : ConstructorActivation.TypeName(arguments[0]));
            activations.Add(ReadActivation(compilation, arguments[^1], null, option.Syntax.GetLocation(), false, out _));
        }

        var models = ImmutableDictionary.CreateBuilder<string, string?>(StringComparer.Ordinal);
        var viewOfModel = compilation.GetTypeByMetadataName(ViewContractType + "`1");
        var viewModel = compilation.GetTypeByMetadataName(ViewModelType);
        var viewType = compilation.GetTypeByMetadataName(ViewType);
        var viewContract = compilation.GetTypeByMetadataName(ViewContractType);
        var implementationName = ConstructorActivation.TypeName(implementation);
        if (implementation is INamedTypeSymbol concrete && viewOfModel is not null && viewModel is not null)
            foreach (var contract in concrete.AllInterfaces)
            {
                if (!SymbolEqualityComparer.Default.Equals(contract.OriginalDefinition, viewOfModel) ||
                    contract.TypeArguments[0] is not INamedTypeSymbol { IsReferenceType: true } model ||
                    !Implements(model, viewModel)) continue;
                var modelName = ConstructorActivation.TypeName(model);
                var index = -1;
                var error = constructor is null ? "no supported constructor on the registered implementation" :
                    FindArgument(compilation, constructor, model, out index);
                models[modelName] = error;
                if (error is not null) continue;
                // The required dependencies of this factory are a subset of the already checked no-argument activation.
                var factory = RenderFactory(implementationName, constructor!, viewType, viewContract, index, out _);
                activations.Add(new($"{implementationName}, {modelName}", factory, null, location, []));
            }

        return new(services.ToImmutable(), [], activations.ToImmutable(),
            new(ConstructorActivation.TypeName(types[0]), implementationName, location, models.ToImmutable()));
    }

    private static ModelRequest ReadViewFor(Compilation compilation, IInvocationOperation call, INamedTypeSymbol? registrationType)
    {
        var types = call.TargetMethod.TypeArguments;
        var links = ImmutableArray.CreateBuilder<Location>();
        var repeatedModel = false;
        var optionsType = compilation.GetTypeByMetadataName(OptionsType);
        for (var previous = Receiver(call); previous is not null; previous = Receiver(previous))
        {
            var method = previous.TargetMethod;
            var definition = (method.ReducedFrom ?? method).OriginalDefinition;
            if (!SymbolEqualityComparer.Default.Equals(definition.ContainingType, registrationType)) continue;
            if (method.Name == "ViewFor" && SymbolEqualityComparer.Default.Equals(method.TypeArguments[1], types[1]))
                repeatedModel = true;
            if (UsesViewOptions(definition, optionsType) && SymbolEqualityComparer.Default.Equals(method.TypeArguments[0], types[0]))
                links.Add(previous.Syntax.GetLocation());
        }
        return new(ConstructorActivation.TypeName(types[0]), ConstructorActivation.TypeName(types[1]),
            FactoryName(types), call.Syntax.GetLocation(), links.ToImmutable(), repeatedModel,
            SymbolEqualityComparer.Default.Equals(types[0].ContainingAssembly, compilation.Assembly));
    }

    private static IInvocationOperation? Receiver(IInvocationOperation call) =>
        (call.Instance ?? (call.TargetMethod.IsExtensionMethod
            ? call.Arguments.FirstOrDefault(static argument => argument.Parameter?.Ordinal == 0)?.Value
            : null)) as IInvocationOperation;

    private static string FactoryName(ImmutableArray<ITypeSymbol> arguments) =>
        "global::TrueMoon.IFactory<" + string.Join(", ", arguments.Select(static argument => ConstructorActivation.TypeName(argument))) + ">";

    private static string StyleName(ITypeSymbol type) =>
        $"global::TrueMoon.Argentis.Styling.IViewStyle<{ConstructorActivation.TypeName(type)}>";

    private static Activation ReadActivation(Compilation compilation, ITypeSymbol type, ITypeSymbol? argumentType,
        Location location, bool view, out IMethodSymbol? constructor)
    {
        var name = ConstructorActivation.TypeName(type);
        constructor = null;
        string error;
        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Class, IsAbstract: false } concrete || !IsUsable(compilation, type))
            error = "use an accessible, closed, non-abstract class";
        else if (ConstructorActivation.SelectedConstructor(concrete, out var failure) is not { } selected)
        {
            if (failure == ActivationConstructorFailure.AmbiguousLongest)
                return new(name, null, Diagnostic.Create(AmbiguousConstructor, location, name), location, []);
            error = failure switch
            {
                ActivationConstructorFailure.NoPublicConstructor => "no public instance constructor",
                ActivationConstructorFailure.MultipleMarkedConstructors => "more than one constructor is marked with ViewConstructor",
                _ => "the ViewConstructor-marked constructor must be public",
            };
        }
        else if (selected.Parameters.FirstOrDefault(parameter => parameter.RefKind != RefKind.None ||
                 !IsUsable(compilation, parameter.Type)) is { } invalid)
            error = $"dependency '{invalid.Name}' must be an accessible managed value passed by value";
        else if (!ConstructorActivation.SetsRequiredMembers(selected))
            error = "the constructor must initialize required members with SetsRequiredMembers";
        else
        {
            constructor = selected;
            var argumentIndex = -1;
            if (argumentType is not null && FindArgument(compilation, selected, argumentType, out argumentIndex) is { } argumentError)
                return new(name, null, Diagnostic.Create(InvalidArgument, location, name, ConstructorActivation.TypeName(argumentType),
                    argumentError), location, []);
            var viewType = view ? compilation.GetTypeByMetadataName(ViewType) : null;
            var viewContract = view ? compilation.GetTypeByMetadataName(ViewContractType) : null;
            var factory = RenderFactory(name, selected, viewType, viewContract, argumentIndex, out var dependencies);
            var signature = argumentType is null ? name : $"{name}, {ConstructorActivation.TypeName(argumentType)}";
            return new(signature, factory, null, location, dependencies);
        }
        return new(name, null, Diagnostic.Create(InvalidActivation, location, name, error), location, []);
    }

    private static string? FindArgument(Compilation compilation, IMethodSymbol constructor, ITypeSymbol type, out int index)
    {
        index = -1;
        if (!IsUsable(compilation, type)) return "use an accessible, closed runtime argument type";
        foreach (var parameter in constructor.Parameters)
        {
            if (!SymbolEqualityComparer.Default.Equals(parameter.Type, type)) continue;
            if (index >= 0) return "more than one parameter of this type in the selected constructor";
            index = parameter.Ordinal;
        }
        return index < 0 ? "no parameter of this type in the selected constructor" : null;
    }

    private static string RenderFactory(string type, IMethodSymbol constructor, INamedTypeSymbol? viewType,
        INamedTypeSymbol? viewContract, int argumentIndex, out ImmutableArray<Dependency> dependencies)
    {
        var childCount = 0;
        var parameters = constructor.Parameters;
        var arguments = new string[parameters.Length];
        var requiredDependencies = ImmutableArray.CreateBuilder<Dependency>();
        for (var i = 0; i < parameters.Length; i++)
        {
            var parameter = parameters[i];
            if (i == argumentIndex)
            {
                arguments[i] = "argument";
                continue;
            }
            var name = ConstructorActivation.TypeName(parameter.Type);
            var optional = parameter.HasExplicitDefaultValue || parameter.NullableAnnotation == NullableAnnotation.Annotated;
            var kind = DependencyKind.Service;
            if (parameter.Type is INamedTypeSymbol { TypeKind: TypeKind.Interface } contract &&
                viewContract is not null && Implements(contract, viewContract))
            {
                childCount++;
                kind = DependencyKind.InjectedView;
                arguments[i] = $"children.{(optional ? "TryResolve" : "Resolve")}<{name}>()";
            }
            else if (viewType is not null && IsConcreteView(parameter.Type, viewType))
            {
                childCount++;
                kind = DependencyKind.ChildFactory;
                arguments[i] = $"children.{(optional ? "TryCreate" : "Create")}<{name}>()";
            }
            else arguments[i] = ConstructorActivation.Argument(parameter, i);
            if (!optional) requiredDependencies.Add(new(name, kind));
        }
        dependencies = requiredDependencies.ToImmutable();
        var call = $"new {type}({string.Join(", ", arguments)})";
        if (argumentIndex >= 0)
            return childCount == 0 ? $"static (context, argument) => {call}"
                : $"static (resolver, value) => global::TrueMoon.Alloy.Hosting.Generation.ViewConstructor.Construct(resolver, {childCount}, value, static (context, children, argument) => {call})";
        return childCount == 0 ? $"static context => {call}"
            : $"static resolver => global::TrueMoon.Alloy.Hosting.Generation.ViewConstructor.Construct(resolver, {childCount}, static (context, children) => {call})";
    }

    private static bool Implements(INamedTypeSymbol type, INamedTypeSymbol contract) =>
        SymbolEqualityComparer.Default.Equals(type, contract) || type.AllInterfaces.Contains(contract, SymbolEqualityComparer.Default);

    private static bool IsConcreteView(ITypeSymbol type, INamedTypeSymbol viewType)
    {
        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Class, IsAbstract: false } named) return false;
        for (var current = named.BaseType; current is not null; current = current.BaseType)
            if (SymbolEqualityComparer.Default.Equals(current, viewType)) return true;
        return false;
    }

    private static bool IsUsable(Compilation compilation, ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => IsUsable(compilation, array.ElementType),
        INamedTypeSymbol named => !named.IsFileLocal && !named.IsRefLikeType && named.TypeKind != TypeKind.Error &&
            compilation.IsSymbolAccessibleWithin(named, compilation.Assembly) &&
            (named.ContainingType is null || IsUsable(compilation, named.ContainingType)) &&
            named.TypeArguments.All(argument => IsUsable(compilation, argument)),
        IDynamicTypeSymbol => true,
        _ => false
    };

    private static bool ValidateViewFor(SourceProductionContext output, ModelRequest request, IEnumerable<ViewRegistration> views,
        ImmutableHashSet<string> services)
    {
        string? error = null;
        if (request.RepeatedModel)
            error = "the model already has a ViewFor registration in this chain";
        else if (services.Contains(request.Factory))
            return true;
        else
        {
            ViewRegistration? known = null;
            ViewRegistration? linked = null;
            var multiple = false;
            foreach (var candidate in views)
            {
                multiple |= known is not null;
                known ??= candidate;
                if (!request.LinkedViews.Contains(candidate.Location)) continue;
                if (linked is not null)
                {
                    error = "more than one View implementation is registered in this chain";
                    break;
                }
                linked = candidate;
            }

            if (known is null && request.LocalView)
                error = "no matching services.View<>() or explicit factory registration is visible";
            else if (error is null && (linked ?? (multiple ? null : known)) is { } view)
            {
                if (!view.Models.TryGetValue(request.Model, out var argumentError))
                    argumentError = "the registered implementation does not implement IView<TModel> for this model";
                if (argumentError is not null)
                {
                    output.ReportDiagnostic(Diagnostic.Create(InvalidArgument, request.Location, Display(view.Implementation),
                        Display(request.Model), argumentError));
                    return false;
                }
            }
            // Separate registrations can belong to another App or assembly; the App catalog validates those.
        }
        if (error is null) return true;
        output.ReportDiagnostic(Diagnostic.Create(InvalidViewFor, request.Location, Display(request.View),
            Display(request.Model), error));
        return false;
    }

    private static void Generate(SourceProductionContext output, ImmutableArray<Registration?> registrations)
    {
        var entries = registrations.OfType<Registration>().ToArray();
        var services = entries.SelectMany(static registration => registration.Services)
            .ToImmutableHashSet(StringComparer.Ordinal);
        var injected = entries.SelectMany(static registration => registration.Injected)
            .ToImmutableHashSet(StringComparer.Ordinal);
        var views = entries.Select(static registration => registration.View).OfType<ViewRegistration>()
            .ToLookup(static view => view.Contract, StringComparer.Ordinal);
        var available = services.ToBuilder();
        foreach (var registration in entries)
            if (registration.Request is { } request && ValidateViewFor(output, request, views[request.View], services))
                available.Add(request.Factory);
        var constructors = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var registration in entries)
        {
            foreach (var activation in registration.Activations)
            {
                if (activation.Error is { } error)
                {
                    output.ReportDiagnostic(error);
                    continue;
                }
                foreach (var dependency in activation.Dependencies)
                {
                    var missing = dependency.Kind switch
                    {
                        DependencyKind.InjectedView when !injected.Contains(dependency.Name) => MissingInjectedView,
                        DependencyKind.ChildFactory when !available.Contains($"global::TrueMoon.IFactory<{dependency.Name}>") => MissingChildRegistration,
                        DependencyKind.Service when !available.Contains(dependency.Name) => MissingServiceRegistration,
                        _ => null
                    };
                    if (missing is not null)
                        output.ReportDiagnostic(Diagnostic.Create(missing, activation.Location,
                            Display(activation.Type), Display(dependency.Name)));
                }
                constructors.TryAdd(activation.Type, activation.Factory!);
            }
        }
        if (constructors.Count == 0) return;

        var source = new StringBuilder("""
            // <auto-generated/>
            #nullable enable
            namespace TrueMoon.Argentis.Generated;

            file static class ViewRegistrations
            {
                [global::System.Runtime.CompilerServices.ModuleInitializer]
                internal static void Register()
                {
            """).AppendLine();
        foreach (var (type, factory) in constructors)
            source.Append("        global::TrueMoon.Alloy.Hosting.Generation.ViewActivation<").Append(type)
                .Append(">.Register(").Append(factory).AppendLine(");");
        source.AppendLine("    }").AppendLine("}");
        output.AddSource("ViewRegistrations.g.cs", source.ToString());
    }

    private static string Display(string type) => type.StartsWith("global::", StringComparison.Ordinal) ? type[8..] : type;

    private enum DependencyKind { Service, ChildFactory, InjectedView }
    private readonly record struct Dependency(string Name, DependencyKind Kind);
    private sealed record Activation(string Type, string? Factory, Diagnostic? Error, Location Location,
        ImmutableArray<Dependency> Dependencies);
    private sealed record ViewRegistration(string Contract, string Implementation, Location Location,
        ImmutableDictionary<string, string?> Models);
    private sealed record ModelRequest(string View, string Model, string Factory, Location Location,
        ImmutableArray<Location> LinkedViews, bool RepeatedModel, bool LocalView);
    private sealed record Registration(ImmutableArray<string> Services, ImmutableArray<string> Injected,
        ImmutableArray<Activation> Activations, ViewRegistration? View = null, ModelRequest? Request = null);
}

