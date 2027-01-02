// Exercise one desktop window's modes, monitors, icon, pointer, clipboard and rumble on the current display.
// With MANTIS_PROBE_GPU=1 it also presents WebGPU frames windowed and fullscreen, and checks the frame-rate cap.
// Usage: dotnet run tests/window-probe.cs. On Linux, window-smoke runs it under Xvfb and a headless Weston.
#:project Support/Mantis.TestSupport.csproj
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Runtime.InteropServices;
using static Mantis.Gpu.Api;
using Mantis.Native;
using Mantis.Platform;
using Mantis.Rendering;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    var monitors = Monitors.List();
    Check.That(monitors.Count > 0, "no monitors");
    Check.That(monitors[0].Primary && monitors.Count(m => m.Primary) == 1, string.Join(", ", monitors));
    foreach (var m in monitors)
    {
        Check.That(m.Width > 0 && m.Height > 0 && m.Scale > 0 && m.Modes.Contains(m.Current), m);
        Check.That(m.ClosestMode(m.Current.Width, m.Current.Height, m.Current.RefreshRate) == m.Current, m);
        Console.WriteLine($"Monitor {m.Id} '{m.Name}' {m.Width}x{m.Height} at {m.X},{m.Y}, scale {m.Scale}, {m.Current}, {m.Modes.Count} modes");
    }
    var primary = monitors[0];

    using var window = Window.Open("Mantis window probe", 320, 200, new WindowOptions { Monitor = primary.Id });
    Console.WriteLine($"Driver {window.Driver}");
    bool wayland = window.Driver == "wayland";
    Settle(window);
    Check.Equal((320, 200), window.PixelSize);
    Check.That(window.Monitor is not null, "no current monitor");
    Check.That(Monitors.List().Count == monitors.Count);

    // A 32x32 icon with transparent corners.
    var icon = new byte[32 * 32 * 4];
    for (int i = 0; i < 32 * 32; i++)
    {
        int x = i % 32, y = i / 32;
        bool inside = (x - 15.5) * (x - 15.5) + (y - 15.5) * (y - 15.5) < 256;
        (icon[i * 4], icon[i * 4 + 1], icon[i * 4 + 2], icon[i * 4 + 3]) = ((byte)(x * 8), 160, (byte)(y * 8), (byte)(inside ? 255 : 0));
    }
    window.SetIcon(32, 32, icon);
    Expect<ArgumentException>(() => window.SetIcon(32, 32, icon.AsSpan(4)));

    // Pointer shapes, visibility and confinement switch without leaving a grab behind.
    foreach (var shape in Enum.GetValues<CursorShape>()) window.Cursor = shape;
    window.Cursor = CursorShape.Arrow;
    window.CursorVisible = false;
    window.CursorConfined = true;
    Settle(window);
    window.RelativeMouse = true;
    Settle(window);
    window.RelativeMouse = false;
    window.CursorConfined = false;
    window.CursorVisible = true;
    Settle(window);
    if (wayland) Check.That(!window.WarpCursor(10, 20), "Wayland clients cannot warp outside relative mode");
    else if (Environment.GetEnvironmentVariable("MANTIS_PROBE_POINTER") != "0")
    {
        Check.That(window.WarpCursor(40, 30), "warp refused");
        Settle(window);
        var position = window.CursorPosition;
        Check.That(position is { } p && Math.Abs(p.X - 40) <= 1 && Math.Abs(p.Y - 30) <= 1, position);
        Console.WriteLine($"Warped the pointer to {position}");
    }

    if (window.Driver == "x11") FollowTheMouse(window);
    if (OperatingSystem.IsWindows()) HoldTwoButtons(window);

    // Holding the display takes effect with the next events and never outlives the window.
    window.KeepDisplayOn = true;
    Settle(window);
    if (window.Driver == "x11" && window.HasFocus) KeepScreenOn(window);
    window.KeepDisplayOn = false;
    Settle(window);
    window.KeepDisplayOn = true;
    Settle(window);

    // The clipboard holds text across scripts and the BMP, and it reads back what was written.
    const string text = "Mantis ✓ clipboard 剪贴板 🪶";
    // A headless Weston has no seat, and Wayland serves the clipboard through one.
    if (wayland && Environment.GetEnvironmentVariable("MANTIS_PROBE_SEATLESS") == "1")
        Check.That(!Clipboard.SetText(text) && Clipboard.GetText() == null, "a seatless clipboard should refuse");
    else
    {
        Check.That(Clipboard.SetText(text), "clipboard refused");
        Settle(window);
        Check.Equal(text, Clipboard.GetText());
        Console.WriteLine("Clipboard round trip");
    }

    // Fullscreen modes cover the monitor and return to the windowed size.
    Expect<ArgumentException>(() => window.SetMode(WindowMode.Windowed, primary, primary.Current));
    var target = window.Monitor!;
    foreach (var mode in new[] { WindowMode.BorderlessFullscreen, WindowMode.ExclusiveFullscreen, WindowMode.Windowed })
    {
        Check.That(window.SetMode(mode, target), $"{mode} refused");
        Settle(window);
        Check.Equal(mode, window.Mode);
        var expected = mode == WindowMode.Windowed ? (320, 200) : (target.Width, target.Height);
        Wait(window, () => window.PixelSize == expected);
        Check.Equal(expected, window.PixelSize);
        Console.WriteLine($"{mode}: {window.PixelSize}");
    }
    // The desktop's own mode is always accepted. Another one only where the monitor offers it.
    Check.That(window.SetMode(WindowMode.ExclusiveFullscreen, target, target.Current), "the current mode was refused");
    Settle(window);
    var other = target.Modes.FirstOrDefault(m => m.Width != target.Current.Width || m.Height != target.Current.Height);
    if (other != default && !wayland && Environment.GetEnvironmentVariable("MANTIS_PROBE_MODES") == "1")
    {
        Check.That(window.SetMode(WindowMode.ExclusiveFullscreen, target, other), $"{other} refused");
        Settle(window);
        Check.Equal(other, Monitors.List().First(m => m.Id == target.Id).Current);
        Console.WriteLine($"Switched to {other}");
    }
    Check.That(window.SetMode(WindowMode.Windowed), "windowed refused");
    Settle(window);
    Wait(window, () => window.PixelSize == (320, 200));
    Check.Equal((320, 200), window.PixelSize);
    Check.Equal(target.Current, Monitors.List().First(m => m.Id == target.Id).Current);

    if (OperatingSystem.IsMacOS())
    {
        LeaveSpaces(window, target);
        HoldMouse(window);
    }

    // Rumble reaches a pad and stops when its duration ends.
    Gamepads.Init();
    var pad = Gamepads.AttachVirtual("Rumble probe");
    Settle(window);
    Check.That(Gamepads.CanRumble(pad.Id) && Gamepads.Rumble(pad.Id, 1, .5f, TimeSpan.FromMilliseconds(60)));
    Check.Close(1, pad.Rumble.Strong, 1e-4);
    Check.Close(.5, pad.Rumble.Weak, 1e-4);
    Thread.Sleep(120);
    Settle(window);
    Check.Equal((0f, 0f), pad.Rumble);
    pad.Detach();
    Gamepads.Quit();
    window.Dispose();
    if (Environment.GetEnvironmentVariable("MANTIS_PROBE_GPU") == "1") Present();
    Console.WriteLine("Window probe passed");
    return Task.CompletedTask;
});

