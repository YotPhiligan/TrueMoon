using System.Diagnostics;
using TrueMoon.Aether.Runtime.Frames;
using TrueMoon.Aether.Runtime.Gpu.OpenGl;
using TrueMoon.Aether.Runtime.Gpu.Vulkan;
using TrueMoon.Aether.Runtime.Sessions;

namespace TrueMoon.Aether.Runtime.Gpu.Surfaces;

/// <summary>Explicit local surface creation arguments. Source/context remain borrowed until safe cleanup.</summary>
public sealed record GpuLocalSurfaceRequest(SessionIdentity Identity, IGpuSurfaceFrameSource Source,
    GpuAdapterId Adapter, GpuOpenGlContext Context, bool Validation = false)
{
    internal Execution.AetherWorkers? Workers { get; init; }
    internal DdaSnapshotLightingOptions? ProbeLighting { get; init; }
}

/// <summary>Caller-owned, App-retained local Vulkan/GL surface. Uses no child process, bootstrap, pipe or remote lease.</summary>
public sealed class GpuLocalSurfaceSession : IGpuResource
{
    private readonly GpuResourceHost _host;
    private readonly GpuLocalSurfaceRequest _request;
    private readonly SemaphoreSlim _gate = new(1,1);
    private readonly Lock _closeGate = new();
    private readonly CancellationTokenSource _end = new();
    private VulkanSurface? _surface;
    private GpuSurfaceImports? _imports;
    private GpuSlotLedger? _ledger;
    private ulong _generation;
    // Serialized by _gate. At most one submitted frame plus one CPU capture.
    private Task<ViewportFrame?>? _pending;

    private async Task DrainAsync()
    {
        if (_pending is not { } previous) return;
        _pending = null;
        await previous.ConfigureAwait(false);
    }
    private int _closed, _created, _released, _slotsCreated, _slotsReleased, _devicesCreated, _devicesReleased, _errors, _warnings;
    private readonly List<string> _messages=[];
    private readonly Queue<VulkanResourceDiagnostics> _meshes=[];
    internal GpuLocalSurfaceSession(GpuResourceHost host, GpuLocalSurfaceRequest request)
    {
        ArgumentNullException.ThrowIfNull(request); request.Identity.Validate(); ArgumentNullException.ThrowIfNull(request.Source);
        ArgumentNullException.ThrowIfNull(request.Adapter); ArgumentNullException.ThrowIfNull(request.Context); _host=host; _request=request;
    }
    /// <summary>Current acknowledged surface generation, including suspended generations.</summary>
    public ulong Generation => _generation;
    /// <summary>True only after local imports, mesh resources and exporter/device have been released.</summary>
    public bool IsReleased { get; private set; }
    /// <summary>Copied ownership/validation observations including retired surfaces.</summary>
    public GpuSurfaceProducerDiagnostics Diagnostics
    {
        get
        {
            var live=_surface; var diagnostics=live?.Diagnostics;
            return new(_request.Validation,_errors+(diagnostics?.Errors??0),_warnings+(diagnostics?.Warnings??0),
                _messages.Concat(diagnostics?.Messages??[]).Take(64).ToArray(),_created,_released,_slotsCreated,_slotsReleased,live?.LiveSlots??0,_host.OpenHandleCount,
                _devicesCreated+(live?.DeviceCreations??0),_devicesReleased+(live?.DeviceReleases??0))
                { MeshResources=Array.AsReadOnly(_meshes.Concat(live?.ResourceDiagnostics??[]).TakeLast(16).ToArray()) };
        }
    }
    /// <summary>Drains the previous generation before configuring a fresh extent; 0x0 suspends without a GPU allocation.</summary>
    /// <param name="width">Physical target width.</param><param name="height">Physical target height.</param><param name="token">Cancellation.</param><returns>Configured generation.</returns>
    public async Task ConfigureAsync(int width,int height,CancellationToken token=default)
    {
        GpuSurfaceOffer.ValidateExtent(width,height); using var linked=CancellationTokenSource.CreateLinkedTokenSource(token,_end.Token);
        await _gate.WaitAsync(linked.Token).ConfigureAwait(false);
        try
        {
            Guard(linked.Token); await DrainAsync().ConfigureAwait(false); await DestroyAsync().ConfigureAwait(false); _generation=checked(_generation+1);
            if(width==0)return;
            _surface=new(_request.Identity,_generation,_request.Adapter,width,height,_request.Validation,_request.ProbeLighting,_request.Workers); _created++;
            try{await _surface.InitializeAsync(linked.Token).ConfigureAwait(false); _host.ObserveDevice(_surface.DeviceObservation);}
            finally{_slotsCreated+=_surface.SlotCount;}
            _imports=new(_surface.Offer,_request.Context);
            // Real current-process handle, borrowed only while duplicating exact exporter tokens.
            using(var process=Process.GetCurrentProcess())
                await _request.Context.Invoke(()=>_imports.Initialize(process.SafeHandle)).ConfigureAwait(false);
            _ledger=new(_request.Identity,_generation); _ledger.Imported();
        }
        catch{Fence();throw;}
        finally{_gate.Release();}
    }
    /// <summary>Produces one complete snapshot, copies on the GL owner, observes GL completion and retires the slot.</summary>
    /// <param name="slot">Idle slot0..2.</param><param name="presentation">Current local presentation.</param><param name="consume">Copy/submit synchronously; never retain the borrowed texture.</param>
    /// <param name="token">Cancellation.</param><returns>The issued ticket; production/copy is not actual presentation.</returns>
    public Task<ViewportFrame?> ProduceAsync(int slot,ViewportPresentation presentation,Action<GpuViewportImage> consume,CancellationToken token=default)
        => ProduceCoreAsync(slot, presentation, consume, null, false, token);

