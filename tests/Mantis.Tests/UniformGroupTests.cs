using Mantis.Gpu;
using Xunit;

namespace Mantis.Tests;

public sealed class UniformGroupTests
{
    [Fact]
    public void ChunkBoundaryMovesEverySlotOfTheGroupToTheNewBuffer()
    {
        // A material fits at 1024, but its second uniform needs another chunk.
        Span<uint> offsets = stackalloc uint[2];
        Assert.True(Api.LayoutUniformGroup(992, 1536, 256, [320, 256], offsets, out int end));
        Assert.Equal(new uint[] { 0, 512 }, offsets.ToArray());
        Assert.Equal(768, end);
        Assert.False(Api.LayoutUniformGroup(992, 1792, 256, [320, 256], offsets, out end));
        Assert.Equal(new uint[] { 1024, 1536 }, offsets.ToArray());
        Assert.Equal(1792, end);
    }

    [Fact]
    public void FirstGroupSizesTheNewChunkIncludingAlignment()
    {
        Span<uint> offsets = stackalloc uint[3];
        Assert.True(Api.LayoutUniformGroup(0, 0, 64, [80, 64, 112], offsets, out int end));
        Assert.Equal(new uint[] { 0, 128, 192 }, offsets.ToArray());
        Assert.Equal(304, end);
    }
}