// Moves that arrive before the window has put the pointer back count from the move before them, and a confined pointer
// that is visible stays where the player puts it.
static void FollowTheMouse(Window window)
{
    if (!window.HasFocus)
    {
        Console.WriteLine("X11 gives the window no focus here, so the mouse was not tried");
        return;
    }
    window.RelativeMouse = true;
    Settle(window);
    double x = 0;
    foreach (int to in new[] { 170, 180, 190, 200 }) window.WarpCursor(to, 100); // The middle is 160, 100.
    for (int i = 0; i < 10; i++)
    {
        while (EventQueue.Poll(out var e))
            if (e.Kind == EventKind.MouseMotion) x += e.X;
        Thread.Sleep(10);
    }
    Check.Equal(40.0, x);
    window.RelativeMouse = false;
    window.CursorConfined = true;
    window.WarpCursor(30, 40);
    Settle(window);
    window.WarpCursor(90, 80);
    Settle(window);
    Check.Equal<(double, double)?>((90, 80), window.CursorPosition);
    window.CursorConfined = false;
    Settle(window);
    Console.WriteLine($"Followed the mouse for {x} pixels and left a confined one alone");
}

// The X server blanks its screen after a second without input, unless the window holds it.
static void KeepScreenOn(Window window)
{
    nint display = X.XOpenDisplay(0);
    X.XSetScreenSaver(display, 1, 0, 1, 1);
    int Blank()
    {
        X.XResetScreenSaver(display);
        X.XSync(display, 0);
        for (int i = 0; i < 20; i++) Settle(window);
        nint info = X.XScreenSaverAllocInfo();
        X.XScreenSaverQueryInfo(display, X.XDefaultRootWindow(display), info);
        return Marshal.ReadInt32(info, nint.Size); // state: 0 off, 1 on
    }
    int held = Blank();
    window.KeepDisplayOn = false;
    Settle(window);
    int free = Blank();
    window.KeepDisplayOn = true;
    X.XSetScreenSaver(display, 0, 0, 1, 1);
    X.XCloseDisplay(display);
    Check.Equal((0, 1), (held, free));
    Console.WriteLine("Kept the screen on");
}

