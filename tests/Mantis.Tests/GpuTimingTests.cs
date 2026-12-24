using Mantis.Gpu;
using Xunit;

namespace Mantis.Tests;

public sealed class GpuTimingTests
{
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
