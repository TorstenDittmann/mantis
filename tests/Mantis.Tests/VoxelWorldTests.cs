using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

public class VoxelWorldTests
{
    [Theory]
    [InlineData(-17, -2, 15)]
    [InlineData(-16, -1, 0)]
    [InlineData(-1, -1, 15)]
    [InlineData(0, 0, 0)]
    [InlineData(15, 0, 15)]
    [InlineData(16, 1, 0)]
    public void FloorCoordinatesAndLocalCellOrder(int x, int key, int local)
    {
        var world = new VoxelWorld(.25f);
        var chunk = new VoxelChunk(key, key, key);
        var cell = world.CellAt(new Vector3((x + .25f) * .25f));
        Assert.Equal(new VoxelCell(x, x, x), cell);
        Assert.Equal(chunk, cell.Chunk);
        Assert.True(world.Set(x, x, x, 5));
        Assert.False(world.Set(x, x, x, 5));
        Assert.Equal(5, world.Get(x, x, x));
        Assert.Equal(5, world.Cells(chunk)[local + local * 16 + local * 256]);
        Assert.Equal(0, world.Get(x + 1, x, x));
    }

    [Fact]
    public void LoadsCopyDataAndRequireExplicitEviction()
    {
        var world = new VoxelWorld(capacity: 1);
        var cells = new byte[VoxelChunk.Volume];
        cells[VoxelChunk.Index(1, 2, 3)] = 9;
        Assert.True(world.Load(default, cells));
        Assert.False(world.Load(default, cells));
        cells[1 + 2 * 16 + 3 * 256] = 0;
        Assert.Equal(9, world.Get(1, 2, 3));
        Assert.Throws<ArgumentException>(() => world.Load(default, [1]));
        Assert.Throws<InvalidOperationException>(() => world.Set(-1, 0, 0, 1));
        Assert.False(world.Set(-1, 0, 0, 0));
        Assert.True(world.Unload(default));
        Assert.False(world.Unload(default));
        Assert.True(world.Set(-1, 0, 0, 1));
        Assert.True(world.Cells(default).IsEmpty);
    }

    [Fact]
    public void NotificationsFollowActualFaceChangesIncludingLoadAndUnload()
    {
        var world = new VoxelWorld();
        VoxelChunk here = default, x = new(-1, 0, 0), y = new(0, -1, 0), z = new(0, 0, -1);
        world.Set(-1, 0, 0, 1);
        world.Set(0, -1, 0, 2);
        world.Set(0, 0, -1, 3);
        world.Set(-1, -1, 0, 4); // Diagonal chunks do not share a face.
        List<VoxelChunk> changed = [];
        world.Changed += changed.Add;
        world.Set(0, 0, 0, 3);
        Assert.Equal([here, x, y, z], changed);
        changed.Clear();
        world.Set(0, 0, 0, 3);
        Assert.Empty(changed);
        world.Set(0, 0, 0, 1);
        Assert.Equal([here], changed);
        changed.Clear();
        world.Unload(here);
        Assert.Equal([here, x, y, z], changed);
        changed.Clear();
        var cells = new byte[VoxelChunk.Volume];
        cells[0] = 1;
        world.Load(here, cells);
        Assert.Equal([here, x, y, z], changed);
        changed.Clear();
        cells[VoxelChunk.Index(0, 1, 1)] = 4;
        world.Load(here, cells);
        Assert.Equal([here], changed); // No touching solid in the neighboring chunk.
    }

