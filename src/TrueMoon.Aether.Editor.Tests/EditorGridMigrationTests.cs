using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests;

public sealed class EditorGridMigrationTests
{
    [Theory]
    [InlineData(200, 90)]
    [InlineData(300, 116)]
    public void ReadOnlyPropertyRow_KeepsColumnRatioAndRoutesFocusToValue(int width, int labelWidth)
    {
        var row = new PropertyRow("Mass", "42");
        using var ui = DocumentUiFixture.Ui(row);
        ui.Resize(new(width, 36));
        ui.Update();
        var value = Assert.Single(DocumentUiFixture.Tree(row).OfType<TextBox>());
        Assert.Equal(labelWidth, value.Bounds.X, precision: 3);
        Assert.Equal(width - labelWidth, value.Bounds.Width, precision: 3);
        ui.HandleInput(new(InputKind.PointerDown, value.Bounds.X + 4, value.Bounds.Y + 4));
        ui.HandleInput(new(InputKind.PointerUp, value.Bounds.X + 4, value.Bounds.Y + 4));
        Assert.Same(value, ui.FocusedElement);
        Assert.True(value.IsReadOnly);
        Assert.Equal("42", value.Value);
    }
}
