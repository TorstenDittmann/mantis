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

    /// <summary>
    /// Apply settings spelled as <c>budget|scale</c>, such as <c>8.33|</c> or <c>16.7|0.4-1</c>, over
    /// <paramref name="fallback"/>. An empty half keeps the fallback's value, as in <see cref="Parse"/>.
    /// </summary>
    public static ResolutionSettings Layer(string? spelled, ResolutionSettings fallback)
    {
        if (string.IsNullOrWhiteSpace(spelled)) return fallback;
        var parts = spelled.Split('|');
        return Parse(parts[0], parts.Length > 1 ? parts[1] : null, fallback);
    }

    /// <summary>The render size for an output size at a scale, at least one pixel on each axis.</summary>
    public static (int Width, int Height) Size(int width, int height, float scale) => scale >= 1 ? (width, height)
        : (Math.Max(1, (int)MathF.Round(width * scale)), Math.Max(1, (int)MathF.Round(height * scale)));
}

/// <summary>
/// Chooses the render scale from the time between presented frames. It drops quickly when frames miss the
/// budget. While they meet it, it probes back up, with larger steps after each probe that holds. A probe that
/// misses returns to the scale before it and waits twice as long before the next, so a view that is just over
/// budget does not make the image pulse. When lowering the scale does not shorten the interval, something other
/// than pixels sets the pace, such as the display's refresh, the simulation tick or the CPU. The controller then
/// returns to the scale before and treats that interval as its budget until the pace changes.
/// </summary>
public sealed class DynamicResolution
{
    /// <summary>Scales are multiples of this step, so small changes in cost do not reallocate the targets.</summary>
    public const float Step = .05f;
    /// <summary>Frames skipped after a change, while targets are rebuilt and temporal history settles.</summary>
    public const int SettleFrames = 10;
    /// <summary>Frames in one measurement. The decision uses their median, or their average when late frames raise it.</summary>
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
    /// <summary>
    /// A drop that leaves the median above this share of the median before it bought nothing. The controller
    /// then tries the minimum scale, and if that does not help either, it returns and holds.
    /// </summary>
    public const double NoGain = .95;
    /// <summary>A median below this share of the observed pace means the pace got faster, so the budget applies again.</summary>
    public const double FasterPace = .9;

    private readonly double[] _intervals = new double[WindowFrames];
    private int _count, _over, _farOver, _under, _settle = SettleFrames, _onTime, _patience = FirstPatience;
    private bool _probing;
    private float _before, _probeStep = Step;
    private double _beforeMedian, _missedAt;
    // The scale before the last drop and the median that caused it, while the next measurement judges the drop.
    private float _dropFrom;
    private double _dropMedian;
    // The scale before the first drop that bought nothing, while the minimum scale is tried.
    private float? _testFrom;

    public DynamicResolution(ResolutionSettings settings)
    {
        Settings = settings.Validate();
        Scale = LowestUsed = settings.MaxScale;
    }

    public ResolutionSettings Settings { get; }
    /// <summary>The current scale of each axis.</summary>
    public float Scale { get; private set; }
    /// <summary>The interval the last full measurement found in milliseconds, or zero before the first. See <see cref="WindowFrames"/>.</summary>
    public double MedianMs { get; private set; }
    /// <summary>Scale changes down and up since the start.</summary>
    public int Drops { get; private set; }
    public int Raises { get; private set; }
    /// <summary>Probes up that missed the budget and went back down.</summary>
    public int MissedProbes { get; private set; }
    /// <summary>The lowest scale used since the start.</summary>
    public float LowestUsed { get; private set; }
    /// <summary>
    /// The interval that pixels could not shorten, such as a display refresh or the simulation tick, or null while
    /// the budget is reachable. The scale then aims for this instead of the budget.
    /// </summary>
    public double? PaceMs { get; private set; }
    /// <summary>The interval the scale aims for: the budget, or the observed pace when that is longer.</summary>
    public double EffectiveBudgetMs => Math.Max(Settings.FrameBudgetMs ?? 0, PaceMs ?? 0);
    /// <summary>Times the controller found that a lower scale did not shorten the interval and went back.</summary>
    public int PaceHolds { get; private set; }

