using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    // GPU time per frame stage from timestamp queries around every render pass, when profiling
    // frames on a device that offers them. Results arrive a few frames late. See Api.Timing.cs.
    private bool _gpuTimingTried, _gpuTiming, _gpuStagesReady;
    private readonly double[] _gpuStageMs = new double[GPUTimingSlotCount];
    private readonly double[] _gpuOverlapMs = new double[GPUTimingSlotCount];
    private double _gpuTickNs, _gpuBetweenMs = double.NaN;

    /// <summary>
    /// How per-pass GPU times are measured: "timestamps" once results arrive, "calibrating" while
    /// the first second of frames fixes the timestamp tick, "pending" in the browser until the first
    /// results arrive, because its ticks need no calibration, "unsupported" when the device or browser
    /// has no timestamp queries, and "unavailable" while frames are not profiled.
    /// </summary>
    public string GpuTimingStatus => !_gpuTimingTried ? "unavailable" : !_gpuTiming ? "unsupported"
        : _gpuStagesReady ? "timestamps" : OperatingSystem.IsBrowser() ? "pending" : "calibrating";

    /// <summary>Why there are no GPU times, or null once they arrive.</summary>
    public string? GpuTimingReason => GpuTimingStatus switch
    {
        "timestamps" => null,
        "pending" => "No timestamps have arrived yet. Draw more frames.",
        "calibrating" => "Timestamps have not arrived and calibrated yet. Draw more frames.",
        "unsupported" => OperatingSystem.IsBrowser() ? "This browser or its adapter has no timestamp queries."
            : "This device has no timestamp queries.",
        _ => "This host has not profiled a frame."
    };

    /// <summary>Frames whose timestamps have arrived, including those that lacked some. See <see cref="GpuStageLoss"/>.</summary>
    public long GpuTimedFrames => _gpuTiming ? GetGPUTimedFrames(_device) : 0;

    /// <summary>The calibrated length of one GPU timestamp tick in nanoseconds, 0 before calibration.</summary>
    public double GpuTickNanoseconds => _gpuTickNs;

    private int ComputeTimingSlot => _gpuTiming && !_preparing ? (int)FrameStage.Compute : -1;

    /// <summary>Trace frame that submitted the latest calibrated result, independent of the current draw.</summary>
    public long? GpuSourceFrame => _gpuStagesReady && _gpuSource >= 0 ? _gpuSource : null;
    private long _gpuSource = -1;
    private long _gpuSourceTick;
    private int _gpuSubmitted, _gpuPlanned;

    /// <summary>Tick reported by the host for the source frame.</summary>
    public long? GpuSourceTick => GpuSourceFrame.HasValue ? _gpuSourceTick : null;
    /// <summary>Render plan of the source frame, indexed by FrameStage.</summary>
    public int GpuPlanMask => _gpuStagesReady ? _gpuPlanned : 0;

    /// <summary>Submitted query slots, including incomplete stages, indexed by FrameStage.</summary>
    public int GpuStageMask => _gpuStagesReady ? _gpuSubmitted : 0;

    private static readonly FrameStage[] AllStages = Enum.GetValues<FrameStage>();

    /// <summary>Stages from the delayed result plus the current plan and compute for compatibility.</summary>
    public FrameStage[] TimedStages => [.. LastPlan.Stages, FrameStage.Compute,
        .. AllStages.Where(s => s != FrameStage.Compute && Timed(s) && !LastPlan.Has(s))];

    private bool Timed(FrameStage stage) => (uint)stage < GPUTimingSlotCount && (GpuStageMask & (1 << (int)stage)) != 0;

    /// <summary>GPU milliseconds of a stage's passes in a recent frame, or null when not measured.</summary>
    public double? GpuStageMs(FrameStage stage) =>
        Timed(stage) && !double.IsNaN(_gpuStageMs[(int)stage])
            ? _gpuStageMs[(int)stage] : null;

    /// <summary>
    /// GPU milliseconds a stage's render passes ran while earlier passes had not ended, or null when not measured.
    /// <see cref="GpuStageMs"/> leaves them out. A tile-based GPU runs a pass's vertex work then, so shortening the
    /// passes before it moves this time into the stage instead of saving it.
    /// </summary>
    public double? GpuOverlapMs(FrameStage stage) =>
        Timed(stage) && !double.IsNaN(_gpuOverlapMs[(int)stage])
            ? _gpuOverlapMs[(int)stage] : null;

    /// <summary>
    /// GPU milliseconds between the first and the last timed pass of a recent frame in which none ran, or null when not
    /// measured. Copies outside passes, barriers and waits run there. The stages and this time add up to the frame's GPU span.
    /// </summary>
    public double? GpuBetweenPassesMs => _gpuStagesReady && !double.IsNaN(_gpuBetweenMs) ? _gpuBetweenMs : null;

    /// <summary>
    /// Share of the timed frames, from 0 to 1, in which the GPU left out a timestamp of a stage's passes, as Metal sometimes
    /// does. <see cref="GpuStageMs"/> leaves the stage out of those frames. At 1 it is null.
    /// </summary>
    public double GpuStageLoss(FrameStage stage) =>
        _gpuStagesReady && (int)stage < GPUTimingSlotCount ? GetGPUTimingLoss(_device, (int)stage) : 0;
}
