using System.Diagnostics;
using System.Reflection;
using Mantis.Gpu;
using Xunit;

namespace Mantis.Tests;

public sealed class GpuTimingTests
{
    [Fact]
    public void OnlyCompleteSlotsFromTheSubmittedFrameHaveTimes()
    {
        int[] missing = new int[Api.GPUTimingSlotCount];
        missing[2] = 1;
        Assert.Equal((0b110, 0b010), Api.TimingMasks([1, 2, 2], missing));
        Assert.Equal((0b1000, 0b1000), Api.TimingMasks([3], missing));
        Assert.Equal((0, 0), Api.TimingMasks([], missing));
    }

    // Drive the same private callback state as a device, without creating handles or polling a GPU.
    private static readonly Type Timing = typeof(Api).GetNestedType("Timing", BindingFlags.NonPublic)!;

    [Fact]
    public void ReadyFramesKeepSubmissionOrderAndStableTies()
    {
        var timing = Activator.CreateInstance(Timing)!;
        var ready = Timing.GetMethod("Ready")!.CreateDelegate<Func<Span<int>, int>>(timing);
        var frames = (Array)Timing.GetField("Frames")!.GetValue(timing)!;
        var type = frames.GetType().GetElementType()!;
        var state = type.GetField("State")!;
        var submitted = type.GetField("SubmittedAt")!;
        int Code(string name) => (int)type.GetField(name)!.GetRawConstantValue()!;
        int mapped = Code("Mapped"), failed = Code("Failed"), pending = Code("Mapping");
        long[] times = [15, 3, 3, 0, 5, 1, 8, 0];
        Assert.Equal(frames.Length, times.Length);
        for (int i = 0; i < frames.Length; i++)
        {
            var frame = Activator.CreateInstance(type)!;
            submitted.SetValue(frame, times[i]);
            frames.SetValue(frame, i);
        }
        var indices = new int[frames.Length];
        for (int mask = 0; mask < 1 << frames.Length; mask++)
        {
            bool Included(int i) => (mask & 1 << i) != 0;
            for (int i = 0; i < frames.Length; i++)
                state.SetValue(frames.GetValue(i), !Included(i) ? pending : i % 2 == 0 ? mapped : failed);
            int count = ready(indices);
            Assert.Equal(Enumerable.Range(0, times.Length).Where(Included).OrderBy(i => times[i]), indices.Take(count));
        }
    }

    [Fact]
    public void CalibrationMatchesSlidingWindowThroughRestartsAndLongPauses()
    {
        var timing = Activator.CreateInstance(Timing)!;
        var calibrate = typeof(Api).GetMethod("Calibrate", BindingFlags.Static | BindingFlags.NonPublic)!
            .CreateDelegate<Action<long, ulong>>(timing);
        var tick = Timing.GetField("TickNanoseconds")!;
        Queue<(long Cpu, ulong Gpu)> history = new();
        long cpu = 0;
        ulong gpu = 0;
        double expected = 0;
        var random = new Random(128);
        for (int i = 0; i < 3000; i++)
        {
            cpu += i == 1500 ? 6 * Stopwatch.Frequency : Stopwatch.Frequency / random.Next(40, 220);
            gpu = i switch { 600 => 0, 1100 => gpu, 2400 => 1, _ => gpu + (uint)random.Next(10000, 50000) };
            if (history.Count > 0 && gpu <= history.Last().Gpu) history.Clear();
            history.Enqueue((cpu, gpu));
            while (history.Count > 2 && cpu - history.Peek().Cpu > 3 * Stopwatch.Frequency) history.Dequeue();
            var first = history.Peek();
            double seconds = (double)(cpu - first.Cpu) / Stopwatch.Frequency;
            if (seconds >= .5 && gpu > first.Gpu) expected = seconds * 1e9 / (gpu - first.Gpu);
            calibrate(cpu, gpu);
            Assert.Equal(expected, (double)tick.GetValue(timing)!);
        }
    }

    // Begin and end ticks of passes in submission order, attributed to slots.
    static (ulong[] Sums, ulong First) Run(ulong[] ticks, int[] slots)
    {
        var sums = new ulong[Api.GPUTimingSlotCount];
        ulong first = Api.ExclusiveTicks(ticks, slots, sums);
        return (sums, first);
    }

    [Fact]
    public void SequentialPassesKeepTheirOwnTime()
    {
        var (sums, first) = Run([100, 140, 150, 300, 300, 320], [1, 2, 2]);
        Assert.Equal(100UL, first);
        Assert.Equal(40UL, sums[1]);
        Assert.Equal(170UL, sums[2]);
    }

