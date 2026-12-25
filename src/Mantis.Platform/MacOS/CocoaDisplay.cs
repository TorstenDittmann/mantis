using System.Runtime.InteropServices;
using static Mantis.Platform.MacOS.ObjC;

namespace Mantis.Platform.MacOS;

// Screens, fullscreen modes, the Dock icon, the pointer and the pasteboard.
internal sealed unsafe partial class CocoaWindow
{
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const string PasteboardText = "public.utf8-plain-text";
    private static readonly Dictionary<nint, CocoaWindow> Views = [];
    private static nint _blankCursor;

    private const nuint FullScreenStyle = 1 << 14; // NSWindowStyleMaskFullScreen
    private const nuint FullScreenNone = 1 << 9; // NSWindowCollectionBehaviorFullScreenNone

    private readonly nuint _style;
    private CursorState _pointer = new(true, CursorShape.Arrow, false);
    private WindowMode _mode;
    private CGRect _windowedFrame;
    // The display whose mode exclusive fullscreen changed, the desktop mode to restore and the one it asked for.
    private (uint Display, nint Desktop, nint Wanted)? _changed;
    private bool _modeApplied;
    // The window's collection behavior outside Mantis's own fullscreen, and whether macOS is animating it between Spaces.
    private nuint _behavior;
    private bool _changingSpace;

    [LibraryImport(MacLibraries.Graphics)] private static partial nint CGDisplayCopyAllDisplayModes(uint display, nint options);
    [LibraryImport(MacLibraries.Graphics)] private static partial nint CGDisplayCopyDisplayMode(uint display);
    [LibraryImport(MacLibraries.Graphics)] private static partial int CGDisplaySetDisplayMode(uint display, nint mode, nint options);
    [LibraryImport(MacLibraries.Graphics)] private static partial nuint CGDisplayModeGetPixelWidth(nint mode);
    [LibraryImport(MacLibraries.Graphics)] private static partial nuint CGDisplayModeGetPixelHeight(nint mode);
    [LibraryImport(MacLibraries.Graphics)] private static partial double CGDisplayModeGetRefreshRate(nint mode);
    [LibraryImport(MacLibraries.Graphics)] private static partial void CGDisplayModeRelease(nint mode);
    [LibraryImport(MacLibraries.Graphics)] private static partial nint CGDisplayModeRetain(nint mode);
    [LibraryImport(MacLibraries.Graphics)] private static partial int CGWarpMouseCursorPosition(CGPoint point);
    [LibraryImport(MacLibraries.Graphics)] private static partial nint CGColorSpaceCreateWithName(nint name);
    [LibraryImport(CoreFoundation)] private static partial nint CFArrayGetCount(nint array);
    [LibraryImport(CoreFoundation)] private static partial nint CFArrayGetValueAtIndex(nint array, nint index);
    [LibraryImport(CoreFoundation)] private static partial void CFRelease(nint value);

    // NSWindow refuses key status without a title bar. This subclass accepts it, so borderless fullscreen gets input.
    private static nint RegisterWindowClass()
    {
        nint cls = objc_allocateClassPair(Class("NSWindow"), "MantisWindow", 0);
        if (cls == 0) return Class("MantisWindow");
        class_addMethod(cls, Sel("canBecomeKeyWindow"), (nint)(delegate* unmanaged<nint, nint, byte>)&Yes, "c@:");
        class_addMethod(cls, Sel("canBecomeMainWindow"), (nint)(delegate* unmanaged<nint, nint, byte>)&Yes, "c@:");
        objc_registerClassPair(cls);
        return cls;
    }

    [UnmanagedCallersOnly]
    private static byte Yes(nint self, nint selector) => 1;

    private static void RegisterFullScreenMethods(nint cls)
    {
        foreach (string name in (string[])["windowWillEnterFullScreen:", "windowWillExitFullScreen:"])
            class_addMethod(cls, Sel(name), (nint)(delegate* unmanaged<nint, nint, nint, void>)&WillChangeSpace, "v@:@");
        foreach (string name in (string[])["windowDidEnterFullScreen:", "windowDidExitFullScreen:",
            "windowDidFailToEnterFullScreen:", "windowDidFailToExitFullScreen:"])
            class_addMethod(cls, Sel(name), (nint)(delegate* unmanaged<nint, nint, nint, void>)&DidChangeSpace, "v@:@");
    }

    [UnmanagedCallersOnly]
    private static void WillChangeSpace(nint self, nint selector, nint notification)
    {
        if (Delegates.TryGetValue(self, out var window)) window._changingSpace = true;
    }

