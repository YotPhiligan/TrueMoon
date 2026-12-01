using Xunit;

namespace TrueMoon.Argentis.Generator.Tests;

public class ConditionalSlotTests
{
    [Fact]
    public void WidthRuleFindsOptionalPartsInNamedContentFactory()
    {
        var (run, output) = TestHelper.Generate("""
            using TrueMoon.Argentis;
            using TrueMoon.Argentis.Views;
            namespace App;
            public sealed class Form : View<object>
            {
                public Form() => Content(null, ui => ui.WhenWidthAtLeast(this, 100,
                    focusFallback: () => null, content: BuildActions).Element);
                private Element BuildActions() => BuildSubtree(ui => ui.Button("Save").NamedOptional("Save").Element);
            }
            """);
        Assert.Contains("Button? Save", TestHelper.GeneratedFile(run, "Form.ViewParts.g.cs"));
        Assert.DoesNotContain(output.GetDiagnostics(), item => item.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error);
    }

    [Fact]
    public void NamedPartInsideConditionalFactoryLambdaIsRecognized()
    {
        var run = TestHelper.Verify("""
            namespace App;

            using TrueMoon.Argentis;
            using TrueMoon.Argentis.Layout;
            using TrueMoon.Argentis.Views;

            public sealed class FormView : View
            {
                public FormView() => Content(ui => ui.Grid()
                    .WithRows("Auto")
                    .WithColumns("Auto, 1*")
                    .Cell(0, 0, new ConditionalContent<bool>(true, wide => wide ? ui.Text("title").Named("Title").Element : null))
                    .Element);
            }
            """);
        var source = TestHelper.GeneratedFile(run, "FormView.ViewParts.g.cs")!;

        Assert.Contains("Text Title", source);
        Assert.DoesNotContain("TryGetPart", source);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void OptionalPartInsideConditionalFactoryLambdaIsNullable()
    {
        var run = TestHelper.Verify("""
            namespace App;

            using TrueMoon.Argentis;
            using TrueMoon.Argentis.Layout;
            using TrueMoon.Argentis.Views;

            public sealed class FormView : View
            {
                public FormView() => Content(ui => ui.Grid()
                    .WithRows("Auto")
                    .WithColumns("Auto, 1*")
                    .Cell(0, 0, new ConditionalContent<bool>(true, wide => wide ? ui.TextBox().NamedOptional("Editor").Element : null))
                    .Element);
            }
            """);
        var source = TestHelper.GeneratedFile(run, "FormView.ViewParts.g.cs")!;

        Assert.Contains("TextBox? Editor => view.TryGetPart<global::TrueMoon.Argentis.Editors.TextBox>(\"Editor\", out var part) ? part : null;", source);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void NamedPartInsideViewMethodUsedAsConditionalFactoryIsRecognized()
    {
        var run = TestHelper.Verify("""
            namespace App;

            using TrueMoon.Argentis;
            using TrueMoon.Argentis.Layout;
            using TrueMoon.Argentis.Views;

            public sealed class FormView : View
            {
                public FormView() => Content(ui => ui.Grid()
                    .WithRows("Auto")
                    .WithColumns("Auto, 1*")
                    .Cell(0, 0, new ConditionalContent<bool>(true, BuildBranch))
                    .Element);

                private static Element? BuildBranch(bool wide) => wide ? new Text("title").Named("Title") : null;
            }
            """);
        var source = TestHelper.GeneratedFile(run, "FormView.ViewParts.g.cs")!;

        Assert.Contains("Text Title", source);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void InferredRoleInsideConditionalFactoryIsRecognized()
    {
        var run = TestHelper.Verify("""
            namespace App;

            using TrueMoon.Argentis;
            using TrueMoon.Argentis.Layout;
            using TrueMoon.Argentis.Views;

            public sealed class FormView : View
            {
                public FormView() => Content(ui => ui.Grid()
                    .WithRows("Auto")
                    .WithColumns("Auto, 1*")
                    .Cell(0, 0, new ConditionalContent<bool>(true, wide => wide ? ui.TextBox().WithRole(FormViewRoles.HintRole).Element : null))
                    .Element);
            }
            """);
        var roles = TestHelper.GeneratedFile(run, "FormView.InferredViewRoles.g.cs")!;

        Assert.Contains("ViewStyleRole<global::TrueMoon.Argentis.Editors.TextBox> @HintRole", roles);
        Assert.Empty(run.Diagnostics);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConditionalSlotBuiltByViewMethodExpandsItsFactory(bool implicitCreation)
    {
        var creation = implicitCreation ? "new" : "new ConditionalContent<bool>";
        var run = TestHelper.Verify($$"""
            namespace App;

            using TrueMoon.Argentis;
            using TrueMoon.Argentis.Layout;
            using TrueMoon.Argentis.Views;

            public sealed class FormView : View
            {
                public FormView() => Content(ui => ui.Grid()
                    .WithRows("Auto")
                    .WithColumns("Auto, 1*")
                    .Cell(0, 0, CreateSlot())
                    .Element);

                private ConditionalContent<bool> CreateSlot() => {{creation}}(true, BuildBranch);

                private static Element? BuildBranch(bool wide) => wide ? new Text("title").NamedOptional("Title") : null;
            }
            """);
        var source = TestHelper.GeneratedFile(run, "FormView.ViewParts.g.cs")!;

        Assert.Contains("Text? Title", source);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void TypedSubtreeInsideConditionalSlot_GeneratesItsOptionalParts()
    {
        var run = TestHelper.Verify("""
            namespace App;

            using TrueMoon.Argentis;
            using TrueMoon.Argentis.Layout;
            using TrueMoon.Argentis.Views;

            public sealed class FormView : View<object>
            {
                public FormView() => Content(null, ui => ui.VStack(CreateSlot()).Element);

                private ConditionalContent<bool> CreateSlot() => new(true, BuildBranch);

                private Element? BuildBranch(bool wide) => wide
                    ? BuildSubtree(ui => ui.Text("title").NamedOptional("Title").Element)
                    : null;
            }
            """);

        var source = TestHelper.GeneratedFile(run, "FormView.ViewParts.g.cs");
        Assert.NotNull(source);
        Assert.Contains("Text? Title", source);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void ConditionalBranchUnderViewMethodContentKeepsPartsReachable()
    {
        var run = TestHelper.Verify("""
            namespace App;

            using TrueMoon.Argentis;
            using TrueMoon.Argentis.Layout;
            using TrueMoon.Argentis.Views;

            public sealed class FormView : View
            {
                public FormView() => Content(BuildLayout);

                private Element BuildLayout(IUiBuildContext<object> ui) => ui.Grid()
                    .WithRows("Auto")
                    .WithColumns("Auto, 1*")
                    .Cell(0, 0, new ConditionalContent<bool>(true, wide => wide ? ui.TextBox().Named("Editor").Element : null))
                    .Element;
            }
            """);
        var source = TestHelper.GeneratedFile(run, "FormView.ViewParts.g.cs")!;

        Assert.Contains("TextBox Editor", source);
        Assert.Empty(run.Diagnostics);
    }
}
