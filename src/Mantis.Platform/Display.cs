namespace Mantis.Platform;

/// <summary>How a window covers the screen.</summary>
public enum WindowMode
{
    /// <summary>A decorated window the player can move and resize.</summary>
    Windowed,
    /// <summary>
    /// An undecorated window covering one monitor at the desktop's own resolution. Switching in and out is instant
    /// and other windows can appear on top, as players expect from alt-tab.
    /// </summary>
    BorderlessFullscreen,
    /// <summary>
    /// Fullscreen on one monitor, optionally at another <see cref="DisplayMode"/>. The desktop mode returns when the
    /// window leaves this mode, loses focus or closes. Without a mode it keeps the desktop resolution, which modern
    /// compositors present without copying, like borderless fullscreen.
    /// </summary>
    ExclusiveFullscreen
}

/// <summary>A resolution and refresh rate a monitor supports, in physical pixels.</summary>
public readonly record struct DisplayMode(int Width, int Height, double RefreshRate)
{
    public override string ToString() => FormattableString.Invariant($"{Width}x{Height}@{RefreshRate:0.##}Hz");
}

/// <summary>
/// One connected monitor. <see cref="X"/>, <see cref="Y"/>, <see cref="Width"/> and <see cref="Height"/> are its
/// desktop bounds in window units: pixels on Windows and X11, points on macOS and logical pixels on Wayland.
/// <see cref="Scale"/> is the ratio of physical pixels to the nominal 96 DPI units, like <see cref="Window.DisplayScale"/>.
/// </summary>
public sealed record Monitor(string Id, string Name, int X, int Y, int Width, int Height, float Scale, bool Primary,
    DisplayMode Current, IReadOnlyList<DisplayMode> Modes)
{
    /// <summary>The closest supported mode, preferring the requested refresh rate and then the highest one.</summary>
    public DisplayMode? ClosestMode(int width, int height, double refreshRate = 0)
    {
        DisplayMode? best = null;
        foreach (var mode in Modes)
        {
            if (best is not { } b) { best = mode; continue; }
            long size = Math.Abs((long)mode.Width * mode.Height - (long)width * height);
            long bestSize = Math.Abs((long)b.Width * b.Height - (long)width * height);
            int fit = Math.Abs(mode.Width - width) + Math.Abs(mode.Height - height);
            int bestFit = Math.Abs(b.Width - width) + Math.Abs(b.Height - height);
            if (fit != bestFit) { if (fit < bestFit) best = mode; continue; }
            if (size != bestSize) { if (size < bestSize) best = mode; continue; }
            double rate = refreshRate > 0 ? -Math.Abs(mode.RefreshRate - refreshRate) : mode.RefreshRate;
            double bestRate = refreshRate > 0 ? -Math.Abs(b.RefreshRate - refreshRate) : b.RefreshRate;
            if (rate > bestRate) best = mode;
        }
        return best;
    }
}

/// <summary>How a screen shows HDR at the moment.</summary>
/// <param name="Active">Whether it shows values above white. False when HDR is off in the system settings.</param>
/// <param name="White">The desktop's white in the linear light of an RGBA16F surface: nits over 80 on Windows, 1 on macOS.</param>
/// <param name="Headroom">
/// How many times brighter than that white it can get, or null when unknown. It changes with the brightness on macOS.
/// </param>
public readonly record struct HdrDisplay(bool Active, float White, float? Headroom);

/// <summary>The connected monitors. Lists are read fresh on each call.</summary>
public static class Monitors
{
    /// <summary>Every connected monitor, the primary first. Empty when the platform reports none.</summary>
    public static IReadOnlyList<Monitor> List()
    {
        IReadOnlyList<Monitor> found;
        if (Window.Current is { } window) found = window.Backend.Monitors();
        else if (Phone.Enabled) found = [];
        else if (OperatingSystem.IsWindows()) found = Windows.Win32Window.ListMonitors();
        else if (OperatingSystem.IsMacOS()) found = MacOS.CocoaWindow.ListMonitors();
        else found = Window.LinuxDriver() == "wayland" ? Linux.WaylandWindow.ListMonitors() : Linux.X11Window.ListMonitors();
        return [.. found.OrderByDescending(m => m.Primary)];
    }

    /// <summary>The primary monitor, or null when none is reported.</summary>
    public static Monitor? Primary => List() is { Count: > 0 } list ? list[0] : null;

    internal static List<DisplayMode> Sorted(IEnumerable<DisplayMode> modes) =>
        [.. modes.Distinct().OrderByDescending(m => (long)m.Width * m.Height).ThenByDescending(m => m.Width)
            .ThenByDescending(m => m.RefreshRate)];
}

/// <summary>Standard pointer shapes, as each platform draws them.</summary>
public enum CursorShape { Arrow, Text, Crosshair, Hand, ResizeHorizontal, ResizeVertical, Move, NotAllowed, Wait }

/// <summary>Options for <see cref="Window.Open(string, int, int, WindowOptions)"/>.</summary>
public sealed record WindowOptions
{
    public bool Resizable { get; init; } = true;
    public WindowMode Mode { get; init; } = WindowMode.Windowed;
    /// <summary>The monitor to open on, by <see cref="Monitor.Id"/>. Null picks the primary monitor.</summary>
    public string? Monitor { get; init; }
    /// <summary>The display mode for <see cref="WindowMode.ExclusiveFullscreen"/>. Null keeps the desktop mode.</summary>
    public DisplayMode? DisplayMode { get; init; }
}
