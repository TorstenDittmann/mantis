using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class DynamicResolutionTests
{
    private const double Refresh = 1000.0 / 60;

    // A camera crosses an expensive view twice. The cheap view costs 10 ms at full scale and the expensive one
    // 32 ms, both with 3 ms that do not depend on the pixel count. Display sync rounds each frame up to a refresh.
    private static readonly (string View, int Frames, double FullMs)[] Route =
    [
        ("cheap", 180, 10), ("expensive", 240, 32), ("cheap", 300, 10), ("expensive", 240, 32), ("cheap", 300, 10)
    ];

    private static double Cost(double fullMs, float scale) => 3 + (fullMs - 3) * scale * scale;

    private static List<(string View, float Scale, double Interval)> Cross(DynamicResolution controller, bool vsync)
    {
        var frames = new List<(string, float, double)>();
        foreach (var (view, count, full) in Route)
            for (int i = 0; i < count; i++)
            {
                double cost = Cost(full, controller.Scale);
                double interval = vsync ? Math.Ceiling(cost / Refresh - 1e-9) * Refresh : cost;
                frames.Add((view, controller.Scale, interval));
                controller.Frame(interval);
            }
        return frames;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CrossingAnExpensiveViewTwiceDropsMeetsTheBudgetAndRecovers(bool vsync)
    {
        var controller = new DynamicResolution(new ResolutionSettings(Refresh, .5f, 1));
        var frames = Cross(controller, vsync);
        int start = 0;
        var segments = Route.Select(r => { var s = frames.Skip(start).Take(r.Frames).ToArray(); start += r.Frames; return s; }).ToArray();

        // The cheap view starts and stays at full scale.
        Assert.All(segments[0], f => Assert.Equal(1f, f.Scale));
        foreach (int expensive in new[] { 1, 3 })
        {
            var segment = segments[expensive];
            // Response: a view far over budget drops the scale within one settle period and a third of a measurement.
            int response = Array.FindIndex(segment, f => f.Scale < 1);
            Assert.InRange(response, 1, DynamicResolution.SettleFrames + DynamicResolution.EarlyFrames);
            // After it settles, the view meets the budget for at least 80 % of its frames at a stable scale.
            var settled = segment[(segment.Length / 2)..];
            Assert.True(settled.Count(f => f.Interval <= Refresh * DynamicResolution.OverBudget) >= settled.Length * .8,
                string.Join(",", settled.Select(f => f.Scale)));
            Assert.True(settled.Select(f => f.Scale).Distinct().Count() <= 3, string.Join(",", settled.Select(f => f.Scale)));
            // 32 ms at full scale fits 16.7 ms only below about 0.7.
            Assert.InRange(settled.Min(f => f.Scale), .5f, .7f);

            // Recovery: back at full scale within 2.5 s of returning to the cheap view.
            var after = segments[expensive + 1];
            int recovered = Array.FindIndex(after, f => f.Scale == 1);
            Assert.InRange(recovered, 0, 150);
            Assert.All(after[recovered..], f => Assert.Equal(1f, f.Scale));
        }
        // Each crossing needs only a few steps down and up.
        Assert.InRange(controller.Drops, 2, 8);
        Assert.InRange(controller.Raises, 2, 24);
        Assert.Equal(.5f, controller.Settings.MinScale);
    }

    [Theory]
    [InlineData(12, true)]
    [InlineData(2, false)]
    public void LateFramesUnderDisplaySyncLowerTheScaleBeforeTheyAreHalf(int late, bool drops)
    {
        var controller = new DynamicResolution(new ResolutionSettings(Refresh, .5f, 1));
        // Spread out, so that no run of late frames ends a measurement early.
        for (int i = 0; i < DynamicResolution.SettleFrames + 2 * DynamicResolution.WindowFrames; i++)
            controller.Frame(i * late / DynamicResolution.WindowFrames != (i + 1) * late / DynamicResolution.WindowFrames
                ? 2 * Refresh : Refresh);
        Assert.Equal(drops, controller.Drops > 0);
        if (!drops) Assert.Equal(1f, controller.Scale);
    }

    [Fact]
    public void AMissedProbeWaitsLongerBeforeTheNext()
    {
        // 18 ms at full scale and 16 ms at 0.95: the probe to full scale always misses at 60 Hz.
        var controller = new DynamicResolution(new ResolutionSettings(Refresh, .5f, 1));
        var scales = new List<float>();
        for (int i = 0; i < 60 * 40; i++)
        {
            double cost = controller.Scale >= 1 ? 18 : 16;
            controller.Frame(Math.Ceiling(cost / Refresh) * Refresh);
            scales.Add(controller.Scale);
        }
        // The wait doubles after each miss, so the misses thin out and most of the 40 s stay below full scale.
        Assert.InRange(controller.MissedProbes, 3, 8);
        Assert.True(scales.Count(s => s < 1) > scales.Count * .8);
        Assert.True(controller.Raises <= 14, controller.Raises.ToString());
    }

    [Fact]
    public void PausesRestartTheMeasurementAndTheLimitsHold()
    {
        var controller = new DynamicResolution(new ResolutionSettings(Refresh, .6f, .9f));
        Assert.Equal(.9f, controller.Scale);
        // 100 ms at 0.9 scale, all of it pixels.
        double Slow() => 100 * controller.Scale * controller.Scale / (.9 * .9);
        for (int i = 0; i < 1000; i++)
        {
            controller.Frame(Slow());
            if (i % 15 == 0) controller.Frame(400);
        }
        // A pause every 15 frames never lets a measurement finish, early or not.
        Assert.Equal(.9f, controller.Scale);
        for (int i = 0; i < 1000; i++) controller.Frame(Slow());
        Assert.Equal(.6f, controller.Scale, 3);
        for (int i = 0; i < 2000; i++) controller.Frame(2);
        Assert.Equal(.9f, controller.Scale, 3);
        Assert.Equal(.6f, controller.LowestUsed, 3);
    }

    // How long a frame waits for: the GPU's work for the pixels, the CPU, the simulation tick and the display.
    public sealed record Pacing(double GpuMs, double CpuMs = 2, double TickMs = 0, double RefreshHz = 0)
    {
        public double Interval(float scale)
        {
            double work = Math.Max(Math.Max(1 + (GpuMs - 1) * scale * scale, CpuMs), TickMs);
            if (RefreshHz <= 0) return work;
            double refresh = 1000 / RefreshHz;
            return Math.Ceiling(work / refresh - 1e-9) * refresh;
        }
    }

    private static (List<float> Scales, List<double> Intervals) Run(DynamicResolution controller, Func<int, Pacing> pacing, int frames)
    {
        var scales = new List<float>();
        var intervals = new List<double>();
        for (int i = 0; i < frames; i++)
        {
            double interval = pacing(i).Interval(controller.Scale);
            intervals.Add(interval);
            scales.Add(controller.Scale);
            controller.Frame(interval);
        }
        return (scales, intervals);
    }

    private static double P95(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        return sorted[(int)Math.Ceiling(sorted.Length * .95) - 1];
    }

    public static TheoryData<string, Pacing> PaceLimited => new()
    {
        // A 120 fps budget on a 60 Hz display with light GPU work: the refresh sets the pace.
        { "refresh 60 Hz", new Pacing(4, RefreshHz: 60) },
        // A game that draws only when the 60 Hz simulation ticks, on a 144 Hz display.
        { "tick 60 Hz on 144 Hz", new Pacing(4, TickMs: 1000.0 / 60, RefreshHz: 144) },
        // A CPU that needs 14 ms a frame, with the GPU at 5 ms, and no display sync.
        { "CPU 14 ms", new Pacing(5, CpuMs: 14) },
        // The same CPU on a 120 Hz display.
        { "CPU 14 ms on 120 Hz", new Pacing(5, CpuMs: 14, RefreshHz: 120) },
    };

    [Theory]
    [MemberData(nameof(PaceLimited))]
    public void APaceThatPixelsCannotShortenKeepsFullScale(string name, Pacing pacing)
    {
        var controller = new DynamicResolution(new ResolutionSettings(1000.0 / 120, .5f, 1));
        var (scales, intervals) = Run(controller, _ => pacing, 240 * 10);
        // A drop and a try at the minimum show that pixels are not the cost. The scale returns within a second and holds.
        int returned = scales.FindIndex(60, s => s == 1);
        Assert.InRange(returned, 0, 120);
        Assert.All(scales[returned..], s => Assert.Equal(1f, s));
        Assert.Equal(1, controller.PaceHolds);
        Assert.InRange(controller.Drops, 1, 2);
        Assert.NotNull(controller.PaceMs);
        Assert.Equal(controller.PaceMs!.Value, controller.EffectiveBudgetMs);
        // The pace is the same with fewer pixels.
        Assert.Equal(P95(intervals[..60]), P95(intervals[returned..]), 1);
        _ = name;
    }

    [Theory]
    [InlineData(60)]
    [InlineData(120)]
    [InlineData(144)]
    public void ADisplayFasterThanTheBudgetDoesNotLowerTheScale(double hz)
    {
        // Light work on a display at or above a 60 fps budget never moves the scale.
        var controller = new DynamicResolution(new ResolutionSettings(1000.0 / 60, .5f, 1));
        var (scales, _) = Run(controller, _ => new Pacing(6, RefreshHz: hz), 2400);
        Assert.All(scales, s => Assert.Equal(1f, s));
        Assert.Equal(0, controller.Drops);
        Assert.Null(controller.PaceMs);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(60)]
    [InlineData(120)]
    [InlineData(144)]
    public void GpuOverloadStillLowersTheScaleAndRecovers(double hz)
    {
        // 26 ms of GPU work at full scale against a 60 fps budget, then a cheap 6 ms view.
        var controller = new DynamicResolution(new ResolutionSettings(1000.0 / 60, .5f, 1));
        var (scales, intervals) = Run(controller, i => new Pacing(i < 1200 ? 26 : 6, RefreshHz: hz), 2400);
        Assert.Null(controller.PaceMs);
        Assert.Equal(0, controller.PaceHolds);


        var settled = intervals[600..1200];
        Assert.True(settled.Count(f => f <= 1000.0 / 60 * DynamicResolution.OverBudget) >= settled.Count * .8, $"p95 {P95(settled):0.0} ms");
        Assert.InRange(scales[600..1200].Min(), .5f, .8f);
        // Display sync hides the headroom, so after missed probes recovery can take the longest patience.
        int recovered = scales.FindIndex(1200, s => s == 1);
        Assert.InRange(recovered, 1200, hz > 0 ? 1800 : 1350);
        Assert.All(scales[recovered..], s => Assert.Equal(1f, s));
    }

    [Fact]
    public void GpuCostAboveTheHeldPaceLowersTheScaleAgain()
    {
        // The refresh holds the pace at 16.7 ms against a 120 fps budget. Then the view costs 30 ms of GPU work:
        // the scale drops to bring frames back to the refresh, and returns when the view gets cheap.
        var controller = new DynamicResolution(new ResolutionSettings(1000.0 / 120, .5f, 1));
        var (scales, intervals) = Run(controller, i => new Pacing(i is >= 600 and < 1500 ? 30 : 4, RefreshHz: 60), 2400);
        Assert.Equal(1f, scales[590]);
        var heavy = intervals[1000..1500];
        Assert.True(heavy.Count(f => f <= 1000.0 / 60 + .01) >= heavy.Count * .8, $"p95 {P95(heavy):0.0} ms");
        Assert.True(scales[1000..1500].Max() < 1);
        int recovered = scales.FindIndex(1500, s => s == 1);
        Assert.InRange(recovered, 1500, 2100);
        Assert.All(scales[recovered..], s => Assert.Equal(1f, s));
    }

    [Fact]
    public void PausesAndResizesForgetThePace()
    {
        var controller = new DynamicResolution(new ResolutionSettings(1000.0 / 120, .5f, 1));
        Run(controller, _ => new Pacing(4, RefreshHz: 60), 600);
        Assert.NotNull(controller.PaceMs);
        controller.Frame(1000);

        Run(controller, _ => new Pacing(4, RefreshHz: 60), 600);
        Assert.NotNull(controller.PaceMs);
        controller.Restart();

        Assert.Equal(1f, controller.Scale);
        // On a 120 Hz display after the move, the budget is met without a pace.
        var (scales, _) = Run(controller, _ => new Pacing(4, RefreshHz: 120), 1200);
        Assert.All(scales, s => Assert.Equal(1f, s));
        Assert.Equal(2, controller.PaceHolds);
    }

    [Fact]
    public void ALongBudgetCountsLongFramesAsFrames()
    {
        // A software renderer with a 260 ms budget draws its expensive view in 400 ms. That is a slow frame, not a pause.
        var controller = new DynamicResolution(new ResolutionSettings(260, .5f, 1));
        int frames = 0;
        while (controller.Scale == 1 && frames < 100)
        {
            controller.Frame(400);
            frames++;
        }
        Assert.InRange(frames, 1, DynamicResolution.SettleFrames + DynamicResolution.EarlyFrames);
        Assert.True(controller.Scale < 1);
    }

    [Fact]
    public void FixedSettingsNeverChangeTheScale()
    {
        foreach (var settings in new[] { ResolutionSettings.Off, new ResolutionSettings(null, .5f, 1), new ResolutionSettings(10, .75f, .75f) })
        {
            var controller = new DynamicResolution(settings);
            for (int i = 0; i < 500; i++) Assert.False(controller.Frame(200));
            Assert.Equal(settings.MaxScale, controller.Scale);
            Assert.False(settings.Adapts);
        }
    }

    [Fact]
    public void ParsesTheEnvironmentAndPageSpelling()
    {
        var fallback = new ResolutionSettings();
        Assert.Equal(fallback, ResolutionSettings.Parse(null, "", fallback));
        Assert.Equal(new ResolutionSettings(33.3, .5f, 1), ResolutionSettings.Parse("33.3", null, fallback));
        Assert.Equal(new ResolutionSettings(8, .5f, 1), ResolutionSettings.Parse("8ms", null, fallback));
        Assert.Equal(new ResolutionSettings(null, .5f, 1), ResolutionSettings.Parse("off", null, fallback));
        Assert.Equal(new ResolutionSettings(fallback.FrameBudgetMs, .6f, .8f), ResolutionSettings.Parse(null, "0.6-0.8", fallback));
        var fixedScale = ResolutionSettings.Parse(null, "0.75", fallback);
        Assert.Equal((.75f, .75f), (fixedScale.MinScale, fixedScale.MaxScale));
        Assert.False(fixedScale.Adapts);
        Assert.Throws<ArgumentException>(() => ResolutionSettings.Parse("fast", null, fallback));
        Assert.Throws<ArgumentException>(() => ResolutionSettings.Parse(null, "half", fallback));
        Assert.Throws<ArgumentOutOfRangeException>(() => ResolutionSettings.Parse(null, "0.1-1", fallback));
        Assert.Throws<ArgumentOutOfRangeException>(() => ResolutionSettings.Parse(null, "0.9-0.5", fallback));
        Assert.Throws<ArgumentOutOfRangeException>(() => ResolutionSettings.Parse("0", null, fallback));
    }

    [Fact]
    public void PageSettingsLayerOverTheFilmDefaultsHalfByHalf()
    {
        // A hardware film at automatic quality draws with the cinematic preset, which keeps full scale by itself.
        var host = ResolutionSettings.Off;
        const string film = "16.7|0.4-1", softwareFilm = "off|";
        ResolutionSettings Page(string page, string filmDefault = film) =>
            ResolutionSettings.Layer(page, ResolutionSettings.Layer(filmDefault, host));

        // No query: the film's 60 fps budget and 0.4-1 range.
        Assert.Equal(new ResolutionSettings(16.7, .4f, 1), Page(""));
        // A budget alone keeps the film's range, so it still adapts.
        var budgetOnly = Page("8.33|");
        Assert.Equal(new ResolutionSettings(8.33, .4f, 1), budgetOnly);
        Assert.True(budgetOnly.Adapts);
        // Explicit values win over the film's.
        Assert.Equal(new ResolutionSettings(8.33, .5f, .9f), Page("8.33|0.5-0.9"));
        var fixedScale = Page("|0.75");
        Assert.Equal(new ResolutionSettings(16.7, .75f, .75f), fixedScale);
        Assert.False(fixedScale.Adapts);
        var off = Page("off|");
        Assert.Null(off.FrameBudgetMs);
        Assert.False(off.Adapts);
        // A software film keeps full scale unless the page asks for a budget and a range.
        Assert.False(Page("", softwareFilm).Adapts);
        Assert.Equal(new ResolutionSettings(8.33, .5f, 1), Page("8.33|0.5-1", softwareFilm));
        // Pages that are not films, and paused or captured films, keep the host's settings under the page's.
        Assert.Equal(host, Page("", ""));
        Assert.Equal(new ResolutionSettings(null, .75f, .75f), Page("|0.75", ""));
    }

    [Fact]
    public void RenderSizesRoundAndKeepAPixel()
    {
        Assert.Equal((1280, 720), ResolutionSettings.Size(1280, 720, 1));
        Assert.Equal((640, 360), ResolutionSettings.Size(1280, 720, .5f));
        Assert.Equal((960, 540), ResolutionSettings.Size(1280, 720, .75f));
        Assert.Equal((1, 1), ResolutionSettings.Size(2, 1, .25f));
    }
}
