using TrueMoon.Configuration;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;

namespace TrueMoon.Aether.Player;

/// <summary>Startup-only Player window data. Artifact/scene identity is supplied separately as PlayerStart.</summary>
public sealed class PlayerOptions
{
    /// <summary>Initial logical width,16..1920.</summary>
    public int Width{get;set;}=960;
    /// <summary>Initial logical height,16..1080.</summary>
    public int Height{get;set;}=540;
    /// <summary>Bounded native title.</summary>
    public string Title{get;set;}="Aether Player";
    /// <summary>Requires an installed Vulkan core/synchronization validation layer.</summary>
    public bool Validation{get;set;}
    /// <summary>Explicitly enables experimental scene-driven GI on the local Vulkan mesh surface.</summary>
    public bool ExperimentalGlobalIllumination { get; set; }
    /// <summary>Opts a test host into explicit fixed ticks and capture requests after the first presentation.</summary>
    public bool ManualTicks { get; set; }
    /// <summary>Presentation ceiling (60–240 Hz). Zero keeps the legacy half-rate render loop.</summary>
    public int TargetFramesPerSecond { get; set; }
    /// <summary>Choose configured (legacy or explicit), active monitor or uncapped production.</summary>
    public PlayerFrameRateMode FrameRateMode { get; set; }
    /// <summary>Prepare one CPU snapshot while the previous frame renders. Applies to live paced players.</summary>
    public bool OverlapFrames { get; set; } = true;
    /// <summary>Blend consecutive completed poses in live views above the fixed tick rate.</summary>
    public bool InterpolateMotion { get; set; }
    /// <summary>Sample controls nearer the submission deadline on a paced, overlapping Player.</summary>
    public bool LateInput { get; set; }
    internal Action<Runtime.Gpu.Surfaces.GpuFrameWork>? ObserveWork { get; set; }
    internal DdaSnapshotLightingOptions? ProbeLighting { get; set; }
    internal bool SplitGrid { get; set; }
    internal bool FullRebuild { get; set; }
    internal bool RetainDomain { get; set; }
    internal Action<DdaSnapshotLightingOptions>? ObserveLightingOptions { get; set; }
    internal bool ProfileDdaStages { get; set; }
    internal bool ReprojectSkyline { get; set; }
    internal bool SkipShortGroups { get; set; }
    internal bool IncrementalCells { get; set; }
    internal bool CacheRayBoxes { get; set; }
    internal bool ProfileBindings { get; set; }
    internal bool ProfileFramePath { get; set; }
    internal Action<PlayerScenarioFrameTiming>? ProfileFrames { get; set; }
    internal Action<DdaSnapshotLightingFrame>? ProfilePipeline { get; set; }
    internal ulong ProfileFromTick { get; set; }
    internal EnvironmentProfile ProfileEnvironment { get; set; }
    internal int ProfileFrameStride { get; set; } = 2;
    internal PlayerOptions Snapshot()
    {
        if(Width is <16 or >1920||Height is <16 or >1080||string.IsNullOrWhiteSpace(Title)||Title.Length>256)throw new ArgumentOutOfRangeException(nameof(PlayerOptions));
        if (!Enum.IsDefined(FrameRateMode)) throw new ArgumentOutOfRangeException(nameof(FrameRateMode));
        if (TargetFramesPerSecond != 0 && TargetFramesPerSecond is < 60 or > 240)
            throw new ArgumentOutOfRangeException(nameof(TargetFramesPerSecond));
        return new(){Width=Width,Height=Height,Title=Title,Validation=Validation,ManualTicks=ManualTicks,TargetFramesPerSecond=TargetFramesPerSecond,
            FrameRateMode=FrameRateMode,OverlapFrames=OverlapFrames,ObserveWork=ObserveWork,InterpolateMotion=InterpolateMotion,LateInput=LateInput,
            ExperimentalGlobalIllumination=ExperimentalGlobalIllumination,ProbeLighting=ProbeLighting,ProfileFrames=ProfileFrames,ProfileFramePath=ProfileFramePath,ProfileBindings=ProfileBindings,SplitGrid=SplitGrid,FullRebuild=FullRebuild,RetainDomain=RetainDomain,
            ObserveLightingOptions=ObserveLightingOptions,ProfileDdaStages=ProfileDdaStages,ReprojectSkyline=ReprojectSkyline,CacheRayBoxes=CacheRayBoxes,
            SkipShortGroups=SkipShortGroups,IncrementalCells=IncrementalCells,
            ProfileFromTick=ProfileFromTick,ProfileEnvironment=ProfileEnvironment,
            ProfileFrameStride=ProfileFrameStride,ProfilePipeline=ProfilePipeline};
    }
    /// <summary>Standard immutable window schema; explicitly add this exact instance and sources in the composition root.</summary>
    public static IConfigurationSchema<PlayerOptions> Schema{get;}=ConfigurationSchemaDefinitions.Create("Aether:Player",()=>new PlayerOptions(),value=>value.Snapshot(),value=>{_ = value.Snapshot();},fields=>
    {
        fields.Field("Width",value=>value.Width,(value,next)=>value.Width=next);
        fields.Field("Height",value=>value.Height,(value,next)=>value.Height=next);
        fields.Field(nameof(FrameRateMode),value=>value.FrameRateMode,(value,next)=>value.FrameRateMode=next);
        fields.Field(nameof(InterpolateMotion),value=>value.InterpolateMotion,(value,next)=>value.InterpolateMotion=next);
        fields.Field(nameof(LateInput),value=>value.LateInput,(value,next)=>value.LateInput=next);
        fields.Field(nameof(OverlapFrames),value=>value.OverlapFrames,(value,next)=>value.OverlapFrames=next);
        fields.Field(nameof(TargetFramesPerSecond),value=>value.TargetFramesPerSecond,(value,next)=>value.TargetFramesPerSecond=next);
        fields.Field("Title",value=>value.Title,(value,next)=>value.Title=next);
        fields.Field("Validation",value=>value.Validation,(value,next)=>value.Validation=next);
        fields.Field("ExperimentalGlobalIllumination", value => value.ExperimentalGlobalIllumination,
            (value, next) => value.ExperimentalGlobalIllumination = next);
    });
}

internal readonly record struct PlayerScenarioFrameTiming(ulong FrameId, ulong Tick, long PresentedTimestamp,
    double ProduceMilliseconds, double PresentMilliseconds, bool EncodedPng, int Width, int Height)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ScenarioFramePath? Path { get; init; }
}

// Absolute Stopwatch ticks. After Copied the slot can retire in parallel with window painting.
internal sealed record ScenarioFramePath(long Step, long Begin, long Capture, long Captured, long Drained,
    long Dispatch, long LightStart, long LightEnd, long Record, long Recorded, long SubmitStart, long Submitted,
    long Fence, long UiPost, long UiStart, long CopyStart, long CopyEnd, long Copied, long GlSignal, long GlDone,
    long RetireStart, long Retired, long Produced, long SwapStart, long SwapEnd, long Joined, long Acknowledged,
    int FenceTimeouts, int PollCalls, long PollTicks, int Slot,
    long GcPauseTimeSpanTicks = 0, int Gen0 = 0, int Gen1 = 0, int Gen2 = 0, VulkanRecording? Recording = null);