// The mouse stays with the window until the last button is up.
static void HoldTwoButtons(Window window)
{
    nint handle = window.Surface().Handle;
    const uint LeftDown = 0x201, LeftUp = 0x202, RightDown = 0x204, RightUp = 0x205;
    Win32.SendMessageW(handle, LeftDown, 1, 0);
    Win32.SendMessageW(handle, RightDown, 3, 0);
    Win32.SendMessageW(handle, LeftUp, 2, 0);
    Check.Equal(handle, Win32.GetCapture());
    Win32.SendMessageW(handle, RightUp, 0, 0);
    Check.Equal((nint)0, Win32.GetCapture());
    Settle(window);
    Console.WriteLine("Held the mouse until the last button was up");
}

// The green button gives a window its own fullscreen Space. AppKit throws if the style mask changes there, so each
// mode has to leave the Space first, also while macOS still animates into it.
static void LeaveSpaces(Window window, Mantis.Platform.Monitor target)
{
    nint handle = Cocoa.Window();
    foreach (bool settled in new[] { true, false })
        foreach (var mode in new[] { WindowMode.BorderlessFullscreen, WindowMode.ExclusiveFullscreen, WindowMode.Windowed })
        {
            Cocoa.ToggleFullScreen(handle);
            if (settled)
            {
                Wait(window, () => Cocoa.InFullScreenSpace(handle));
                Check.That(Cocoa.InFullScreenSpace(handle), "macOS did not enter its own fullscreen");
                // The style changes before the animation ends.
                for (int i = 0; i < 20; i++) Settle(window);
            }
            Check.That(window.SetMode(mode, target), $"{mode} refused from a fullscreen Space");
            Check.That(!Cocoa.InFullScreenSpace(handle), $"{mode} kept the fullscreen Space");
            var expected = mode == WindowMode.Windowed ? (320, 200) : (target.Width, target.Height);
            Wait(window, () => window.PixelSize == expected);
            Check.Equal(expected, window.PixelSize);
            Check.That(window.SetMode(WindowMode.Windowed), "windowed refused");
            Wait(window, () => window.PixelSize == (320, 200));
            Check.Equal((320, 200), window.PixelSize);
            Console.WriteLine($"Left a fullscreen Space for {mode}{(settled ? "" : " during its animation")}");
        }
}

