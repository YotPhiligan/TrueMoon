namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

// One scenario frame. Boundaries use the same Stopwatch clock as Record / Recorded.
// Binding time is nested in depth and colour passes. Secondary workers never write here.
internal sealed class VulkanRecording
{
    internal bool MeasureBindings { get; init; }
    public long Snapshot { get; internal set; }
    public long PackVertices { get; internal set; }
    public long Upload { get; internal set; }
    public long Uploaded { get; internal set; }
    public long Resolve { get; internal set; }
    public long Resolved { get; internal set; }
    public long LightCommands { get; internal set; }
    public long Passes { get; internal set; }
    public long DepthEnd { get; internal set; }
    public long MaskEnd { get; internal set; }
    public long ColorEnd { get; internal set; }
    public bool Secondary { get; internal set; }
    public bool BindingsMeasured => MeasureBindings && !Secondary;
    public long BindingTicks { get; internal set; }
    public int IndexedDraws { get; internal set; }
    public int RepeatedGeometry { get; internal set; }
    public int RepeatedMaterials { get; internal set; }
}
