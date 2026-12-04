using TrueMoon.Aether.Editor.Tests.DocumentsUi;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Runtime.Semantics;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using Xunit;

namespace TrueMoon.Aether.Editor.Tests;

internal sealed class SemanticUiInput(IUiSession ui)
{
    internal UiSemanticTargetStatus Target(string id) => Find(id).Status;

    internal UiSemanticNode Node(string id)
    {
        Drain();
        return Node(ui.CaptureSemantics(includeAccessibleNames: true), id);
    }

    internal static UiSemanticNode Node(UiSemanticSnapshot snapshot, string id) =>
        Assert.Single(snapshot.Nodes, node => node.Id == id);

    internal string[] TargetIds(string prefix)
    {
        Drain();
        return ui.CaptureSemantics().Nodes.Select(node => node.Id).OfType<string>()
            .Where(id => id.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
    }

    internal bool IsFocused(string id) => Find(id).Node?.IsFocused == true;

    internal Element Control(string id)
    {
        Drain();
        return Assert.Single(DocumentUiFixture.Tree(ui.Root), candidate => candidate.SemanticId == id);
    }

    internal void MoveTo(string id)
    {
        var (x, y) = VisibleCenter(id);
        Send(new(InputKind.PointerMove, x, y), handled: false);
    }

    internal void Click(string id)
    {
        var element = Control(id);
        for (var parent = element.Parent; parent != null; parent = parent.Parent)
        {
            if (parent is not ScrollViewer scroll) continue;
            scroll.BringIntoView(element.Bounds);
            Drain();
        }

        var (x, y) = VisibleCenter(id);
        Send(id, new(InputKind.PointerDown, x, y));
        Send(id, new(InputKind.PointerUp, x, y), handled: element is Button or RichTextEditor);
    }

    internal void RejectDisabledClick(string id)
    {
        Drain();
        var snapshot = ui.CaptureSemantics();
        var target = ui.FindSemanticTarget(snapshot, id);
        Assert.Equal(UiSemanticTargetStatus.Disabled, target.Status);
        var bounds = target.Node!.VisibleBounds;
        var result = ui.HandleSemanticInput(snapshot, id,
            new(InputKind.PointerDown, bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2));
        Assert.Equal(UiSemanticTargetStatus.Disabled, result.Status);
        Assert.False(result.Input.Handled);
    }

    internal void Send(string id, UiInput input, string? interceptedBy = null, bool handled = true)
    {
        Drain();
        var result = ui.HandleSemanticInput(ui.CaptureSemantics(), id, input);
        var expectedStatus = interceptedBy != null ? UiSemanticTargetStatus.Intercepted : UiSemanticTargetStatus.Routed;
        var expectedTarget = interceptedBy ?? id;
        Assert.True(result.Status == expectedStatus && result.HitTargetId == expectedTarget && result.Input.Handled == handled,
            $"Input {input.Kind} for '{id}' returned {result}. Expected {expectedStatus} at '{expectedTarget}' with Handled={handled}.");
        Drain();
    }

    internal void Send(UiInput input, bool handled = true)
    {
        Drain();
        var result = ui.HandleInput(input);
        Assert.True(result.Handled == handled,
            $"Input {input.Kind} ({input.Key}) returned {result}. Expected Handled={handled}.");
        Drain();
    }

    internal void Drain()
    {
        for (var pass = 0; pass < 5 && ui.NeedsUpdate; pass++) ui.Update();
    }

    private (float X, float Y) VisibleCenter(string id)
    {
        var target = Find(id);
        Assert.True(target.Status == UiSemanticTargetStatus.Ready, $"Cannot target '{id}': {target.Status}.");
        var bounds = target.Node!.VisibleBounds;
        Assert.True(bounds.Width > 0 && bounds.Height > 0, $"'{id}' has no visible bounds.");
        return (bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
    }

    private UiSemanticTargetResult Find(string id)
    {
        Drain();
        return ui.FindSemanticTarget(ui.CaptureSemantics(), id);
    }
}