// A game holds the mouse only while its window has the focus. The window has to agree with macOS about that after a
// notification too many and after the green button, and the mouse has to come back when something moves it.
static void HoldMouse(Window window)
{
    nint handle = Cocoa.Window();
    window.RelativeMouse = true;
    Wait(window, () => window.HasFocus);
    Cocoa.Resign(handle);
    Settle(window);
    Check.Equal(Cocoa.IsKey(handle), window.HasFocus);
    foreach (string place in new[] { "a window", "a fullscreen Space", "a window again" })
    {
        if (place != "a window")
        {
            bool enters = place == "a fullscreen Space";
            Cocoa.ToggleFullScreen(handle);
            Wait(window, () => Cocoa.InFullScreenSpace(handle) == enters);
            for (int i = 0; i < 20; i++) Settle(window);
        }
        Check.Equal(Cocoa.IsKey(handle), window.HasFocus);
        if (!window.HasFocus || Environment.GetEnvironmentVariable("MANTIS_PROBE_POINTER") == "0")
        {
            Console.WriteLine($"macOS gives {place} no focus here, so the mouse was not tried");
            continue;
        }
        var held = window.CursorPosition;
        Check.That(held != null, $"the mouse is outside {place}");
        Cocoa.MoveMouse(200, 200);
        Settle(window);
        Check.That(window.CursorPosition is { } p && Math.Abs(p.X - held!.Value.X) + Math.Abs(p.Y - held.Value.Y) <= 4, (place, held, window.CursorPosition));
        Console.WriteLine($"Held the mouse at {held} in {place}");
    }
    window.RelativeMouse = false;
    Settle(window);
}

// WebGPU presents to the window in each mode, follows its size and honors a frame-rate cap.
static void Present()
{
    using var host = new NativeHost(320, 200, false, "Mantis present probe");
    var window = host.Window!;
    void Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            foreach (var _ in host.Poll()) { }
            host.Draw(new Scene());
        }
    }
    Frames(10);
    Check.Equal((320, 200), (host.Width, host.Height));
    var monitor = window.Monitor!;
    Check.That(window.SetMode(WindowMode.BorderlessFullscreen));
    Frames(10);
    Check.Equal((monitor.Width, monitor.Height), (host.Width, host.Height));
    host.MaxFrameRate = 20;
    Frames(1);
    var clock = Stopwatch.StartNew();
    Frames(10);
    Check.That(clock.Elapsed.TotalMilliseconds >= 450, clock.Elapsed);
    host.MaxFrameRate = 0;
    host.Vsync = false;
    Frames(5);
    Check.That(window.SetMode(WindowMode.Windowed));
    Frames(10);
    Check.Equal((320, 200), (host.Width, host.Height));
    Console.WriteLine($"Presented with {host.Driver} windowed and fullscreen, capped at 20 fps in {clock.ElapsedMilliseconds} ms per 10 frames");
    LoseDrawable(host);
}

// A window without an image, as when it is minimized, covered or busy, skips the world after the first frame that
// finds none, probes again with a growing wait, still writes captures and does not sample pacing until it is back.
static void LoseDrawable(NativeHost host)
{
    var scene = new Scene();
    foreach (var stub in new[] { GPUSwapchainStub.Occluded, GPUSwapchainStub.Timeout, GPUSwapchainStub.ZeroSize })
    {
        host.Draw(scene);
        var before = host.Presentation;
        Check.That(!host.DrawableLost, stub);
        host.SurfaceStub = stub;
        // The frame that finds no image was already recorded, so it is submitted without being shown.
        host.Draw(scene);
        var lost = host.Presentation;
        Check.That(host.DrawableLost, stub);
        Check.Equal(before.Submissions + 1, lost.Submissions);
        Check.Equal(before.Missed + 1, lost.Missed);
        Check.Equal(before.Presented, lost.Presented);
        // Later frames neither draw nor submit, and wait longer between probes up to the limit.
        var clock = Stopwatch.StartNew();
        for (int i = 0; i < 8; i++) host.Draw(scene);
        double hiddenMs = clock.Elapsed.TotalMilliseconds;
        var hidden = host.Presentation;
        Check.Equal(lost.Submissions, hidden.Submissions);
        Check.Equal(lost.Skipped + 8, hidden.Skipped);
        Check.Equal(0, host.DrawCalls);
        // 16, 32, 64 and 100 ms waits from the frame that found no image, then 100 ms each.
        Check.That(hiddenMs >= 16 + 32 + 64 + 5 * 100 - 20, hiddenMs);
        // A capture while hidden still draws, submits and writes its image.
        string png = Path.Combine(Path.GetTempPath(), $"mantis-hidden-{Environment.ProcessId}-{stub}.png");
        try
        {
            host.Draw(scene, png);
            Check.That(File.Exists(png), png);
        }
        finally { File.Delete(png); }
        Check.Equal(hidden.Submissions + 1, host.Presentation.Submissions);
        Check.That(host.DrawableLost, stub);
        // The time to restore counts from the last probe. Without one here it would include writing the capture.
        host.Draw(scene);
        // Restoring the surface shows the next frame within one probe interval.
        host.SurfaceStub = GPUSwapchainStub.None;
        host.Draw(scene);
        var restored = host.Presentation;
        Check.That(!host.DrawableLost, stub);
        Check.Equal(hidden.Presented + 1, restored.Presented);
        Check.Equal(hidden.Restores + 1, restored.Restores);
        Check.That(restored.LastRestoreMs is < 150, restored);
        Console.WriteLine($"Lost the drawable by {stub}: 8 frames skipped in {hiddenMs:0} ms, restored after {restored.LastRestoreMs:0.0} ms");
    }
}

