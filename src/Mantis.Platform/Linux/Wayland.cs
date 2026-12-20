using System.Runtime.InteropServices;

namespace Mantis.Platform.Linux;

/// <summary>union wl_argument: one 8-byte slot per request or event argument.</summary>
[StructLayout(LayoutKind.Explicit, Size = 8)]
internal struct WlArgument
{
    [FieldOffset(0)] public int I;
    [FieldOffset(0)] public uint U;
    [FieldOffset(0)] public nint P;

    public static WlArgument Int(int value) => new() { P = 0, I = value };
    public static WlArgument UInt(uint value) => new() { P = 0, U = value };
    public static WlArgument Pointer(nint value) => new() { P = value };
    public readonly double Fixed => I / 256.0;
}

/// <summary>
/// libwayland-client through its array-based entry points, so no variadic calls are needed. Core interfaces are the
/// library's own exports. Extension protocols are described here as wl_interface tables in native memory.
/// </summary>
internal static unsafe partial class Wl
{
    private const string Lib = "libwayland-client.so.0";
    public const uint MarshalDestroy = 1;

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial nint wl_display_connect(string? name);
    [LibraryImport(Lib)] public static partial void wl_display_disconnect(nint display);
    [LibraryImport(Lib)] public static partial int wl_display_roundtrip(nint display);
    [LibraryImport(Lib)] public static partial int wl_display_dispatch_pending(nint display);
    [LibraryImport(Lib)] public static partial int wl_display_prepare_read(nint display);
    [LibraryImport(Lib)] public static partial int wl_display_read_events(nint display);
    [LibraryImport(Lib)] public static partial void wl_display_cancel_read(nint display);
    [LibraryImport(Lib)] public static partial int wl_display_flush(nint display);
    [LibraryImport(Lib)] public static partial int wl_display_get_fd(nint display);
    [LibraryImport(Lib)] public static partial int wl_display_get_error(nint display);
    [LibraryImport(Lib)]
    public static partial nint wl_proxy_marshal_array_flags(nint proxy, uint opcode, nint iface, uint version, uint flags, WlArgument* args);
    [LibraryImport(Lib)]
    public static partial int wl_proxy_add_dispatcher(nint proxy, delegate* unmanaged<nint, nint, uint, nint, WlArgument*, int> dispatcher,
        nint implementation, nint data);
    [LibraryImport(Lib)] public static partial void wl_proxy_destroy(nint proxy);
    [LibraryImport(Lib)] public static partial uint wl_proxy_get_version(nint proxy);

    private static nint _library;

    /// <summary>A core interface exported by libwayland-client, such as wl_surface_interface.</summary>
    public static nint Core(string name)
    {
        if (_library == 0) _library = NativeLibrary.Load(Lib);
        return NativeLibrary.GetExport(_library, name + "_interface");
    }

    /// <summary>Send a request. With an interface, the request creates and returns a new object of that interface.</summary>
    public static nint Request(nint proxy, uint opcode, nint iface, ReadOnlySpan<WlArgument> args, uint flags = 0)
    {
        if (proxy == 0) return 0;
        uint version = wl_proxy_get_version(proxy);
        Span<WlArgument> copy = stackalloc WlArgument[Math.Max(args.Length, 1)];
        args.CopyTo(copy);
        fixed (WlArgument* p = copy) return wl_proxy_marshal_array_flags(proxy, opcode, iface, version, flags, p);
    }

    public static nint Request(nint proxy, uint opcode, params ReadOnlySpan<WlArgument> args) => Request(proxy, opcode, 0, args);

    /// <summary>Send a destructor request and free the proxy.</summary>
    public static void Destroy(ref nint proxy, uint opcode)
    {
        if (proxy == 0) return;
        Request(proxy, opcode, 0, [], MarshalDestroy);
        proxy = 0;
    }

