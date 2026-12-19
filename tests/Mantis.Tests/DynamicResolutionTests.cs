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
        for (int i = 0; i < 1000; i++)
        {
            controller.Frame(100);
            if (i % 15 == 0) controller.Frame(400);
        }
        // A pause every 15 frames never lets a measurement finish, early or not.
        Assert.Equal(.9f, controller.Scale);
        for (int i = 0; i < 1000; i++) controller.Frame(100);
        Assert.Equal(.6f, controller.Scale, 3);
        for (int i = 0; i < 2000; i++) controller.Frame(2);
        Assert.Equal(.9f, controller.Scale, 3);
        Assert.Equal(.6f, controller.LowestUsed, 3);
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
    public void RenderSizesRoundAndKeepAPixel()
    {
        Assert.Equal((1280, 720), ResolutionSettings.Size(1280, 720, 1));
        Assert.Equal((640, 360), ResolutionSettings.Size(1280, 720, .5f));
        Assert.Equal((960, 540), ResolutionSettings.Size(1280, 720, .75f));
        Assert.Equal((1, 1), ResolutionSettings.Size(2, 1, .25f));
    }
}
