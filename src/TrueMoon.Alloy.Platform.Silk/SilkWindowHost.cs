using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Windows;
using TrueMoon.Alloy.Runtime;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.Windowing;
using TrueMoon.Argentis;

namespace TrueMoon.Alloy.Platform.Silk;

/// <summary>A standalone graphics window and normalized input adapter. Create/run/dispose on one thread.</summary>
public sealed class SilkWindowHost : IWindowAppearanceHost, IWindowChromeHost, IWindowSystemMenu, IUiClipboard, IWindowSystemColors
{
    private readonly global::Silk.NET.Input.IInputContext _input;
    private readonly Win32Clipboard? _windowsClipboard;
    private readonly Win32TransparentFramebuffer? _transparency;
    private readonly Win32WindowChrome? _chrome;
    private readonly Win32WindowDpi? _dpi;
    private Color? _accentColor;
    /// <inheritdoc />
    public Color? AccentColor { get { VerifyWindowAccess(); return _accentColor; } }
    /// <summary>Requested custom frame settings, or null for the original GLFW frame behavior.</summary>
    public WindowChromeOptions? Chrome { get; }
    /// <summary>Whether this window has the Windows custom frame adapter installed.</summary>
    public bool SupportsCustomFrame => _chrome != null;
    /// <inheritdoc />
    public WindowChromeCapabilities ChromeCapabilities { get; } = new(false, false, false);
    private bool _focused;
    /// <summary>Observed native focus on the window owner thread.</summary>
    public bool IsFocused { get { VerifyWindowAccess(); return _focused; } }
    /// <inheritdoc />
    public UiWindowState State
    {
        get
        {
            VerifyWindowAccess();
            return NativeWindow.WindowState switch
            { WindowState.Minimized => UiWindowState.Minimized, WindowState.Maximized => UiWindowState.Maximized, _ => UiWindowState.Normal };
        }
    }
    private readonly global::Silk.NET.GLFW.Glfw? _glfw;
    private readonly int _thread = Environment.CurrentManagedThreadId;
    private bool _disposed;
    private readonly WindowCallbackBoundary _callbacks;
    private readonly Action<double>? _renderHandler;
    private readonly Action<bool>? _focusHandler;
    private readonly global::Silk.NET.GLFW.GlfwCallbacks.CursorEnterCallback? _cursorBoundary;
    private readonly global::Silk.NET.GLFW.GlfwCallbacks.CursorEnterCallback? _previousCursorBoundary;
    private readonly Action<Vector2D<int>>? _resizeHandler;
    private readonly Action<WindowState>? _stateHandler;
    private bool _manualLoop;
    /// <summary>The native graphics window. Windows client/position coordinates are physical pixels; use Viewport and Resize for UI coordinates.</summary>
    public IWindow NativeWindow { get; }
    /// <inheritdoc />
    public WindowAppearance Appearance { get; }
    /// <inheritdoc />
    public WindowAppearanceCapabilities AppearanceCapabilities { get; } = new(false, false);
    /// <inheritdoc />
    public unsafe float Opacity
    {
        get
        {
            VerifyWindowAccess();
            var value = _glfw?.GetWindowOpacity((global::Silk.NET.GLFW.WindowHandle*)NativeWindow.Native!.Glfw) ?? 1;
            global::Silk.NET.GLFW.Glfw.ThrowExceptions(); return value;
        }
    }
    internal int TransparencyClearCount => _transparency?.ClearCount ?? 0;
    /// <inheritdoc />
    public UiViewport Viewport
    {
        get
        {
            VerifyWindowAccess();
            using var awareness = _dpi != null ? new Win32WindowDpi.AwarenessScope() : default;
            var size = NativeWindow.WindowState == WindowState.Minimized ? new Vector2D<int>(0, 0) : NativeWindow.FramebufferSize;
            var logical = NativeWindow.Size;
            return new UiViewport(Math.Max(0, size.X), Math.Max(0, size.Y),
                _dpi?.PixelScale.Scale ?? (logical.X > 0 && size.X > 0 ? (float)size.X / logical.X : 1));
        }
    }
    /// <inheritdoc />
    public event Action? RenderRequested;
    /// <inheritdoc />
    public event Action<UiInput>? Input;
    /// <summary>Initializes a window without starting its loop or creating a graphics device.</summary>
    public SilkWindowHost(int width = 960, int height = 540, string title = "TrueMoon UI")
        : this(width, height, title, false) { }
    /// <summary>Initializes a Vulkan or desktop OpenGL window without starting its loop.</summary>
    /// <param name="width">Logical width.</param>
    /// <param name="height">Logical height.</param>
    /// <param name="title">Window title.</param>
    /// <param name="openGL">Selects OpenGL instead of Vulkan; the host explicitly swaps buffers.</param>
    public SilkWindowHost(int width, int height, string title, bool openGL)
        : this(width, height, title, openGL, new WindowAppearance()) { }
    /// <summary>Creates a window with explicit desktop composition and decoration settings.</summary>
    /// <param name="width">Logical width.</param>
    /// <param name="height">Logical height.</param>
    /// <param name="title">Window title.</param>
    /// <param name="openGL">Whether to create an OpenGL context.</param>
    /// <param name="appearance">Immutable settings validated before allocating the window.</param>
    public SilkWindowHost(int width, int height, string title, bool openGL, WindowAppearance appearance)
        : this(width, height, title, openGL, appearance, null) { }
    /// <summary>Creates an explicitly configured window and optional Windows custom frame.</summary>
    /// <param name="width">Initial logical client width in 96-DPI units.</param>
    /// <param name="height">Initial logical client height in 96-DPI units.</param>
    /// <param name="title">Native title.</param>
    /// <param name="openGL">Selects OpenGL instead of Vulkan.</param>
    /// <param name="appearance">Immutable composition settings.</param>
    /// <param name="chrome">Custom frame settings; requires Decorated=false and Windows x64.</param>
    public unsafe SilkWindowHost(int width, int height, string title, bool openGL, WindowAppearance appearance, WindowChromeOptions? chrome)
    {
        _callbacks = new WindowCallbackBoundary(VerifyWindowAccess);
        ArgumentNullException.ThrowIfNull(appearance);
        appearance.Validate(); Appearance = appearance;
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (chrome != null)
        {
            chrome.Validate(); chrome.ValidateSize(new Size(width, height));
            if (appearance.Decorated) throw new ArgumentException("Custom chrome requires Decorated=false.", nameof(chrome));
            if (!OperatingSystem.IsWindows() || !Environment.Is64BitProcess) throw new PlatformNotSupportedException("Custom chrome currently requires Windows x64.");
            if (chrome.NativeSnapLayouts && !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
                throw new PlatformNotSupportedException("Native Snap Layouts require Windows 11.");
        }
        Chrome = chrome;
        var options = openGL ? WindowOptions.Default : WindowOptions.DefaultVulkan;
        NativeWindow = global::Silk.NET.Windowing.Window.Create(options with
        { Size = new Vector2D<int>(width, height), Title = title, FramesPerSecond = 60, UpdatesPerSecond = 60,
            ShouldSwapAutomatically = false, PreferredStencilBufferBits = 8, IsVisible = false,
            TransparentFramebuffer = appearance.Transparency == WindowTransparencyMode.PerPixel,
            WindowBorder = appearance.Decorated ? WindowBorder.Resizable : WindowBorder.Hidden,
            PreferredBitDepth = new Vector4D<int>(8, 8, 8, 8) });
        try
        {
            using var awareness = OperatingSystem.IsWindows() ? new Win32WindowDpi.AwarenessScope() : default;
            NativeWindow.Initialize();
            if (OperatingSystem.IsWindows() && NativeWindow.Native?.Win32 is { } dpiWindow)
                _dpi = new Win32WindowDpi(dpiWindow.Hwnd, chrome != null);
            if (chrome != null)
            {
                _chrome = new Win32WindowChrome(NativeWindow.Native?.Win32?.Hwnd
                    ?? throw new NotSupportedException("Custom chrome requires a Windows HWND."), chrome);
                _accentColor = Win32AccentColors.TryRead();
                ChromeCapabilities = new(true, true, true)
                { SnapLayouts = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000), SystemMenu = chrome.SystemMenu };
            }
            if (NativeWindow.Native?.Glfw is { } glfwHandle)
            {
                _glfw = global::Silk.NET.GLFW.Glfw.GetApi();
                var transparent = _glfw.GetWindowAttrib((global::Silk.NET.GLFW.WindowHandle*)glfwHandle,
                    global::Silk.NET.GLFW.WindowAttributeGetter.TransparentFramebuffer);
                AppearanceCapabilities = new(transparent, OperatingSystem.IsWindows());
                _focused = _glfw.GetWindowAttrib((global::Silk.NET.GLFW.WindowHandle*)glfwHandle, global::Silk.NET.GLFW.WindowAttributeGetter.Focused);
                global::Silk.NET.GLFW.Glfw.ThrowExceptions();
            }
            if (appearance.Transparency == WindowTransparencyMode.PerPixel)
            {
                if (!AppearanceCapabilities.TransparentFramebuffer)
                    throw new NotSupportedException("The native window did not provide the requested transparent framebuffer.");
                if (OperatingSystem.IsWindows())
                    _transparency = new Win32TransparentFramebuffer(NativeWindow.Native?.Win32?.Hwnd
                        ?? throw new NotSupportedException("Transparent Windows framebuffer requires HWND."));
            }
            if (appearance.Transparency == WindowTransparencyMode.Opacity) SetOpacity(appearance.Opacity);
            Resize(width, height);
            NativeWindow.IsVisible = true;
            _input = NativeWindow.CreateInput();
            if (_glfw != null && NativeWindow.Native?.Glfw is { } inputWindow)
            {
                _cursorBoundary = (window, entered) => _callbacks.Execute(() =>
                {
                    _previousCursorBoundary?.Invoke(window, entered);
                    if (!entered) Input?.Invoke(new UiInput(InputKind.PointerLeave));
                });
                _previousCursorBoundary = _glfw.SetCursorEnterCallback((global::Silk.NET.GLFW.WindowHandle*)inputWindow, _cursorBoundary);
            }
            if (OperatingSystem.IsWindows() && NativeWindow.Native?.Win32 is { } win32)
                _windowsClipboard = new Win32Clipboard(win32.Hwnd, Win32ClipboardApi.Instance);
            Action render = () => RenderRequested?.Invoke();
            _renderHandler = _ => _callbacks.Execute(render);
            if (_dpi != null) _dpi.RefreshRequested = () => { if (_manualLoop) _callbacks.Execute(render); };
            _focusHandler = focused => _callbacks.Execute(() => { _focused = focused; if (!focused) Input?.Invoke(new UiInput(InputKind.FocusLost)); render(); });
            NativeWindow.Render += _renderHandler;
            NativeWindow.FocusChanged += _focusHandler;
            _resizeHandler = _ => { if (_manualLoop) _callbacks.Execute(render); };
            _stateHandler = _ => { if (_manualLoop) _callbacks.Execute(render); };
            NativeWindow.FramebufferResize += _resizeHandler;
            NativeWindow.StateChanged += _stateHandler;
            foreach (var mouse in _input.Mice)
            {
                var initial = mouse.Position;
                var pointer = new WindowPointerState(initial.X, initial.Y);
                mouse.MouseMove += (_, p) => _callbacks.Execute(() =>
                { pointer.Move(p.X, p.Y); Dispatch(InputKind.PointerMove); });
                mouse.MouseDown += (_, b) => _callbacks.Execute(() => Dispatch(InputKind.PointerDown, (int)b));
                mouse.MouseUp += (_, b) => _callbacks.Execute(() => Dispatch(InputKind.PointerUp, (int)b));
                mouse.Scroll += (_, wheel) => _callbacks.Execute(() => Dispatch(InputKind.Wheel, wheel: wheel.Y));
                void Dispatch(InputKind kind, int button = 0, float wheel = 0)
                {
                    var shift = _input.Keyboards.Any(k => k.IsKeyPressed(Key.ShiftLeft) || k.IsKeyPressed(Key.ShiftRight));
                    var control = _input.Keyboards.Any(k => k.IsKeyPressed(Key.ControlLeft) || k.IsKeyPressed(Key.ControlRight));
                    PointerInput(pointer.Create(kind, button, wheel, shift, control));
                }
            }
            foreach (var keyboard in _input.Keyboards)
            {
                keyboard.KeyDown += (k, key, _) => _callbacks.Execute(() => KeyInput(k, key, InputKind.KeyDown));
                keyboard.KeyUp += (k, key, _) => _callbacks.Execute(() => KeyInput(k, key, InputKind.KeyUp));
                keyboard.KeyChar += (_, c) => _callbacks.Execute(() => Input?.Invoke(new UiInput(InputKind.Text, Text: c.ToString())));
            }
        }
        catch (Exception error) { UiCleanup.Complete(error, DetachWindowHandlers, () => _input?.Dispose(), () => _transparency?.Dispose(), () => _chrome?.Dispose(), () => _dpi?.Dispose(), NativeWindow.Dispose, () => _glfw?.Dispose()); throw; }
    }
    /// <summary>Publishes copied title-bar geometry after layout. It is never queried through UI callbacks by native code.</summary>
    /// <param name="regions">Immutable geometry in logical client coordinates.</param>
    public void SetWindowRegions(WindowRegionMap regions)
    {
        VerifyWindowAccess(); ArgumentNullException.ThrowIfNull(regions);
        if (_chrome == null) throw new NotSupportedException("Custom frame was not requested.");
        _chrome.SetRegions(regions, Viewport);
    }
    /// <summary>Dispatches queued custom caption input outside native message callbacks. Direct hosts call this after DoEvents.</summary>
    public void DispatchPendingWindowInput()
    {
        VerifyWindowAccess();
        if (_chrome?.TakeSystemColorsChanged() == true)
        {
            _accentColor = Win32AccentColors.TryRead();
            RenderRequested?.Invoke();
        }
        while (_chrome != null && _chrome.TryDequeueInput(out var input)) Input?.Invoke(input);
    }
    /// <inheritdoc />
    public void ShowSystemMenu(float x, float y)
    {
        VerifyWindowAccess();
        using var awareness = _dpi != null ? new Win32WindowDpi.AwarenessScope() : default;
        if (!float.IsFinite(x) || !float.IsFinite(y)) throw new ArgumentOutOfRangeException(nameof(x));
        if (_chrome == null) throw new NotSupportedException("The system menu service requires custom Chrome.");
        _chrome.ShowSystemMenu(x, y);
    }
    /// <summary>Requests a client resize, rejecting sizes outside custom frame limits.</summary>
    /// <param name="width">Positive logical width.</param>
    /// <param name="height">Positive logical height.</param>
    public void Resize(int width, int height)
    {
        VerifyWindowAccess();
        using var awareness = _dpi != null ? new Win32WindowDpi.AwarenessScope() : default;
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        Chrome?.ValidateSize(new Size(width, height));
        var scale = _dpi?.PixelScale;
        var pixels = new Vector2D<int>(scale?.RoundPixels(width) ?? width, scale?.RoundPixels(height) ?? height);
        if (_chrome != null) _chrome.Resize(pixels.X, pixels.Y);
        else NativeWindow.Size = pixels;
    }
    /// <inheritdoc />
    public void Minimize() { VerifyWindowAccess(); NativeWindow.WindowState = WindowState.Minimized; }
    /// <inheritdoc />
    public void Maximize()
    {
        VerifyWindowAccess();
        if (Chrome is { Resizable: false }) throw new InvalidOperationException("Fixed custom windows cannot maximize.");
        NativeWindow.WindowState = WindowState.Maximized;
    }
    /// <inheritdoc />
    public void Restore() { VerifyWindowAccess(); NativeWindow.WindowState = WindowState.Normal; }
    /// <inheritdoc />
    public unsafe void SetOpacity(float opacity)
    {
        VerifyWindowAccess(); WindowAppearance.ValidateOpacity(opacity);
        if (Appearance.Transparency != WindowTransparencyMode.Opacity)
            throw new InvalidOperationException("Uniform opacity can only change on a window created in Opacity mode.");
        if (_glfw == null || !AppearanceCapabilities.WindowOpacity) throw new NotSupportedException("Native window opacity is unavailable.");
        _glfw.SetWindowOpacity((global::Silk.NET.GLFW.WindowHandle*)NativeWindow.Native!.Glfw, opacity);
        global::Silk.NET.GLFW.Glfw.ThrowExceptions();
        if (Math.Abs(Opacity - opacity) > .005f) throw new NotSupportedException("Native window did not apply the requested opacity.");
    }
    /// <summary>Checks owner-thread access and errors captured by native composition hooks.</summary>
    public void VerifyWindowAccess()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Environment.CurrentManagedThreadId != _thread) throw new InvalidOperationException("Window access requires its owner thread.");
        _callbacks.Verify();
        _transparency?.Verify();
        _chrome?.Verify();
        _dpi?.Verify();
    }
    private void PointerInput(UiInput input)
    {
        // GLFW coordinates are already logical on framebuffer-scaled platforms, but physical on Windows.
        var scale = _dpi?.PixelScale;
        Input?.Invoke(input with { X = scale?.ToLogical(input.X) ?? input.X, Y = scale?.ToLogical(input.Y) ?? input.Y });
    }
    private void KeyInput(IKeyboard keyboard, Key key, InputKind kind)
    {
        var uiKey = key switch
        {
            Key.Tab => UiKey.Tab, Key.Enter => UiKey.Enter, Key.Space => UiKey.Space, Key.Escape => UiKey.Escape,
            Key.Left => UiKey.Left, Key.Right => UiKey.Right, Key.Home => UiKey.Home, Key.End => UiKey.End,
            Key.Backspace => UiKey.Backspace, Key.Delete => UiKey.Delete, Key.A => UiKey.A, Key.C => UiKey.C,
            Key.V => UiKey.V, Key.X => UiKey.X, Key.Up => UiKey.Up, Key.Down => UiKey.Down,
            Key.Z => UiKey.Z, Key.Y => UiKey.Y, Key.B => UiKey.B, Key.I => UiKey.I, Key.U => UiKey.U,
            Key.W => UiKey.W, Key.S => UiKey.S, Key.D => UiKey.D, Key.E => UiKey.E, Key.F10 => UiKey.F10, Key.F2 => UiKey.F2,
            Key.Insert => UiKey.Insert, Key.F => UiKey.F, _ => UiKey.None
        };
        Input?.Invoke(new UiInput(kind, Key: uiKey,
            Shift: keyboard.IsKeyPressed(Key.ShiftLeft) || keyboard.IsKeyPressed(Key.ShiftRight),
            Control: keyboard.IsKeyPressed(Key.ControlLeft) || keyboard.IsKeyPressed(Key.ControlRight)));
    }
    /// <inheritdoc />
    public string? GetText()
    {
        VerifyClipboardAccess();
        try { return _windowsClipboard != null ? _windowsClipboard.GetText() : _input.Keyboards.FirstOrDefault()?.ClipboardText; }
        catch (Exception error) when (IsClipboardFailure(error))
        { throw new UiClipboardException(UiClipboardOperation.Read, error); }
    }
    /// <inheritdoc />
    public void SetText(string text)
    {
        VerifyClipboardAccess();
        ArgumentNullException.ThrowIfNull(text);
        if (text.Contains('\0')) throw new ArgumentException("Clipboard text cannot contain a null character.", nameof(text));
        try
        {
            if (_windowsClipboard != null) _windowsClipboard.SetText(text);
            else if (_input.Keyboards.FirstOrDefault() is { } keyboard) keyboard.ClipboardText = text;
        }
        catch (Exception error) when (IsClipboardFailure(error))
        { throw new UiClipboardException(UiClipboardOperation.Write, error); }
    }
    private void VerifyClipboardAccess()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Environment.CurrentManagedThreadId != _thread) throw new InvalidOperationException("Clipboard access requires the window owner thread.");
    }
    private static bool IsClipboardFailure(Exception error) => error is System.ComponentModel.Win32Exception or InvalidDataException or global::Silk.NET.GLFW.GlfwException
        || error is AggregateException aggregate && aggregate.InnerExceptions.Count > 0 && aggregate.InnerExceptions.All(IsClipboardFailure);
    /// <inheritdoc />
    /// <remarks>The native window and input remain alive after the loop returns, until Dispose on the same thread.</remarks>
    public void Run()
    {
        VerifyWindowAccess();
        _manualLoop = false;
        using var awareness = _dpi != null ? new Win32WindowDpi.AwarenessScope() : default;
        // Silk's parameterless Run resets the window on return. Input still owns
        // GLFW callbacks, so keep the native handle alive until our Dispose.
        NativeWindow.Run(() =>
        {
            NativeWindow.DoEvents();
            VerifyWindowAccess();
            DispatchPendingWindowInput();
            if (!NativeWindow.IsClosing) NativeWindow.DoUpdate();
            if (!NativeWindow.IsClosing) NativeWindow.DoRender();
        });
        NativeWindow.DoEvents();
        VerifyWindowAccess();
    }
    /// <summary>Processes one owner-loop iteration without resetting or disposing the window.</summary>
    /// <returns>True when the window requests closure.</returns>
    /// <remarks>Event processing can invoke callbacks for other windows on this owner thread.</remarks>
    public bool Pump() => Pump(render: true);
    /// <summary>Processes events and native updates, optionally invoking Silk's periodic render callback.
    /// Native refresh/resize/state callbacks remain active when periodic rendering is disabled.</summary>
    /// <param name="render">Whether to request Silk's periodic rendering phase.</param>
    /// <returns>True when the native window requests closure.</returns>
    public bool Pump(bool render)
    {
        VerifyWindowAccess();
        using var awareness = _dpi != null ? new Win32WindowDpi.AwarenessScope() : default;
        _manualLoop = true;
        NativeWindow.DoEvents();
        VerifyWindowAccess();
        DispatchPendingWindowInput();
        if (!NativeWindow.IsClosing) NativeWindow.DoUpdate();
        if (render && !NativeWindow.IsClosing) NativeWindow.DoRender();
        VerifyWindowAccess();
        return NativeWindow.IsClosing;
    }
    /// <inheritdoc />
    public void Close() { VerifyWindowAccess(); NativeWindow.Close(); }
    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed) return;
        if (Environment.CurrentManagedThreadId != _thread) throw new InvalidOperationException("Window disposal requires its owner thread.");
        _disposed = true;
        UiCleanup.Complete(null, DetachWindowHandlers, () => _input.Dispose(), () => _transparency?.Dispose(), () => _chrome?.Dispose(), () => _dpi?.Dispose(), NativeWindow.Dispose, () => _glfw?.Dispose());
    }
    private unsafe void DetachWindowHandlers()
    {
        // GLFW's platform may retain its last disposed native window. Its managed events must not root this host.
        if (_renderHandler != null) NativeWindow.Render -= _renderHandler;
        if (_focusHandler != null) NativeWindow.FocusChanged -= _focusHandler;
        if (_resizeHandler != null) NativeWindow.FramebufferResize -= _resizeHandler;
        if (_stateHandler != null) NativeWindow.StateChanged -= _stateHandler;
        if (_cursorBoundary != null && NativeWindow.Native?.Glfw is { } window)
            _glfw!.SetCursorEnterCallback((global::Silk.NET.GLFW.WindowHandle*)window, _previousCursorBoundary);
        if (_dpi != null) _dpi.RefreshRequested = null;
    }
}
