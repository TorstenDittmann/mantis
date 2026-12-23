using Mantis.Gpu;
using Xunit;

namespace Mantis.Tests;

public sealed class SharedBufferTests
{
    private static Api.SharedChunk Chunk(uint size)
    {
        var chunk = new Api.SharedChunk { Size = size };
        chunk.Free.Add((0, size));
        return chunk;
    }

    [Fact]
    public void PartsStartOnAWholeElementAndLeaveTheGapFree()
    {
        var chunk = Chunk(1000);
        Assert.True(chunk.Take(8, 8, out uint first));
        Assert.True(chunk.Take(240, 80, out uint second));
        Assert.Equal((0u, 80u), (first, second));
        Assert.Equal([(8u, 72u), (320u, 680u)], chunk.Free);
        // The gap serves a smaller part.
        Assert.True(chunk.Take(72, 8, out uint third));
        Assert.Equal(8u, third);
        Assert.False(chunk.Take(681, 1, out _));
    }

    [Fact]
    public void FreedPartsJoinTheirNeighboursInAnyOrder()
    {
        int[][] orders = [[0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0]];
        foreach (var order in orders)
        {
            var chunk = Chunk(300);
            for (int i = 0; i < 3; i++) Assert.True(chunk.Take(100, 4, out _));
            Assert.Empty(chunk.Free);
            foreach (int part in order) chunk.Give((uint)part * 100, 100);
            Assert.True(chunk.Empty);
            Assert.Equal([(0u, 300u)], chunk.Free);
        }
    }

    [Fact]
    public void PartsNeverOverlap()
    {
        var chunk = Chunk(64 * 1024);
        var random = new Random(3);
        uint[] strides = [4, 8, 12, 16, 20, 80];
        List<(uint Start, uint Size)> held = [];
        for (int step = 0; step < 5000; step++)
        {
            if (held.Count > 0 && random.Next(5) < 2)
            {
                int i = random.Next(held.Count);
                chunk.Give(held[i].Start, held[i].Size);
                held.RemoveAt(i);
                continue;
            }
            uint stride = strides[random.Next(strides.Length)], size = stride * (uint)random.Next(1, 60);
            if (!chunk.Take(size, stride, out uint start)) continue;
            Assert.Equal(0u, start % stride);
            Assert.True(start + size <= chunk.Size);
            Assert.DoesNotContain(held, h => start < h.Start + h.Size && h.Start < start + size);
            held.Add((start, size));
        }
        foreach (var (start, size) in held) chunk.Give(start, size);
        Assert.True(chunk.Empty);
        Assert.Equal([(0u, chunk.Size)], chunk.Free);
    }
}
