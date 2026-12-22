using System.Diagnostics;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    // A window that had no image skips the world until the surface gives one again. See PresentTracker.
    private readonly PresentTracker _presents = new();
    // The command buffer and image of a probe that found one. The frame records into it and presents to it.
    private nint _probeCommands, _probeScreen;
    private uint _probeWidth, _probeHeight;
    private long _submissions, _visibleDrawCalls, _hiddenDrawCalls;
    private GPUSwapchainStub _surfaceStub;

    /// <summary>Counts of a windowed host's frames by whether they reached the window. Offscreen hosts report zeroes.</summary>
    /// <param name="Presented">Frames shown in the window.</param>
    /// <param name="Missed">Frames and probes that found no image, because the window was minimized, covered or busy.</param>
    /// <param name="Skipped">Of those, frames whose world was neither drawn nor submitted.</param>
    /// <param name="Submissions">Command buffers submitted for frames.</param>
    /// <param name="VisibleDrawCalls">Draw calls submitted in frames that reached the window.</param>
    /// <param name="HiddenDrawCalls">
    /// Draw calls submitted in frames that did not: the frame that found the window gone, and captures taken while hidden.
    /// </param>
    /// <param name="Restores">Times the window showed frames again after a loss.</param>
    /// <param name="LastRestoreMs">For the last restore, milliseconds from the last probe without an image to the frame shown.</param>
    /// <param name="MaxRestoreMs">The longest of those.</param>
    public readonly record struct PresentStats(long Presented, long Missed, long Skipped, long Submissions,
        long VisibleDrawCalls, long HiddenDrawCalls, long Restores, double? LastRestoreMs, double MaxRestoreMs);

    public PresentStats Presentation => new(_presents.Presented, _presents.Missed, _presents.Skipped, _submissions,
        _visibleDrawCalls, _hiddenDrawCalls, _presents.Restores, _presents.LastRestoreMs, _presents.MaxRestoreMs);

    /// <summary>True from a frame that found no image in the window until one is shown again.</summary>
    public bool DrawableLost => _presents.Lost;

    /// <summary>
    /// Make the window report no image, for tests: a zero-sized drawable, a timeout or occlusion. None restores it.
    /// Offscreen hosts ignore it.
    /// </summary>
    public GPUSwapchainStub SurfaceStub
    {
        get => _surfaceStub;
        set
        {
            _surfaceStub = value;
            if (_claimed) SetGPUSwapchainStub(_surface, value);
        }
    }

    // Frames that write pixels, motion or counts somewhere run in full even without a window image.
    private bool ExplicitCapture(string? pngPath) =>
        pngPath is not null || KeepPixels || CaptureMotion || DebugMotion || CaptureResidentCounts;

    /// <summary>
    /// While the window has no image, wait out the retry delay and ask the surface again before drawing anything.
    /// Returns false when there is still none, so the frame draws nothing. On success the frame uses the probe's
    /// command buffer and image.
    /// </summary>
    private bool ProbeDrawable()
    {
        // A browser page cannot block. Its animation frames stop while the tab is hidden anyway.
        if (!OperatingSystem.IsBrowser() && _presents.RetryDelay(Stopwatch.GetTimestamp()) is { Ticks: > 0 } delay)
        {
            _trace.Enter(FramePhase.Pace);
            Thread.Sleep(delay);
        }
        _trace.Enter(FramePhase.Acquire);
        nint commands = Require(AcquireGPUCommandBuffer(_device));
        nint screen;
        uint width, height;
        try { Check(WaitAndAcquireGPUSwapchainTexture(commands, _surface, out screen, out width, out height)); }
        catch
        {
            CancelGPUCommandBuffer(commands);
            throw;
        }
        if (screen == 0)
        {
            CancelGPUCommandBuffer(commands);
            _presents.Miss(Stopwatch.GetTimestamp(), skipped: true);
            return false;
        }
        _trace.Enter(FramePhase.Prepare);
        (_probeCommands, _probeScreen, _probeWidth, _probeHeight) = (commands, screen, width, height);
        return true;
    }

    // The probe's command buffer for this frame, or a new one.
    private nint FrameCommands()
    {
        nint commands = _probeCommands;
        _probeCommands = 0;
        return commands != 0 ? commands : Require(AcquireGPUCommandBuffer(_device));
    }

    // A probe whose frame did not take its command buffer, because the frame failed before recording.
    private void CancelProbe()
    {
        if (_probeCommands != 0) CancelGPUCommandBuffer(_probeCommands);
        _probeCommands = _probeScreen = 0;
    }

    private void CountSubmission(bool shown)
    {
        _submissions++;
        if (shown) _visibleDrawCalls += DrawCalls;
        else _hiddenDrawCalls += DrawCalls;
    }
}
