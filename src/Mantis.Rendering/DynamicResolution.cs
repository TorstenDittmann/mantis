using System.Globalization;

namespace Mantis.Rendering;

/// <summary>
/// The frame budget and scale limits of dynamic resolution. The scale applies to each axis of the
/// world's render targets. The output, the HUD and menus keep the window's size. See docs/dynamic-resolution.md.
/// </summary>
/// <param name="FrameBudgetMs">
/// The time between presented frames to aim for, in milliseconds. Null keeps the scale fixed at <paramref name="MaxScale"/>.
/// </param>
/// <param name="MinScale">The lowest scale, from 0.25 to 1.</param>
/// <param name="MaxScale">The highest scale and the starting scale, from <paramref name="MinScale"/> to 1.</param>
public readonly record struct ResolutionSettings(double? FrameBudgetMs = 1000.0 / 60, float MinScale = .5f, float MaxScale = 1)
{
    /// <summary>The lowest scale a setting accepts. A quarter of each axis is a sixteenth of the pixels.</summary>
    public const float LowestScale = .25f;

    /// <summary>A 60 fps budget between half and full scale.</summary>
    public ResolutionSettings() : this(1000.0 / 60) { }

    /// <summary>Full resolution with no adaptation, as before dynamic resolution.</summary>
    public static ResolutionSettings Off => new(null, 1, 1);

    /// <summary>True when the scale follows the frame budget.</summary>
    public bool Adapts => FrameBudgetMs.HasValue && MinScale < MaxScale;

    /// <summary>Throws when a value is out of range.</summary>
    public ResolutionSettings Validate()
    {
        if (FrameBudgetMs is { } budget && !(budget is >= 1 and <= 1000))
            throw new ArgumentOutOfRangeException(nameof(FrameBudgetMs), "Expected a frame budget from 1 to 1000 ms.");
        if (!(MinScale is >= LowestScale and <= 1))
            throw new ArgumentOutOfRangeException(nameof(MinScale), $"Expected a minimum scale from {LowestScale} to 1.");
        if (!(MaxScale >= MinScale && MaxScale <= 1))
            throw new ArgumentOutOfRangeException(nameof(MaxScale), "Expected a maximum scale from the minimum to 1.");
        return this;
    }

    /// <summary>
    /// Read a budget and a scale as MANTIS_FRAME_BUDGET and MANTIS_RENDER_SCALE spell them, with
    /// <paramref name="fallback"/> for each value that is null or empty. The budget is milliseconds, such as
    /// <c>16.7</c>, or <c>off</c>. The scale is a range, such as <c>0.5-1</c>, or one value that fixes it.
    /// </summary>
    public static ResolutionSettings Parse(string? budget, string? scale, ResolutionSettings fallback)
    {
        var result = fallback;
        if (!string.IsNullOrWhiteSpace(budget))
        {
            budget = budget.Trim();
            result = result with
            {
                FrameBudgetMs = budget.Equals("off", StringComparison.OrdinalIgnoreCase) ? null
                    : double.TryParse(budget.EndsWith("ms", StringComparison.OrdinalIgnoreCase) ? budget[..^2] : budget,
                        NumberStyles.Float, CultureInfo.InvariantCulture, out var ms)
                        ? ms : throw new ArgumentException($"Expected a frame budget in milliseconds or off, not '{budget}'.")
            };
        }
        if (!string.IsNullOrWhiteSpace(scale))
        {
            var parts = scale.Split('-', StringSplitOptions.TrimEntries);
            float Value(string text) => float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)
                ? v : throw new ArgumentException($"Expected a render scale such as 0.75 or 0.5-1, not '{scale}'.");
            result = parts switch
            {
                [var one] => result with { MinScale = Value(one), MaxScale = Value(one) },
                [var low, var high] => result with { MinScale = Value(low), MaxScale = Value(high) },
                _ => throw new ArgumentException($"Expected a render scale such as 0.75 or 0.5-1, not '{scale}'.")
            };
        }
        return result.Validate();
    }

    /// <summary>The render size for an output size at a scale, at least one pixel on each axis.</summary>
    public static (int Width, int Height) Size(int width, int height, float scale) => scale >= 1 ? (width, height)
        : (Math.Max(1, (int)MathF.Round(width * scale)), Math.Max(1, (int)MathF.Round(height * scale)));
}

/// <summary>
/// Chooses the render scale from the time between presented frames. It drops quickly when frames miss the
/// budget. While they meet it, it probes back up, with larger steps after each probe that holds. A probe that
/// misses returns to the scale before it and waits twice as long before the next, so a view that is just over
/// budget does not make the image pulse.
/// </summary>
public sealed class DynamicResolution
{
    /// <summary>Scales are multiples of this step, so small changes in cost do not reallocate the targets.</summary>
    public const float Step = .05f;
    /// <summary>Frames skipped after a change, while targets are rebuilt and temporal history restarts.</summary>
    public const int SettleFrames = 10;
    /// <summary>Frames in one measurement. The decision uses their median.</summary>
    public const int WindowFrames = 30;
    /// <summary>
    /// An interval this long, or four budgets if that is longer, is a pause, such as a hidden window or a load,
    /// not a rendering cost.
    /// </summary>
    public const double PauseMs = 250;
    /// <summary>A median above the budget by this factor lowers the scale. Below it, the frames are on time.</summary>
    public const double OverBudget = 1.05;
    /// <summary>A median below this share of the budget has room for a larger step up.</summary>
    public const double Headroom = .75;
    /// <summary>On-time measurements before a probe up, and the most a missed probe can wait.</summary>
    public const int FirstPatience = 1, MaxPatience = 16;
    /// <summary>
    /// Consecutive frames that end a measurement early: over budget after a probe up, at least
    /// <see cref="FarOver"/> times the budget, or under <see cref="Headroom"/> times the budget. A probe that
    /// misses, a sudden expensive view or a return to a cheap one then costs a third of a measurement.
    /// </summary>
    public const int EarlyFrames = 10;
    public const double FarOver = 1.5;
    /// <summary>A median below this share of the one before a missed probe ends the wait for the next probe.</summary>
    public const double CheaperView = .8;
    /// <summary>The largest step of a probe up. Each probe that holds doubles the next step up to this.</summary>
    public const float MaxProbeStep = .2f;

