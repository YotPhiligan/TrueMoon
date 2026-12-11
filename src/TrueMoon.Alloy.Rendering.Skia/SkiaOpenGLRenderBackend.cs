using TrueMoon.Argentis.Painting;
using TrueMoon.Alloy.Runtime;
using SkiaSharp;
using TrueMoon.Argentis;

namespace TrueMoon.Alloy.Rendering.Skia;

/// <summary>Borrowed desktop OpenGL context. The host keeps the context and callbacks alive until all sessions close.</summary>
/// <remarks>All operations use the session's creator thread. Skia changes GL state; the host must rebind its own state afterwards.</remarks>
public sealed class OpenGLUiTarget : UiRenderTarget
{
    internal Func<string, nint> GetProcedureAddress { get; }
    internal Action VerifyCurrent { get; }
    /// <summary>Optional value-only host observation, captured on its current GL context.</summary>
    public UiRenderDeviceInfo? DeviceInfo { get; init; }
    /// <summary>Describes an existing context without taking ownership of it.</summary>
    /// <param name="getProcedureAddress">Resolves desktop GL procedures for this context.</param>
    /// <param name="verifyCurrent">Ensures this live context is current, or throws before native calls.</param>
    public OpenGLUiTarget(Func<string, nint> getProcedureAddress, Action verifyCurrent)
    {
        ArgumentNullException.ThrowIfNull(getProcedureAddress); ArgumentNullException.ThrowIfNull(verifyCurrent);
        GetProcedureAddress = getProcedureAddress; VerifyCurrent = verifyCurrent;
    }
}

/// <summary>Creates session-owned GPU surfaces on a borrowed desktop OpenGL context.</summary>
public sealed class SkiaOpenGLRenderBackend : IRenderBackend
{
    private readonly SkiaFontCatalog? _fonts;
    /// <summary>Overrides subpixel glyph positioning for single-line plain editor text. Null inherits plain text positioning.</summary>
    public bool? EditorSubpixelPositioning { get; init; }
    /// <summary>Uses the platform's system font lookup.</summary>
    public SkiaOpenGLRenderBackend() { }
    /// <summary>Uses explicit font snapshots for measurement and drawing.</summary>
    /// <param name="fonts">Immutable catalog shared safely between surfaces.</param>
    public SkiaOpenGLRenderBackend(SkiaFontCatalog fonts) => _fonts = fonts ?? throw new ArgumentNullException(nameof(fonts));
    /// <inheritdoc />
    public IUiRenderSurface CreateSurface(UiRenderTarget target, UiViewport viewport)
    {
        if (target is not OpenGLUiTarget gl) throw new ArgumentException("OpenGLUiTarget is required.", nameof(target));
        viewport.Validate(); gl.VerifyCurrent(); SkiaNativeLibrary.Initialize();
        return new SkiaOpenGLSurface(gl, viewport, _fonts, EditorSubpixelPositioning);
    }
}

/// <summary>A retained premultiplied RGBA GPU surface. Owns Skia resources, never the host GL context or destination framebuffer.</summary>
public sealed class SkiaOpenGLSurface : IUiRenderSurface, IUiRenderDiagnostics, IUiResourceDecoder
{
    bool IUiResourceDecoder.PrepareIcon(VectorIcon icon)
    {
        VerifyAvailable();
        return _drawingResources.PrepareIcon(icon);
    }

    IImageSource? IUiResourceDecoder.DecodeImage(ReadOnlySpan<byte> encoded)
    {
        VerifyAvailable();
        return SkiaImageSource.Decode(encoded);
    }

    private readonly int _thread = Environment.CurrentManagedThreadId;
    private readonly OpenGLUiTarget _host;
    private readonly GRGlInterface _interface;
    private readonly GRContext _context;
    private readonly SKSurface _measurement;
    private readonly SkiaDrawingResources _drawingResources;
    private SKSurface? _surface;
    private UiViewport _viewport;
    private bool _disposed, _drawing, _hasFrame;
    /// <inheritdoc />
    public ITextLayoutService TextLayout { get; }
    /// <inheritdoc />
    public UiRenderDeviceInfo? DeviceInfo => _host.DeviceInfo;

