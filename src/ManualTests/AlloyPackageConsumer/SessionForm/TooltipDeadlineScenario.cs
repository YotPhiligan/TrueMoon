using Microsoft.Extensions.Time.Testing;
using SessionForm;
using SkiaSharp;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
#if HOSTED_FORM
using TrueMoon;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Dependencies;
using TrueMoon.Extensions.DependencyInjection;
#endif

namespace AlloyPackageConsumer;

internal sealed class TooltipDeadlineScenario(IUiSession session, Func<IUiSession, Rect, SKColor[]> readHint)
{
    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(375);
    private static readonly TimeSpan LastTick = TimeSpan.FromTicks(1);
    private static readonly TimeSpan[] WaitingSteps = [Delay / 2, Delay - Delay / 2 - LastTick];
    private readonly UiDiagnostics _diagnostics = session.EnableDiagnostics();
    private readonly Button _target = ((DocumentForm)session.Root).GetRequiredPart<Button>("SaveButton");
    private SKColor[] _background = [];
    private UiDiagnosticsSnapshot _hover;

    private static DocumentForm CreateForm() => new(new DocumentModel("Untitled.txt", (_, _) => Task.CompletedTask,
        action => { action(); return Task.CompletedTask; }));

    private void Enter()
    {
        _background = readHint(session, _target.Bounds);
        session.SetTheme(session.Themes.Current with { TooltipDelay = Delay });
        var anchor = _target.Bounds;
        session.HandleInput(new(InputKind.PointerMove, anchor.X + anchor.Width / 2, anchor.Y + anchor.Height / 2));
    }

    private void AfterHover()
    {
        _hover = _diagnostics.Snapshot;
        CheckWaiting();
    }

    private void CheckWaiting()
    {
        var counts = _diagnostics.Snapshot;
        if (session.NeedsUpdate || counts.Render.Completed != _hover.Render.Completed || counts.Present.Completed != _hover.Present.Completed ||
            !readHint(session, _target.Bounds).SequenceEqual(_background))
            throw new InvalidOperationException("The stationary tooltip requested work, rendered or became visible before its deadline.");
    }

    private void CheckShown()
    {
        var counts = _diagnostics.Snapshot;
        var renders = counts.Render.Completed - _hover.Render.Completed;
        var presents = counts.Present.Completed - _hover.Present.Completed;
        if (renders != 1 || readHint(session, _target.Bounds).SequenceEqual(_background))
            throw new InvalidOperationException($"Expected visible tooltip pixels in exactly one deadline render, got {renders} renders.");
#if HOSTED_FORM
        if (presents != 1) throw new InvalidOperationException($"Expected one presented deadline frame, got {presents}.");
#endif
        Console.WriteLine($"Tooltip at {Delay.TotalMilliseconds} ms: idle renders=0, idle presents=0, deadline renders={renders}, deadline presents={presents}.");
        session.HandleInput(new(InputKind.PointerLeave));
    }

    private void CheckCleared()
    {
        if (!readHint(session, _target.Bounds).SequenceEqual(_background))
            throw new InvalidOperationException("Leaving the button did not restore the pixels behind the tooltip.");
    }

#if HOSTED_FORM
    internal static async Task RunHostedAsync(SkiaFontCatalog fonts, Func<IUiSession, Rect, SKColor[]> readHint)
    {
        var clock = new FakeTimeProvider();
        var builder = App.Builder(options => options.UseDI());
        builder.Setup(context => context.UsePresentation(_ => CreateForm(), options => options
            .UseSessionClock(clock).UseSkiaOpenGL(fonts).UseSilkWindow(window =>
            {
                window.Width = 480; window.Height = 300; window.FrameMode = UiFrameMode.OnDemand;
            })));
        await using var app = builder.Build();
        var window = app.Services.Resolve<HostedUiWindow>() ?? throw new InvalidOperationException("Missing hosted window.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var token = timeout.Token;
        var ready = new TaskCompletionSource<IUiSession>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cleared = false;
        var shown = false;
        var start = clock.GetTimestamp();
        TooltipDeadlineScenario? scenario = null;
        window.FramePresented += ui =>
        {
            if (scenario == null)
            {
                scenario = new(ui, readHint);
                scenario.Enter();
            }
            else if (!ready.Task.IsCompleted)
            {
                scenario.AfterHover();
                ready.SetResult(ui);
            }
            else if (shown)
            {
                scenario.CheckCleared();
                cleared = true;
                window.Close();
            }
            else if (clock.GetElapsedTime(start) == Delay)
            {
                scenario.CheckShown();
                shown = true;
            }
        };
        await app.StartAsync(token);
        var firstResult = await Task.WhenAny(ready.Task, window.Completion).WaitAsync(token);
        await firstResult;
        if (!ready.Task.IsCompleted) throw new InvalidOperationException("The window closed before the hover frame.");
        var session = await ready.Task.WaitAsync(token);
        foreach (var step in WaitingSteps)
        {
            clock.Advance(step);
            // Let the real frame pump process one update. Inspect it only after that update returns.
            await session.InvokeAsync(static () => { }, token);
            var checkedFrame = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            window.PostWindow(_ =>
            {
                try { scenario!.CheckWaiting(); checkedFrame.SetResult(); }
                catch (Exception error) { checkedFrame.SetException(error); }
            });
            await checkedFrame.Task.WaitAsync(token);
        }
        // Only the session's timer wakes the on-demand window at the deadline.
        clock.Advance(LastTick);
        await window.Completion.WaitAsync(token);
        await app.StopAsync(token);
        if (!cleared) throw new InvalidOperationException("The window closed before the deadline and leave frames were checked.");
        Console.WriteLine("TOOLTIP_DEADLINE_IDLE_PASSED");
    }
#else
    internal static void RunDirect(SkiaFontCatalog fonts, Func<IUiSession, Rect, SKColor[]> readHint)
    {
        var clock = new FakeTimeProvider();
        var factory = IUiSessionFactory.ForBackend(new SkiaRasterRenderBackend(fonts), clock);
        using var session = factory.Create(CreateForm(), new RasterUiTarget(), new UiViewport(480, 300));
        session.Update();
        var scenario = new TooltipDeadlineScenario(session, readHint);
        scenario.Enter();
        session.Update();
        scenario.AfterHover();
        var wakes = 0;
        session.SetUpdateSignal(() => wakes++);
        foreach (var step in WaitingSteps)
        {
            clock.Advance(step);
            if (wakes != 0 || session.Update()) throw new InvalidOperationException("The idle raster host woke or rendered early.");
            scenario.CheckWaiting();
        }
        clock.Advance(LastTick);
        if (wakes != 1 || !session.NeedsUpdate || !session.Update())
            throw new InvalidOperationException("The tooltip deadline did not wake and render in the raster host.");
        scenario.CheckShown();
        session.Update();
        scenario.CheckCleared();
        Console.WriteLine("TOOLTIP_DEADLINE_IDLE_PASSED");
    }
#endif
}