    /// <summary>A native wl_interface: name, version, method_count, methods, event_count, events.</summary>
    public static nint Interface(string name, int version, string[] requests, string[] events)
    {
        // Messages carry "name:signature". Argument type tables are only needed for events that create objects,
        // which none of these protocols have, so every message shares one table of null interfaces.
        static nint Messages(string[] list)
        {
            if (list.Length == 0) return 0;
            nint messages = (nint)NativeMemory.AllocZeroed((nuint)(list.Length * 24));
            for (int i = 0; i < list.Length; i++)
            {
                string[] parts = list[i].Split(':');
                ((nint*)messages)[i * 3] = Marshal.StringToCoTaskMemUTF8(parts[0]);
                ((nint*)messages)[i * 3 + 1] = Marshal.StringToCoTaskMemUTF8(parts[1]);
                ((nint*)messages)[i * 3 + 2] = Types;
            }
            return messages;
        }
        byte* iface = (byte*)NativeMemory.AllocZeroed(40);
        *(nint*)iface = Marshal.StringToCoTaskMemUTF8(name);
        *(int*)(iface + 8) = version;
        *(int*)(iface + 12) = requests.Length;
        *(nint*)(iface + 16) = Messages(requests);
        *(int*)(iface + 24) = events.Length;
        *(nint*)(iface + 32) = Messages(events);
        return (nint)iface;
    }

    private static readonly nint Types = (nint)NativeMemory.AllocZeroed((nuint)(8 * nint.Size));

    public static string NameOf(nint iface) => Marshal.PtrToStringUTF8(*(nint*)iface)!;

    // Extension protocols, at the versions Mantis speaks.
    public static readonly nint XdgWmBase = Interface("xdg_wm_base", 4,
        ["destroy:", "create_positioner:n", "get_xdg_surface:no", "pong:u"], ["ping:u"]);
    public static readonly nint XdgSurface = Interface("xdg_surface", 4,
        ["destroy:", "get_toplevel:n", "get_popup:n?oo", "set_window_geometry:iiii", "ack_configure:u"], ["configure:u"]);
    public static readonly nint XdgToplevel = Interface("xdg_toplevel", 4,
        ["destroy:", "set_parent:?o", "set_title:s", "set_app_id:s", "show_window_menu:ouii", "move:ou", "resize:ouu",
            "set_max_size:ii", "set_min_size:ii", "set_maximized:", "unset_maximized:", "set_fullscreen:?o", "unset_fullscreen:",
            "set_minimized:"],
        ["configure:iia", "close:", "configure_bounds:4ii"]);
    public static readonly nint DecorationManager = Interface("zxdg_decoration_manager_v1", 1,
        ["destroy:", "get_toplevel_decoration:no"], []);
    public static readonly nint ToplevelDecoration = Interface("zxdg_toplevel_decoration_v1", 1,
        ["destroy:", "set_mode:u", "unset_mode:"], ["configure:u"]);
    public static readonly nint RelativePointerManager = Interface("zwp_relative_pointer_manager_v1", 1,
        ["destroy:", "get_relative_pointer:no"], []);
    public static readonly nint RelativePointer = Interface("zwp_relative_pointer_v1", 1, ["destroy:"], ["relative_motion:uuffff"]);
    public static readonly nint PointerConstraints = Interface("zwp_pointer_constraints_v1", 1,
        ["destroy:", "lock_pointer:noo?ou", "confine_pointer:noo?ou"], []);
    public static readonly nint LockedPointer = Interface("zwp_locked_pointer_v1", 1,
        ["destroy:", "set_cursor_position_hint:ff", "set_region:?o"], ["locked:", "unlocked:"]);
    public static readonly nint ConfinedPointer = Interface("zwp_confined_pointer_v1", 1,
        ["destroy:", "set_region:?o"], ["confined:", "unconfined:"]);
    public static readonly nint CursorShapeManager = Interface("wp_cursor_shape_manager_v1", 1,
        ["destroy:", "get_pointer:no", "get_tablet_tool_v2:no"], []);
    public static readonly nint CursorShapeDevice = Interface("wp_cursor_shape_device_v1", 1, ["destroy:", "set_shape:uu"], []);
    public static readonly nint ToplevelIconManager = Interface("xdg_toplevel_icon_manager_v1", 1,
        ["destroy:", "create_icon:n", "set_icon:o?o"], ["icon_size:i", "done:"]);
    public static readonly nint ToplevelIcon = Interface("xdg_toplevel_icon_v1", 1, ["destroy:", "set_name:s", "add_buffer:oi"], []);
}

