using System.Diagnostics;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    private readonly long _created = Stopwatch.GetTimestamp();
    private readonly double? _processMs = ProcessUptimeMs();
    private double _deviceMs, _cacheMs, _hostMs;
    private double? _firstDrawMs, _firstPresentMs;
    private int _firstDrawCompiled = -1;
    private double _firstDrawCompileMs;
    private GPUPipelineStats? _beforeFirstDraw;

    /// <summary>
    /// Where the time until the first usable frame went. Milliseconds from the start of the host's constructor, except
    /// <paramref name="ProcessMs"/>.
    /// </summary>
    /// <param name="ProcessMs">From process start to the host's constructor: runtime start and game setup. Null in a browser.</param>
    /// <param name="DeviceMs">Opening the WebGPU adapter and device.</param>
    /// <param name="PipelineCacheMs">Opening the pipeline cache, including an eager warm-up.</param>
    /// <param name="HostMs">The whole constructor: device, cache, window surface and targets.</param>
    /// <param name="FirstDrawMs">The first submitted frame's Draw call: its uploads, first-use compiles and recording.</param>
    /// <param name="FirstDrawCompiled">Pipelines that frame compiled at first use, and the time they took.</param>
    /// <param name="FirstPresentMs">
    /// From the constructor to the first frame shown in the window, or submitted offscreen. It includes the game's
    /// work between the constructor and its first Draw, such as loading assets.
    /// </param>
    public readonly record struct StartupTimings(double? ProcessMs, double DeviceMs, double PipelineCacheMs, double HostMs,
        double? FirstDrawMs, int FirstDrawCompiled, double FirstDrawCompileMs, double? FirstPresentMs)
    {
        /// <summary>From process start to the first usable frame, or null when either is unknown.</summary>
        public double? ProcessToFirstPresentMs => ProcessMs + FirstPresentMs;
    }

    public StartupTimings Startup => new(_processMs, _deviceMs, _cacheMs, _hostMs, _firstDrawMs,
        Math.Max(0, _firstDrawCompiled), _firstDrawCompileMs, _firstPresentMs);

    private static double? ProcessUptimeMs()
    {
        if (OperatingSystem.IsBrowser()) return null;
        try
        {
            using var process = Process.GetCurrentProcess();
            return Math.Max(0, (DateTime.Now - process.StartTime).TotalMilliseconds);
        }
        catch (Exception e) when (e is InvalidOperationException or NotSupportedException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    private double SinceCreated => Stopwatch.GetElapsedTime(_created).TotalMilliseconds;

    // Before the first frame that submits, note the compile counters so the frame's own compiles can be told apart.
    private void BeginStartupFrame()
    {
        if (_firstDrawCompiled < 0 && _beforeFirstDraw is null) _beforeFirstDraw = Pipelines;
    }

    // After a frame was submitted. shown is false for offscreen hosts and for windows without an image.
    private void EndStartupFrame(bool shown)
    {
        if (_firstDrawCompiled < 0 && _beforeFirstDraw is { } before)
        {
            var after = Pipelines;
            _firstDrawMs = Stopwatch.GetElapsedTime(_drawStart).TotalMilliseconds;
            _firstDrawCompiled = after.Compiled - before.Compiled;
            _firstDrawCompileMs = after.CompileMs - before.CompileMs;
            _beforeFirstDraw = null;
        }
        if (_firstPresentMs is null && (shown || _window == null)) _firstPresentMs = SinceCreated;
    }
}
