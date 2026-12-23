using System.Runtime.InteropServices;
using static Mantis.Platform.MacOS.ObjC;

namespace Mantis.Platform.MacOS;

/// <summary>
/// An NSWindow whose content view hosts a CAMetalLayer. Sizes passed in are points, as in AppKit and SDL.
/// The drawable is one pixel per point too, and Core Animation scales it up on Retina displays, so a game
/// does not render two or three times the pixels of the same window on another platform. Events are read from NSApp before dispatch, so key
/// events never reach the responder chain (no beeps, no menu shortcuts except Command-Q, which quits).
/// While text input is on, key events go through the view's NSTextInputContext, which handles dead keys and IME
/// composition and calls back into the view's NSTextInputClient methods.
/// </summary>
internal sealed unsafe partial class CocoaWindow : WindowBackend
{
    private const ulong CommandFlag = 1 << 20;
    private static readonly Dictionary<nint, CocoaWindow> Delegates = [];
    private static nint _app, _delegateClass, _windowClass, _viewClass, _defaultMode;

    private readonly nint _window, _view, _delegate;
    private readonly HashSet<Key> _down = [];
    private nint _layer;
    private bool _focused, _active, _relative, _text, _cursorHidden, _captureWaits;
    // Where a captured cursor was left, in window units.
    private (double X, double Y) _parked;

    [LibraryImport("/usr/lib/libSystem.B.dylib")]
    private static partial int pthread_main_np();

    [LibraryImport("/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices")]
    private static partial int CGAssociateMouseAndMouseCursorPosition(byte connected);

    public CocoaWindow(string title, int width, int height, bool resizable)
    {
        if (pthread_main_np() == 0) throw new InvalidOperationException("Open macOS windows on the main thread.");
        Start();
        using var pool = new Pool();
        var frame = new CGRect { Size = new CGSize { Width = width, Height = height } };
        const nuint Titled = 1, Closable = 2, Miniaturizable = 4, Resizable = 8, Buffered = 2;
        nuint style = Titled | Closable | Miniaturizable | (resizable ? Resizable : 0);
        _style = style;
        _window = Send(Send(_windowClass, Sel("alloc")), Sel("initWithContentRect:styleMask:backing:defer:"), frame, style, Buffered, 0);
        if (_window == 0) throw new InvalidOperationException("NSWindow could not be created.");
        Send(_window, Sel("setReleasedWhenClosed:"), (byte)0);
        Send(_window, Sel("setAcceptsMouseMovedEvents:"), (byte)1);
        _view = Send(Send(_viewClass, Sel("alloc")), Sel("initWithFrame:"), frame);
        Views[_view] = this;
        Send(_window, Sel("setContentView:"), _view);
        Send(_window, Sel("makeFirstResponder:"), _view);
        _delegate = Send(Send(_delegateClass, Sel("alloc")), Sel("init"));
        Delegates[_delegate] = this;
        Send(_window, Sel("setDelegate:"), _delegate);
        SetTitle(title);
        Send(_window, Sel("center"));
        Send(_window, Sel("makeKeyAndOrderFront:"), (nint)0);
        Send(_app, Sel("activateIgnoringOtherApps:"), (byte)1);
        Pump();
    }

    // NSApplication setup and the window delegate class, once per process.
    private static void Start()
    {
        if (_app != 0) return;
        LoadFramework("AppKit");
        LoadFramework("QuartzCore");
        nint foundation = NativeLibrary.Load("/System/Library/Frameworks/Foundation.framework/Foundation");
        _defaultMode = *(nint*)NativeLibrary.GetExport(foundation, "NSDefaultRunLoopMode");
        _app = Send(Class("NSApplication"), Sel("sharedApplication"));
        Send(_app, Sel("setActivationPolicy:"), (nuint)0); // NSApplicationActivationPolicyRegular
        Send(_app, Sel("finishLaunching"));
        nint cls = objc_allocateClassPair(Class("NSObject"), "MantisWindowDelegate", 0);
        if (cls == 0) cls = Class("MantisWindowDelegate"); // Another copy of this assembly registered it.
        else
        {
            class_addMethod(cls, Sel("windowShouldClose:"), (nint)(delegate* unmanaged<nint, nint, nint, byte>)&ShouldClose, "c@:@");
            class_addMethod(cls, Sel("windowDidResize:"), (nint)(delegate* unmanaged<nint, nint, nint, void>)&DidResize, "v@:@");
            class_addMethod(cls, Sel("windowDidChangeBackingProperties:"), (nint)(delegate* unmanaged<nint, nint, nint, void>)&DidChangeScale, "v@:@");
            class_addMethod(cls, Sel("windowDidBecomeKey:"), (nint)(delegate* unmanaged<nint, nint, nint, void>)&DidBecomeKey, "v@:@");
            class_addMethod(cls, Sel("windowDidResignKey:"), (nint)(delegate* unmanaged<nint, nint, nint, void>)&DidResignKey, "v@:@");
            RegisterFullScreenMethods(cls);
            objc_registerClassPair(cls);
        }
        _delegateClass = cls;
        _windowClass = RegisterWindowClass();
        _viewClass = RegisterViewClass();
    }

