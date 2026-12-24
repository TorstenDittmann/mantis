using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Mantis.Platform.Linux;

/// <summary>The libX11 calls the X11 window uses. The library loads on first use.</summary>
internal static unsafe partial class Xlib
{
    private const string Lib = "libX11.so.6";

    public const int KeyPress = 2, KeyRelease = 3, ButtonPress = 4, ButtonRelease = 5, MotionNotify = 6,
        FocusIn = 9, FocusOut = 10, Expose = 12, DestroyNotify = 17, UnmapNotify = 18, MapNotify = 19,
        ConfigureNotify = 22, PropertyNotify = 28, SelectionClear = 29, SelectionRequest = 30, SelectionNotify = 31,
        ClientMessage = 33, MappingNotify = 34;

    public const long KeyPressMask = 1, KeyReleaseMask = 2, ButtonPressMask = 4, ButtonReleaseMask = 8,
        PointerMotionMask = 0x40, ExposureMask = 0x8000, StructureNotifyMask = 0x20000,
        FocusChangeMask = 0x200000, PropertyChangeMask = 0x400000, SubstructureNotifyMask = 0x80000,
        SubstructureRedirectMask = 0x100000;

    public const int NotifyNormal = 0, NotifyGrab = 1, NotifyUngrab = 2, NotifyInferior = 2, NotifyPointer = 5;
    public const int PropModeReplace = 0, GrabModeAsync = 1, GrabSuccess = 0, RevertToParent = 2;
    public const nint XA_ATOM = 4, XA_CARDINAL = 6, XA_STRING = 31, XA_WINDOW = 33, AnyPropertyType = 0;

    [LibraryImport(Lib)] public static partial int XInitThreads();
    [LibraryImport(Lib)] public static partial nint XOpenDisplay(nint name);
    [LibraryImport(Lib)] public static partial int XCloseDisplay(nint display);
    [LibraryImport(Lib)] public static partial int XDefaultScreen(nint display);
    [LibraryImport(Lib)] public static partial nint XRootWindow(nint display, int screen);
    [LibraryImport(Lib)] public static partial nuint XBlackPixel(nint display, int screen);
    [LibraryImport(Lib)] public static partial int XConnectionNumber(nint display);

    [LibraryImport(Lib)]
    public static partial nint XCreateSimpleWindow(nint display, nint parent, int x, int y, uint width, uint height,
        uint border, nuint borderPixel, nuint background);

    [LibraryImport(Lib)] public static partial int XDestroyWindow(nint display, nint window);
    [LibraryImport(Lib)] public static partial int XSelectInput(nint display, nint window, nint mask);
    [LibraryImport(Lib)] public static partial int XMapWindow(nint display, nint window);
    [LibraryImport(Lib)] public static partial int XResizeWindow(nint display, nint window, uint width, uint height);
    [LibraryImport(Lib)] public static partial int XMoveWindow(nint display, nint window, int x, int y);
    [LibraryImport(Lib)] public static partial int XMoveResizeWindow(nint display, nint window, int x, int y, uint width, uint height);
    [LibraryImport(Lib)] public static partial int XRaiseWindow(nint display, nint window);
    [LibraryImport(Lib)] public static partial int XDisplayWidth(nint display, int screen);
    [LibraryImport(Lib)] public static partial int XDisplayHeight(nint display, int screen);

    [LibraryImport(Lib)]
    public static partial int XTranslateCoordinates(nint display, nint source, nint destination, int x, int y,
        out int destinationX, out int destinationY, out nint child);

    [LibraryImport(Lib)]
    public static partial int XQueryPointer(nint display, nint window, out nint root, out nint child, out int rootX,
        out int rootY, out int windowX, out int windowY, out uint mask);

    [LibraryImport(Lib)]
    public static partial int XGetWindowProperty(nint display, nint window, nint property, nint offset, nint length,
        int delete, nint type, out nint actualType, out int actualFormat, out nuint items, out nuint bytesAfter, out nint data);

    [LibraryImport(Lib)] public static partial int XDeleteProperty(nint display, nint window, nint property);
    [LibraryImport(Lib)] public static partial int XSetSelectionOwner(nint display, nint selection, nint owner, nint time);
    [LibraryImport(Lib)] public static partial nint XGetSelectionOwner(nint display, nint selection);
    [LibraryImport(Lib)]
    public static partial int XConvertSelection(nint display, nint selection, nint target, nint property, nint requestor, nint time);
    [LibraryImport(Lib)] public static partial int XCheckTypedWindowEvent(nint display, nint window, int type, XEvent* e);
    [LibraryImport(Lib)] public static partial nint XCreateFontCursor(nint display, uint shape);
    [LibraryImport(Lib)] public static partial int XFlush(nint display);
    [LibraryImport(Lib)] public static partial int XSync(nint display, int discard);
    [LibraryImport("libXss.so.1")] public static partial void XScreenSaverSuspend(nint display, int suspend);
    [LibraryImport(Lib)] public static partial int XPending(nint display);
    [LibraryImport(Lib)] public static partial int XNextEvent(nint display, XEvent* e);
    [LibraryImport(Lib)] public static partial int XPeekEvent(nint display, XEvent* e);
    [LibraryImport(Lib)] public static partial int XEventsQueued(nint display, int mode);
    [LibraryImport(Lib)] public static partial int XSendEvent(nint display, nint window, int propagate, nint mask, XEvent* e);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    public static partial nint XInternAtom(nint display, string name, int onlyIfExists);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int XStoreName(nint display, nint window, string name);

    [LibraryImport(Lib)]
    public static partial int XChangeProperty(nint display, nint window, nint property, nint type, int format, int mode,
        void* data, int elements);