    [UnmanagedCallersOnly]
    private static void DidChangeSpace(nint self, nint selector, nint notification)
    {
        if (Delegates.TryGetValue(self, out var window)) window._changingSpace = false;
    }

    private bool InFullScreenSpace => _changingSpace || (SendUInt(_window, Sel("styleMask")) & FullScreenStyle) != 0;

    // The green button and Mission Control give the window a fullscreen Space of its own. AppKit throws, which ends
    // the process, when the style mask loses its fullscreen bit there, so leave the Space and wait for the animation.
    private bool LeaveFullScreenSpace()
    {
        long deadline = Environment.TickCount64 + 5000;
        bool asked = false;
        while (InFullScreenSpace)
        {
            if (Environment.TickCount64 >= deadline) return false;
            // AppKit ignores the request during an animation.
            if (!_changingSpace && !asked)
            {
                Send(_window, Sel("toggleFullScreen:"), (nint)0);
                asked = true;
            }
            Pump();
            Thread.Sleep(5);
        }
        return true;
    }

    private static double PrimaryHeight()
    {
        nint screens = Send(Class("NSScreen"), Sel("screens"));
        return SendUInt(screens, Sel("count")) == 0 ? 0 : SendRect(Send(screens, Sel("objectAtIndex:"), (nuint)0), Sel("frame")).Size.Height;
    }

    private static uint DisplayId(nint screen)
    {
        nint number = Send(Send(screen, Sel("deviceDescription")), Sel("objectForKey:"), String("NSScreenNumber"));
        return number == 0 ? 0 : (uint)SendUInt(number, Sel("unsignedIntValue"));
    }

    private static nint ScreenFor(string id)
    {
        nint screens = Send(Class("NSScreen"), Sel("screens"));
        nuint count = SendUInt(screens, Sel("count"));
        for (nuint i = 0; i < count; i++)
        {
            nint screen = Send(screens, Sel("objectAtIndex:"), i);
            if (DisplayId(screen).ToString() == id) return screen;
        }
        return 0;
    }

    public static IReadOnlyList<Monitor> ListMonitors()
    {
        LoadFramework("AppKit");
        using var pool = new Pool();
        nint screens = Send(Class("NSScreen"), Sel("screens"));
        nuint count = SendUInt(screens, Sel("count"));
        double primaryHeight = PrimaryHeight();
        var found = new List<Monitor>();
        for (nuint i = 0; i < count; i++)
        {
            nint screen = Send(screens, Sel("objectAtIndex:"), i);
            uint display = DisplayId(screen);
            var frame = SendRect(screen, Sel("frame"));
            string name = SendBool(screen, Sel("respondsToSelector:"), Sel("localizedName")) != 0
                ? ToManaged(Send(screen, Sel("localizedName"))) ?? $"Display {display}" : $"Display {display}";
            float scale = (float)SendDouble(screen, Sel("backingScaleFactor"));
            double fallbackRate = SendBool(screen, Sel("respondsToSelector:"), Sel("maximumFramesPerSecond")) != 0
                ? (double)(long)SendUInt(screen, Sel("maximumFramesPerSecond")) : 60;
            var modes = new List<DisplayMode>();
            nint all = CGDisplayCopyAllDisplayModes(display, 0);
            if (all != 0)
            {
                for (nint k = 0, n = CFArrayGetCount(all); k < n; k++) modes.Add(Describe(CFArrayGetValueAtIndex(all, k), fallbackRate));
                CFRelease(all);
            }
            nint currentMode = CGDisplayCopyDisplayMode(display);
            var current = currentMode != 0 ? Describe(currentMode, fallbackRate)
                : new DisplayMode((int)(frame.Size.Width * scale), (int)(frame.Size.Height * scale), fallbackRate);
            if (currentMode != 0) CGDisplayModeRelease(currentMode);
            if (!modes.Contains(current)) modes.Add(current);
            // Cocoa's origin is the bottom left of the primary screen. Mantis uses the top left, like the other platforms.
            int top = (int)Math.Round(primaryHeight - frame.Origin.Y - frame.Size.Height);
            found.Add(new Monitor(display.ToString(), name, (int)Math.Round(frame.Origin.X), top, (int)Math.Round(frame.Size.Width),
                (int)Math.Round(frame.Size.Height), scale, i == 0, current, Platform.Monitors.Sorted(modes)));
        }
        return found;
    }

    private static DisplayMode Describe(nint mode, double fallbackRate)
    {
        double rate = CGDisplayModeGetRefreshRate(mode);
        return new((int)CGDisplayModeGetPixelWidth(mode), (int)CGDisplayModeGetPixelHeight(mode), rate > 0 ? Math.Round(rate, 2) : fallbackRate);
    }

