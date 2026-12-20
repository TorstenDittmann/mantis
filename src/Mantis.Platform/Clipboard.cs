namespace Mantis.Platform;

/// <summary>
/// The system clipboard as text. On Windows and macOS it works without a window. On Linux it needs an open window,
/// because X11 and Wayland serve the clipboard through one, and text stays offered only while that window is open.
/// </summary>
public static class Clipboard
{
    /// <summary>The clipboard's text, or null when it holds none or cannot be read.</summary>
    public static string? GetText()
    {
        if (Window.Current is { } window) return window.Backend.GetClipboard();
        if (OperatingSystem.IsWindows()) return Windows.Win32Clipboard.Get(0);
        if (OperatingSystem.IsMacOS()) return MacOS.CocoaWindow.ReadPasteboard();
        return null;
    }

    /// <summary>Replace the clipboard with text. Returns false when the platform refused.</summary>
    public static bool SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (Window.Current is { } window) return window.Backend.SetClipboard(text);
        if (OperatingSystem.IsWindows()) return Windows.Win32Clipboard.Set(0, text);
        if (OperatingSystem.IsMacOS()) return MacOS.CocoaWindow.WritePasteboard(text);
        return false;
    }
}
