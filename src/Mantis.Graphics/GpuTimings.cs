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
    /// the first second of frames fixes the timestamp tick, "unsupported" when the device
    /// has no timestamp queries, and "unavailable" while frames are not profiled and in the browser, which
    /// does not request timestamp queries yet.
    /// </summary>
    public string GpuTimingStatus => !_gpuTimingTried || OperatingSystem.IsBrowser() ? "unavailable" : !_gpuTiming ? "unsupported"
        : _gpuStagesReady ? "timestamps" : "calibrating";

    /// <summary>The calibrated length of one GPU timestamp tick in nanoseconds, 0 before calibration.</summary>
    public double GpuTickNanoseconds => _gpuTickNs;

    private int ComputeTimingSlot => _gpuTiming && !_preparing ? (int)FrameStage.Compute : -1;

    /// <summary>The stages with a GPU time of their own: those of <see cref="LastPlan"/>, then <see cref="FrameStage.Compute"/>.</summary>
    public FrameStage[] TimedStages => [.. LastPlan.Stages, FrameStage.Compute];

    private bool Timed(FrameStage stage) => _gpuStagesReady && (int)stage < GPUTimingSlotCount &&
        (stage == FrameStage.Compute || LastPlan.Has(stage));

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
