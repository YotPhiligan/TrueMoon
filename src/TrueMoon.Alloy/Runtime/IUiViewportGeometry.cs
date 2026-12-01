namespace TrueMoon.Alloy.Runtime;

/// <summary>Read-only framebuffer size and scale, observed on the UI owner thread.</summary>
public interface IUiViewportGeometry
{
    /// <summary>Current framebuffer dimensions and scale.</summary>
    UiViewport Viewport { get; }
    /// <summary>Raised after a changed viewport is applied, before the next layout.</summary>
    event Action<UiViewport>? ViewportChanged;
}