    private readonly double[] _intervals = new double[WindowFrames];
    private int _count, _over, _farOver, _under, _settle = SettleFrames, _onTime, _patience = FirstPatience;
    private bool _probing;
    private float _before, _probeStep = Step;
    private double _beforeMedian, _missedAt;

    public DynamicResolution(ResolutionSettings settings)
    {
        Settings = settings.Validate();
        Scale = LowestUsed = settings.MaxScale;
    }

    public ResolutionSettings Settings { get; }
    /// <summary>The current scale of each axis.</summary>
    public float Scale { get; private set; }
    /// <summary>The median of the last full measurement in milliseconds, or zero before the first.</summary>
    public double MedianMs { get; private set; }
    /// <summary>Scale changes down and up since the start.</summary>
    public int Drops { get; private set; }
    public int Raises { get; private set; }
    /// <summary>Probes up that missed the budget and went back down.</summary>
    public int MissedProbes { get; private set; }
    /// <summary>The lowest scale used since the start.</summary>
    public float LowestUsed { get; private set; }

    /// <summary>Start a new measurement, for example after a pause or a resize.</summary>
    public void Restart()
    {
        _count = _over = _farOver = _under = 0;
        _settle = SettleFrames;
    }

    /// <summary>Record the time since the previous presented frame. Returns true when <see cref="Scale"/> changed.</summary>
    public bool Frame(double intervalMs)
    {
        if (Settings.FrameBudgetMs is not { } budget || !Settings.Adapts) return false;
        // A slow budget, such as on a software renderer, keeps frames up to four budgets long as frames.
        if (intervalMs > Math.Max(PauseMs, budget * 4) || intervalMs <= 0)
        {
            Restart();
            return false;
        }
        if (_settle > 0)
        {
            _settle--;
            return false;
        }
        _intervals[_count++] = intervalMs;
        _over = intervalMs > budget * OverBudget ? _over + 1 : 0;
        _farOver = intervalMs >= budget * FarOver ? _farOver + 1 : 0;
        _under = intervalMs < budget * Headroom ? _under + 1 : 0;
        bool early = _over >= EarlyFrames && (_probing || _farOver >= EarlyFrames) || _under >= EarlyFrames;
        if (_count < WindowFrames && !early) return false;
        // Early, the window holds only the frames that ended it.
        var window = _intervals.AsSpan(early ? _count - EarlyFrames : 0, early ? EarlyFrames : WindowFrames);
        window.Sort();
        double median = MedianMs = window[window.Length / 2];
        _count = _over = _farOver = _under = 0;
        bool probe = _probing;
        _probing = false;
        float scale = Scale;
        if (median > budget * OverBudget)
        {
            _onTime = 0;
            _probeStep = Step;
            if (probe)
            {
                // The last step up cost more than the budget allows. Return and wait longer before the next.
                MissedProbes++;
                _patience = Math.Min(_patience * 2, MaxPatience);
                _missedAt = _beforeMedian;
                scale = _before;
            }
            else
            {
                // Pixel cost grows with the square of the scale. Fixed costs make this an underestimate,
                // which the next measurement corrects.
                _patience = FirstPatience;
                scale = Math.Min(Floor(scale * (float)Math.Sqrt(budget / median)), scale - Step);
            }
            return Apply(scale);
        }
        if (probe) _probeStep = Math.Min(_probeStep * 2, MaxProbeStep);
        if (_patience > FirstPatience && median < _missedAt * CheaperView)
        {
            // Frames at this scale got much cheaper than when the last probe missed: the view changed.
            _patience = FirstPatience;
            _onTime = 0;
        }
        // After a missed probe, wait the patience before stepping up again. A probe that held may step again at once.
        if (!probe && ++_onTime < _patience) return false;
        _onTime = 0;
        _before = scale;
        _beforeMedian = median;
        // Without display sync, or on a faster display, the interval shows how much room is left. With it, the
        // interval hides the headroom, so step up and measure. Either way a miss returns to this scale.
        float raised = median < budget * Headroom
            ? Math.Max(Floor(scale * (float)Math.Sqrt(budget * .9 / median)), scale + _probeStep)
            : scale + _probeStep;
        if (!Apply(raised)) return false;
        _probing = true;
        return true;
    }

    private bool Apply(float scale)
    {
        scale = Math.Clamp(MathF.Round(scale / Step) * Step, Settings.MinScale, Settings.MaxScale);
        if (MathF.Abs(scale - Scale) < Step / 2) return false;
        if (scale < Scale) Drops++;
        else Raises++;
        Scale = scale;
        LowestUsed = Math.Min(LowestUsed, scale);
        Restart();
        return true;
    }

    private static float Floor(float scale) => MathF.Floor(scale / Step + 1e-4f) * Step;
}