    internal Task<ViewportFrame?> QueuePlayerAsync(int slot, ViewportPresentation presentation,
        Action<GpuViewportImage> consume, GpuFrameWork work, bool overlap, CancellationToken token)
        => ProduceCoreAsync(slot, presentation, consume, work, overlap, token);

    private async Task<ViewportFrame?> ProduceCoreAsync(int slot, ViewportPresentation presentation,
        Action<GpuViewportImage> consume, GpuFrameWork? work, bool overlap, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(presentation); ArgumentNullException.ThrowIfNull(consume);
        using var linked=CancellationTokenSource.CreateLinkedTokenSource(token,_end.Token); await _gate.WaitAsync(linked.Token).ConfigureAwait(false);
        try
        {
            Guard(linked.Token); var ledger=_ledger??throw new InvalidOperationException("Local surface is suspended/not configured.");
            if(presentation.Surface.Identity!=_request.Identity||presentation.Surface.Generation!=_generation||presentation.Surface.Transport!=ViewportTransportKind.Gpu)
                throw new InvalidDataException("Presentation belongs to another local surface.");
            if (!overlap) await DrainAsync().ConfigureAwait(false);
            if (work != null) work.Capture = Stopwatch.GetTimestamp();
            var stamp=ledger.Begin(slot); var offer=_surface!.Offer.Slots[slot];
            var data=await _request.Source.CaptureAsync(new(stamp,offer.Width,offer.Height,_surface.RenderBackends)
                {LiveFrame=work is { ScenarioTiming: true } ? null : work, CaptureGiGeometry=_request.ProbeLighting!=null, ExtendedDirectLights=_request.ProbeLighting?.DirectLightBenchmark!=null},
                linked.Token).ConfigureAwait(false);
            if (work != null)
            {
                work.FrameId = data.Metadata.FrameId;
                work.Captured = Stopwatch.GetTimestamp();
            }
            // Capture N+1 may overlap the GPU and copy of N. The lighting history,
            // submission queue, protocol publication and GL ownership stay ordered.
            try
            {
                await DrainAsync().ConfigureAwait(false);
                linked.Token.ThrowIfCancellationRequested();
                data.Validate(stamp,offer.Width,offer.Height);
                if (work != null) work.Drained = Stopwatch.GetTimestamp();
                work?.BeforeDispatch?.Invoke(linked.Token);
            }
            catch
            {
                if (data.Snapshot is { IsReleased: false } unused) await unused.DisposeAsync().ConfigureAwait(false);
                throw;
            }
            var task = FinishAsync(data, stamp, ledger, presentation, consume, work, token);
            if (overlap && work != null && data.Snapshot != null)
            {
                _pending = task;
                await Task.WhenAny(work.Admitted.Task, task).ConfigureAwait(false);
                if (!task.IsCompleted) return null;
                _pending = null;
            }
            return await task.ConfigureAwait(false);
        }
        catch
        {
            CloseAdmission();
            try { await DrainAsync().ConfigureAwait(false); }
            catch (OperationCanceledException) when (_end.IsCancellationRequested) { }
            finally { _ledger?.Fault(); }
            throw;
        }
        finally { _gate.Release(); }
    }