    public override IReadOnlyList<Monitor> Monitors() => ListMonitors();

    public override Monitor? CurrentMonitor()
    {
        using var pool = new Pool();
        nint screen = Send(_window, Sel("screen"));
        string? id = screen == 0 ? null : DisplayId(screen).ToString();
        var monitors = ListMonitors();
        return monitors.FirstOrDefault(m => m.Id == id) ?? (monitors.Count > 0 ? monitors[0] : null);
    }

    // The current headroom falls as the player turns the screen brighter, and grows for a moment after the window first
    // asks for it. The potential one says whether the screen has any.
    public override HdrDisplay? Hdr
    {
        get
        {
            using var pool = new Pool();
            nint screen = Send(_window, Sel("screen"));
            if (screen == 0 || SendBool(screen, Sel("respondsToSelector:"), Sel("maximumPotentialExtendedDynamicRangeColorComponentValue")) == 0)
                return new(false, 1, null);
            double potential = SendDouble(screen, Sel("maximumPotentialExtendedDynamicRangeColorComponentValue"));
            double current = SendDouble(screen, Sel("maximumExtendedDynamicRangeColorComponentValue"));
            return new(potential > 1, 1, (float)Math.Max(current, 1));
        }
    }

    // The surface turns extended range on for RGBA16F by itself, but leaves the layer without a color space. Its values
    // would then go to the screen as if already encoded for it.
    public override void ShowHdr(bool hdr)
    {
        if (_layer == 0) return;
        nint space = 0;
        using var pool = new Pool();
        if (hdr) space = CGColorSpaceCreateWithName(String("kCGColorSpaceExtendedLinearSRGB"));
        Send(_layer, Sel("setColorspace:"), space);
        if (space != 0) CFRelease(space);
    }

    public override void MoveToMonitor(Monitor monitor)
    {
        if (_mode != WindowMode.Windowed || InFullScreenSpace) return;
        using var pool = new Pool();
        nint screen = ScreenFor(monitor.Id);
        if (screen == 0) return;
        var visible = SendRect(screen, Sel("visibleFrame"));
        var frame = SendRect(_window, Sel("frame"));
        Send(_window, Sel("setFrameOrigin:"), new CGPoint
        {
            X = visible.Origin.X + Math.Max(0, (visible.Size.Width - frame.Size.Width) / 2),
            Y = visible.Origin.Y + Math.Max(0, (visible.Size.Height - frame.Size.Height) / 2)
        });
        Pump();
    }

    // Fullscreen without a Space or its animation, as games expect: an undecorated window over the whole screen,
    // with the menu bar and the Dock hidden while the application is active.
    public override bool SetMode(WindowMode mode, Monitor? monitor, DisplayMode? displayMode)
    {
        using var pool = new Pool();
        if (!LeaveFullScreenSpace()) return false;
        monitor ??= CurrentMonitor();
        if (_mode == WindowMode.Windowed && mode != WindowMode.Windowed) _windowedFrame = SendRect(_window, Sel("frame"));
        if (_changed != null && (mode != WindowMode.ExclusiveFullscreen || displayMode == null || _changed.Value.Display.ToString() != monitor?.Id))
            RestoreMode();
        if (mode == WindowMode.Windowed)
        {
            if (_mode == WindowMode.Windowed)
            {
                if (monitor != null) MoveToMonitor(monitor);
                return true;
            }
            _mode = WindowMode.Windowed;
            Send(_app, Sel("setPresentationOptions:"), (nuint)0);
            Send(_window, Sel("setStyleMask:"), _style);
            Send(_window, Sel("setCollectionBehavior:"), _behavior);
            Send(_window, Sel("setLevel:"), (nint)0);
            Send(_window, Sel("setFrame:display:"), _windowedFrame, (byte)1);
            Send(_window, Sel("makeFirstResponder:"), _view);
            EventQueue.Push(Event.Of(EventKind.PixelSizeChanged));
            return true;
        }
        if (monitor == null) return false;
        if (mode == WindowMode.ExclusiveFullscreen && displayMode is { } wanted)
        {
            uint display = uint.Parse(monitor.Id);
            nint chosen = FindMode(display, wanted);
            if (chosen == 0) return false;
            nint desktop = _changed?.Desktop ?? CGDisplayCopyDisplayMode(display);
            if (CGDisplaySetDisplayMode(display, chosen, 0) != 0)
            {
                CGDisplayModeRelease(chosen);
                if (_changed == null) CGDisplayModeRelease(desktop);
                return false;
            }
            if (_changed is { } previous) CGDisplayModeRelease(previous.Wanted);
            _changed = (display, desktop, chosen);
            _modeApplied = true;
            monitor = ListMonitors().FirstOrDefault(m => m.Id == monitor.Id) ?? monitor;
        }
        nint screen = ScreenFor(monitor.Id);
        if (screen == 0) return false;
        if (_mode == WindowMode.Windowed)
        {
            // Keep macOS from moving the undecorated window into a fullscreen Space.
            _behavior = SendUInt(_window, Sel("collectionBehavior"));
            Send(_window, Sel("setCollectionBehavior:"), FullScreenNone);
        }
        _mode = mode;
        Send(_window, Sel("setStyleMask:"), (nuint)0); // NSWindowStyleMaskBorderless
        Send(_window, Sel("setFrame:display:"), SendRect(screen, Sel("frame")), (byte)1);
        Send(_window, Sel("makeFirstResponder:"), _view);
        Send(_window, Sel("makeKeyAndOrderFront:"), (nint)0);
        // Only the screen with the menu bar needs it hidden. HideDock | HideMenuBar.
        bool main = Send(Class("NSScreen"), Sel("screens")) is var screens && Send(screens, Sel("objectAtIndex:"), (nuint)0) == screen;
        Send(_app, Sel("setPresentationOptions:"), main ? (nuint)(2 | 8) : 0);
        EventQueue.Push(Event.Of(EventKind.PixelSizeChanged));
        return true;
    }

