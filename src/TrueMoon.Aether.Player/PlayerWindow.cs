
using System.Collections.Immutable;
using System.Diagnostics;
using System.Threading.Channels;
using SkiaSharp;
using TrueMoon.Aether.Input;
using TrueMoon.Aether.Sessions;
using TrueMoon.Aether.Player.Scenarios;
using TrueMoon.Aether.Runtime;
using TrueMoon.Aether.Runtime.Frames;
using TrueMoon.Aether.Runtime.Gpu;
using TrueMoon.Aether.Runtime.Gpu.OpenGl;
using TrueMoon.Aether.Runtime.Gpu.Surfaces;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Platform.Silk;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;

namespace TrueMoon.Aether.Player;

/// <summary>App-owned Player window coordination. Borrows window/session/input, owns bounded loop/acknowledgement, retains no game World.</summary>
public sealed class PlayerWindow:IStartable,IStoppable,IAsyncDisposable
{
    private readonly HostedUiWindow _window;
    private readonly PlayerSession _session;
    private readonly PlayerInput _input;
    private readonly PlayerViewport _viewport;
    private readonly PlayerOptions _options;
    private readonly Channel<ScenarioRequest>? _scenario;
    private readonly CancellationTokenSource _end=new();
    private readonly TaskCompletionSource _first=new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _ready=new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Lock _stopGate=new();
    private Task _loop=Task.CompletedTask,_ack=Task.CompletedTask;
    private Task? _stop;
    private IUiSession? _ui;
    private SilkWindowHost? _native;
    private GpuOpenGlContext? _context;
    private Action? _current;
    private int _owner,_closing;
    private long _extent;

