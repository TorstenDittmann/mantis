using System.Diagnostics;
using System.Runtime.InteropServices;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

/// <summary>
/// Spaces frames at most <see cref="MaxFrameRate"/> per second. Deadlines advance by whole intervals, so short sleeps
/// do not drift, and a late frame starts a new schedule instead of rushing to catch up.
/// </summary>
public sealed partial class FrameLimiter
{
    private double _maxFrameRate;
    private long _next;

    /// <summary>Frames per second, or zero for no cap.</summary>
    public double MaxFrameRate
    {
        get => _maxFrameRate;
        set
        {
            if (double.IsNaN(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value), "Expected zero or a positive rate.");
            _maxFrameRate = value;
            _next = 0;
        }
    }

    /// <summary>How long to wait at timestamp <paramref name="now"/> before the next frame may start.</summary>
    public TimeSpan Delay(long now)
    {
        if (_maxFrameRate <= 0) return TimeSpan.Zero;
        long interval = (long)Math.Round(Stopwatch.Frequency / _maxFrameRate);
        if (_next == 0 || now - _next > interval)
        {
            // The first frame, or one later than a whole interval: start from here.
            _next = now + interval;
            return TimeSpan.Zero;
        }
        long wait = Math.Max(0, _next - now);
        _next += interval;
        return Stopwatch.GetElapsedTime(0, wait);
    }

    /// <summary>Wait until the next frame may start: sleep for most of it and spin for the last millisecond.</summary>
    public void Wait()
    {
        var delay = Delay(Stopwatch.GetTimestamp());
        if (delay <= TimeSpan.Zero) return;
        long until = Stopwatch.GetTimestamp() + (long)(delay.TotalSeconds * Stopwatch.Frequency);
        if (delay.TotalMilliseconds > 2)
        {
            FineSleep();
            Thread.Sleep(delay - TimeSpan.FromMilliseconds(1.5));
        }
        while (Stopwatch.GetTimestamp() < until) Thread.SpinWait(64);
    }

    private static bool _fine;

    // A sleep on Windows ends on a timer tick, and those come 15.6 ms apart until a program asks for shorter ones.
    // A cap of 120 frames a second would give 64. Windows restores the ticks when the process ends.
    private static void FineSleep()
    {
        if (_fine || !OperatingSystem.IsWindows()) return;
        _fine = true;
        _ = timeBeginPeriod(1);
    }

    [LibraryImport("winmm.dll")] private static partial uint timeBeginPeriod(uint milliseconds);
}

public partial class GpuHost
{
    private readonly FrameLimiter _limiter = new();
    private bool _vsync = true;

    /// <summary>
    /// Wait for the display's vertical blank before showing a frame. On by default. Turning it off allows tearing
    /// where the surface supports it and otherwise lets newer frames replace queued ones. Offscreen hosts ignore it.
    /// </summary>
    public bool Vsync
    {
        get => _vsync;
        set
        {
            _vsync = value;
            if (_claimed) SetGPUSwapchainVsync(_surface, value);
        }
    }

    /// <summary>
    /// The most frames a windowed host presents per second, alongside or instead of vsync. Zero, the default, does
    /// not cap. Draw waits before returning when a frame would come early.
    /// </summary>
    public double MaxFrameRate
    {
        get => _limiter.MaxFrameRate;
        set => _limiter.MaxFrameRate = value;
    }

    private void PaceFrame()
    {
        if (_window != null) _limiter.Wait();
    }
}