    /// <summary>Start a new measurement and forget the observed pace, for example after a pause or a resize.</summary>
    public void Restart()
    {
        Measure();
        PaceMs = null;
        _dropMedian = 0;
        _testFrom = null;
    }

    private void Measure()
    {
        _count = _over = _farOver = _under = 0;
        _settle = SettleFrames;
    }

    /// <summary>Record the time since the previous presented frame. Returns true when <see cref="Scale"/> changed.</summary>
    public bool Frame(double intervalMs)
    {
        if (Settings.FrameBudgetMs is not { } target || !Settings.Adapts) return false;
        // A slow budget, such as on a software renderer, keeps frames up to four budgets long as frames.
        if (intervalMs > Math.Max(PauseMs, target * 4) || intervalMs <= 0)
        {
            Restart();
            return false;
        }
        if (_settle > 0)
        {
            _settle--;
            return false;
        }
        double budget = EffectiveBudgetMs;
        _intervals[_count++] = intervalMs;
        _over = intervalMs > budget * OverBudget ? _over + 1 : 0;
        _farOver = intervalMs >= budget * FarOver ? _farOver + 1 : 0;
        _under = intervalMs < budget * Headroom ? _under + 1 : 0;
        bool early = _over >= EarlyFrames && (_probing || _farOver >= EarlyFrames) || _under >= EarlyFrames;
        if (_count < WindowFrames && !early) return false;
        // Early, the window holds only the frames that ended it.
        var window = _intervals.AsSpan(early ? _count - EarlyFrames : 0, early ? EarlyFrames : WindowFrames);
        window.Sort();
        double median = MedianMs = Pace(window);
        _count = _over = _farOver = _under = 0;
        bool probe = _probing;
        _probing = false;
        float scale = Scale;
        double dropMedian = _dropMedian;
        _dropMedian = 0;
        if (PaceMs is { } pace && median < pace * FasterPace)
        {
            // The pace got faster, so pixels may matter again.
            PaceMs = null;
            budget = target;
        }
        if (median > budget * OverBudget)
        {
            _onTime = 0;
            _probeStep = Step;
            if (dropMedian > 0 && median >= dropMedian * NoGain)
            {
                // The last drop did not shorten the interval. Display sync can hide a partial gain, so try the
                // minimum scale once. If that does not help either, pixels do not set the pace: go back and hold.
                float from = _testFrom ?? _dropFrom;
                if (scale > Settings.MinScale + Step / 2)
                {
                    _testFrom = from;
                    return Drop(Settings.MinScale, median);
                }
                _testFrom = null;
                PaceMs = Math.Max(median, budget);
                PaceHolds++;
                _patience = FirstPatience;
                return Apply(from);
            }
            _testFrom = null;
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
                return Drop(Math.Min(Floor(scale * (float)Math.Sqrt(budget / median)), scale - Step), median);
            }
            return Apply(scale);
        }
        _testFrom = null;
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

    // With display sync a frame that is late takes two refreshes, and the median hides those until they are half of
    // all frames. The average tells of them. The two slowest frames of a full window are left out as hitches.
    private static double Pace(ReadOnlySpan<double> sorted)
    {
        double median = sorted[sorted.Length / 2];
        if (sorted.Length < WindowFrames) return median;
        double sum = 0;
        foreach (double interval in sorted[..^2]) sum += interval;
        return Math.Max(median, sum / (sorted.Length - 2));
    }

    // Lower the scale and judge the drop by the next measurement.
    private bool Drop(float scale, double median)
    {
        float from = Scale;
        if (!Apply(scale)) return false;
        _dropFrom = from;
        _dropMedian = median;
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
        Measure();
        return true;
    }

    private static float Floor(float scale) => MathF.Floor(scale / Step + 1e-4f) * Step;
}
