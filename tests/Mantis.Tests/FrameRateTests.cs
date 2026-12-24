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
        var limiter = new FrameLimiter { MaxFrameRate = 120 };
        var frames = new List<double>();
        limiter.Wait();
        for (int onTime = 0; onTime < 4;)
        {
            Assert.True(frames.Count < 1200, string.Join(' ', frames.TakeLast(60).Select(frame => frame.ToString("0.0"))));
            long start = Stopwatch.GetTimestamp();
            limiter.Wait();
            frames.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            onTime = frames[^1] is > 6 and < 11 ? onTime + 1 : 0;
        }
    }
}