    [Fact]
    public void RayFindsNearestSolidAcrossGapsAndIncludesTheEndpoint()
    {
        var world = new VoxelWorld(.25f);
        world.Set(-35, 0, -1, 8);
        world.Set(-17, 0, -1, 9);
        Vector3 origin = new(3, .125f, -.125f), direction = new(-100, 0, 0);
        Assert.False(world.Raycast(origin, direction, 6.999f, out _));
        Assert.True(world.Raycast(origin, direction, 7, out var hit));
        Assert.Equal(new VoxelCell(-17, 0, -1), hit.Cell);
        Assert.Equal(9, hit.Material);
        Assert.Equal(7, hit.Distance);
        Assert.Equal(Vector3.UnitX, hit.Normal);
        Assert.Equal(new Vector3(-4, .125f, -.125f), hit.Position);
        world.Set(-17, 0, -1, 0);
        Assert.True(world.Raycast(origin, direction, float.MaxValue, out hit));
        Assert.Equal(8, hit.Material);
        Assert.Equal(11.5f, hit.Distance);
        Assert.Throws<ArgumentOutOfRangeException>(() => world.Raycast(origin, default, 2, out _));
    }

    [Fact]
    public void RaysUseTheEnteredCellAndIgnoreTangentialAndCornerTouches()
    {
        var world = new VoxelWorld();
        world.Set(-1, 0, 0, 1);
        world.Set(0, 0, 0, 2);
        Assert.True(world.Raycast(Vector3.Zero, -Vector3.UnitX, 0, out var left));
        Assert.Equal(1, left.Material);
        Assert.Equal(Vector3.Zero, left.Normal);
        Assert.True(world.Raycast(Vector3.Zero, Vector3.UnitX, 0, out var right));
        Assert.Equal(2, right.Material);
        Assert.False(world.Raycast(new(-3, 1, 0), Vector3.UnitX, 8, out _));
        world.Set(0, 0, 0, 0);
        world.Set(0, -1, 0, 3);
        world.Set(1, 1, 0, 4);
        Assert.True(world.Raycast(new(-2, -2, .5f), new(1, 1, 0), 6, out var diagonal));
        Assert.Equal(4, diagonal.Material);
        Assert.Equal(-Vector3.UnitX, diagonal.Normal);
        Assert.Equal(3 * MathF.Sqrt(2), diagonal.Distance, 5);
    }

    [Fact]
    public void ColliderRunsFeedTheCharacterSweepAndDisappearWithTheRayTarget()
    {
        var world = new VoxelWorld(.5f);
        for (int x = -4; x < 0; x++) world.Set(x, 1, -2, 3);
        world.Set(-1, 1, 12, 9);
        var query = PhysicsBox.FromBounds(new(-5, .4f, -3), new(0, 1, 1));
        Vector3 center = new(-.25f, .75f, .5f);
        List<PhysicsBox> solids = [];
        world.Query(query, solids);
        Assert.Equal(PhysicsBox.FromBounds(new(-2, .5f, -1), new(0, 1, -.5f)), Assert.Single(solids));
        Assert.True(world.Raycast(center, -Vector3.UnitZ, 3, out var hit));
        var speed = -Vector3.UnitZ * 120;
        Assert.True(Physics3D.Move(ref center, ref speed, new(.125f), CollectionsMarshal.AsSpan(solids)).Blocked);
        Assert.Equal(-.375f, center.Z);
        world.Set(hit.Cell.X, hit.Cell.Y, hit.Cell.Z, 0);
        solids.Clear();
        world.Query(query, solids);
        speed = -Vector3.UnitZ * 120;
        Assert.False(world.Raycast(center, -Vector3.UnitZ, 3, out _));
        Assert.False(Physics3D.Move(ref center, ref speed, new(.125f), CollectionsMarshal.AsSpan(solids)).Hit);
        Assert.True(center.Z < -2);
    }

    [Fact]
    public void ContactQueryIncludesTheSupportingPlaneAndAppendsWithoutClearing()
    {
        var world = new VoxelWorld();
        world.Set(-2, -1, 0, 1);
        world.Set(-2, -2, 0, 2);
        var floor = PhysicsBox.FromBounds(new(-2, -1, 0), new(-1, 0, 1));
        List<PhysicsBox> solids = [default];
        world.Query(new(new(-1.5f, .5f, .5f), new(.25f, .5f, .25f)), solids);
        Assert.Equal([default, floor], solids);
    }
}
