using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class VoxelStreamTests
{
    private static byte[] Cells(byte material)
    {
        var data = new byte[VoxelChunk.Volume];
        data[VoxelChunk.Index(1, 1, 1)] = material;
        return data;
    }

    [Fact]
    public async Task WindowShiftsOnlyReadNewChunksAndRetainOverlappingEditsAndBatches()
    {
        var world = new VoxelWorld(capacity: 9);
        var reads = new List<VoxelChunk>();
        using var geometry = new VoxelGeometry(world, _ => Vector4.One);
        using var stream = new VoxelStream(world, (key, _) =>
        {
            reads.Add(key);
            return ValueTask.FromResult(Cells(1));
        });
        await stream.RequestAsync(default, 1);
        Assert.Equal(0, world.Count);
        Assert.True(stream.TryApply());
        Assert.False(stream.TryApply());
        Assert.Equal(9, world.Count);
        Assert.Equal(9, reads.Count);
        geometry.Append(new());
        Assert.Equal(9, geometry.CachedChunks);
        await stream.RequestAsync(new(-1, 0, 0), 1);
        Assert.Equal(12, reads.Count);
        world.Set(1, 1, 1, 8);
        var retained = geometry.Get(default)!.Value;
        Assert.True(stream.TryApply());
        Assert.Equal(6, geometry.CachedChunks);
        Assert.Equal(9, world.Count);
        Assert.Equal(8, world.Get(1, 1, 1));
        Assert.Equal(retained, geometry.Get(default));
        Assert.Equal(0, world.Get(17, 1, 1));
        Assert.Equal(1, world.Get(-31, 1, 1));
    }

    [Fact]
    public async Task StaleLateReadCannotEvictANewerWindowEvenWhenSourceIgnoresCancellation()
    {
        var world = new VoxelWorld(capacity: 1);
        var old = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var stream = new VoxelStream(world, (key, _) => key == default
            ? new ValueTask<byte[]>(old.Task) : ValueTask.FromResult(Cells(3)));
        var stale = stream.RequestAsync(default, 0);
        Assert.False(stream.TryApply());
        await stream.RequestAsync(new(0, 1, 0), 0);
        Assert.True(stream.TryApply());
        old.SetResult(Cells(7));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => stale);
        Assert.False(stream.TryApply());
        Assert.Equal(3, world.Get(1, 17, 1));
        Assert.False(world.Contains(default));
    }

    [Fact]
    public async Task CancellationAfterReadAndFailureBothPreserveThePreviousWindow()
    {
        var world = new VoxelWorld(capacity: 9);
        world.Set(80, 0, 0, 7);
        using var stream = new VoxelStream(world, (key, _) =>
            ValueTask.FromResult(key == default ? new byte[12] : Cells(1)));
        using var cancel = new CancellationTokenSource();
        await stream.RequestAsync(new(-2, 0, 0), 0, cancellationToken: cancel.Token);
        cancel.Cancel();
        Assert.False(stream.TryApply());
        await Assert.ThrowsAsync<InvalidDataException>(() => stream.RequestAsync(default, 1));
        Assert.False(stream.TryApply());
        await Assert.ThrowsAsync<ArgumentException>(() => stream.RequestAsync(default, 1, 1));
        Assert.Equal(1, world.Count);
        Assert.Equal(7, world.Get(80, 0, 0));
    }

    [Fact]
    public async Task BoundConcurrentReadsEvenWhenReplacedAndDisposed()
    {
        var world = new VoxelWorld(capacity: 9);
        int started = 0;
        var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var stream = new VoxelStream(world, async (_, _) =>
        {
            Interlocked.Increment(ref started);
            await signal.Task;
            return Cells(8);
        }, concurrency: 2);
        var first = stream.RequestAsync(default, 1);
        Assert.Equal(2, started);
        var second = stream.RequestAsync(new(4, 0, 0), 0);
        Assert.Equal(2, started);
        stream.Dispose();
        signal.SetResult();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => second);
        Assert.Equal(2, started);
        Assert.Throws<ObjectDisposedException>(() => stream.TryApply());
        Assert.Equal(0, world.Count);
    }

    [Fact]
    public async Task UnloadingARetainedChunkWhileReadingRequiresAFreshWindow()
    {
        var world = new VoxelWorld(capacity: 3);
        world.Set(1, 1, 1, 7);
        using var stream = new VoxelStream(world, (_, _) => ValueTask.FromResult(Cells(3)));
        await stream.RequestAsync(default, 0, 1);
        world.Unload(default);
        Assert.False(stream.TryApply());
        Assert.Equal(0, world.Count);
        await stream.RequestAsync(default, 0, 1);
        Assert.True(stream.TryApply());
        Assert.Equal(3, world.Count);
        Assert.Equal(3, world.Get(1, -15, 1));
    }
}
