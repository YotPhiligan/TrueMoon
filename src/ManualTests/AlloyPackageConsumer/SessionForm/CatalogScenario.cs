using System.Text.Json;
using AlloyPackageConsumer;
using SkiaSharp;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Resources;
#if HOSTED_FORM
using TrueMoon;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Dependencies;
using TrueMoon.Extensions.DependencyInjection;
#endif

namespace SessionForm;

internal static class CatalogScenario
{
    private const int ItemCount = 2496;
    private const int Width = 720;
    private const int Height = 480;
    private static readonly SKColor TextureColor = new(70, 180, 90);
    private static readonly SKColor MeshColor = new(35, 155, 205);

    internal static async Task RunAsync(SkiaFontCatalog fonts, string directory)
    {
#if HOSTED_FORM
        var builder = App.Builder(options => options.UseDI());
        builder.Setup(context => context.UsePresentation(_ => new ContentControl(),
            options => options.UseResources(ConfigureResources).UseSkiaOpenGL(fonts).UseSilkWindow(window =>
            {
                window.Width = Width; window.Height = Height; window.FrameMode = UiFrameMode.OnDemand;
            })));
        await using var app = builder.Build();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var window = app.Services.Resolve<HostedUiWindow>() ?? throw new InvalidOperationException("Missing catalog window.");
        var ready = new TaskCompletionSource<IUiSession>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Presented(IUiSession session) => ready.TrySetResult(session);
        window.FramePresented += Presented;
        IUiSession session;
        try
        {
            await app.StartAsync(timeout.Token);
            session = await ready.Task.WaitAsync(timeout.Token);
        }
        finally { window.FramePresented -= Presented; }
        var completion = new TaskCompletionSource<CatalogReport>(TaskCreationOptions.RunContinuationsAsynchronously);
        window.PostWindow(_ =>
        {
            try { completion.SetResult(Exercise(session, "Hosting/OpenGL")); }
            catch (Exception error) { completion.SetException(error); }
        });
        var report = await completion.Task.WaitAsync(timeout.Token);
        window.Close();
        await window.Completion.WaitAsync(timeout.Token);
        await app.StopAsync(timeout.Token);
#else
        var factory = IUiSessionFactory.ForBackendWithResources(new SkiaRasterRenderBackend(fonts),
            UiResourceCatalog.Create(ConfigureResources));
        using var session = factory.Create(new ContentControl(), new RasterUiTarget(), new(Width, Height));
        var report = Exercise(session, "Raster");
        await Task.CompletedTask;
#endif
        File.WriteAllText(Path.Combine(directory, "pa6-catalog.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("PA6_VIRTUAL_CATALOG_SELECTION_FOCUS_REBIND_AND_METRICS_PASSED");
    }

    private static CatalogReport Exercise(IUiSession session, string backend)
    {
        var root = (ContentControl)session.Root;
        var diagnostics = session.EnableDiagnostics();
        VerifyInteraction();
        Trial(virtualized: false);
        Trial(virtualized: true);

        var trials = new List<CatalogTrial>();
        for (var round = 0; round < 3; round++)
        {
            var virtualizedFirst = round % 2 != 0;
            trials.Add(Trial(virtualizedFirst));
            trials.Add(Trial(!virtualizedFirst));
        }
        return new(backend, ItemCount, session.Viewport, trials);

        void VerifyInteraction()
        {
            var model = new CatalogViewModel(ItemCount);
            using var view = new CatalogView(model, virtualized: true, static () => { });
            root.SetContent(view);
            try
            {
                Settle();
                var scroll = view.GetRequiredPart<ScrollViewer>("CatalogScroll");
                var rows = (VirtualizingStack)scroll.Child!;
                var preview = view.GetRequiredPart<Image>("CatalogPreview");
                var first = FindButton(rows, model.Entry(2).SemanticId);
                Click(first.SemanticId!);
                Settle();
                Require(model.SelectedId == 2 && first.IsFocused, "Selection or focus did not follow the clicked ID.");
                VerifyPreview(session, preview, TextureColor);

                model.Filter = "Texture";
                Settle();
                Require(model.Items.Count == ItemCount / 2 && model.SelectedId == 2 && first.IsFocused &&
                    ReferenceEquals(first, FindButton(rows, model.Entry(2).SemanticId)), "Filtering lost the surviving row, focus or selected ID.");

                var previousEntries = new Dictionary<Button, CatalogEntry>(ReferenceEqualityComparer.Instance);
                foreach (var button in Buttons(rows))
                    previousEntries.Add(button, model.Items.Single(entry => entry.SemanticId == button.SemanticId));
                scroll.Offset = CatalogView.RowHeight * 150;
                Settle();
                Require(rows.WindowStart > 100 && model.SelectedId == 2 && !previousEntries.Keys.Any(button => button.IsFocused),
                    "Scrolling transferred focus or the selection to a recycled row.");
                var recycled = Buttons(rows).First(button => previousEntries.ContainsKey(button) &&
                    scroll.ChildClipBounds.Contains(button.Bounds.X + 2, button.Bounds.Y + button.Bounds.Height / 2));
                var newEntry = model.Items.Single(entry => entry.SemanticId == recycled.SemanticId);
                var oldEntry = previousEntries[recycled];
                Require(oldEntry.Id != newEntry.Id && recycled.Value == newEntry.Name, "The recycled row retained its old label or ID.");
                oldEntry.Name = "Texture renamed offscreen";
                Settle();
                Require(recycled.Value == newEntry.Name, "An old entry notification reached a recycled row.");
                session.Focus(recycled);
                Key(UiKey.Enter);
                Settle();
                Require(model.SelectedId == newEntry.Id && recycled.IsFocused, "The recycled row's command did not select its new ID.");

                var filter = view.GetRequiredPart<TextBox>("Filter");
                session.Focus(filter);
                Key(UiKey.A, control: true);
                session.HandleInput(new(InputKind.Text, Text: "Mesh 0001"));
                Settle();
                Require(model.Items.Count == 1 && model.SelectedId == newEntry.Id && filter.IsFocused,
                    "Typing a filter changed the selection or moved focus away from the editor.");
                Click(model.Entry(1).SemanticId);
                Settle();
                Require(model.SelectedId == 1 && FindButton(rows, model.Entry(1).SemanticId).IsFocused, "Selection followed a list index after filtering.");
                VerifyPreview(session, preview, MeshColor);
            }
            finally { root.SetContent(null); Settle(); }
        }

        CatalogTrial Trial(bool virtualized)
        {
            var model = new CatalogViewModel(ItemCount);
            var created = 0;
            var before = diagnostics.Snapshot;
            var bytes = GC.GetAllocatedBytesForCurrentThread();
            using var view = new CatalogView(model, virtualized, () => created++);
            root.SetContent(view);
            try
            {
                Settle();
                var mount = ReadPhase(before, bytes);
                var scroll = view.GetRequiredPart<ScrollViewer>("CatalogScroll");
                var rows = (ElementList)scroll.Child!;
                var peak = rows.Items.Count;
                Require(virtualized ? peak is > 0 and < 64 : peak == ItemCount,
                    $"Unexpected realized row count {peak} at viewport height {scroll.ViewportHeight} (virtualized: {virtualized}).");

                before = diagnostics.Snapshot;
                bytes = GC.GetAllocatedBytesForCurrentThread();
                for (var step = 1; step <= 12; step++)
                {
                    scroll.Offset = CatalogView.RowHeight * 17 * step;
                    Settle();
                    peak = Math.Max(peak, rows.Items.Count);
                }
                model.Filter = "Mesh";
                Settle();
                scroll.Offset = 0;
                Settle();
                model.Filter = "";
                Settle();
                var workload = ReadPhase(before, bytes);
                Require(mount.Draws == 1 && workload.Draws == 15,
                    $"Expected one draw per action (virtualized: {virtualized}), got {mount.Draws} for mount and {workload.Draws} for workload.");
                Require(virtualized ? peak < 64 && created < 128 : peak == ItemCount && created >= ItemCount,
                    $"Unexpected row realization (virtualized: {virtualized}): peak {peak}, created {created}.");
                return new(virtualized ? "Virtualized" : "Full", mount, workload, peak, created);
            }
            finally { root.SetContent(null); Settle(); }
        }

        CatalogPhase ReadPhase(UiDiagnosticsSnapshot before, long bytes)
        {
            var allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            var after = diagnostics.Snapshot;
            var layout = after.Measure.Total - before.Measure.Total + after.Arrange.Total - before.Arrange.Total;
            var draws = after.Render.Completed - before.Render.Completed;
            Require(draws > 0 && after.Measure.Completed > before.Measure.Completed &&
                after.Render.Failed == before.Render.Failed, "The performance window did not contain successful layout and drawing.");
            return new(allocated, layout.TotalMilliseconds, (after.Render.Total - before.Render.Total).TotalMilliseconds, draws);
        }

        void Settle()
        {
            for (var frame = 0; frame < 8 && session.NeedsUpdate; frame++) session.Update();
            Require(!session.NeedsUpdate, "Catalog layout did not settle.");
        }

        void Click(string id)
        {
            var snapshot = session.CaptureSemantics();
            var node = snapshot.Nodes.Single(node => node.Id == id && node.VisibleBounds.Height > 0);
            var x = node.VisibleBounds.X + node.VisibleBounds.Width / 2;
            var y = node.VisibleBounds.Y + node.VisibleBounds.Height / 2;
            session.HandleInput(new(InputKind.PointerDown, x, y));
            session.HandleInput(new(InputKind.PointerUp, x, y));
        }

        void Key(UiKey key, bool control = false)
        {
            session.HandleInput(new(InputKind.KeyDown, Key: key, Control: control));
            session.HandleInput(new(InputKind.KeyUp, Key: key, Control: control));
        }
    }

    private static IEnumerable<Button> Buttons(ElementList rows) => rows.Items.Select(row => (Button)row.Children.Single());
    private static Button FindButton(ElementList rows, string id) => Buttons(rows).Single(button => button.SemanticId == id);

    private static void ConfigureResources(UiResourceBuilder resources)
    {
        resources.AddImage(CatalogViewModel.TexturePreview, Encode(TextureColor));
        resources.AddImage(CatalogViewModel.MeshPreview, Encode(MeshColor));

        static byte[] Encode(SKColor color)
        {
            using var bitmap = new SKBitmap(8, 8);
            bitmap.Erase(color);
            using var encoded = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            return encoded.ToArray();
        }
    }

    private static void VerifyPreview(IUiSession session, Image preview, SKColor expected)
    {
        using var frame = session.Rendering is SkiaOpenGLSurface openGl
            ? openGl.ReadbackImage() : session.SnapshotRasterImage();
        using var bitmap = SKBitmap.FromImage(frame);
        var bounds = preview.Bounds;
        var scale = session.Viewport.Scale;
        var pixel = bitmap.GetPixel((int)((bounds.X + bounds.Width / 2) * scale), (int)((bounds.Y + bounds.Height / 2) * scale));
        Require(pixel == expected, $"Unexpected catalog preview pixel {pixel}, expected {expected}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed record CatalogReport(string Backend, int ItemCount, UiViewport Viewport, IReadOnlyList<CatalogTrial> Trials);
    private sealed record CatalogTrial(string Mode, CatalogPhase Mount, CatalogPhase Workload, int PeakRealizedRows, int CreatedRows);
    private sealed record CatalogPhase(long AllocatedBytes, double LayoutMs, double DrawMs, long Draws);
}
