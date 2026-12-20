using System.Runtime.InteropServices;

namespace Mantis.Platform.MacOS;

[StructLayout(LayoutKind.Sequential)]
internal struct CGPoint
{
    public double X, Y;
}

[StructLayout(LayoutKind.Sequential)]
internal struct CGSize
{
    public double Width, Height;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NSRange
{
    public nuint Location, Length;
    public static NSRange NotFound => new() { Location = nuint.MaxValue >> 1 };
}

[StructLayout(LayoutKind.Sequential)]
internal struct CGRect
{
    public CGPoint Origin;
    public CGSize Size;
}

/// <summary>
/// The Objective-C runtime. Each objc_msgSend overload states the method's real C signature, which the
/// trampoline forwards unchanged. Only x86_64 needs objc_msgSend_stret, for structs returned in memory.
/// </summary>
internal static unsafe partial class ObjC
{
    private const string Lib = "/usr/lib/libobjc.A.dylib";

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial nint objc_getClass(string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial nint sel_registerName(string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    public static partial nint objc_allocateClassPair(nint superclass, string name, nuint extraBytes);
    [LibraryImport(Lib)] public static partial void objc_registerClassPair(nint cls);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    public static partial byte class_addMethod(nint cls, nint selector, nint implementation, string types);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial nint objc_getProtocol(string name);
    [LibraryImport(Lib)] public static partial byte class_addProtocol(nint cls, nint protocol);

    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, CGPoint a);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, CGRect a, byte b);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, CGRect a, nint b);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, nint a, CGPoint b);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, nint a, nint b, nint c);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, float a);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, nint a, float b);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, nint a, nint b, double c, double d);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, double a, nint b);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")]
    public static partial nint Send(nint receiver, nint selector, nint planes, nint width, nint height, nint bitsPerSample,
        nint samplesPerPixel, byte alpha, byte planar, nint colorSpace, nint bytesPerRow, nint bitsPerPixel);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial CGPoint SendPoint(nint receiver, nint selector, CGPoint a);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial CGPoint SendPoint(nint receiver, nint selector, CGPoint a, nint b);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, nint a);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, nint a, nint b);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, nuint a, nint b, nint c, byte d);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, byte a);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, nuint a);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, double a);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, CGSize a);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, CGRect a);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nint Send(nint receiver, nint selector, CGRect a, nuint b, nuint c, byte d);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial byte SendBool(nint receiver, nint selector);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial byte SendBool(nint receiver, nint selector, nint a);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial byte SendBool(nint receiver, nint selector, nint a, nint b);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial byte SendBool(nint receiver, nint selector, double a, nint b);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial ushort SendUInt16(nint receiver, nint selector);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial nuint SendUInt(nint receiver, nint selector);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial double SendDouble(nint receiver, nint selector);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial float SendFloat(nint receiver, nint selector);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] public static partial CGPoint SendPoint(nint receiver, nint selector);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] private static partial CGRect SendRectDirect(nint receiver, nint selector);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend_stret")] private static partial CGRect SendRectStret(nint receiver, nint selector);

    [LibraryImport(Lib, EntryPoint = "objc_msgSend")] private static partial CGRect SendRectDirect(nint receiver, nint selector, CGRect a);
    [LibraryImport(Lib, EntryPoint = "objc_msgSend_stret")] private static partial CGRect SendRectStret(nint receiver, nint selector, CGRect a);

    public static CGRect SendRect(nint receiver, nint selector, CGRect a) =>
        RuntimeInformation.ProcessArchitecture == Architecture.X64 ? SendRectStret(receiver, selector, a) : SendRectDirect(receiver, selector, a);

    public static CGRect SendRect(nint receiver, nint selector) =>
        RuntimeInformation.ProcessArchitecture == Architecture.X64 ? SendRectStret(receiver, selector) : SendRectDirect(receiver, selector);

    private static readonly Dictionary<string, nint> Selectors = [];

    /// <summary>A cached selector.</summary>
    public static nint Sel(string name)
    {
        lock (Selectors)
        {
            if (!Selectors.TryGetValue(name, out nint selector)) Selectors[name] = selector = sel_registerName(name);
            return selector;
        }
    }

    public static nint Class(string name) => objc_getClass(name) is var cls and not 0 ? cls :
        throw new PlatformNotSupportedException($"Objective-C class {name} is not available.");

    /// <summary>An autoreleased NSString.</summary>
    public static nint String(string value)
    {
        nint utf8 = Marshal.StringToCoTaskMemUTF8(value);
        try { return Send(Class("NSString"), Sel("stringWithUTF8String:"), utf8); }
        finally { Marshal.FreeCoTaskMem(utf8); }
    }

    public static string? ToManaged(nint nsString) =>
        nsString == 0 ? null : Marshal.PtrToStringUTF8(Send(nsString, Sel("UTF8String")));

    /// <summary>Drain autoreleased objects created inside the scope.</summary>
    public readonly struct Pool : IDisposable
    {
        private readonly nint _pool;
        public Pool() => _pool = Send(Send(Class("NSAutoreleasePool"), Sel("alloc")), Sel("init"));
        public void Dispose() => Send(_pool, Sel("drain"));
    }

    public static void LoadFramework(string name) =>
        NativeLibrary.Load($"/System/Library/Frameworks/{name}.framework/{name}");
}
