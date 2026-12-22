using Mantis.Graphics;
using Xunit;

namespace Mantis.Tests;

public class ResidentRangeTests
{
    [Fact]
    public void GivenRangesMergeAndServeTheNextPage()
    {
        var ranges = new GpuHost.Ranges();
        int a = ranges.Take(10), b = ranges.Take(20), c = ranges.Take(30), d = ranges.Take(5);
        Assert.Equal((0, 10, 30, 60, 65), (a, b, c, d, ranges.End));

        // Two neighbours returned in either order make one hole that fits both.
        ranges.Give(c, 30);
        ranges.Give(b, 20);
        Assert.Equal(10, ranges.Take(50));
        ranges.Give(10, 50);
        Assert.Equal(10, ranges.Take(8));
        Assert.Equal(18, ranges.Take(42));
        Assert.Equal(65, ranges.End);
    }

    [Fact]
    public void ReturningTheTailShrinksTheEnd()
    {
        var ranges = new GpuHost.Ranges();
        int a = ranges.Take(10), b = ranges.Take(20), c = ranges.Take(30);
        ranges.Give(b, 20);
        ranges.Give(c, 30);
        Assert.Equal(10, ranges.End);
        ranges.Give(a, 10);
        Assert.Equal(0, ranges.End);
        Assert.Equal(0, ranges.Take(4));
    }

    [Fact]
    public void PagesNeverOverlap()
    {
        var random = new Random(7);
        var ranges = new GpuHost.Ranges();
        List<(int Start, int Count)> held = [];
        for (int step = 0; step < 4000; step++)
        {
            if (held.Count > 0 && random.Next(100) < 48)
            {
                int i = random.Next(held.Count);
                ranges.Give(held[i].Start, held[i].Count);
                held.RemoveAt(i);
            }
            else
            {
                int count = random.Next(1, 40), start = ranges.Take(count);
                Assert.All(held, h => Assert.True(start + count <= h.Start || h.Start + h.Count <= start));
                Assert.True(start + count <= ranges.End);
                held.Add((start, count));
            }
        }
        Assert.Equal(held.Sum(h => h.Count), ranges.Used);
        foreach (var (start, count) in held) ranges.Give(start, count);
        Assert.Equal(0, ranges.Used);
        Assert.Equal(0, ranges.End);
    }
}
