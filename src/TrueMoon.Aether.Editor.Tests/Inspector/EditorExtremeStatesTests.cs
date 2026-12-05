using static AetherGuiConsumer.InspectorUiProbe;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Styling;
using TrueMoon.ManualTests.AetherEditorHost;
using Xunit;
using Xunit.Abstractions;

namespace TrueMoon.Aether.Editor.Tests.Inspector;

public sealed class EditorExtremeStatesTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(false, 1f)]
    [InlineData(true, 1f)]
    [InlineData(true, 1.25f)]
    public async Task NarrowPanel_KeepsLongCyrillicDiagnosticReadableAndKeyboardApplyAddressable(bool light, float scale)
    {
        using var fixture = new InspectorFixture(CameraProjectionInspectorTests.Scene());
        var inspector = EditorInspectorView.Create(fixture.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(inspector, width: 168, height: 620, scale: scale);
        var root = Environment.GetEnvironmentVariable("TRUEMOON_UIQA_RESULTS");
        var name = light ? "light" : "dark";
        var directory = Path.Combine(root ?? Path.GetTempPath(), $"extreme-{name}-{scale * 100:0}-{Guid.NewGuid():N}");
        try
        {
            await EditorExtremeStatesSmoke.RunRasterAsync(ui, inspector, CameraProjectionInspectorTests.Camera,
                () => fixture.Owner.Document.Read().Content, light ? Theme.Light : Theme.Dark, name, directory);
        }
        finally
        {
            if (root == null && Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
            else output.WriteLine(directory);
        }
    }

    [Fact]
    public void StandardWidth_KeepsFieldLabelBesideTheEditor()
    {
        using var fixture = new InspectorFixture(CameraProjectionInspectorTests.Scene());
        var inspector = EditorInspectorView.Create(fixture.Model, new EditorInspectorViewStyle());
        using var ui = InspectorFixture.Ui(inspector, width: 224, height: 480);
        ui.Update();
        var camera = CameraProjectionInspectorTests.Camera;
        Assert.Equal($"editor.inspector.field.{camera.Value:N}.far", Field(inspector, (camera, "far")).Input.SemanticId);
        var field = (TextBox)Field(inspector, (camera, "far")).Input;
        var row = Field(inspector, (camera, "far")).Row.Bounds;
        Assert.True(field.Bounds.X > row.X + 40, "The standard width must keep the value column right of the label.");
        Assert.True(field.Bounds.Y - row.Y < 20, "The standard width must keep the label and the editor on one line.");
    }
}
