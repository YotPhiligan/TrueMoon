using static AetherGuiConsumer.InspectorUiProbe;
using TrueMoon.Aether.Editor.Tests.Documents;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Scenes;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests.Inspector;

public sealed class InspectorDeferredTreeSyncTests
{
    private static string Independent => DocumentData.Id(3).ToString("D");
    private static ComponentId Note => new(DocumentData.Id(41));
    private static ComponentId[] ChildComponents =>
        [DocumentData.Transform, DocumentData.Appearance, DocumentData.Interaction, DocumentData.Custom, DocumentData.Local];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ComponentChoices_BlockStaleClicksAndRetainRowsAcrossContextChanges(bool restore)
    {
        using var previous = new InspectorFixture();
        using var current = new InspectorFixture();
        if (restore)
        {
            previous.Model.RemoveComponent(DocumentData.Interaction);
            current.Model.RemoveComponent(DocumentData.Interaction);
        }

        var view = EditorInspectorView.Create(previous.Model, new EditorInspectorViewStyle());
        var host = new Panel().WithChildren(view);
        using var ui = InspectorFixture.Ui(host);
        var input = new SemanticUiInput(ui);
        var id = restore ? InspectorSemanticIds.Restore(DocumentData.Interaction)
            : InspectorSemanticIds.AddChoice(DocumentData.CustomType, 2);
        if (!restore) input.Click(InspectorSemanticIds.AddComponent);
        var button = input.Control(id);
        ui.Focus(button);
        var bounds = input.Node(id).VisibleBounds;
        Assert.True(bounds.Width > 0 && bounds.Height > 0);
        var previousContent = previous.Owner.Document.Read().Content;
        var currentContent = current.Owner.Document.Read().Content!;

        view.DataContext = current.Model;
        Assert.True(button.Parent!.IsInputBlocked || button.Parent.Parent!.IsInputBlocked);
        var click = new UiInput(InputKind.PointerDown, bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        Assert.True(ui.HandleInput(click).Handled);
        Assert.True(ui.HandleInput(click with { Kind = InputKind.PointerUp }).Handled);
        Assert.Same(previousContent, previous.Owner.Document.Read().Content);
        Assert.Same(currentContent, current.Owner.Document.Read().Content);
        Assert.Same(button, input.Control(id));
        Assert.True(input.IsFocused(id));

        view.DataContext = previous.Model;
        Assert.True(host.Items.Remove(view));
        Assert.False(button.Parent!.IsInputBlocked);
        Assert.False(button.Parent.Parent!.IsInputBlocked);
        view.DataContext = current.Model;
        ui.Update();
        host.Add(view);
        Assert.Same(button, input.Control(id));
        input.Click(id);
        var updated = current.Owner.Document.Read().Content!;
        Assert.Same(previousContent, previous.Owner.Document.Read().Content);
        Assert.Equal(currentContent.UndoCount + 1, updated.UndoCount);
        var added = Assert.Single(updated.Resolved.Entities[DocumentData.Child].Components.Values,
            component => !currentContent.Resolved.Entities[DocumentData.Child].Components.ContainsKey(component.Id));
        if (restore) Assert.Equal(DocumentData.Interaction, added.Id);
        else Assert.Equal(DocumentData.CustomType, added.TypeId);
    }

    [Fact]
    public void ContextReplacementsBeforeUpdate_BuildSectionsOnlyForTheCurrentContext()
    {
        using var first = new InspectorFixture(InspectorFixture.WithIndependentEntity(false));
        using var second = new InspectorFixture(InspectorFixture.WithIndependentEntity(false));
        using var current = new InspectorFixture();
        first.Refresh(Independent);
        second.Refresh(Independent);
        var view = EditorInspectorView.Create(first.Model, new EditorInspectorViewStyle());
        var host = new Panel().WithChildren(view);
        using var ui = InspectorFixture.Ui(host);
        ui.Update();
        Assert.Equal([Note], RenderedComponents(view));
        Assert.Single(RenderedFieldRows(view));

        view.DataContext = second.Model;
        view.DataContext = current.Model;
        // One window covers both replacements: no section of a superseded context is built while it waits.
        Assert.True(view.ComponentListPart.IsInputBlocked);
        Assert.Equal([Note], RenderedComponents(view));
        Assert.Single(RenderedFieldRows(view));

        ui.Update();
        Assert.False(view.ComponentListPart.IsInputBlocked);
        Assert.Equal(ChildComponents.ToHashSet(), RenderedComponents(view).ToHashSet());
        Assert.DoesNotContain(Note, RenderedComponents(view));
        Assert.Equal(23, RenderedFieldRows(view).Count());
    }

    [Fact]
    public void DetachWhilePassIsQueued_BuildsNoNodesAndRedrawsTheCurrentContextOnReattach()
    {
        using var previous = new InspectorFixture();
        using var current = new InspectorFixture(InspectorFixture.WithIndependentEntity(false));
        current.Refresh(Independent);
        var view = EditorInspectorView.Create(previous.Model, new EditorInspectorViewStyle());
        var host = new Panel().WithChildren(view);
        using var ui = InspectorFixture.Ui(host);
        ui.Update();
        Assert.Equal(5, RenderedComponents(view).Length);

        view.DataContext = current.Model;
        Assert.True(view.ComponentListPart.IsInputBlocked);
        host.Items.Remove(view);
        Assert.False(view.ComponentListPart.IsInputBlocked);
        Assert.Equal(5, RenderedComponents(view).Length);
        ui.Update();
        Assert.Equal(5, RenderedComponents(view).Length);

        host.Add(view);
        ui.Update();
        Assert.Equal([Note], RenderedComponents(view));
        Assert.Equal(FieldAddress("row", Note, "note"), Assert.Single(RenderedFieldRows(view)).SemanticId);
        Assert.False(view.ComponentListPart.IsInputBlocked);
    }
}