    private void PublishExtent()
    {
        var viewport = _native!.Viewport;
        var (width, height) = FitExtent(viewport.Width, viewport.Height);
        Volatile.Write(ref _extent, ((long)width << 32) | (uint)height);
    }
    internal PlayerWindow(HostedUiWindow window, PlayerSession session, PlayerInput input, PlayerViewport viewport, PlayerOptions options)
    {
        _window=window;_session=session;_input=input;_viewport=viewport;_options=options;window.FramePresented+=OnPresented;window.Closing+=OnClosing;
        if (options.ManualTicks)
            _scenario = Channel.CreateBounded<ScenarioRequest>(new BoundedChannelOptions(1) { SingleReader = true });
    }
    /// <summary>Completes only after actual current presentation and admission to Playing.</summary>
    public Task Ready=>_ready.Task;
    /// <summary>Owned fixed/render loop; a fault is terminal until App cleanup.</summary>
    public Task Completion=>_loop;
    /// <summary>Confirmed GPU copies, retained images are bounded to one.</summary>
    public long CopiedFrames{get;private set;}
    /// <summary>Admitted actual presentation attempts.</summary>
    public long PresentedFrames{get;private set;}
    /// <summary>Starts after the registered window and local game; no parent/bootstrap or SDK lookup occurs.</summary><param name="cancellationToken">Startup cancellation.</param><returns>First playable frame.</returns>
    public async Task StartAsync(CancellationToken cancellationToken=default)
    {
        try
        {
            if(!_session.SupportsRendering)throw new NotSupportedException("Player window requires a game render capability.");
            var initialized=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);GpuAdapterId adapter=null!;
            _window.PostWindow(host=>
            {
                try
                {
                    _native=host;_owner=Environment.CurrentManagedThreadId;var gl=host.NativeWindow.GLContext!;_current=gl.MakeCurrent;_current();
                    nint Resolve(string name)=>gl.TryGetProcAddress(name,out var pointer)?pointer:0;
                    _context=new(Resolve,_current,Invoke);adapter=_context.ReadAdapter();initialized.TrySetResult();
                }
                catch(Exception error){initialized.TrySetException(error);}
            });
            await initialized.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            var lighting = _options.ProbeLighting;
            if (_options.ProfilePipeline is { } observe)
            {
                var pipeline = _session.PipelineLighting ?? throw new InvalidOperationException("GPU timings require a lit pipeline.");
                if (_options.ProfileEnvironment != EnvironmentProfile.Full && (!pipeline.DirectOnly || pipeline.Environment == null))
                    throw new InvalidOperationException("Environment controls require a direct Forward profile with environment lighting.");
                if ((_options.SplitGrid || _options.FullRebuild || _options.RetainDomain) && !pipeline.DirectOnly)
                    throw new ArgumentException("Grid comparison requires direct Forward lighting.");
                // An ordinary timing run inherits the same policy as an uninstrumented Player.
                lighting = pipeline with { MeasureGpu = true, Observe = observe, ProfileEnvironment = _options.ProfileEnvironment };
                if (_options.RetainDomain)
                    lighting = lighting with { AdaptiveDomain = false };
                if (_options.FullRebuild)
                    lighting = lighting with { RebuildGrid = true, SplitGrid = false, SkipShortGroups = false, IncrementalCells = false };
                else if (_options.SplitGrid)
                    lighting = lighting with
                    {
                        SplitGrid = true, ProfileDdaStages = _options.ProfileDdaStages,
                        ReprojectSkyline = _options.ReprojectSkyline, CacheRayBoxes = _options.CacheRayBoxes,
                        SkipShortGroups = _options.SkipShortGroups, IncrementalCells = _options.IncrementalCells
                    };
                _options.ObserveLightingOptions?.Invoke(lighting);
            }
            var surface=await _session.AttachSurfaceAsync(adapter,_context!,_options.Validation,lighting,cancellationToken).ConfigureAwait(false);
            _loop=_scenario is {} scenario ? RunScenarioAsync(surface,scenario,_end.Token) : RunAsync(surface,_end.Token);
            await _first.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            await _session.SetPlayingAsync(true,cancellationToken).ConfigureAwait(false);_ready.TrySetResult();
        }
        catch(Exception error){_ready.TrySetException(error);_end.Cancel();throw;}
    }

    /// <summary>Stages input through the Player protocol, advances one fixed tick, and optionally captures its presented window frame.</summary>
    /// <param name="input">Complete held state and one-tick changes.</param>
    /// <param name="capture">Capture scene and HUD at this tick.</param>
    /// <param name="cancellationToken">Cancels admission and the caller's wait. Stop the owned Player to abort admitted work.</param>
    /// <returns>The exact completed tick. At most one request can wait behind the active request.</returns>
    public Task<PlayerScenarioStep> AdvanceScenarioAsync(GameInputState input, bool capture = false,
        CancellationToken cancellationToken = default)
        => AdvanceScenarioAsync(input, capture, observe: false, cancellationToken);

    /// <summary>Advances one fixed tick and optionally reads game state before capturing the presented frame for that tick.</summary>
    /// <param name="input">Complete held state and one-tick changes.</param>
    /// <param name="capture">Capture scene and HUD at this tick.</param>
    /// <param name="observe">Read the game's optional observation at this tick.</param>
    /// <param name="cancellationToken">Cancels admission and the caller's wait. Stop the owned Player to abort admitted work.</param>
    /// <returns>The exact completed tick with any requested data.</returns>
    public async Task<PlayerScenarioStep> AdvanceScenarioAsync(GameInputState input, bool capture, bool observe,
        CancellationToken cancellationToken)
    {
        var scenario = _scenario ?? throw new InvalidOperationException("The Player was not configured for manual ticks.");
        await Ready.WaitAsync(cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        input.Validate();
        var request = new ScenarioRequest(input, capture, observe);
        if (Volatile.Read(ref _closing) != 0 || !scenario.Writer.TryWrite(request))
            throw new InvalidOperationException("The scenario queue is full or closed.");
        return await request.Result.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }
    /// <summary>Fits a physical extent within the existing GPU profile, preserving aspect. Tiny/zero/extreme extents suspend.</summary>
    /// <param name="width">Framebuffer width.</param><param name="height">Framebuffer height.</param><returns>Bounded render extent.</returns>
    public static (int Width,int Height) FitExtent(int width,int height)
    {
        if(width<0||height<0)throw new ArgumentOutOfRangeException(nameof(width));
        if(width<16||height<16)return(0,0);
        var scale=Math.Min(1d,Math.Min(1920d/width,1080d/height));var result=((int)(width*scale),(int)(height*scale));
        return result.Item1<16||result.Item2<16?(0,0):result;
    }
    /// <summary>Most recently observed desktop refresh rate, if supplied by the platform.</summary>
    public int? MonitorHertz { get; private set; }
    /// <summary>Selected software ceiling. Zero indicates uncapped or legacy production.</summary>
    public int EffectiveFramesPerSecond { get; private set; }
    private async Task RunAsync(GpuLocalSurfaceSession surface,CancellationToken token)
    {
        try
        {
            bool legacy = _options.FrameRateMode == PlayerFrameRateMode.Configured && _options.TargetFramesPerSecond == 0;
            using var timer = legacy ? new PeriodicTimer(TimeSpan.FromSeconds(1d / 60)) : null;
            using var pacer = legacy ? null : new PlayerFramePacer();
            var clock = legacy ? null : new PlayerFrameClock(Stopwatch.Frequency);
            long nextDisplayQuery = 0;
            var slot=0;var iteration=0; (int Width,int Height)? old=null;
            do
            {
                token.ThrowIfCancellationRequested();if(_ack.IsFaulted)await _ack.ConfigureAwait(false);
                if (_options.OverlapFrames) pacer?.Prepare(token, _options.LateInput);
                var work = legacy ? null : new GpuFrameWork { BeforeDispatch = pacer!.Wait, TraceMotion = _options.ObserveWork != null };
                // The copy callback already runs on the GL owner. A second window
                // round trip per ticket would serialize CPU work behind presentation.
                if (legacy || old is { Width: 0 } || Stopwatch.GetTimestamp() >= nextDisplayQuery)
                    await Invoke(() =>
                    {
                        PublishExtent();
                        if (legacy || Stopwatch.GetTimestamp() < nextDisplayQuery) return;
                        var window = _native!.NativeWindow;
                        if (nextDisplayQuery == 0 && _options.FrameRateMode == PlayerFrameRateMode.Unlimited)
                            window.VSync = false;
                        MonitorHertz = window.Monitor?.VideoMode.RefreshRate;
                        EffectiveFramesPerSecond = PlayerFramePacer.Resolve(_options, MonitorHertz);
                        nextDisplayQuery = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 2;
                    }).ConfigureAwait(false);
                var packed = Volatile.Read(ref _extent);
                var extent = (Width: (int)(packed >> 32), Height: (int)packed);
                var resized = old != extent;
                if(resized)
                {
                    _input.Release();await _session.ConfigureSurfaceAsync(extent.Width,extent.Height,token).ConfigureAwait(false);old=extent;slot=0;_window.RequestFrame();
                }
                int steps = clock?.Begin(Stopwatch.GetTimestamp(), resized) ?? 1;
                if (work != null && _options.InterpolateMotion && EffectiveFramesPerSecond is 0 or > 60)
                    work.Phase = clock!.Phase;
                for (int step = 0; step < steps; step++)
                {
                    var packet = _input.Take();
                    var sample = Stopwatch.GetTimestamp();
                    await _session.InputAsync(packet,token).ConfigureAwait(false);
                    await _session.FixedTickAsync(token).ConfigureAwait(false);
                    if (work is { TraceMotion: true, InputSample: 0 })
                    {
                        work.InputSample = sample;
                        work.Buttons = (int)packet.Buttons;
                        work.Yaw = packet.Yaw;
                        work.AppliedTick = _session.Status.Tick;
                    }
                }
                if(extent.Width!=0 && (clock != null || iteration++%2==0))
                {
                    var presentation=_session.Presentation!;
                    if (work == null)
                        await surface.ProduceAsync(slot,presentation,Consume,token).ConfigureAwait(false);
                    else
                    {
                        pacer!.Update(EffectiveFramesPerSecond, resized);
                        var hud = _session.Hud;
                        await surface.QueuePlayerAsync(slot, presentation, image => Consume(image, hud),
                            work, _options.OverlapFrames, token).ConfigureAwait(false);
                        _options.ObserveWork?.Invoke(work);
                    }
                    slot=(slot+1)%3;
                }
                else if (extent.Width == 0 && !legacy)
                    await Task.Delay(16, token).ConfigureAwait(false);
            }while(timer == null || await timer.WaitForNextTickAsync(token).ConfigureAwait(false));
        }
        catch(OperationCanceledException)when(token.IsCancellationRequested){}
        catch(Exception error){_first.TrySetException(error);throw;}
    }

    private async Task RunScenarioAsync(GpuLocalSurfaceSession surface, Channel<ScenarioRequest> requests,
        CancellationToken token)
    {
        ScenarioRequest? active = null;
        try
        {
            (int Width, int Height) extent = default;
            await Invoke(() =>
            {
                var viewport = _native!.Viewport;
                extent = FitExtent(viewport.Width, viewport.Height);
            }).ConfigureAwait(false);
            if (extent.Width == 0)
                throw new InvalidOperationException("A manual Player requires a nonempty window.");
            var presentation = await _session.ConfigureSurfaceAsync(extent.Width, extent.Height, token).ConfigureAwait(false);
            await surface.ProduceAsync(0, presentation, Consume, token).ConfigureAwait(false);
            var slot = 1;
            await foreach (var request in requests.Reader.ReadAllAsync(token).ConfigureAwait(false))
            {
                active = request;
                token.ThrowIfCancellationRequested();
                long stepStart = _options.ProfileFramePath ? Stopwatch.GetTimestamp() : 0;
                var step = await PlayerScenarioTick.AdvanceAsync(_session, request.Input, request.Observe, paused: false, token)
                    .ConfigureAwait(false);
                if (request.Capture || (_options.ProfileFrames != null && step.Status.Tick >= _options.ProfileFromTick &&
                    step.Status.Tick % (ulong)_options.ProfileFrameStride == 0))
                {
                    var frame = await PresentScenarioFrameAsync(surface, presentation, slot, step.Status.Tick, request.Capture, stepStart, token).ConfigureAwait(false);
                    step = step with { Frame = frame };
                    slot = (slot + 1) % 3;
                }
                request.Result.TrySetResult(step);
                active = null;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            active?.Result.TrySetCanceled(token);
            _first.TrySetCanceled(token);
        }
        catch (Exception error)
        {
            active?.Result.TrySetException(error);
            _first.TrySetException(error);
            throw;
        }
        finally
        {
            requests.Writer.TryComplete();
            while (requests.Reader.TryRead(out var pending))
                pending.Result.TrySetCanceled();
        }
    }

    private async Task<PlayerScenarioFrame?> PresentScenarioFrameAsync(GpuLocalSurfaceSession surface,
        ViewportPresentation presentation, int slot, ulong tick, bool capturePng, long stepStart, CancellationToken token)
    {
        var presented = new TaskCompletionSource<(PlayerScenarioFrame? Capture, long Timestamp)>(TaskCreationOptions.RunContinuationsAsynchronously);
        ViewportFrame? expected = null;
        (long Start, long End) swap = default;
        (long Paused, int Gen0, int Gen1, int Gen2) gc = default;
        var work = _options.ProfileFramePath ? new GpuFrameWork { ScenarioTiming = true, Recording = new() { MeasureBindings = _options.ProfileBindings } } : null;
        _window.FramePresented += OnScenarioPresented;
        try
        {
            var begin = Stopwatch.GetTimestamp();
            void Copy(GpuViewportImage source)
            {
                expected = source.Frame;
                Consume(source, _session.Hud, work);
            }
            var frame = work == null
                ? await surface.ProduceAsync(slot, presentation, Copy, token).ConfigureAwait(false)
                : await surface.QueuePlayerAsync(slot, presentation, Copy, work, overlap: false, token).ConfigureAwait(false);
            if (frame == null || frame.Metadata.Tick != tick)
                throw new InvalidDataException($"Player did not produce a frame for tick {tick}.");
            var produced = Stopwatch.GetTimestamp();
            var (capture, timestamp) = await presented.Task.WaitAsync(token).ConfigureAwait(false);
            long joined = work == null ? 0 : Stopwatch.GetTimestamp();
            if (!await AcknowledgeAsync(frame).ConfigureAwait(false))
                throw new InvalidDataException($"Player rejected presentation of frame {frame.Metadata.FrameId} at tick {tick}.");
            _options.ProfileFrames?.Invoke(new(frame.Metadata.FrameId, tick, timestamp,
                Stopwatch.GetElapsedTime(begin, produced).TotalMilliseconds, Stopwatch.GetElapsedTime(begin, timestamp).TotalMilliseconds,
                capturePng, presentation.Surface.Width, presentation.Surface.Height)
            {
                Path = work == null ? null : new(stepStart, begin, work.Capture, work.Captured, work.Drained,
                    work.Dispatch, work.LightStart, work.LightEnd, work.Record, work.Recorded, work.SubmitStart,
                    work.Submitted, work.Fence, work.UiPost, work.UiStart, work.CopyStart, work.CopyEnd, work.Copied,
                    work.GlSignal, work.GlDone, work.RetireStart, work.Retired, produced, swap.Start, swap.End,
                    joined, Stopwatch.GetTimestamp(), work.FenceTimeouts, work.PollCalls, work.PollTicks, slot,
                    gc.Paused, gc.Gen0, gc.Gen1, gc.Gen2, work.Recording)
            });
            return capture;
        }
        finally { _window.FramePresented -= OnScenarioPresented; }

        void OnScenarioPresented(IUiSession ui)
        {
            if (presented.Task.IsCompleted || expected is not {} drawn ||
                !ReferenceEquals(drawn, _viewport.Drawn)) return;
            try
            {
                if (!ReferenceEquals(drawn.Presentation, _session.Presentation) || drawn.Metadata.Tick != tick)
                    throw new InvalidDataException($"Player presented a stale frame while capturing tick {tick}.");
                var timestamp = Stopwatch.GetTimestamp();
                if (work != null)
                {
                    swap = _window.LastOpenGlSwap;
                    // Sample cumulative process counters at presentation, before PNG encoding.
                    gc = (GC.GetTotalPauseDuration().Ticks, GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2));
                }
                if (!capturePng)
                {
                    presented.TrySetResult((null, timestamp));
                    return;
                }
                using var image = ((SkiaOpenGLSurface)ui.Rendering).ReadbackImage();
                using var png = image.Encode(SKEncodedImageFormat.Png, 100) ?? throw new IOException("Could not encode Player frame.");
                presented.TrySetResult((new(tick, drawn.Metadata.FrameId, presentation.Surface.Generation,
                    image.Width, image.Height, ui.Viewport.Scale, ImmutableArray.Create(png.ToArray())), timestamp));
            }
            catch (Exception error) { presented.TrySetException(error); }
        }
    }
    private void Consume(GpuViewportImage source) => Consume(source, _session.Hud);
    private void Consume(GpuViewportImage source, GameHudSnapshot? hud, GpuFrameWork? timing = null)
    {
        if(_ui==null||!_viewport.IsAttached||!ReferenceEquals(_session.Presentation,source.Frame.Presentation)||Volatile.Read(ref _closing)!=0)return;
        if (_scenario == null) PublishExtent();
        if (timing != null) timing.CopyStart = Stopwatch.GetTimestamp();
        var image=((SkiaOpenGLSurface)_ui.Rendering).CopyTexture(source.Texture.Name,source.Texture.Width,source.Texture.Height);
        if (timing != null) timing.CopyEnd = Stopwatch.GetTimestamp();
        try{_viewport.Upload(image,source.Frame,hud,()=>ReferenceEquals(_session.Presentation,source.Frame.Presentation));CopiedFrames++;}
        catch{image.Dispose();throw;}
        // Upload invalidates the attached canvas and wakes the on-demand pump.
        if (_options.TargetFramesPerSecond == 0 && _options.FrameRateMode == PlayerFrameRateMode.Configured) _window.RequestFrame();
    }
    private void OnPresented(IUiSession ui)
    {
        if(Volatile.Read(ref _closing)!=0)return;
        _ui=ui;
        if((_scenario==null||!_first.Task.IsCompleted)&&_ack.IsCompleted&&_viewport.Drawn is {} frame)_ack=AcknowledgeAsync(frame);
    }
    private async Task<bool> AcknowledgeAsync(ViewportFrame frame)
    {
        if (!await _session.PresentedAsync(frame,_end.Token).ConfigureAwait(false)) return false;
        PresentedFrames++;
        _first.TrySetResult();
        return true;
    }
    private Task Invoke(Action action)
    {
        if(Environment.CurrentManagedThreadId==_owner){_current!();action();return Task.CompletedTask;}
        var done=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _window.PostWindow(_=>{try{_current!();action();done.TrySetResult();}catch(Exception error){done.TrySetException(error);}});return done.Task;
    }
    private async Task<bool> OnClosing(UiCloseReason reason){await StopAsync().ConfigureAwait(false);return true;}
    /// <summary>Drains local game/GPU work while the borrowed UI context is still live. Never waits for window Completion from its close handler.</summary>
    /// <param name="cancellationToken">Cancels only the caller wait.</param><returns>Drained work.</returns>
    public Task StopAsync(CancellationToken cancellationToken=default)
    {
        lock(_stopGate)
        {
            if(_stop is not ({IsCompletedSuccessfully:true} or {IsCompleted:false}))_stop=StopCoreAsync();
            return _stop.WaitAsync(cancellationToken);
        }
    }
    private async Task StopCoreAsync()
    {
        Interlocked.Exchange(ref _closing,1);_end.Cancel();_input.Release();_first.TrySetCanceled();
        await _session.StopAsync().ConfigureAwait(false);
        // Execution faults remain observable on Completion. They must not prevent
        // releasing subscriptions after the native/session drain has succeeded.
        try{await _loop.ConfigureAwait(false);}catch(Exception)when(_loop.IsCompleted){}
        try{await _ack.ConfigureAwait(false);}catch(Exception)when(_ack.IsCompleted){}
        _window.FramePresented-=OnPresented;_window.Closing-=OnClosing;_ui=null;
        _end.Dispose();
    }
    /// <summary>App fallback for the same owned loop and subscriptions.</summary>
    public ValueTask DisposeAsync()=>new(StopAsync());

    private sealed record ScenarioRequest(GameInputState Input, bool Capture, bool Observe)
    {
        public TaskCompletionSource<PlayerScenarioStep> Result { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