    private static nint FindMode(uint display, DisplayMode wanted)
    {
        nint all = CGDisplayCopyAllDisplayModes(display, 0);
        if (all == 0) return 0;
        try
        {
            nint best = 0;
            double bestRate = double.MaxValue;
            for (nint k = 0, n = CFArrayGetCount(all); k < n; k++)
            {
                nint mode = CFArrayGetValueAtIndex(all, k);
                if ((int)CGDisplayModeGetPixelWidth(mode) != wanted.Width || (int)CGDisplayModeGetPixelHeight(mode) != wanted.Height) continue;
                double rate = CGDisplayModeGetRefreshRate(mode);
                double distance = rate <= 0 || wanted.RefreshRate <= 0 ? 0 : Math.Abs(rate - wanted.RefreshRate);
                if (distance < bestRate) (best, bestRate) = (mode, distance);
            }
            return best == 0 ? 0 : CGDisplayModeRetain(best);
        }
        finally { CFRelease(all); }
    }

    private void RestoreMode()
    {
        if (_changed is not { } changed) return;
        if (_modeApplied) CGDisplaySetDisplayMode(changed.Display, changed.Desktop, 0);
        CGDisplayModeRelease(changed.Desktop);
        CGDisplayModeRelease(changed.Wanted);
        _changed = null;
        _modeApplied = false;
    }

    // An exclusive mode gives the desktop its resolution back while the player is in another application.
    private void FocusMode(bool focused)
    {
        if (_changed is not { } changed || _mode != WindowMode.ExclusiveFullscreen || focused == _modeApplied) return;
        if (CGDisplaySetDisplayMode(changed.Display, focused ? changed.Wanted : changed.Desktop, 0) == 0) _modeApplied = focused;
    }

    public override void SetIcon(int width, int height, ReadOnlySpan<byte> rgba)
    {
        using var pool = new Pool();
        nint rep = Send(Send(Class("NSBitmapImageRep"), Sel("alloc")),
            Sel("initWithBitmapDataPlanes:pixelsWide:pixelsHigh:bitsPerSample:samplesPerPixel:hasAlpha:isPlanar:colorSpaceName:bytesPerRow:bitsPerPixel:"),
            0, width, height, 8, 4, 1, 0, String("NSDeviceRGBColorSpace"), width * 4, 32);
        if (rep == 0) return;
        byte* pixels = (byte*)Send(rep, Sel("bitmapData"));
        // NSBitmapImageRep expects premultiplied alpha by default.
        for (int i = 0; i < width * height; i++)
        {
            int a = rgba[i * 4 + 3];
            pixels[i * 4] = (byte)((rgba[i * 4] * a + 127) / 255);
            pixels[i * 4 + 1] = (byte)((rgba[i * 4 + 1] * a + 127) / 255);
            pixels[i * 4 + 2] = (byte)((rgba[i * 4 + 2] * a + 127) / 255);
            pixels[i * 4 + 3] = (byte)a;
        }
        nint image = Send(Send(Class("NSImage"), Sel("alloc")), Sel("initWithSize:"), new CGSize { Width = width, Height = height });
        Send(image, Sel("addRepresentation:"), rep);
        Send(_app, Sel("setApplicationIconImage:"), image);
        Send(rep, Sel("release"));
        Send(image, Sel("release"));
    }