static void Settle(Window window)
{
    for (int i = 0; i < 10; i++)
    {
        while (EventQueue.Poll(out _)) { }
        Thread.Sleep(10);
    }
}

static void Wait(Window window, Func<bool> done)
{
    long deadline = Environment.TickCount64 + 3000;
    while (!done() && Environment.TickCount64 < deadline) Settle(window);
}

static void Expect<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new CheckFailed($"expected {typeof(T).Name}");
}

static class Win32
{
    [DllImport("user32.dll")] public static extern nint SendMessageW(nint window, uint message, nuint wParam, nint lParam);
    [DllImport("user32.dll")] public static extern nint GetCapture();
}

static class X
{
    [DllImport("libX11.so.6")] public static extern nint XOpenDisplay(nint name);
    [DllImport("libX11.so.6")] public static extern int XCloseDisplay(nint display);
    [DllImport("libX11.so.6")] public static extern nint XDefaultRootWindow(nint display);
    [DllImport("libX11.so.6")] public static extern int XSync(nint display, int discard);
    [DllImport("libX11.so.6")] public static extern int XSetScreenSaver(nint display, int timeout, int interval, int blanking, int exposures);
    [DllImport("libX11.so.6")] public static extern int XResetScreenSaver(nint display);
    [DllImport("libXss.so.1")] public static extern nint XScreenSaverAllocInfo();
    [DllImport("libXss.so.1")] public static extern int XScreenSaverQueryInfo(nint display, nint drawable, nint info);
}

static class Cocoa
{
    private const string Lib = "/usr/lib/libobjc.A.dylib";
    [DllImport(Lib)] private static extern nint objc_getClass(string name);
    [DllImport(Lib)] private static extern nint sel_registerName(string name);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] private static extern nint Send(nint receiver, nint selector);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] private static extern nint Send(nint receiver, nint selector, nint a);
    [DllImport("/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices")] private static extern int CGWarpMouseCursorPosition(Point to);
    private struct Point { public double X, Y; }

    /// <summary>The process's first NSWindow.</summary>
    public static nint Window()
    {
        nint app = Send(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));
        return Send(Send(app, sel_registerName("windows")), sel_registerName("objectAtIndex:"), 0);
    }

    public static void ToggleFullScreen(nint window) => Send(window, sel_registerName("toggleFullScreen:"), 0);
    public static bool IsKey(nint window) => (Send(window, sel_registerName("isKeyWindow")) & 0xff) != 0;
    /// <summary>Tell the window's delegate that the focus is gone while the window keeps it.</summary>
    public static void Resign(nint window) => Send(Send(window, sel_registerName("delegate")), sel_registerName("windowDidResignKey:"), 0);
    /// <summary>Move the mouse on the primary screen behind the window's back.</summary>
    public static void MoveMouse(double x, double y) => CGWarpMouseCursorPosition(new() { X = x, Y = y });
    public static bool InFullScreenSpace(nint window) => (Send(window, sel_registerName("styleMask")) & 1 << 14) != 0;
}
