using System.Diagnostics;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    // A window that keeps missing ~55 fps steps multisampling down to the next supported count.
    // WebGPU offers 4x or none, so on current devices this turns multisampling off.
    // Only the auto preset in a window adapts. Captures, benchmarks, explicit presets and MANTIS_MSAA stay fixed.
    private const double FrameBudgetMs = 1000.0 / 55;
    private const int SettleFrames = 60, WindowFrames = 90;
    private const double PauseMs = 250;
    private readonly double[] _intervals = new double[WindowFrames];
    private int _intervalCount, _settle = SettleFrames, _sampleCap = 4, _pendingCap;
    private long _lastPresent;

    /// <summary>
    /// Whether the window lowers its multisample count when frames stay over budget. On for the auto
    /// preset in a window unless MANTIS_MSAA is set.
    /// </summary>
    public bool AdaptSamples { get; init; }

    /// <summary>The highest multisample count the host will request: 4, 2 or 1.</summary>
    public int SampleCap => _sampleCap;

    private void ApplySampleCap()
    {
        if (_pendingCap == 0) return;
        _sampleCap = _pendingCap;
        _pendingCap = 0;
        ReleaseLitColor();
    }

    private void TrackPresentedFrame()
    {
        long now = Stopwatch.GetTimestamp();
        long last = _lastPresent;
        _lastPresent = now;
        if (!_presents.Present(now))
        {
            // The first frame after frames that found no window image. Its interval includes them, so it measures
            // no rendering cost. After a pause, as when a window was minimized, both controllers measure afresh.
            if (last != 0 && Stopwatch.GetElapsedTime(last, now).TotalMilliseconds > PauseMs)
            {
                _intervalCount = 0;
                _settle = SettleFrames;
                _resolution.Restart();
            }
            return;
        }
        if (last == 0) return;
        double interval = Stopwatch.GetElapsedTime(last, now).TotalMilliseconds;
        TrackResolution(interval);
        int samples = ShownSamples;
        if (!AdaptSamples || samples <= 1 || !LastFrameLit) return;
        if (interval > PauseMs)
        {
            // A hidden window, a debugger or a load is not a rendering cost.
            _intervalCount = 0;
            _settle = SettleFrames;
            return;
        }
        if (_settle > 0)
        {
            _settle--;
            return;
        }
        _intervals[_intervalCount++] = interval;
        if (_intervalCount < WindowFrames) return;
        _intervalCount = 0;
        Array.Sort(_intervals);
        double median = _intervals[WindowFrames / 2];
        // Dynamic resolution responds first, since it recovers when the view gets cheaper. Multisampling
        // drops only once the scale has reached its minimum and frames still miss the budget.
        // A pace that pixels cannot shorten, such as a slow display, is not a reason to drop samples either.
        double budget = _resolution.Settings.Adapts
            ? _resolution.EffectiveBudgetMs * DynamicResolution.OverBudget : FrameBudgetMs;
        if (median <= budget || ResolutionCanDrop) return;
        _pendingCap = samples > 2 && GPUTextureSupportsSampleCount(_device, _panes.Count > 0 ? _panes[0]._worldFormat : _worldFormat, GPUSampleCount.SampleCount2)
            && GPUTextureSupportsSampleCount(_device, Depth, GPUSampleCount.SampleCount2) ? 2 : 1;
        _settle = SettleFrames;
        Console.Error.WriteLine(FormattableString.Invariant(
            $"Mantis native host: frames took {median:0.0} ms, so multisampling drops from {samples}x to {(_pendingCap > 1 ? $"{_pendingCap}x" : "none")}."));
    }
}