    public override void SetCursor(CursorState state)
    {
        _pointer = state;
        UpdateCursor();
    }

    // The view's cursor rectangle, which AppKit applies whenever the pointer is over the content.
    private nint ViewCursor()
    {
        if (!_pointer.Visible)
        {
            if (_blankCursor == 0)
            {
                nint image = Send(Send(Class("NSImage"), Sel("alloc")), Sel("initWithSize:"), new CGSize { Width = 16, Height = 16 });
                _blankCursor = Send(Send(Class("NSCursor"), Sel("alloc")), Sel("initWithImage:hotSpot:"), image, default(CGPoint));
                Send(image, Sel("release"));
            }
            return _blankCursor;
        }
        string name = _pointer.Shape switch
        {
            CursorShape.Text => "IBeamCursor", CursorShape.Crosshair => "crosshairCursor", CursorShape.Hand => "pointingHandCursor",
            CursorShape.ResizeHorizontal => "resizeLeftRightCursor", CursorShape.ResizeVertical => "resizeUpDownCursor",
            CursorShape.Move => "closedHandCursor", CursorShape.NotAllowed => "operationNotAllowedCursor", _ => "arrowCursor"
        };
        return Send(Class("NSCursor"), Sel(name));
    }

    [UnmanagedCallersOnly]
    private static void ResetCursorRects(nint self, nint selector)
    {
        if (!Views.TryGetValue(self, out var window)) return;
        Send(self, Sel("addCursorRect:cursor:"), SendRect(self, Sel("bounds")), window.ViewCursor());
    }

    // Top-left window units to global display coordinates, whose origin is the primary screen's top left.
    private CGPoint ToDisplay(double x, double y)
    {
        var bounds = SendRect(_view, Sel("bounds"));
        var inWindow = SendPoint(_view, Sel("convertPoint:toView:"), new CGPoint { X = x, Y = bounds.Size.Height - y }, 0);
        var onScreen = SendRect(_window, Sel("convertRectToScreen:"), new CGRect { Origin = inWindow }).Origin;
        return new CGPoint { X = onScreen.X, Y = PrimaryHeight() - onScreen.Y };
    }

    public override (double X, double Y)? CursorPosition()
    {
        using var pool = new Pool();
        var inWindow = SendPoint(_window, Sel("mouseLocationOutsideOfEventStream"));
        var point = SendPoint(_view, Sel("convertPoint:fromView:"), inWindow, 0);
        var bounds = SendRect(_view, Sel("bounds"));
        double x = point.X, y = bounds.Size.Height - point.Y;
        return x >= 0 && y >= 0 && x < bounds.Size.Width && y < bounds.Size.Height ? (x, y) : null;
    }

    public override bool WarpCursor(double x, double y)
    {
        using var pool = new Pool();
        if (CGWarpMouseCursorPosition(ToDisplay(x, y)) != 0) return false;
        // Warping suppresses movement for a quarter second unless the pointer is reattached.
        if (!_cursorHidden) CGAssociateMouseAndMouseCursorPosition(1);
        else _parked = (x, y);
        return true;
    }

    // macOS cannot confine the pointer, so pull it back inside whenever it leaves the content.
    private void Confine()
    {
        if (CursorPosition() != null) return;
        var inWindow = SendPoint(_window, Sel("mouseLocationOutsideOfEventStream"));
        var point = SendPoint(_view, Sel("convertPoint:fromView:"), inWindow, 0);
        var bounds = SendRect(_view, Sel("bounds"));
        double x = Math.Clamp(point.X, 0, Math.Max(0, bounds.Size.Width - 1));
        double y = Math.Clamp(bounds.Size.Height - point.Y, 0, Math.Max(0, bounds.Size.Height - 1));
        WarpCursor(x, y);
    }

    public override string? GetClipboard() => ReadPasteboard();
    public override bool SetClipboard(string text) => WritePasteboard(text);

    public static string? ReadPasteboard()
    {
        LoadFramework("AppKit");
        using var pool = new Pool();
        nint board = Send(Class("NSPasteboard"), Sel("generalPasteboard"));
        return ToManaged(Send(board, Sel("stringForType:"), String(PasteboardText)));
    }

    public static bool WritePasteboard(string text)
    {
        LoadFramework("AppKit");
        using var pool = new Pool();
        nint board = Send(Class("NSPasteboard"), Sel("generalPasteboard"));
        Send(board, Sel("clearContents"));
        return SendBool(board, Sel("setString:forType:"), String(text), String(PasteboardText)) != 0;
    }
}
