using System.Runtime.InteropServices;

namespace Mantis.Platform.Linux;

/// <summary>The libXrandr 1.3 calls for monitors and display modes. Read by LP64 field offsets.</summary>
internal static unsafe partial class XRandr
{
    private const string Lib = "libXrandr.so.2";

    [LibraryImport(Lib)] public static partial int XRRQueryExtension(nint display, out int eventBase, out int errorBase);
    [LibraryImport(Lib)] public static partial int XRRQueryVersion(nint display, out int major, out int minor);
    [LibraryImport(Lib)] public static partial nint XRRGetScreenResourcesCurrent(nint display, nint window);
    [LibraryImport(Lib)] public static partial void XRRFreeScreenResources(nint resources);
    [LibraryImport(Lib)] public static partial nint XRRGetOutputInfo(nint display, nint resources, nint output);
    [LibraryImport(Lib)] public static partial void XRRFreeOutputInfo(nint info);
    [LibraryImport(Lib)] public static partial nint XRRGetCrtcInfo(nint display, nint resources, nint crtc);
    [LibraryImport(Lib)] public static partial void XRRFreeCrtcInfo(nint info);
    [LibraryImport(Lib)] public static partial nint XRRGetOutputPrimary(nint display, nint window);

    [LibraryImport(Lib)]
    public static partial int XRRSetCrtcConfig(nint display, nint resources, nint crtc, nint time, int x, int y, nint mode,
        ushort rotation, nint* outputs, int count);

    /// <summary>One active output: its CRTC, geometry, current mode and the modes it supports.</summary>
    public sealed record Output(string Name, nint Id, nint Crtc, int X, int Y, int Width, int Height, ushort Rotation,
        nint[] CrtcOutputs, nint Mode, List<(nint Id, DisplayMode Mode)> Modes, bool Primary);

    private static bool? _available;

    public static bool Available(nint display)
    {
        if (_available is { } known) return known;
        try
        {
            _available = XRRQueryExtension(display, out _, out _) != 0 && XRRQueryVersion(display, out int major, out int minor) != 0
                && (major > 1 || major == 1 && minor >= 3);
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            _available = false;
        }
        return _available.Value;
    }

    /// <summary>Connected outputs that drive a CRTC, or null without RandR 1.3.</summary>
    public static List<Output>? Outputs(nint display, nint root)
    {
        if (!Available(display)) return null;
        nint resources = XRRGetScreenResourcesCurrent(display, root);
        if (resources == 0) return null;
        try
        {
            byte* r = (byte*)resources;
            int outputCount = *(int*)(r + 32), modeCount = *(int*)(r + 48);
            nint* outputs = *(nint**)(r + 40);
            byte* modes = *(byte**)(r + 56);
            var modeTable = new Dictionary<nint, DisplayMode>();
            for (int i = 0; i < modeCount; i++)
            {
                // XRRModeInfo: id, width, height, dotClock, hSyncStart, hSyncEnd, hTotal, hSkew, vSyncStart, vSyncEnd,
                // vTotal, name, nameLength, modeFlags. 80 bytes.
                byte* m = modes + i * 80;
                nint id = *(nint*)m;
                uint width = *(uint*)(m + 8), height = *(uint*)(m + 12), hTotal = *(uint*)(m + 32), vTotal = *(uint*)(m + 48);
                ulong clock = *(ulong*)(m + 16), flags = *(ulong*)(m + 72);
                double lines = vTotal;
                if ((flags & 0x20) != 0) lines *= 2; // RR_DoubleScan
                if ((flags & 0x10) != 0) lines /= 2; // RR_Interlace
                double rate = hTotal > 0 && lines > 0 ? clock / (hTotal * lines) : 0;
                modeTable[id] = new((int)width, (int)height, Math.Round(rate, 2));
            }
            nint primary = XRRGetOutputPrimary(display, root);
            var found = new List<Output>();
            for (int i = 0; i < outputCount; i++)
            {
                nint info = XRRGetOutputInfo(display, resources, outputs[i]);
                if (info == 0) continue;
                try
                {
                    byte* o = (byte*)info;
                    nint crtc = *(nint*)(o + 8);
                    ushort connection = *(ushort*)(o + 48);
                    if (crtc == 0 || connection != 0) continue; // RR_Connected is 0.
                    string name = Marshal.PtrToStringUTF8(*(nint*)(o + 16), *(int*)(o + 24));
                    int count = *(int*)(o + 80);
                    nint* ids = *(nint**)(o + 88);
                    var supported = new List<(nint, DisplayMode)>();
                    for (int k = 0; k < count; k++)
                        if (modeTable.TryGetValue(ids[k], out var mode)) supported.Add((ids[k], mode));
                    nint crtcInfo = XRRGetCrtcInfo(display, resources, crtc);
                    if (crtcInfo == 0) continue;
                    try
                    {
                        byte* c = (byte*)crtcInfo;
                        nint current = *(nint*)(c + 24);
                        if (current == 0) continue;
                        int crtcOutputs = *(int*)(c + 36);
                        var list = new nint[crtcOutputs];
                        for (int k = 0; k < crtcOutputs; k++) list[k] = (*(nint**)(c + 40))[k];
                        if (!supported.Any(s => s.Item1 == current) && modeTable.TryGetValue(current, out var active))
                            supported.Add((current, active));
                        found.Add(new(name, outputs[i], crtc, *(int*)(c + 8), *(int*)(c + 12), (int)*(uint*)(c + 16),
                            (int)*(uint*)(c + 20), *(ushort*)(c + 32), list, current, supported, outputs[i] == primary));
                    }
                    finally { XRRFreeCrtcInfo(crtcInfo); }
                }
                finally { XRRFreeOutputInfo(info); }
            }
            return found;
        }
        finally { XRRFreeScreenResources(resources); }
    }

    /// <summary>Drive a CRTC with another mode, keeping its position, rotation and outputs.</summary>
    public static bool SetMode(nint display, nint root, Output output, nint mode)
    {
        nint resources = XRRGetScreenResourcesCurrent(display, root);
        if (resources == 0) return false;
        try
        {
            fixed (nint* outputs = output.CrtcOutputs)
                return XRRSetCrtcConfig(display, resources, output.Crtc, 0, output.X, output.Y, mode, output.Rotation, outputs,
                    output.CrtcOutputs.Length) == 0;
        }
        finally { XRRFreeScreenResources(resources); }
    }
}