    private async Task<ViewportFrame?> FinishAsync(GpuFrameData data, GpuFrameStamp stamp, GpuSlotLedger ledger,
        ViewportPresentation presentation, Action<GpuViewportImage> consume, GpuFrameWork? work, CancellationToken token)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, _end.Token);
        int slot = stamp.Slot;
        GpuFrameCompletion ready;
        try
        {
            if (work != null) work.Dispatch = Stopwatch.GetTimestamp();
            ready=data.Snapshot is {} recording ? await _surface!.ProduceSnapshotAsync(stamp,recording,linked.Token,data.PreviewOverlay,work).ConfigureAwait(false)
                : await _surface!.ProduceAsync(stamp,linked.Token,data.Pixels,data.Scene).ConfigureAwait(false);
            _request.Source.Produced(data);
        }
        catch(Exception original)
        {
            if(data.Snapshot is {IsReleased:false} recording)
                try{await recording.DisposeAsync().ConfigureAwait(false);}catch(Exception cleanup){throw new AggregateException(original,cleanup);}
            throw;
        }
        ledger.Produced(ready); ledger.BeginRead(ready); ViewportFrame? frame=null;
        GpuFrameCompletion? completed=null;
        if (work != null) work.UiPost = Stopwatch.GetTimestamp();
        await _request.Context.Invoke(() =>
        {
            if (work != null) work.UiStart = Stopwatch.GetTimestamp();
            _imports!.Use(ready, texture =>
            {
                if (presentation.TryIssue(data.Metadata) is {} ticket)
                {
                    frame = ticket;
                    consume(new(texture, ticket));
                    if (work != null) work.Copied = Stopwatch.GetTimestamp();
                }
            }, () => Guard(linked.Token));
            // Retire short copies before the owner can block in SwapBuffers.
            if (work is { ScenarioTiming: true }) work.GlSignal = Stopwatch.GetTimestamp();
            completed = Poll();
        }).ConfigureAwait(false);
        var clock=Stopwatch.StartNew();
        while(completed==null)
        {
            linked.Token.ThrowIfCancellationRequested();
            await _request.Context.Invoke(()=>completed=Poll()).ConfigureAwait(false);
            if(clock.Elapsed>TimeSpan.FromSeconds(5))throw new TimeoutException("Local GL use remains unconfirmed.");
            if(completed==null)await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
        }
        if (work is { ScenarioTiming: true }) work.RetireStart = Stopwatch.GetTimestamp();
        ledger.ReadCompleted(completed); ledger.Return(completed);
        ledger.Retired(await _surface.RetireAsync(completed,linked.Token).ConfigureAwait(false));
        if (work != null) work.Retired = Stopwatch.GetTimestamp();
        return frame;

        GpuFrameCompletion? Poll()
        {
            if (work is not { ScenarioTiming: true }) return _imports!.Poll(slot, 250_000);
            long start = Stopwatch.GetTimestamp();
            var completion = _imports!.Poll(slot, 250_000);
            long end = Stopwatch.GetTimestamp();
            work.PollCalls++;
            work.PollTicks += end - start;
            if (completion != null) work.GlDone = end;
            return completion;
        }
    }
    private void Guard(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (Volatile.Read(ref _closed) != 0) throw new OperationCanceledException(token);
    }

    private void CloseAdmission()
    {
        lock (_closeGate)
        {
            if (Interlocked.Exchange(ref _closed, 1) == 0) _end.Cancel();
        }
    }

    private void Fence()
    {
        CloseAdmission();
        _ledger?.Fault();
    }
    private async Task DestroyAsync()
    {
        await _request.Source.DetachAsync().ConfigureAwait(false);
        if(_imports!=null){await _imports.DisposeAsync().ConfigureAwait(false);_imports=null;}
        if(_surface==null)return;
        await _surface.DisposeAsync().ConfigureAwait(false); var diagnostic=_surface.Diagnostics;
        _errors+=diagnostic.Errors;_warnings+=diagnostic.Warnings;_messages.AddRange(diagnostic.Messages.Take(Math.Max(0,64-_messages.Count)));
        foreach(var mesh in _surface.ResourceDiagnostics){if(_meshes.Count==16)_meshes.Dequeue();_meshes.Enqueue(mesh);}
        _released++;_slotsReleased+=_surface.SlotCount;_devicesCreated+=_surface.DeviceCreations;_devicesReleased+=_surface.DeviceReleases;
        _surface=null;_ledger=null;
    }
    /// <summary>Closes admission and releases local use before exporter/context; errors retain ownership for retry.</summary>
    public async ValueTask DisposeAsync()
    {
        CloseAdmission();await _gate.WaitAsync().ConfigureAwait(false);
        // An admitted frame owns its ledger transitions until it leaves the gate.
        try
        {
            if (IsReleased) return;
            Exception? failure = null;
            try { await DrainAsync().ConfigureAwait(false); }
            catch (OperationCanceledException) when (_end.IsCancellationRequested) { }
            catch (Exception error) { failure = error; }
            _ledger?.Fault();
            await DestroyAsync().ConfigureAwait(false);
            IsReleased = true;
            _host.LastSurfaceProducer = Diagnostics;
            _end.Dispose();
            if (failure != null) throw new InvalidOperationException("Pending Player frame failed during drain.", failure);
        }
        finally{_gate.Release();}
    }
}
