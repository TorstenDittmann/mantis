using System.Runtime.InteropServices;
using static Mantis.Platform.Windows.User32;

namespace Mantis.Platform.Windows;

// Whether the window's monitor shows HDR, how bright it gets and where the player put the white of ordinary windows.
internal sealed unsafe partial class Win32Window
{
    private const long HdrCheckMs = 1000;
    private const uint Hdr10 = 12; // DXGI_COLOR_SPACE_RGB_FULL_G2084_NONE_P2020
    // Zero asks DXGI again. Windows announces a change of HDR with WM_DISPLAYCHANGE.
    private nint _hdrMonitor;
    private bool _hdrActive;
    private float _hdrPeakNits, _hdrWhiteNits = 80;
    private long _hdrWhiteRead;

    public override HdrDisplay? Hdr
    {
        get
        {
            nint monitor = MonitorFromWindow(_hwnd, MONITOR_DEFAULTTONEAREST);
            long now = Environment.TickCount64;
            bool changed = monitor != _hdrMonitor;
            if (changed)
            {
                (_hdrActive, _hdrPeakNits) = ReadOutput(monitor);
                _hdrMonitor = monitor;
            }
            // Nothing announces the brightness slider for standard content.
            if (_hdrActive && (changed || now - _hdrWhiteRead >= HdrCheckMs))
            {
                _hdrWhiteNits = ReadWhite(monitor);
                _hdrWhiteRead = now;
            }
            return _hdrActive ? new(true, _hdrWhiteNits / 80, _hdrPeakNits > _hdrWhiteNits ? _hdrPeakNits / _hdrWhiteNits : null)
                : new(false, 1, null);
        }
    }

    private static nint Method(nint instance, int index) => (*(nint**)instance)[index];

    private static void Release(nint instance)
    {
        if (instance != 0) ((delegate* unmanaged[Stdcall]<nint, uint>)Method(instance, 2))(instance);
    }

    // The IDXGIOutput6 description of a monitor: its color space at the moment and its peak brightness.
    private static (bool Active, float PeakNits) ReadOutput(nint monitor)
    {
        nint factory = 0;
        // DXGI_OUTPUT_DESC1: DeviceName[32], DesktopCoordinates, Attached, Rotation, Monitor, BitsPerColor, ColorSpace, four
        // primaries, MinLuminance, MaxLuminance, MaxFullFrameLuminance.
        byte* desc = stackalloc byte[152];
        try
        {
            Guid factoryId = new("770aae78-f26f-4dba-a829-253c83d1b387"), outputId = new("068346e8-aaec-4b84-add7-137f513f77a1");
            if (CreateDXGIFactory1(&factoryId, &factory) < 0) return default;
            for (uint a = 0; ; a++)
            {
                nint adapter = 0;
                if (((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)Method(factory, 12))(factory, a, &adapter) < 0) return default;
                try
                {
                    for (uint o = 0; ; o++)
                    {
                        nint output = 0, output6 = 0;
                        if (((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)Method(adapter, 7))(adapter, o, &output) < 0) break;
                        try
                        {
                            // Missing before Windows 10 1803, which has no HDR worth using either.
                            if (((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)Method(output, 0))(output, &outputId, &output6) < 0) continue;
                            if (((delegate* unmanaged[Stdcall]<nint, void*, int>)Method(output6, 27))(output6, desc) < 0) continue;
                            if (*(nint*)(desc + 88) == monitor) return (*(uint*)(desc + 100) == Hdr10, *(float*)(desc + 140));
                        }
                        finally
                        {
                            Release(output6);
                            Release(output);
                        }
                    }
                }
                finally { Release(adapter); }
            }
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { return default; }
        finally { Release(factory); }
    }

    // The "SDR content brightness" of the display settings, in nits. 80 when Windows does not say.
    private static float ReadWhite(nint monitor)
    {
        const float fallback = 80;
        const int pathSize = 72, modeSize = 64, activePaths = 2;
        byte* info = stackalloc byte[MonitorInfoSize];
        new Span<byte>(info, MonitorInfoSize).Clear();
        *(uint*)info = MonitorInfoSize;
        if (!GetMonitorInfoW(monitor, info)) return fallback;
        string device = new((char*)(info + 40));
        if (GetDisplayConfigBufferSizes(activePaths, out uint paths, out uint modes) != 0 || paths == 0) return fallback;
        var pathData = new byte[paths * pathSize];
        var modeData = new byte[Math.Max(modes, 1) * modeSize];
        fixed (byte* path = pathData)
        fixed (byte* mode = modeData)
        {
            if (QueryDisplayConfig(activePaths, ref paths, path, ref modes, mode, null) != 0) return fallback;
            // Both requests start with a type, a size, an adapter's LUID and an id.
            byte* name = stackalloc byte[84];
            byte* white = stackalloc byte[24];
            for (uint i = 0; i < paths; i++)
            {
                // A path has its source first and its target 20 bytes later. Each begins with the LUID and the id.
                byte* source = path + i * pathSize, target = source + 20;
                new Span<byte>(name, 84).Clear();
                (*(uint*)name, *(uint*)(name + 4)) = (1, 84); // DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME
                new Span<byte>(source, 12).CopyTo(new Span<byte>(name + 8, 12));
                if (DisplayConfigGetDeviceInfo(name) != 0 || new string((char*)(name + 20)) != device) continue;
                new Span<byte>(white, 24).Clear();
                (*(uint*)white, *(uint*)(white + 4)) = (11, 24); // DISPLAYCONFIG_DEVICE_INFO_GET_SDR_WHITE_LEVEL
                new Span<byte>(target, 12).CopyTo(new Span<byte>(white + 8, 12));
                // Thousandths of 80 nits.
                return DisplayConfigGetDeviceInfo(white) == 0 && *(uint*)(white + 20) is > 0 and var level ? level * .08f : fallback;
            }
        }
        return fallback;
    }

    [LibraryImport("dxgi.dll")] private static partial int CreateDXGIFactory1(Guid* id, nint* factory);
    [LibraryImport("user32.dll")] private static partial int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);
    [LibraryImport("user32.dll")] private static partial int QueryDisplayConfig(uint flags, ref uint paths, void* path, ref uint modes, void* mode, void* topology);
    [LibraryImport("user32.dll")] private static partial int DisplayConfigGetDeviceInfo(void* request);
}
