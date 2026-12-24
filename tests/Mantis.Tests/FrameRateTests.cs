using System.Diagnostics;
using Mantis.Graphics;
using Xunit;

namespace Mantis.Tests;

// The other tests would take the processor away from the one that is timed.
[CollectionDefinition(nameof(FrameRateTests), DisableParallelization = true)]
public class FrameRateTestsAlone;

[Collection(nameof(FrameRateTests))]
public class FrameRateTests
{
    [Fact]
    public void FrameLimiterHoldsAHighRate()
    {
        // Windows wakes a sleeping thread every 15.6 ms unless a program asks for more, which is 64 frames a second. Frames
        // then take about 15.6 ms and 1 ms in turn, and never 8.3 ms four times in a row. A busy computer holds up single
        // frames and shortens the ones after them, so wait for four on time.
        // A hosted Mac can be so busy that no sleep ends on time for 20 seconds. The limiter is only to blame when plain
        // sleeps manage four in a row again and again meanwhile. On Windows those are late for the reason tested here.
        var limiter = new FrameLimiter { MaxFrameRate = 120 };
        var frames = new List<double>();
        int sleepsOnTime = 0;
        limiter.Wait();
        for (int onTime = 0; onTime < 4 && frames.Count < 1200;)
        {
            Assert.True(sleepsOnTime < 12, $"Sleeps end on time, but frames do not: {Last()}");
            frames.Add(Time(limiter.Wait));
            onTime = frames[^1] is > 6 and < 11 ? onTime + 1 : 0;
            if (onTime > 0 || frames.Count % 8 != 0) continue;
            int sleeps = 0;
            for (; sleeps < 4 && Time(() => Thread.Sleep(7)) < 11;) sleeps++;
            if (sleeps == 4) sleepsOnTime++;
            limiter.Wait();
        }
        Assert.True(frames.Count < 1200 || !OperatingSystem.IsWindows(), Last());

        string Last() => string.Join(' ', frames.TakeLast(60).Select(frame => frame.ToString("0.0")));

        static double Time(Action wait)
        {
            long start = Stopwatch.GetTimestamp();
            wait();
            return Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
    }
}
