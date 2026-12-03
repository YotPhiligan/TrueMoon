using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace TrueMoon.Argentis.Generator;

/// <summary>Generates Fluent extensions for control properties backed by UiProperty.</summary>
[Generator(LanguageNames.CSharp)]
public sealed class FluentSetterGenerator : IIncrementalGenerator
{
    private const string LocalSettersOption = "build_property.ArgentisGenerateLocalFluentSetters";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var localSetters = context.AnalyzerConfigOptionsProvider.Select(static (options, _) =>
            options.GlobalOptions.TryGetValue(LocalSettersOption, out var value) &&
            bool.TryParse(value, out var enabled) && enabled);
        var setters = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is PropertyDeclarationSyntax { AccessorList.Accessors.Count: 2 },
                static (input, _) => input)
            .Combine(localSetters)
            .Select(static (item, cancellation) => ReadProperty(item.Left, item.Right, cancellation))
            .Where(static setter => setter is not null);
        context.RegisterSourceOutput(setters, static (output, setter) =>
            output.AddSource($"{setter!.Receiver.OwnerName}.{setter.Name}.FluentSetter.g.cs", Render(setter)));
    }

    private static Setter? ReadProperty(GeneratorSyntaxContext input, bool localSetters, CancellationToken cancellation)
    {
        var model = input.SemanticModel;
        var declaration = (PropertyDeclarationSyntax)input.Node;
        var isFramework = model.Compilation.AssemblyName == "TrueMoon.Argentis";
        // The Argentis analyzer also runs in consumers that have not opted into local setters.
        if ((!isFramework && !localSetters) ||
            model.GetDeclaredSymbol(declaration, cancellation) is not IPropertySymbol
            {
                DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsOverride: false,
                GetMethod.DeclaredAccessibility: Accessibility.Public,
                SetMethod: { DeclaredAccessibility: Accessibility.Public, IsInitOnly: false } setter
            } property ||
            property.GetAttributes().Any(static attribute => attribute.AttributeClass?.ToDisplayString() == "System.ObsoleteAttribute") ||
            FluentExtensionReceiver.TryCreate(property.ContainingType, model.Compilation, allowInternal: !isFramework) is not { } receiver ||
            IsExcluded(receiver.OwnerName, property.Name))
            return null;

        // MinWidth was published before UiProperty-based discovery and uses a custom setter.
        if (isFramework && receiver.OwnerName == "TrueMoon.Argentis.Element" && property.Name == "MinWidth")
            return CreateSetter(property, receiver, isFramework);

        var accessors = declaration.AccessorList!.Accessors;
        var read = ReadInvocation(accessors.First(static accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration)), model, cancellation);
        var write = ReadInvocation(accessors.First(static accessor => accessor.IsKind(SyntaxKind.SetAccessorDeclaration)), model, cancellation);
        var readField = ReadField(read, "Get", 1, model.Compilation);
        var writeField = ReadField(write, "Set", 2, model.Compilation);
        if (readField is null || !SymbolEqualityComparer.Default.Equals(readField, writeField) ||
            write!.Arguments[1].Value is not IParameterReferenceOperation reference ||
            !SymbolEqualityComparer.Default.Equals(reference.Parameter, setter.Parameters[0]))
            return null;

        return CreateSetter(property, receiver, isFramework);
    }

    private static Setter CreateSetter(IPropertySymbol property, FluentExtensionReceiver receiver, bool isFramework)
    {
        var ownerNamespace = property.ContainingNamespace;
        var namespaceDeclaration = isFramework ? "namespace TrueMoon.Argentis;" :
            ownerNamespace.IsGlobalNamespace ? string.Empty : $"namespace {ownerNamespace.ToDisplayString()};";
        return new(receiver, property.Name, property.Type.ToDisplayString(FluentExtensionReceiver.TypeFormat),
            property.ContainingType.Name, namespaceDeclaration, isFramework);
    }

    private static IInvocationOperation? ReadInvocation(AccessorDeclarationSyntax accessor, SemanticModel model,
        CancellationToken cancellation)
    {
        var operation = accessor.ExpressionBody is { } expression
            ? model.GetOperation(expression.Expression, cancellation)
            : accessor.Body is { Statements.Count: 1 } body
                ? model.GetOperation(body.Statements[0], cancellation)
                : null;
        return (operation switch
        {
            IReturnOperation statement => statement.ReturnedValue,
            IExpressionStatementOperation statement => statement.Operation,
            _ => operation
        }) as IInvocationOperation;
    }

    private static IFieldSymbol? ReadField(IInvocationOperation? invocation, string method, int argumentCount, Compilation compilation)
    {
        if (invocation is not { Instance: IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance } } ||
            invocation.TargetMethod.Name != method ||
            !SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, compilation.GetTypeByMetadataName("TrueMoon.Argentis.Element")) ||
            invocation.Arguments.Length != argumentCount ||
            invocation.Arguments[0] is not { Parameter.Ordinal: 0, Value: IFieldReferenceOperation { Field.IsStatic: true } field })
            return null;

        return field.Field;
    }

    private static bool IsExcluded(string owner, string property) => (owner, property) switch
    {
        // Keep the existing Fluent entry points and their defaults and overload resolution.
        ("TrueMoon.Argentis.Element", "Width" or "Height" or "Padding" or "Tooltip" or "Background" or "SemanticId" or
            "FontWeight" or "FontItalic" or "Backdrop") => true,
        ("TrueMoon.Argentis.Text", "Value" or "Wrap" or "Ellipsis" or "CenterTextVertically" or "LineSpacing") => true,
        ("TrueMoon.Argentis.Editors.TextBox", "Value") => true,
        ("TrueMoon.Argentis.Layout.Grid", "RowSpacing" or "ColumnSpacing") => true,
        // Runtime metadata and host state.
        ("TrueMoon.Argentis.Element", "TooltipContext") => true,
        ("TrueMoon.Argentis.Windows.WindowFrame", "SystemAccentColor") => true,
        _ => false
    };

    private static string Render(Setter setter)
    {
        var name = SyntaxFacts.GetKeywordKind(setter.Name) == SyntaxKind.None ? setter.Name : "@" + setter.Name;
        // Preserve the published declaring type. Other owners get separate classes since
        // receiver constraints alone cannot distinguish otherwise identical signatures.
        var extensionClass = setter.IsFramework && setter.OwnerName is "Element" or "TreeView"
            ? "ElementExtensions" : setter.OwnerName + "FluentSetters";
        var access = setter.IsFramework ? "public" : "internal";
        return $$"""
            // <auto-generated/>
            #nullable enable

            {{setter.NamespaceDeclaration}}

            {{access}} static partial class {{extensionClass}}
            {
                {{setter.Receiver.Declare("element")}}
                {
                    /// <summary>Sets <see cref="{{setter.Receiver.OwnerType}}.{{name}}"/> and returns the same element.</summary>
                    {{access}} {{setter.Receiver.ReturnType}} {{name}}({{setter.ValueType}} value)
                    {
                        element.{{name}} = value;
                        return element;
                    }
                }

                {{setter.Receiver.DeclareControl("control")}}
                {
                    /// <summary>Sets the property while retaining the control's build context.</summary>
                    {{access}} {{setter.Receiver.ControlType}} {{name}}({{setter.ValueType}} value)
                    {
                        control.Element.{{name}} = value;
                        return control;
                    }
                }
            }
            """;
    }

    private sealed record Setter(FluentExtensionReceiver Receiver, string Name, string ValueType, string OwnerName,
        string NamespaceDeclaration, bool IsFramework);
}
