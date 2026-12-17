using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class VoxelEditTests
{
    private static readonly VoxelChunk West = new(-1, 0, 0), East = default;

    // Each block has pavement and a building of varying height. A two-cell barrier
    // straddles the west/east seam in the street, with air on every other side.
    private static byte[] District(VoxelChunk chunk)
    {
        var data = new byte[VoxelChunk.Volume];
        int height = 3 + ((17 * chunk.X + 31 * chunk.Z + 43) & 7);
        for (int z = 0; z < 16; z++)
            for (int x = 0; x < 16; x++)
            {
                data[VoxelChunk.Index(x, 0, z)] = 1;
                if (x is < 3 or > 11 || z is < 5 or > 11) continue;
                for (int y = 1; y <= height; y++) data[VoxelChunk.Index(x, y, z)] = 2;
            }
        if (chunk == West) data[VoxelChunk.Index(-1, 2, 2)] = 7;
        if (chunk == East) data[VoxelChunk.Index(0, 2, 2)] = 8;
        return data;
    }

    [Fact]
    public async Task DistrictReplaySurvivesCancellationEvictionAndReverseReadCompletion()
    {
        string uninterrupted = await Traverse(reverseReads: false, restore: false);
        string fromSave = await Traverse(reverseReads: true, restore: true);
        Assert.Equal("53F2B0120DA9E675D2AE9A2439DD8A4E2393910B015169B5285FE06B34F6998C", uninterrupted);
        Assert.Equal(uninterrupted, fromSave);
    }

    private static async Task<string> Traverse(bool reverseReads, bool restore)
    {
        var world = new VoxelWorld(capacity: 9, editCapacity: 2);
        var empty = world.CaptureEdits();
        using var geometry = new VoxelGeometry(world, id => new(id, 0, 0, 1));
        List<(VoxelChunk Key, TaskCompletionSource<byte[]> Read)> pending = [];
        using var stream = new VoxelStream(world, (chunk, _) =>
        {
            var read = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
            pending.Add((chunk, read));
            return new ValueTask<byte[]>(read.Task);
        }, concurrency: 9);
        using var history = new MemoryStream();
        using var log = new BinaryWriter(history);

        await Stage(0);
        Publish(10);
        var left = geometry.Get(West)!.Value.Mesh;
        var right = geometry.Get(East)!.Value.Mesh;
        Probe(world, geometry, opened: false);

        using var stop = new CancellationTokenSource();
        await Stage(1, stop.Token);
        Assert.True(world.Set(-1, 2, 2, 0));
        stop.Cancel();
        Assert.False(stream.TryApply());
        Assert.Equal(7, geometry.CachedChunks); // Only the two touching caches were invalidated.
        var saved = world.CaptureEdits();
        Probe(world, geometry, opened: true);
        var openedLeft = geometry.Get(West)!.Value.Mesh;
        var openedRight = geometry.Get(East)!.Value.Mesh;
        Assert.Equal(left.Indices.Length - 30, openedLeft.Indices.Length);
        Assert.Equal(right.Indices.Length + 6, openedRight.Indices.Length);
        Record(11);

        // Publish on recorded ticks, irrespective of which source task completed first.
        for (int x = 1; x <= 8; x++)
        {
            await Stage(x);
            Publish(11 + x);
            Assert.False(world.Contains(West));
            Assert.Null(geometry.Get(West));
        }
        Assert.False(world.Raycast(new(-3.5f, 2.5f, 2.5f), Vector3.UnitX, 6, out _));
        Assert.Equal(saved, world.CaptureEdits());
        if (restore) world.RestoreEdits(empty);
        // Both home chunks are staged. A restore before publication must beat those reads.
        await Stage(0);
        if (restore) world.RestoreEdits(saved);
        Publish(30);
        Probe(world, geometry, opened: true);
        Assert.Equal(openedLeft.Vertices, geometry.Get(West)!.Value.Mesh.Vertices);
        Assert.Equal(openedRight.Vertices, geometry.Get(East)!.Value.Mesh.Vertices);
        Assert.Equal(openedRight.Indices, geometry.Get(East)!.Value.Mesh.Indices);
        return Convert.ToHexString(SHA256.HashData(history.ToArray()));

        async Task Stage(int x, CancellationToken token = default)
        {
            pending.Clear();
            var request = stream.RequestAsync(new(x, 0, 0), 1, cancellationToken: token);
            Assert.False(stream.TryApply());
            Assert.InRange(pending.Count, 1, 9);
            if (reverseReads) pending.Reverse();
            foreach (var (chunk, read) in pending) read.SetResult(District(chunk));
            await request;
        }

        void Publish(int tick)
        {
            Assert.True(stream.TryApply());
            Record(tick);
        }

        void Record(int tick)
        {
            Assert.Equal(9, world.Count);
            log.Write(tick);
            log.Write(world.CaptureEdits());
            foreach (var chunk in world.Chunks.OrderBy(c => (c.Z, c.Y, c.X)))
            {
                log.Write(chunk.X);
                log.Write(chunk.Y);
                log.Write(chunk.Z);
                log.Write(world.Cells(chunk));
                var mesh = geometry.Get(chunk)!.Value.Mesh;
                log.Write(mesh.Vertices.Length);
                log.Write(mesh.Indices.Length);
            }
            Assert.Equal(9, geometry.CachedChunks);
        }
    }

    private static void Probe(VoxelWorld world, VoxelGeometry geometry, bool opened)
    {
        int wall = opened ? 0 : -1;
        Vector3 center = new(-3.5f, 2.5f, 2.5f);
        Assert.True(world.Raycast(center, Vector3.UnitX, 6, out var hit));
        Assert.Equal(new VoxelCell(wall, 2, 2), hit.Cell);
        Assert.Equal(opened ? 8 : 7, hit.Material);
        Assert.Equal(wall - center.X, hit.Distance);
        Assert.Equal(-Vector3.UnitX, hit.Normal);
        List<PhysicsBox> solids = [];
        world.Query(PhysicsBox.FromBounds(new(-4, 2.25f, 2.25f), new(3, 2.75f, 2.75f)), solids);
        Assert.Equal(opened ? 1 : 2, solids.Count);
        var speed = Vector3.UnitX * 360;
        Assert.True(Physics3D.Move(ref center, ref speed, new(.25f), CollectionsMarshal.AsSpan(solids)).Blocked);
        Assert.Equal(wall - .25f, center.X);
        var mesh = geometry.Get(East)!.Value.Mesh;
        Assert.Equal(opened, mesh.Vertices.Any(v => v.Position == new Vector3(0, 2, 2) && v.Normal == -Vector3.UnitX));
    }

    [Fact]
    public void EditsCoalesceAgainstSourceAndRestoreRefreshesExistingNeighbors()
    {
        var world = new VoxelWorld(editCapacity: 2);
        var empty = world.CaptureEdits();
        var source = District(West);
        world.Load(West, source);
        world.Load(East, District(East));
        using var geometry = new VoxelGeometry(world, _ => Vector4.One);
        world.Set(-1, 2, 2, 4);
        world.Set(-1, 2, 2, 0);
        world.Set(7, 12, 9, 255);
        Assert.False(world.Load(West, source));
        Assert.Equal(7, source[VoxelChunk.Index(-1, 2, 2)]);
        Assert.Equal(2, world.EditCount);
        var saved = world.CaptureEdits();
        Assert.Throws<InvalidOperationException>(() => world.Set(1, 1, 1, 1));
        Assert.Equal(0, world.Get(1, 1, 1));
        Probe(world, geometry, opened: true);
        world.RestoreEdits(empty);
        Probe(world, geometry, opened: false);
        Assert.Equal(0, world.Get(7, 12, 9));
        Assert.Equal(0, world.EditCount);
        world.Set(7, 12, 9, 255);
        world.Set(-1, 2, 2, 0);
        Assert.Equal(saved, world.CaptureEdits()); // Same bytes regardless of edit history.
        world.Unload(West);
        world.Load(West, source);
        world.Set(-1, 2, 2, 7);
        Assert.Equal(1, world.EditCount);
        world.Set(7, 12, 9, 0);
        Assert.Equal(empty, world.CaptureEdits());

        var fresh = new VoxelWorld(editCapacity: 2);
        fresh.RestoreEdits(saved);
        Array.Clear(saved);
        Assert.Equal(0, fresh.Count);
        fresh.Load(West, source);
        fresh.Load(East, District(East));
        Assert.Equal(0, fresh.Get(-1, 2, 2));
        Assert.Equal(255, fresh.Get(7, 12, 9));
    }

    [Fact]
    public void SignedCoordinatesRoundTripAndEditsAreOptIn()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new VoxelWorld(editCapacity: -1));
        Assert.Throws<InvalidOperationException>(() => new VoxelWorld().CaptureEdits());
        var world = new VoxelWorld(editCapacity: 2);
        VoxelCell cell = new(int.MinValue, -17, int.MaxValue);
        var air = new byte[VoxelChunk.Volume];
        world.Load(cell.Chunk, air);
        world.Set(cell.X, cell.Y, cell.Z, 5);
        world.Set(cell.X + 1, cell.Y, cell.Z, 7);
        var snapshot = world.CaptureEdits();
        var fresh = new VoxelWorld(editCapacity: 2);
        fresh.RestoreEdits(snapshot);
        fresh.Load(cell.Chunk, air);
        Assert.Equal(5, fresh.Get(cell.X, cell.Y, cell.Z));
        Assert.Equal(7, fresh.Get(cell.X + 1, cell.Y, cell.Z));
        Assert.Equal(snapshot, fresh.CaptureEdits());
    }

    [Fact]
    public async Task InvalidSnapshotsAndMismatchedSourceNeverPartiallyPublish()
    {
        var world = new VoxelWorld(capacity: 9, editCapacity: 2);
        Assert.Throws<InvalidOperationException>(() => world.Set(-1, 2, 2, 0));
        world.Load(West, District(West));
        world.Load(East, District(East));
        world.Set(-1, 2, 2, 0);
        world.Set(0, 2, 2, 6);
        byte[] saved = world.CaptureEdits();
        var tooSmall = new VoxelWorld(editCapacity: 1);
        Assert.Throws<InvalidDataException>(() => tooSmall.RestoreEdits(saved));
        Assert.Throws<InvalidDataException>(() => world.RestoreEdits(saved[..^1]));
        var duplicate = saved.ToArray();
        saved.AsSpan(8, 14).CopyTo(duplicate.AsSpan(22));
        Assert.Throws<InvalidDataException>(() => world.RestoreEdits(duplicate));
        var mismatch = saved.ToArray();
        mismatch[^2] = 9;
        Assert.Throws<InvalidDataException>(() => world.RestoreEdits(mismatch));
        Assert.Equal(saved, world.CaptureEdits());
        Assert.Equal(6, world.Get(0, 2, 2));
        Assert.Equal(0, world.Get(-1, 2, 2));

        world.Unload(West);
        world.Unload(East);
        var away = new VoxelChunk(8, 0, 0);
        world.Load(away, District(away));
        using var stream = new VoxelStream(world, (chunk, _) =>
            ValueTask.FromResult(chunk == East ? new byte[VoxelChunk.Volume] : District(chunk)));
        await stream.RequestAsync(East, 1);
        Assert.Throws<InvalidDataException>(() => stream.TryApply());
        Assert.False(stream.TryApply());
        Assert.Equal(away, Assert.Single(world.Chunks));
        Assert.Equal(saved, world.CaptureEdits());
    }
}