    internal SkiaOpenGLSurface(OpenGLUiTarget host, UiViewport viewport, SkiaFontCatalog? fonts, bool? editorSubpixelPositioning)
    {
        _host = host;
        foreach (var name in new[] { "glGetString", "glGetIntegerv" })
            if (host.GetProcedureAddress(name) == 0) throw new NotSupportedException($"The host GL loader is missing {name}.");
        Exception? loaderError = null;
        _interface = GRGlInterface.CreateOpenGl(name =>
        {
            try { return host.GetProcedureAddress(name); }
            catch (Exception error) { loaderError ??= error; return 0; }
        })!;
        if (loaderError != null || _interface == null || !_interface.Validate())
        {
            _interface?.Dispose();
            throw new NotSupportedException("Could not load a valid desktop OpenGL interface.", loaderError);
        }
        try
        {
            _context = GRContext.CreateGl(_interface) ?? throw new NotSupportedException("Skia OpenGL context creation failed.");
            try
            {
                _measurement = SKSurface.Create(new SKImageInfo(1, 1)) ?? throw new InvalidOperationException("Could not create text service surface.");
                try
                {
                    _drawingResources = new SkiaDrawingResources(fonts, _context, editorSubpixelPositioning);
                    TextLayout = new SkiaDrawingContext(_measurement.Canvas, _drawingResources);
                    Resize(viewport);
                }
                catch (Exception error)
                { UiCleanup.Complete(error, () => _drawingResources?.Dispose(), _measurement.Dispose); throw; }
            }
            catch { _context.AbandonContext(true); _context.Dispose(); throw; }
        }
        catch { _interface.Dispose(); throw; }
    }
    /// <inheritdoc />
    public void VerifyAvailable()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Environment.CurrentManagedThreadId != _thread) throw new InvalidOperationException("OpenGL rendering requires its creator thread.");
        if (_drawing) throw new InvalidOperationException("The OpenGL surface is currently being drawn.");
    }
    private void VerifyContext()
    {
        _host.VerifyCurrent();
        if (_context.IsAbandoned) throw new UiRenderingException("Skia OpenGL", "VerifyContext", UiRenderingFailureKind.ContextLost,
            new InvalidOperationException("The Skia OpenGL context was abandoned."));
    }
    /// <inheritdoc />
    public void Resize(UiViewport viewport)
    {
        VerifyAvailable(); viewport.Validate();
        VerifyContext();
        if (viewport == _viewport) return;
        _context.ResetContext();
        if (viewport.IsEmpty || _surface == null || viewport.Width != _viewport.Width || viewport.Height != _viewport.Height)
        {
            var replacement = viewport.IsEmpty ? null : SKSurface.Create(_context, false,
                new SKImageInfo(viewport.Width, viewport.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
            if (!viewport.IsEmpty && replacement == null) throw new NotSupportedException("Could not allocate the OpenGL UI surface.");
            _surface?.Dispose(); _surface = replacement;
        }
        _viewport = viewport; _hasFrame = false;
    }

    internal (int Resources, long Bytes) GetGpuResourceCacheUsageForProbe()
    {
        VerifyAvailable();
        VerifyContext();
        _context.GetResourceCacheUsage(out var resources, out var bytes);
        return (resources, bytes);
    }

    /// <inheritdoc />
    public void Render(Element root, UiViewport viewport, UiPresenters? presenters = null)
    {
        VerifyAvailable(); ArgumentNullException.ThrowIfNull(root); viewport.Validate();
        VerifyContext();
        if (viewport != _viewport) throw new ArgumentException("Resize before rendering a different viewport.", nameof(viewport));
        if (_surface == null) return;
        _drawing = true; _hasFrame = false;
        try
        {
            _context.ResetContext();
            var canvas = _surface.Canvas; canvas.Clear(SKColors.Transparent); canvas.Save();
            try { canvas.Scale(viewport.Scale); TrueMoon.Alloy.Runtime.UiTreeRenderer.Draw(root, new SkiaDrawingContext(canvas, _drawingResources, _surface), presenters); }
            finally { canvas.Restore(); }
            _context.Flush(); VerifyContext(); _hasFrame = true;
        }
        finally { _drawing = false; }
    }
    private void VerifyFrame()
    {
        VerifyAvailable();
        VerifyContext();
        if (!_hasFrame || _surface == null) throw new InvalidOperationException("Render a nonempty viewport before using its OpenGL output.");
        _context.ResetContext();
    }
    /// <summary>Copies a borrowed RGBA8 premultiplied stored-sRGB, top-left GL_TEXTURE_2D into an independent GPU image.</summary>
    /// <param name="texture">Nonzero texture name in this surface's current GL context.</param>
    /// <param name="width">Positive texture width in pixels.</param>
    /// <param name="height">Positive texture height in pixels.</param>
    /// <returns>Caller-owned image. Draw and dispose it on this owner before this surface/context is destroyed.</returns>
    /// <remarks>Call outside Render after external synchronization. Submits the last source use before returning,
    /// including exceptional returns. Does not wait for GPU completion, take source ownership, read pixels or acknowledge presentation.</remarks>
    public SkiaImageSource CopyTexture(uint texture, int width, int height)
    {
        VerifyAvailable(); VerifyContext();
        if (texture == 0) throw new ArgumentOutOfRangeException(nameof(texture));
        if (width <= 0 || width > _context.MaxTextureSize) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0 || height > _context.MaxTextureSize) throw new ArgumentOutOfRangeException(nameof(height));
        _context.ResetContext();
        using var colorSpace = SKColorSpace.CreateSrgb();
        using var backend = new GRBackendTexture(width, height, false, new GRGlTextureInfo(0x0de1, texture, 0x8058));
        using var source = SKImage.FromTexture(_context, backend, GRSurfaceOrigin.TopLeft, SKColorType.Rgba8888, SKAlphaType.Premul, colorSpace)
            ?? throw new NotSupportedException("Could not borrow the OpenGL texture.");
        using var destination = SKSurface.Create(_context, false, new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul, colorSpace))
            ?? throw new NotSupportedException("Could not allocate the retained GPU image.");
        SKImage? image = null;
        try
        {
            using var paint = new SKPaint { BlendMode = SKBlendMode.Src };
            destination.Canvas.DrawImage(source, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest), paint);
            image = destination.Snapshot();
        }
        finally
        {
            try { _context.Flush(true, false); }
            catch { image?.Dispose(); throw; }
        }
        if (image == null || !image.IsTextureBacked) { image?.Dispose(); throw new InvalidOperationException("Expected a retained GPU image."); }
        return new(image, _context, VerifyImageAccess);
    }
    private void VerifyImageAccess()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Environment.CurrentManagedThreadId != _thread) throw new InvalidOperationException("GPU image requires its GL owner thread.");
        VerifyContext();
    }
    /// <summary>Composites the retained UI on a borrowed RGBA8 framebuffer of the session's pixel size, entirely on the GPU.</summary>
    /// <param name="framebuffer">Host-owned destination FBO; zero selects the window's default framebuffer.</param>
    /// <param name="stencilBits">Actual stencil bit count of the destination.</param>
    /// <param name="sampleCount">Actual sample count of the destination; zero for a single sample.</param>
    /// <param name="clear">Clears the destination to transparent before drawing; false preserves the host scene.</param>
    /// <remarks>Does not swap buffers or preserve GL state. Host completes its scene first, then rebinds state before subsequent GL work.</remarks>
    public void PresentFramebuffer(uint framebuffer = 0, int stencilBits = 8, int sampleCount = 0, bool clear = true)
    {
        VerifyFrame();
        if (stencilBits < 0 || sampleCount < 0) throw new ArgumentOutOfRangeException(nameof(stencilBits));
        using var target = new GRBackendRenderTarget(_viewport.Width, _viewport.Height, sampleCount, stencilBits,
            new GRGlFramebufferInfo(framebuffer, 0x8058)); // GL_RGBA8
        using var destination = SKSurface.Create(_context, target, GRSurfaceOrigin.BottomLeft, SKColorType.Rgba8888)
            ?? throw new NotSupportedException("Could not wrap the host OpenGL framebuffer.");
        using var image = _surface!.Snapshot();
        if (!image.IsTextureBacked) throw new InvalidOperationException("Expected a GPU-backed OpenGL UI frame.");
        if (clear) destination.Canvas.Clear(SKColors.Transparent);
        destination.Canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest));
        _context.Flush();
    }
    /// <summary>Copies the completed GPU frame to an independent CPU image for diagnostics/export.</summary>
    /// <returns>A caller-owned immutable raster image valid after resize or session disposal.</returns>
    public SKImage ReadbackImage()
    {
        VerifyFrame();
        using var bitmap = new SKBitmap(new SKImageInfo(_viewport.Width, _viewport.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        if (!_surface!.ReadPixels(bitmap.Info, bitmap.GetPixels(), bitmap.RowBytes, 0, 0))
            throw new InvalidOperationException("Could not read OpenGL UI pixels.");
        return SKImage.FromPixelCopy(bitmap.Info, bitmap.GetPixels(), bitmap.RowBytes)
            ?? throw new InvalidOperationException("Could not copy OpenGL readback.");
    }
    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed) return;
        VerifyAvailable();
        Exception? failure = null;
        try { VerifyContext(); _context.ResetContext(); }
        // If the host cannot make its context current, release managed wrappers without GL calls.
        catch (Exception error)
        { failure = error; _context.AbandonContext(false); }
        _disposed = true;
        UiCleanup.Complete(failure, _drawingResources.Dispose, () => _surface?.Dispose(), _measurement.Dispose,
            () => _context.AbandonContext(true), _context.Dispose, _interface.Dispose);
    }
}