    [Fact]
    public void OverlappingPassesCountOnlyTimeAfterThePreviousEnd()
    {
        // A tile-based GPU starts three dependent post passes while the opaque pass still shades. Each pass
        // ends after the one before it, but begins long before that end.
        var (sums, _) = Run([1000, 5000, 1010, 5200, 1020, 5500, 1030, 5900], [3, 4, 4, 4]);
        Assert.Equal(4000UL, sums[3]);
        Assert.Equal(900UL, sums[4]);
        Assert.Equal(4900UL, sums[3] + sums[4]);
    }

    [Fact]
    public void AStageGrowsByTheOverlapAShorterPassBeforeItUncovers()
    {
        // The opaque pass starts its vertex work with the occlusion pass and shades for 500 ticks after both.
        static (ulong Own, ulong Overlap) Opaque(ulong occlusionEnd, ulong end)
        {
            var sums = new ulong[Api.GPUTimingSlotCount];
            var overlaps = new ulong[Api.GPUTimingSlotCount];
            Api.ExclusiveTicks([1000, occlusionEnd, 1000, end], [1, 2], sums, overlaps);
            Assert.Equal(0UL, overlaps[1]);
            return (sums[2], overlaps[2]);
        }
        Assert.Equal((500UL, 400UL), Opaque(1400, 1900));
        // Occlusion takes 250 ticks less, but the vertex work now ends last, so the frame ends only 100 earlier.
        Assert.Equal((650UL, 150UL), Opaque(1150, 1800));
    }

    [Fact]
    public void StaleAndMissingTimestampsAddNothing()
    {
        // The second pass kept a begin from an older frame, the third wrote nothing, the fourth ran backwards.
        ulong[] ticks = [1000, 1100, 200, 1150, 0, 0, 1300, 1250, 1300, 1400];
        int[] slots = [1, 2, 3, 4, 5];
        var (sums, _) = Run(ticks, slots);
        var overlaps = new ulong[Api.GPUTimingSlotCount];
        Api.ExclusiveTicks(ticks, slots, new ulong[Api.GPUTimingSlotCount], overlaps);
        Assert.All(overlaps, o => Assert.Equal(0UL, o));
        Assert.Equal(100UL, sums[1]);
        Assert.Equal(50UL, sums[2]);
        Assert.Equal(0UL, sums[3]);
        Assert.Equal(0UL, sums[4]);
        Assert.Equal(100UL, sums[5]);
    }

    [Fact]
    public void TimeBetweenPassesAndTheStagesAddUpToTheSpan()
    {
        // A gap of 10, a pass inside the one before it, then a gap of 25.
        ulong[] ticks = [100, 140, 150, 300, 160, 200, 325, 400];
        var (sums, first) = Run(ticks, [1, 2, 3, 4]);
        Assert.Equal(35UL, Api.IdleTicks(ticks));
        Assert.Equal(400UL - first, Api.IdleTicks(ticks) + sums[1] + sums[2] + sums[3] + sums[4]);
        Assert.Equal(0UL, Api.IdleTicks([100, 140]));
        Assert.Equal(0UL, Api.IdleTicks([]));
    }

    [Fact]
    public void AFrameMissingATimestampIsNotWhole()
    {
        ulong newest = 0;
        Assert.True(Api.AllWritten([1000, 1100, 1050, 1200], ref newest));
        // The second pass still holds the values of the buffer's last use.
        Assert.False(Api.AllWritten([2000, 2100, 1050, 1200], ref newest));
        Assert.False(Api.AllWritten([3000, 3100, 3050, 0], ref newest));
        Assert.False(Api.AllWritten([4000, 4100, 4050, 4040], ref newest));
        Assert.True(Api.AllWritten([5000, 5100, 5050, 5200], ref newest));
        Assert.Equal(5200UL, newest);
    }

    [Fact]
    public void AMissingTimestampOnlyCostsItsOwnStage()
    {
        // Values up to 900 are from the buffer's last use: the second pass wrote nothing and the fourth no end.
        ulong[] ticks = [1000, 1100, 800, 900, 1100, 1300, 1300, 850];
        var sums = new ulong[Api.GPUTimingSlotCount];
        var missing = new int[Api.GPUTimingSlotCount];
        Assert.Equal(1000UL, Api.ExclusiveTicks(ticks, [1, 1, 2, 3], sums, newest: 900, missing: missing));
        Assert.Equal([1, 0, 1], missing[1..4]);
        Assert.Equal(200UL, sums[2]);
        Assert.Equal(0UL, sums[3]);
    }
}
