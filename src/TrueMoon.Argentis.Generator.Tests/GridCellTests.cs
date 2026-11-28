using Microsoft.CodeAnalysis;
using Xunit;

namespace TrueMoon.Argentis.Generator.Tests;

/// <summary>UIA4.12 stage A: a grid cell is an ordinary content position for generated parts and inferred roles.</summary>
public class GridCellTests
{
    [Fact]
    public void NamedPartInsideGridCellIsRecognized()
    {
        var run = TestHelper.Verify("""
            namespace App;

            using TrueMoon.Argentis;
            using TrueMoon.Argentis.Layout;
            using TrueMoon.Argentis.Views;

            public sealed class FormView : View
            {
                public FormView() => Content(ui => ui.Grid()
                    .WithRows("Auto, *")
                    .WithColumns("Auto, 2*")
                    .Cell(0, 0, ui.Text("title").Named("Title"))
                    .Cell(1, 0, 1, 2, ui.TextBox().Named("Editor"))
                    .Element);
            }
            """);
        var source = TestHelper.GeneratedFile(run, "FormView.ViewParts.g.cs")!;

        Assert.Contains("Text Title", source);
        Assert.Contains("TextBox Editor", source);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void InferredRoleInsideGridCellIsRecognized()
    {
        var run = TestHelper.Verify("""
            namespace App;

            using TrueMoon.Argentis;
            using TrueMoon.Argentis.Layout;
            using TrueMoon.Argentis.Views;

            public sealed class FormView : View
            {
                public FormView() => Content(ui => ui.Grid()
                    .WithRows("Auto, *")
                    .Cell(0, 0, ui.TextBox().WithRole(FormViewRoles.HintRole))
                    .Element);
            }
            """);
        var roles = TestHelper.GeneratedFile(run, "FormView.InferredViewRoles.g.cs")!;

        Assert.Contains("ViewStyleRole<global::TrueMoon.Argentis.Editors.TextBox> @HintRole", roles);
        Assert.Empty(run.Diagnostics);
    }
}