    [UnmanagedCallersOnly]
    private static byte ShouldClose(nint self, nint selector, nint sender)
    {
        EventQueue.Push(Event.Of(EventKind.CloseRequested));
        return 0;
    }

    [UnmanagedCallersOnly]
    private static void DidResize(nint self, nint selector, nint notification) =>
        EventQueue.Push(Event.Of(EventKind.PixelSizeChanged));

    [UnmanagedCallersOnly]
    private static void DidChangeScale(nint self, nint selector, nint notification)
    {
        EventQueue.Push(Event.Of(EventKind.ScaleChanged));
        EventQueue.Push(Event.Of(EventKind.PixelSizeChanged));
    }

    [UnmanagedCallersOnly]
    private static void DidBecomeKey(nint self, nint selector, nint notification)
    {
        if (Delegates.TryGetValue(self, out var window)) window.Focus(true);
    }

    [UnmanagedCallersOnly]
    private static void DidResignKey(nint self, nint selector, nint notification)
    {
        if (Delegates.TryGetValue(self, out var window)) window.Focus(false);
    }

    private void Focus(bool focused)
    {
        if (_focused == focused) return;
        _focused = focused;
        FocusMode(focused);
        if (!focused)
        {
            EndComposition();
            foreach (var key in _down) EventQueue.Push(Event.KeyUp(key));
            _down.Clear();
        }
        UpdateCursor();
        EventQueue.Push(Event.Of(focused ? EventKind.FocusGained : EventKind.FocusLost));
    }

    public override (int Width, int Height) PixelSize
    {
        get
        {
            if (SendBool(_window, Sel("isMiniaturized")) != 0) return (0, 0);
            var bounds = SendRect(_view, Sel("bounds"));
            return ((int)Math.Round(bounds.Size.Width), (int)Math.Round(bounds.Size.Height));
        }
    }

    public override string Driver => "cocoa";
    public override float DisplayScale => (float)SendDouble(_window, Sel("backingScaleFactor"));
    public override bool HasFocus => _focused;

    public override NativeSurface Surface()
    {
        if (_layer == 0)
        {
            using var pool = new Pool();
            // A layer-hosting view: set the layer before turning on wantsLayer.
            _layer = Send(Send(Class("CAMetalLayer"), Sel("layer")), Sel("retain"));
            // One pixel per point. Core Animation magnifies the layer to the backing scale.
            Send(_layer, Sel("setContentsScale:"), 1.0);
            Send(_view, Sel("setLayer:"), _layer);
            Send(_view, Sel("setWantsLayer:"), (byte)1);
        }
        return new(SurfaceKind.MetalLayer, 0, _layer);
    }

    public override void SetTitle(string title)
    {
        using var pool = new Pool();
        Send(_window, Sel("setTitle:"), String(title));
    }

    public override void SetRelativeMouse(bool enabled)
    {
        _relative = enabled;
        UpdateCursor();
    }

    // Detach and hide the cursor while relative mode is on, the window is key and the application is active.
    // macOS ignores the request of an application that is still starting. Deltas still arrive.
    // A hidden or shaped pointer outside relative mode comes from the view's cursor rectangle instead.
    private void UpdateCursor()
    {
        _active = SendBool(_app, Sel("isActive")) != 0;
        bool capture = _relative && _focused && _active;
        // A press on the title bar or a border moves or sizes the window. The mouse is taken once it is let go.
        _captureWaits = capture && !_cursorHidden && !CursorWellInside() && SendUInt(Class("NSEvent"), Sel("pressedMouseButtons")) != 0;
        if (_captureWaits) capture = false;
        if (capture != _cursorHidden)
        {
            // A captured cursor stands still, and AppKit gives its movement and clicks to whatever lies under it.
            // So it must stand on the content, and away from the borders that a press would drag.
            if (capture)
            {
                var bounds = SendRect(_view, Sel("bounds"));
                _parked = CursorWellInside() ? CursorPosition()!.Value : (bounds.Size.Width / 2, bounds.Size.Height / 2);
                Park();
            }
            else CGAssociateMouseAndMouseCursorPosition(1);
            Send(Class("NSCursor"), Sel(capture ? "hide" : "unhide"));
            _cursorHidden = capture;
        }
        Send(_window, Sel("invalidateCursorRectsForView:"), _view);
    }