/// <summary>OpenGL output helpers for backend-independent sessions.</summary>
public static class OpenGLUiSessionExtensions
{
    private static SkiaOpenGLSurface Surface(IUiSession session)
    {
        ArgumentNullException.ThrowIfNull(session); session.VerifyRendering();
        if (session.NeedsRender) throw new InvalidOperationException("Update UI before using its OpenGL output.");
        return session.Rendering as SkiaOpenGLSurface ?? throw new InvalidOperationException("Session is not using Skia OpenGL.");
    }
    /// <summary>Composites UI on the current host framebuffer without swapping or CPU copies.</summary>
    /// <param name="session">Updated OpenGL session.</param>
    /// <param name="framebuffer">Borrowed RGBA8 FBO at the session's size.</param>
    /// <param name="stencilBits">Actual destination stencil bits.</param>
    /// <param name="sampleCount">Actual destination sample count.</param>
    /// <param name="clear">Whether to clear the destination first.</param>
    public static void PresentOpenGL(this IUiSession session, uint framebuffer = 0, int stencilBits = 8, int sampleCount = 0, bool clear = true)
    {
        try { Surface(session).PresentFramebuffer(framebuffer, stencilBits, sampleCount, clear); }
        catch (UiRenderingException error) { session.ReportRenderingFailure(error); throw; }
    }
    /// <summary>Reads UI pixels to an independent caller-owned CPU image for diagnostics.</summary>
    /// <param name="session">Updated OpenGL session.</param>
    /// <returns>Dispose the returned image when finished.</returns>
    public static SKImage ReadbackOpenGLImage(this IUiSession session)
    {
        try { return Surface(session).ReadbackImage(); }
        catch (UiRenderingException error) { session.ReportRenderingFailure(error); throw; }
    }
}
