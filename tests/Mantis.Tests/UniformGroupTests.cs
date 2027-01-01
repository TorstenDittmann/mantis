using Mantis.Gpu;
using Xunit;

namespace Mantis.Tests;

public sealed class UniformGroupTests
{
    [Fact]
    public void SmallerPushesZeroTheirTailAndReuseTheLargeBindingUntilReset()
    {
        var slot = new Api.UniformData();
        byte[] large = new byte[4095];
        large[0] = 9;
        large[^1] = 3;
        Assert.True(slot.Push(large));
        Assert.True(slot.Push([9]));
        Assert.Equal(4096, slot.Size);
        Assert.False(slot.Bytes[1..].ContainsAnyExcept((byte)0));
        Assert.False(slot.Push([9, 0, 0]));
        Assert.False(slot.Push([9]));
        Assert.True(slot.Push([9, 2]));
        Assert.True(slot.Push([]));
        Assert.False(slot.Bytes.ContainsAnyExcept((byte)0));
        Assert.True(slot.Push(large));
        slot.Reset();
        Assert.Equal(256, slot.Size);
        Assert.True(slot.Bytes.IsEmpty);
        Assert.True(slot.Push([9]));
        Assert.Equal(1, slot.Bytes.Length);
        Assert.True(slot.Push(new byte[4000]));
        Assert.False(slot.Bytes.ContainsAnyExcept((byte)0));
    }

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
