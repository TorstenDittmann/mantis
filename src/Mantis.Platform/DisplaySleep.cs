using System.Runtime.InteropServices;

namespace Mantis.Platform;

/// <summary>
/// Keeps the display on while at least one window asks for it. Gamepad input does not count as activity for any
/// desktop, so without this the screen dims or locks in the middle of a game.
/// </summary>
internal static unsafe partial class DisplaySleep
{
    private static readonly object Sync = new();
    private static int _holders;
    private static Action? _release;

    public static void Hold()
    {
        lock (Sync)
            if (_holders++ == 0)
                try { _release = Acquire(); }
                catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }
    }

    public static void Release()
    {
        lock (Sync)
        {
            if (--_holders > 0) return;
            _release?.Invoke();
            _release = null;
        }
    }

    private static Action? Acquire() =>
        OperatingSystem.IsWindows() ? Windows() : OperatingSystem.IsMacOS() ? MacOS() : OperatingSystem.IsLinux() ? Linux() : null;

    // The state belongs to the thread that sets it, so a window asks from the thread that polls it.
    private static Action Windows()
    {
        const uint Continuous = 0x80000000, SystemRequired = 1, DisplayRequired = 2;
        _ = SetThreadExecutionState(Continuous | SystemRequired | DisplayRequired);
        return () => _ = SetThreadExecutionState(Continuous);
    }

    private static Action? MacOS()
    {
        const uint On = 255;
        using var pool = new Mantis.Platform.MacOS.ObjC.Pool();
        uint assertion;
        nint kind = Mantis.Platform.MacOS.ObjC.String("PreventUserIdleDisplaySleep"), reason = Mantis.Platform.MacOS.ObjC.String("Playing a game");
        if (IOPMAssertionCreateWithName(kind, On, reason, &assertion) != 0) return null;
        uint made = assertion;
        return () => _ = IOPMAssertionRelease(made);
    }

    // Desktops listen on the session bus. A bare X server has its own timer. Both forget the request when the
    // connection that made it closes. The bus may answer slowly, so this never runs on the game's thread.
    private static Action Linux()
    {
        var held = Task.Run(() =>
        {
            nint bus = 0, display = 0;
            try { bus = InhibitOnBus(); }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }
            try { display = SuspendOnX(); }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }
            return (bus, display);
        });
        return () => held.ContinueWith(done =>
        {
            var (bus, display) = done.Result;
            if (bus != 0) CloseBus(bus);
            if (display != 0) _ = Mantis.Platform.Linux.Xlib.XCloseDisplay(display);
        }, TaskScheduler.Default);
    }

    private static nint InhibitOnBus()
    {
        // Without an address the library would start a bus of its own.
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS")) &&
            !File.Exists(Path.Combine(Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") ?? "/nonexistent", "bus"))) return 0;
        dbus_threads_init_default();
        nint connection = dbus_bus_get_private(0, 0); // DBUS_BUS_SESSION
        if (connection == 0) return 0;
        // By default the library ends the process when the bus goes away.
        dbus_connection_set_exit_on_disconnect(connection, 0);
        const string Name = "org.freedesktop.ScreenSaver";
        nint message = dbus_message_new_method_call(Name, "/org/freedesktop/ScreenSaver", Name, "Inhibit");
        nint application = Marshal.StringToCoTaskMemUTF8(Path.GetFileNameWithoutExtension(Environment.ProcessPath) ?? "Mantis");
        nint reason = Marshal.StringToCoTaskMemUTF8("Playing a game");
        byte* arguments = stackalloc byte[128]; // DBusMessageIter is 72 bytes on 64-bit systems.
        dbus_message_iter_init_append(message, arguments);
        _ = dbus_message_iter_append_basic(arguments, 's', &application);
        _ = dbus_message_iter_append_basic(arguments, 's', &reason);
        _ = dbus_connection_send(connection, message, 0);
        dbus_connection_flush(connection);
        dbus_message_unref(message);
        Marshal.FreeCoTaskMem(application);
        Marshal.FreeCoTaskMem(reason);
        return connection;
    }

    private static void CloseBus(nint connection)
    {
        dbus_connection_close(connection);
        dbus_connection_unref(connection);
    }

    private static nint SuspendOnX()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY"))) return 0;
        nint display = Mantis.Platform.Linux.Xlib.XOpenDisplay(0);
        if (display == 0) return 0;
        try
        {
            XScreenSaverSuspend(display, 1);
            _ = Mantis.Platform.Linux.Xlib.XSync(display, 0);
            return display;
        }
        catch
        {
            _ = Mantis.Platform.Linux.Xlib.XCloseDisplay(display);
            throw;
        }
    }

    [LibraryImport("kernel32.dll")] private static partial uint SetThreadExecutionState(uint state);

    private const string IOKit = "/System/Library/Frameworks/IOKit.framework/IOKit";
    [LibraryImport(IOKit)] private static partial int IOPMAssertionCreateWithName(nint kind, uint level, nint name, uint* assertion);
    [LibraryImport(IOKit)] private static partial int IOPMAssertionRelease(uint assertion);

    [LibraryImport("libXss.so.1")] private static partial void XScreenSaverSuspend(nint display, int suspend);

    private const string DBus = "libdbus-1.so.3";
    [LibraryImport(DBus)] private static partial int dbus_threads_init_default();
    [LibraryImport(DBus)] private static partial nint dbus_bus_get_private(int kind, nint error);
    [LibraryImport(DBus)] private static partial void dbus_connection_set_exit_on_disconnect(nint connection, uint exit);
    [LibraryImport(DBus, StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint dbus_message_new_method_call(string destination, string path, string @interface, string method);
    [LibraryImport(DBus)] private static partial void dbus_message_iter_init_append(nint message, void* arguments);
    [LibraryImport(DBus)] private static partial uint dbus_message_iter_append_basic(void* arguments, int kind, void* value);
    [LibraryImport(DBus)] private static partial uint dbus_connection_send(nint connection, nint message, nint serial);
    [LibraryImport(DBus)] private static partial void dbus_connection_flush(nint connection);
    [LibraryImport(DBus)] private static partial void dbus_connection_close(nint connection);
    [LibraryImport(DBus)] private static partial void dbus_connection_unref(nint connection);
    [LibraryImport(DBus)] private static partial void dbus_message_unref(nint message);
}