    private void Park()
    {
        CGWarpMouseCursorPosition(ToDisplay(_parked.X, _parked.Y));
        CGAssociateMouseAndMouseCursorPosition(0);
    }

    // The application became active or a press on the frame ended, or something set a captured cursor free again.
    private void WatchCursor()
    {
        if (_captureWaits || _relative && _active != (SendBool(_app, Sel("isActive")) != 0)) UpdateCursor();
        else if (_cursorHidden && (CursorPosition() is not var (x, y) || Math.Abs(x - _parked.X) + Math.Abs(y - _parked.Y) > 4)) Park();
    }

    private bool CursorWellInside()
    {
        const double Border = 12;
        var bounds = SendRect(_view, Sel("bounds"));
        return CursorPosition() is var (x, y) && x >= Border && y >= Border && x < bounds.Size.Width - Border && y < bounds.Size.Height - Border;
    }

    public override void SetTextInput(bool enabled)
    {
        _text = enabled;
        if (!enabled) EndComposition();
    }

    public override bool Resize(int width, int height)
    {
        if (_mode != WindowMode.Windowed)
        {
            _windowedFrame.Size = SendRect(_window, Sel("frameRectForContentRect:"), new CGRect { Size = new CGSize { Width = width, Height = height } }).Size;
            return false;
        }
        Send(_window, Sel("setContentSize:"), new CGSize { Width = width, Height = height });
        var bounds = SendRect(_view, Sel("bounds"));
        return Math.Abs(bounds.Size.Width - width) < .5 && Math.Abs(bounds.Size.Height - height) < .5;
    }

    public override void Pump()
    {
        using var pool = new Pool();
        Drain();
        // The notifications can end on the wrong one, and then keys arrive while the mouse stays free. The window itself knows.
        Focus(SendBool(_window, Sel("isKeyWindow")) != 0);
        WatchCursor();
    }

    private void Drain()
    {
        nint distantPast = Send(Class("NSDate"), Sel("distantPast"));
        while (true)
        {
            nint e = Send(_app, Sel("nextEventMatchingMask:untilDate:inMode:dequeue:"), nuint.MaxValue, distantPast, _defaultMode, 1);
            if (e == 0) break;
            if (!Handle(e)) Send(_app, Sel("sendEvent:"), e);
        }
        Send(_app, Sel("updateWindows"));
    }

    // Return true when the event is consumed here and must not reach AppKit.
    private bool Handle(nint e)
    {
        nuint type = SendUInt(e, Sel("type"));
        bool ours = Send(e, Sel("window")) == _window;
        switch (type)
        {
            case 10 or 11: // NSEventTypeKeyDown, NSEventTypeKeyUp
                if (!ours && Send(_app, Sel("keyWindow")) != _window) return false;
                Key(e, type == 10);
                return true;
            case 12: // NSEventTypeFlagsChanged
                Modifier(e);
                return false;
            case 5 or 6 or 7 or 27: // moved and dragged
                if ((ours || _cursorHidden) && _focused)
                {
                    double dx = SendDouble(e, Sel("deltaX")), dy = SendDouble(e, Sel("deltaY"));
                    if (dx != 0 || dy != 0) EventQueue.Push(Event.Motion(dx, dy));
                    if (_pointer.Confined && !_relative) Confine();
                }
                return false;
            case 1 or 2 or 3 or 4 or 25 or 26: // left, right and other buttons
                if (_cursorHidden || ours && InContent(e))
                {
                    bool down = type is 1 or 3 or 25;
                    var button = type switch
                    {
                        1 or 2 => MouseButton.Left,
                        3 or 4 => MouseButton.Right,
                        _ => SendUInt(e, Sel("buttonNumber")) switch { 2 => MouseButton.Middle, 3 => MouseButton.X1, 4 => MouseButton.X2, _ => MouseButton.None }
                    };
                    if (button != MouseButton.None) EventQueue.Push(down ? Event.MouseDown(button) : Event.MouseUp(button));
                }
                return false;
            case 22: // NSEventTypeScrollWheel
                if (ours)
                {
                    double x = SendDouble(e, Sel("deltaX")), y = SendDouble(e, Sel("deltaY"));
                    if (x != 0 || y != 0) EventQueue.Push(new() { Kind = EventKind.MouseWheel, X = -x, Y = y });
                }
                return false;
        }
        return false;
    }

