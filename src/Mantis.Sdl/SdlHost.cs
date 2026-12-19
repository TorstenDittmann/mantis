using Mantis.Graphics;
using static Mantis.Gpu.Api;
using System.Runtime.CompilerServices;
using SdlApi = SDL3.SDL;

namespace Mantis.Sdl;

/// <summary>A <see cref="GpuHost"/> that opens an SDL window for presentation and input. Owns SDL on the calling thread.</summary>
public sealed partial class SdlHost : GpuHost
{
    private readonly nint _sdlWindow;

    public SdlHost(int width, int height, bool offscreen) : this(width, height, offscreen, "Mantis") { }

    public SdlHost(int width, int height, bool offscreen, string title)
        : this(width, height, offscreen, title, "auto") { }

    public SdlHost(int width, int height, bool offscreen, string title, string quality)
        : this(width, height, ValidateQuality(quality), offscreen ? null : SdlWindow.Open(title, width, height)) { }

    private SdlHost(int width, int height, string quality, SdlWindow? window)
        : base(width, height, quality, window) => _sdlWindow = window?.Handle ?? 0;

    /// <summary>Change the window caption, for example to report a failed hot reload. Offscreen hosts ignore it.</summary>
    public void SetTitle(string title)
    {
        if (_sdlWindow != 0) SdlApi.SetWindowTitle(_sdlWindow, title);
    }

    public IEnumerable<string> Poll()
    {
        foreach (var input in PollInputs(false)) yield return input.Name;
    }

    private static void CheckSdl(bool ok, [CallerArgumentExpression(nameof(ok))] string call = "")
    {
        if (!ok)
            throw new InvalidOperationException($"SDL {call.Split('(')[0]} failed: {SdlApi.GetError()}");
    }

    private static nint RequireSdl(nint handle, [CallerArgumentExpression(nameof(handle))] string call = "")
    {
        CheckSdl(handle != 0, call);
        return handle;
    }

    /// <summary>An SDL window with a high-density drawable. Disposing it quits SDL.</summary>
    private sealed class SdlWindow : IGpuWindow
    {
        private nint _metalView;
        public nint Handle { get; private set; }

        public static SdlWindow Open(string title, int width, int height)
        {
            CheckSdl(SdlApi.Init(SdlApi.InitFlags.Video));
            var window = new SdlWindow();
            try
            {
                window.Handle = RequireSdl(SdlApi.CreateWindow(title, width, height,
                    SdlApi.WindowFlags.Resizable | SdlApi.WindowFlags.HighPixelDensity));
            }
            catch
            {
                window.Dispose();
                throw;
            }
            return window;
        }

        public (uint Width, uint Height) Pixels() =>
            SdlApi.GetWindowSizeInPixels(Handle, out int w, out int h) && w > 0 && h > 0 ? ((uint)w, (uint)h) : (0, 0);

        // The native handles behind the SDL window, for the WebGPU surface.
        public SurfaceSource Surface()
        {
            uint props = SdlApi.GetWindowProperties(Handle);
            if (OperatingSystem.IsWindows())
                return new(SurfaceKind.Win32, SdlApi.GetPointerProperty(props, "SDL.window.win32.instance", 0),
                    SdlApi.GetPointerProperty(props, "SDL.window.win32.hwnd", 0));
            if (OperatingSystem.IsMacOS())
            {
                _metalView = RequireSdl(SdlApi.MetalCreateView(Handle));
                return new(SurfaceKind.MetalLayer, 0, SdlApi.MetalGetLayer(_metalView));
            }
            if (SdlApi.GetPointerProperty(props, "SDL.window.wayland.surface", 0) is var wayland and not 0)
                return new(SurfaceKind.Wayland, SdlApi.GetPointerProperty(props, "SDL.window.wayland.display", 0), wayland);
            return new(SurfaceKind.Xlib, SdlApi.GetPointerProperty(props, "SDL.window.x11.display", 0),
                (nint)SdlApi.GetNumberProperty(props, "SDL.window.x11.window", 0));
        }

        public void Dispose()
        {
            if (_metalView != 0) SdlApi.MetalDestroyView(_metalView);
            if (Handle != 0) SdlApi.DestroyWindow(Handle);
            _metalView = Handle = 0;
            SdlApi.Quit();
        }
    }
}