/// <summary>libwayland-cursor, for pointer images where the compositor lacks the cursor-shape protocol.</summary>
internal static partial class WlCursor
{
    private const string Lib = "libwayland-cursor.so.0";
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial nint wl_cursor_theme_load(string? name, int size, nint shm);
    [LibraryImport(Lib)] public static partial void wl_cursor_theme_destroy(nint theme);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial nint wl_cursor_theme_get_cursor(nint theme, string name);
    [LibraryImport(Lib)] public static partial nint wl_cursor_image_get_buffer(nint image);
}

/// <summary>libxkbcommon: keymaps from the compositor, keysyms, text and compose sequences for dead keys.</summary>
internal static unsafe partial class Xkb
{
    private const string Lib = "libxkbcommon.so.0";
    [LibraryImport(Lib)] public static partial nint xkb_context_new(int flags);
    [LibraryImport(Lib)] public static partial void xkb_context_unref(nint context);
    [LibraryImport(Lib)] public static partial nint xkb_keymap_new_from_string(nint context, byte* text, int format, int flags);
    [LibraryImport(Lib)] public static partial void xkb_keymap_unref(nint keymap);
    [LibraryImport(Lib)] public static partial int xkb_keymap_key_repeats(nint keymap, uint key);
    [LibraryImport(Lib)] public static partial int xkb_keymap_key_get_syms_by_level(nint keymap, uint key, uint layout, uint level, uint** syms);
    [LibraryImport(Lib)] public static partial nint xkb_state_new(nint keymap);
    [LibraryImport(Lib)] public static partial void xkb_state_unref(nint state);
    [LibraryImport(Lib)]
    public static partial int xkb_state_update_mask(nint state, uint depressed, uint latched, uint locked, uint depressedLayout,
        uint latchedLayout, uint lockedLayout);
    [LibraryImport(Lib)] public static partial uint xkb_state_key_get_one_sym(nint state, uint key);
    [LibraryImport(Lib)] public static partial int xkb_state_key_get_utf8(nint state, uint key, byte* buffer, nuint size);
    [LibraryImport(Lib)] public static partial uint xkb_state_key_get_layout(nint state, uint key);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    public static partial nint xkb_compose_table_new_from_locale(nint context, string locale, int flags);
    [LibraryImport(Lib)] public static partial void xkb_compose_table_unref(nint table);
    [LibraryImport(Lib)] public static partial nint xkb_compose_state_new(nint table, int flags);
    [LibraryImport(Lib)] public static partial void xkb_compose_state_unref(nint state);
    [LibraryImport(Lib)] public static partial int xkb_compose_state_feed(nint state, uint keysym);
    [LibraryImport(Lib)] public static partial void xkb_compose_state_reset(nint state);
    [LibraryImport(Lib)] public static partial int xkb_compose_state_get_status(nint state);
    [LibraryImport(Lib)] public static partial int xkb_compose_state_get_utf8(nint state, byte* buffer, nuint size);
    [LibraryImport(Lib)] public static partial uint xkb_keysym_to_utf32(uint keysym);
}

internal static unsafe partial class Posix
{
    public const int POLLIN = 1, PROT_READ = 1, PROT_WRITE = 2, MAP_PRIVATE = 2, MAP_SHARED = 1, O_CLOEXEC = 0x80000;

    [StructLayout(LayoutKind.Sequential)]
    public struct PollFd
    {
        public int Fd;
        public short Events, Revents;
    }

    [LibraryImport("libc", SetLastError = true)] public static partial int poll(PollFd* fds, nuint count, int timeout);
    [LibraryImport("libc", SetLastError = true)] public static partial nint mmap(nint address, nuint length, int protection, int flags, int fd, nint offset);
    [LibraryImport("libc")] public static partial int munmap(nint address, nuint length);
    [LibraryImport("libc")] public static partial int close(int fd);
    [LibraryImport("libc", SetLastError = true)] public static partial int pipe2(int* fds, int flags);
    [LibraryImport("libc", SetLastError = true)] public static partial nint read(int fd, void* buffer, nuint count);
    [LibraryImport("libc", SetLastError = true)] public static partial nint write(int fd, void* buffer, nuint count);
    [LibraryImport("libc", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)] public static partial int memfd_create(string name, uint flags);
    [LibraryImport("libc", SetLastError = true)] public static partial int ftruncate(int fd, nint length);
}
