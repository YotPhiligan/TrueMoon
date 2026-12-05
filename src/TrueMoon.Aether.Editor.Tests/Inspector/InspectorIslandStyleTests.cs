using static AetherGuiConsumer.InspectorUiProbe;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Styling;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.Tooling;
using TrueMoon.Aether.Editor.Tooling.Hierarchy;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Editor.UI.Hierarchy;
using TrueMoon.Argentis;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests.Inspector;

public sealed class InspectorIslandStyleTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PanelMaterials_AreScopedSeparateFromMenuAndThemeChangeRetainsInputsDraftFocusAndScroll(bool light)
    {
        using var test = new InspectorFixture();
        var workspace = new EditorWorkspace(EditorScene.Demo());
        workspace.SetDocument(test.Owner.Document.Read().Content); workspace.Select(InspectorFixture.Child);
        using var hierarchy = new EditorHierarchyViewModel(workspace, test.Owner.Commands, test.Model);
        using var model = new EditorViewModel(workspace, new((_, _) => Task.CompletedTask, CancellationToken.None),
            transform: test.Model, hierarchy: hierarchy);
        var view = new EditorView(model, new EditorViewStyle(), new()
        {
            Hierarchy = EditorPanelSource<IEditorHierarchyView>.Registered,
            Inspector = new(new Factory<EditorInspectorView>(() => new(test.Model, new EditorInspectorViewStyle())))
        });
        using var app = InspectorFixture.HierarchyApp(() => new EditorHierarchyView(hierarchy, new EditorHierarchyViewStyle()));
        using var ui = InspectorFixture.HostedUi(app, view);
        var theme = light ? Theme.Light : Theme.Dark; ui.SetTheme(theme); Drain();
        var inspector = view.FindInspector()!;
        var surface = Assert.IsType<Border>(view.FindInspectorIsland().Child);
        var explorer = Assert.IsType<EditorHierarchyView>(view.FindHierarchy()); var tree = explorer.Tree;
        var field = Field(inspector, (DocumentData.Transform, "x"));
        var input = field.Input; var section = Section(inspector, DocumentData.Transform).Section;
        Assert.Equal(new Thickness(8), view.FindHierarchyIsland().Padding);
        Assert.Equal(new Thickness(8), view.FindInspectorIsland().Padding);
        Assert.Equal(theme.PanelBackdrop, surface.Backdrop); Assert.Equal(theme.PanelBackdrop, explorer.Backdrop);
        Assert.Same(theme.PanelShadow, surface.Shadow); Assert.Same(theme.PanelShadow, explorer.Shadow);
        Assert.Equal(Color.Transparent, surface.Background); Assert.Equal(Color.Transparent, section.Background);
        Assert.Equal(8f, surface.CornerRadius); Assert.Equal(1f, surface.BorderWidth);
        Assert.Equal(8f, explorer.CornerRadius); Assert.Equal(1f, explorer.BorderWidth);
        Assert.Equal(255, input.Background.A);
        Assert.Equal(view.Bounds.X + 16, explorer.Bounds.X, 3);
        Assert.Equal(view.Bounds.X + view.Bounds.Width - 16, surface.Bounds.X + surface.Bounds.Width, 3);
        var viewport = SemanticUiInput.Node(ui.CaptureSemantics(), "editor.viewport.frame").Bounds;
        field.Property.Value = "15";
        inspector.ScrollPart.Offset = 35; Drain(); var offset = inspector.ScrollPart.Offset;
        Assert.True(offset > 0); ui.Focus(input);
        var fallback = (light ? Theme.Dark : Theme.Light) with { PanelBackdrop = null };
        ui.SetTheme(fallback); Drain();
        Assert.Same(fallback.PanelShadow, surface.Shadow); Assert.Same(fallback.PanelShadow, explorer.Shadow);
        surface.Shadow = null; Assert.Null(surface.Shadow); surface.Clear(UiProperties.Shadow); Assert.Same(fallback.PanelShadow, surface.Shadow);
        Assert.Same(inspector, view.FindInspector()); Assert.Same(explorer, view.FindHierarchy()); Assert.Same(tree, explorer.Tree);
        Assert.Same(input, Field(inspector, (DocumentData.Transform, "x")).Input);
        Assert.Same(section, Section(inspector, DocumentData.Transform).Section);
        Assert.True(input.IsFocused); Assert.Equal("15", field.Property.Value); Assert.True(test.Model.HasDraft);
        Assert.Equal(offset, inspector.ScrollPart.Offset);
        Assert.Equal(viewport, SemanticUiInput.Node(ui.CaptureSemantics(), "editor.viewport.frame").Bounds);
        Assert.Null(surface.Backdrop); Assert.Null(explorer.Backdrop);
        Assert.Equal(fallback.Surface, surface.Background); Assert.Equal(fallback.Surface, explorer.Background);
        Assert.Equal(Color.Transparent, section.Background); Assert.Equal(255, input.Background.A);
        Assert.NotNull(fallback.MenuBackdrop); Assert.False(test.Owner.Document.Read().IsDirty);
        Assert.Equal(0, test.Owner.Document.Read().Content!.UndoCount);

        void Drain() { ui.Update(); ui.Update(); }
    }
}
