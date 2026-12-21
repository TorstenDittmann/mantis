using System.Diagnostics;
using Mantis.Graphics;
using Xunit;

namespace Mantis.Tests;

public sealed class PresentTrackerTests
{
    static long At(double ms) => 1_000_000 + (long)(ms * Stopwatch.Frequency / 1000);

    [Fact]
    public void FramesThatPresentAreSamplesAndNeedNoWait()
    {
        var tracker = new PresentTracker();
        Assert.True(tracker.Present(At(0)));
        Assert.True(tracker.Present(At(16)));
        Assert.False(tracker.Lost);
        Assert.Equal(TimeSpan.Zero, tracker.RetryDelay(At(16)));
        Assert.Equal(2, tracker.Presented);
        Assert.Equal(0, tracker.Missed);
    }

    [Fact]
    public void ProbesBackOffToTheLimitWhileTheSurfaceStaysLost()
    {
        var tracker = new PresentTracker();
        tracker.Present(At(0));
        // The frame that found no image was drawn. The probes after it were not.
        tracker.Miss(At(10), skipped: false);
        Assert.True(tracker.Lost);
        Assert.Equal(PresentTracker.FirstRetryMs, tracker.RetryDelay(At(10)).TotalMilliseconds, 3);
        Assert.Equal(PresentTracker.FirstRetryMs - 6, tracker.RetryDelay(At(16)).TotalMilliseconds, 3);
        double now = 10, expected = PresentTracker.FirstRetryMs;
        for (int i = 0; i < 8; i++)
        {
            now += expected;
            Assert.Equal(TimeSpan.Zero, tracker.RetryDelay(At(now)));
            tracker.Miss(At(now), skipped: true);
            expected = Math.Min(expected * 2, PresentTracker.MaxRetryMs);
            Assert.Equal(expected, tracker.RetryDelay(At(now)).TotalMilliseconds, 3);
        }
        Assert.Equal(PresentTracker.MaxRetryMs, tracker.RetryDelay(At(now)).TotalMilliseconds, 3);
        Assert.Equal(9, tracker.Missed);
        Assert.Equal(8, tracker.Skipped);
    }

    [Fact]
    public void TheFrameThatEndsALossIsNoSampleAndReportsTheRestore()
    {
        var tracker = new PresentTracker();
        tracker.Present(At(0));
        tracker.Miss(At(16), skipped: false);
        tracker.Miss(At(40), skipped: true);
        Assert.False(tracker.Present(At(65)));
        Assert.False(tracker.Lost);
        Assert.Equal(1, tracker.Restores);
        Assert.Equal(25, tracker.LastRestoreMs!.Value, 3);
        Assert.Equal(TimeSpan.Zero, tracker.RetryDelay(At(65)));
        // The next interval is an ordinary sample again, and a new loss starts from the first wait.
        Assert.True(tracker.Present(At(81)));
        tracker.Miss(At(90), skipped: false);
        Assert.Equal(PresentTracker.FirstRetryMs, tracker.RetryDelay(At(90)).TotalMilliseconds, 3);
        Assert.False(tracker.Present(At(200)));
        Assert.Equal(110, tracker.LastRestoreMs!.Value, 3);
        Assert.Equal(110, tracker.MaxRestoreMs, 3);
        Assert.Equal(2, tracker.Restores);
    }

    [Fact]
    public void TheLongestWaitKeepsAHiddenGameLoopWithinItsCatchUp()
    {
        // LoopHost runs at most eight ticks per frame by default. A probe interval under eight 60 Hz ticks drops none.
        Assert.True(PresentTracker.MaxRetryMs < 8 * 1000.0 / 60);
    }
}