    private bool InContent(nint e)
    {
        var point = SendPoint(e, Sel("locationInWindow"));
        var bounds = SendRect(_view, Sel("bounds"));
        return point.X >= 0 && point.Y >= 0 && point.X < bounds.Size.Width && point.Y < bounds.Size.Height;
    }

    private void Key(nint e, bool down)
    {
        var key = MacKeys.From(SendUInt16(e, Sel("keyCode")));
        ulong flags = SendUInt(e, Sel("modifierFlags"));
        if (down && key == Mantis.Platform.Key.Q && (flags & CommandFlag) != 0)
        {
            EventQueue.Push(Event.Of(EventKind.Quit));
            return;
        }
        var layout = Layout(ToManaged(Send(e, Sel("charactersIgnoringModifiers"))));
        if (layout == Mantis.Platform.Key.Unknown) layout = key;
        if (key != Mantis.Platform.Key.Unknown)
        {
            if (down)
            {
                bool repeat = SendBool(e, Sel("isARepeat")) != 0 || !_down.Add(key);
                EventQueue.Push(new() { Kind = EventKind.KeyDown, Key = key, LayoutKey = layout, Repeat = repeat });
            }
            else if (_down.Remove(key)) EventQueue.Push(new() { Kind = EventKind.KeyUp, Key = key, LayoutKey = layout });
        }
        if (!down || !_text || (flags & CommandFlag) != 0) return;
        // The input context turns keys into insertText: and setMarkedText: calls, with dead keys and input methods.
        nint context = Send(_view, Sel("inputContext"));
        if (context != 0 && SendBool(context, Sel("handleEvent:"), e) != 0) return;
        // The function-key range (U+F700..U+F8FF) is how AppKit spells arrows and other non-text keys.
        if (_marked.Length == 0 && ToManaged(Send(e, Sel("characters"))) is { } text && !text.Any(c => c is >= '\uF700' and <= '\uF8FF'))
            PushText(text);
    }

    private static Key Layout(string? characters) => characters is { Length: 1 } s ? s[0] switch
    {
        >= 'a' and <= 'z' => Mantis.Platform.Key.A + (s[0] - 'a'),
        >= 'A' and <= 'Z' => Mantis.Platform.Key.A + (s[0] - 'A'),
        '0' => Mantis.Platform.Key.Alpha0,
        >= '1' and <= '9' => Mantis.Platform.Key.Alpha1 + (s[0] - '1'),
        _ => Mantis.Platform.Key.Unknown
    } : Mantis.Platform.Key.Unknown;

    // Modifier keys arrive as flag changes. The device-dependent bits tell left from right.
    private void Modifier(nint e)
    {
        if (!_focused) return;
        var key = MacKeys.From(SendUInt16(e, Sel("keyCode")));
        ulong flags = SendUInt(e, Sel("modifierFlags"));
        if (key == Mantis.Platform.Key.Capslock)
        {
            // Caps Lock reports its toggle state, so send a full press for each change.
            EventQueue.Push(Event.KeyDown(key));
            EventQueue.Push(Event.KeyUp(key));
            return;
        }
        ulong bit = MacKeys.ModifierBit(key);
        if (bit == 0) return;
        bool down = (flags & bit) != 0;
        if (down ? _down.Add(key) : _down.Remove(key)) EventQueue.Push(down ? Event.KeyDown(key) : Event.KeyUp(key));
    }

    public override void Dispose()
    {
        using var pool = new Pool();
        RestoreMode();
        if (_mode != WindowMode.Windowed) Send(_app, Sel("setPresentationOptions:"), (nuint)0);
        Views.Remove(_view);
        if (_cursorHidden)
        {
            _relative = false;
            UpdateCursor();
        }
        Send(_window, Sel("setDelegate:"), (nint)0);
        Delegates.Remove(_delegate);
        Send(_window, Sel("orderOut:"), (nint)0);
        Send(_window, Sel("close"));
        Send(_view, Sel("release"));
        Send(_window, Sel("release"));
        Send(_delegate, Sel("release"));
        if (_layer != 0) Send(_layer, Sel("release"));
        Drain();
    }
}
