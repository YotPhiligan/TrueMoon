using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Xunit;

namespace TrueMoon.Argentis.Generator.Tests;

public sealed class FluentSetterTests
{
    [Fact]
    public void GeneratesTypedSettersOnlyForEligibleProperties()
    {
        var (run, output) = Generate("TrueMoon.Argentis");

        Assert.Empty(output.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
        Assert.Equal(
            ["TrueMoon.Argentis.Badge.GlyphSize.FluentSetter.g.cs",
             "TrueMoon.Argentis.Element.MinWidth.FluentSetter.g.cs",
             "TrueMoon.Argentis.OtherBadge.GlyphSize.FluentSetter.g.cs"],
            run.Results.Single().GeneratedSources.Select(source => source.HintName).OrderBy(name => name, StringComparer.Ordinal));
    }

    [Fact]
    public void PackageAnalyzerDoesNotGenerateFrameworkSettersInConsumerAssemblies()
    {
        var (run, _) = Generate("TestConsumer");

        Assert.Empty(run.GeneratedTrees);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConsumerOptInGeneratesInternalSettersForLocalControls(bool enabled)
    {
        var source = enabled ? LocalControl + "\n" + LocalUsage : LocalControl;
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var (run, output) = Generate("TestConsumer", source, new LocalOptionsProvider(enabled),
            MetadataReference.CreateFromFile(typeof(Element).Assembly.Location),
            MetadataReference.CreateFromFile(Path.Combine(runtime, "System.Runtime.dll")));

        Assert.Empty(output.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
        if (enabled)
        {
            var generated = Assert.Single(run.Results.Single().GeneratedSources);
            Assert.Equal("Editor.Island.IsOpen.FluentSetter.g.cs", generated.HintName);
            Assert.Contains("internal static partial class IslandFluentSetters", generated.SourceText.ToString());
        }
        else
            Assert.Empty(run.GeneratedTrees);
    }

    private static (GeneratorDriverRunResult Run, Compilation Output) Generate(string assembly,
        string source = Source, AnalyzerConfigOptionsProvider? config = null, params MetadataReference[] references)
    {
        var options = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp14);
        var input = CSharpCompilation.Create(assembly, [CSharpSyntaxTree.ParseText(source, options)],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location), .. references],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var driver = CSharpGeneratorDriver.Create([new FluentSetterGenerator().AsSourceGenerator()],
                parseOptions: options, optionsProvider: config)
            .RunGeneratorsAndUpdateCompilation(input, out var output, out _);
        return (driver.GetRunResult(), output);
    }

    private sealed class LocalOptionsProvider(bool enabled) : AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions { get; } = new LocalOptions(enabled);
        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => GlobalOptions;
        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => GlobalOptions;
    }

    private sealed class LocalOptions(bool enabled) : AnalyzerConfigOptions
    {
        public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value)
        {
            value = key == "build_property.ArgentisGenerateLocalFluentSetters" ? enabled.ToString() : null;
            return value is not null;
        }
    }

    private const string LocalControl = """
        using TrueMoon.Argentis;
        using TrueMoon.Argentis.Views;
        namespace Editor;

        internal sealed class Island : Element
        {
            private static readonly UiProperty<bool> IsOpenProperty = new("IsOpen", true);
            public bool IsOpen { get => Get(IsOpenProperty); set => Set(IsOpenProperty, value); }
        }
        """;

    private const string LocalUsage = """
        internal static class Usage
        {
            public static Island Set(Island island) => island.IsOpen(false);
            public static UiControl<Island, string> Set(UiControl<Island, string> island) => island.IsOpen(false);
        }
        """;

    private const string Source = """
        namespace TrueMoon.Argentis.Views
        {
            public readonly record struct UiControl<T, TData>(T Element);
        }

        namespace TrueMoon.Argentis
        {
            public sealed class UiProperty<T>;

            public class Element
            {
                private static readonly UiProperty<float> WidthProperty = new();
                private static readonly UiProperty<object?> TooltipContextProperty = new();
                public T Get<T>(UiProperty<T> key) => default!;
                public void Set<T>(UiProperty<T> key, T value) { }
                public float Width { get => Get(WidthProperty); set => Set(WidthProperty, value); }
                public object? TooltipContext { get => Get(TooltipContextProperty); set => Set(TooltipContextProperty, value); }
                public float MinWidth { get; set; }
            }

            public class Badge : Element
            {
                private static readonly UiProperty<float> SizeProperty = new();
                private static readonly UiProperty<float> OtherProperty = new();
                public float GlyphSize { get { return Get(SizeProperty); } set { Set(SizeProperty, value); } }
                public float Mismatched { get => Get(SizeProperty); set => Set(OtherProperty, value); }
                public float Computed { get => Get(SizeProperty); set => Set(SizeProperty, value * 2); }
                public float ReadOnly { get => Get(SizeProperty); private set => Set(SizeProperty, value); }
                [System.Obsolete]
                public float Legacy { get => Get(SizeProperty); set => Set(SizeProperty, value); }
            }

            public class OtherBadge : Element
            {
                private static readonly UiProperty<float> SizeProperty = new();
                public float GlyphSize { get => Get(SizeProperty); set => Set(SizeProperty, value); }
            }

            public sealed class SpecialBadge : Badge;

            public static partial class ElementExtensions
            {
                public static T Width<T>(this T element, float value) where T : Element => element;
            }

            public static class Usage
            {
                public static SpecialBadge Create() => ElementExtensions.MinWidth(new SpecialBadge().GlyphSize(20), 28);
                public static Views.UiControl<SpecialBadge, string> Configure(Views.UiControl<SpecialBadge, string> control) =>
                    control.GlyphSize(20);
            }
        }
        """;
}