    [LibraryImport(Lib)] public static partial int XSetWMProtocols(nint display, nint window, nint* protocols, int count);

    [LibraryImport(Lib)]
    public static partial int XGetGeometry(nint display, nint drawable, out nint root, out int x, out int y,
        out uint width, out uint height, out uint border, out uint depth);

    [LibraryImport(Lib)] public static partial nint XResourceManagerString(nint display);
    [LibraryImport(Lib)] public static partial int XSetInputFocus(nint display, nint window, int revertTo, nint time);

    [LibraryImport(Lib)]
    public static partial int XGrabPointer(nint display, nint window, int ownerEvents, uint mask, int pointerMode,
        int keyboardMode, nint confineTo, nint cursor, nint time);

    [LibraryImport(Lib)] public static partial int XUngrabPointer(nint display, nint time);

    [LibraryImport(Lib)]
    public static partial int XWarpPointer(nint display, nint source, nint destination, int sourceX, int sourceY,
        uint sourceWidth, uint sourceHeight, int x, int y);

    [LibraryImport(Lib)] public static partial nint XCreateBitmapFromData(nint display, nint drawable, byte* data, uint width, uint height);

    [LibraryImport(Lib)]
    public static partial nint XCreatePixmapCursor(nint display, nint source, nint mask, XColor* foreground,
        XColor* background, uint x, uint y);

    [LibraryImport(Lib)] public static partial int XFreePixmap(nint display, nint pixmap);
    [LibraryImport(Lib)] public static partial int XFreeCursor(nint display, nint cursor);
    [LibraryImport(Lib)] public static partial int XDefineCursor(nint display, nint window, nint cursor);
    [LibraryImport(Lib)] public static partial int XUndefineCursor(nint display, nint window);
    [LibraryImport(Lib)] public static partial nint XLookupKeysym(XEvent* e, int index);
    [LibraryImport(Lib)] public static partial int XLookupString(XEvent* e, byte* buffer, int length, out nint keysym, nint status);
    [LibraryImport(Lib)] public static partial byte XKeysymToKeycode(nint display, nint keysym);
    [LibraryImport(Lib)] public static partial int XkbSetDetectableAutoRepeat(nint display, int detectable, out int supported);
    [LibraryImport(Lib)] public static partial nint XSetErrorHandler(delegate* unmanaged<nint, nint, int> handler);
    [LibraryImport(Lib)] public static partial int XFree(nint data);

    // Input methods for composed text.
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    public static partial nint XSetLocaleModifiers(string modifiers);
    [LibraryImport(Lib)] public static partial nint XOpenIM(nint display, nint database, nint name, nint className);
    [LibraryImport(Lib)] public static partial int XCloseIM(nint im);
    // XCreateIC is variadic. Every argument is an integer or pointer, which the variadic convention passes alike.
    [LibraryImport(Lib)]
    public static partial nint XCreateIC(nint im, nint name1, nint value1, nint name2, nint value2, nint name3,
        nint value3, nint terminator);
    [LibraryImport(Lib)] public static partial void XDestroyIC(nint ic);
    [LibraryImport(Lib)] public static partial void XSetICFocus(nint ic);
    [LibraryImport(Lib)] public static partial void XUnsetICFocus(nint ic);
    [LibraryImport(Lib)] public static partial int XFilterEvent(XEvent* e, nint window);
    [LibraryImport(Lib)]
    public static partial int Xutf8LookupString(nint ic, XEvent* e, byte* buffer, int length, out nint keysym, out int status);

    /// <summary>Read a whole window property, or null when it is missing. 32-bit items come back as C longs.</summary>
    public static byte[]? Property(nint display, nint window, nint property, nint type, out nint actualType, out int format)
    {
        actualType = 0;
        format = 0;
        if (XGetWindowProperty(display, window, property, 0, int.MaxValue / 4, 0, type, out actualType, out format,
                out nuint items, out _, out nint data) != 0 || data == 0)
            return null;
        try
        {
            if (actualType == 0) return null;
            long size = format switch { 8 => 1, 16 => sizeof(short), 32 => nint.Size, _ => 0 } * (long)items;
            return new ReadOnlySpan<byte>((void*)data, (int)Math.Min(size, int.MaxValue)).ToArray();
        }
        finally { XFree(data); }
    }

    [UnmanagedCallersOnly]
    public static int IgnoreErrors(nint display, nint error) => 0;
}

[StructLayout(LayoutKind.Sequential)]
internal struct XColor
{
    public nuint Pixel;
    public ushort Red, Green, Blue;
    public byte Flags, Pad;
}

/// <summary>The 192-byte XEvent union, read by LP64 field offsets.</summary>
[InlineArray(24)]
internal struct XEvent
{
    private long _element;

    public readonly int Type => (int)(this[0] & 0xffffffff);
    public readonly bool SendEvent => Int(16) != 0;
    public readonly nint Window => (nint)this[4];

    public readonly int Int(int offset)
    {
        var bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(in this[0], 24));
        return BitConverter.ToInt32(bytes[offset..]);
    }

    public readonly long Long(int offset) => this[offset / 8];

    public void SetLong(int offset, long value) => this[offset / 8] = value;

    public void SetInt(int offset, int value)
    {
        var bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref this[0], 24));
        BitConverter.TryWriteBytes(bytes[offset..], value);
    }

    // XKeyEvent, XButtonEvent and XMotionEvent share this layout.
    public readonly nint Time => (nint)this[7];
    public readonly int X => Int(64);
    public readonly int Y => Int(68);
    public readonly uint State => (uint)Int(80);
    public readonly uint Detail => (uint)Int(84);
}
