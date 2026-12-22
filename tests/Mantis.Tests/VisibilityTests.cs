using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

[Collection(nameof(AllocationTests))]
public class VisibilityTests
{
    private static readonly Mesh Proxy = new([
        new(new(-.5f, -.5f, 0), default, Vector4.One, default),
        new(new(.5f, -.5f, 0), default, Vector4.One, default),
        new(new(0, .5f, 0), default, Vector4.One, default)
    ], [0, 1, 2]);
    private static readonly Lighting Sun = new(
        Matrix4x4.CreateScale(.01f) * Matrix4x4.CreateTranslation(0, 0, .5f), default, default, default, default);

    private static Matrix4x4 Camera(Vector3 eye, Vector3 direction, float near = .05f) =>
        new CameraPose(eye, eye + direction, MathF.PI / 2).ViewProjection(1, near);

    private static Instance At(float x, float y, float z) =>
        new(Matrix4x4.CreateScale(.4f) * Matrix4x4.CreateTranslation(x, y, z), Vector4.One);

    [Fact]
    public async Task DistrictViewsKeepAllReferenceCastersAndReactToDoorEditsEvictionAndRestore()
    {
        var world = new VoxelWorld(capacity: 9, editCapacity: 1);
        using var stream = new VoxelStream(world, (key, _) => ValueTask.FromResult(Room(key)));
        using var walls = new VoxelGeometry(world, _ => Vector4.One);
        await stream.RequestAsync(default, 1);
        Assert.True(stream.TryApply());
        var closed = world.CaptureEdits();
        var front = walls.Get(default)!.Value.Mesh;
        // Two outdoor objects, one offset from the opening. A third stands inside behind the camera.
        Batch[] full = [new(Geometry.Cube, [At(.5f, 2.5f, 5.5f)]),
            new(Geometry.Cube, [At(2.5f, 2.5f, 5.5f)]), new(Geometry.Cube, [At(.5f, 2.5f, -3.5f)])];
        var reference = new StaticGeometry(full);
        var groups = full.Select(batch => new LodGroup(batch, Proxy, 12)).ToArray();
        const float inside = -2.5f, doorway = -.25f, distant = 25.5f;
        Assert.Equal((0, 3, 2, 0), View(inside));
        Assert.Equal((0, 3, 2, 0), View(doorway));
        Assert.Equal((2, 3, 1, 2), View(distant));

        world.Set(0, 2, 0, 0);
        Assert.NotSame(front, walls.Get(default)!.Value.Mesh);
        Assert.Equal((1, 3, 1, 0), View(inside));
        Assert.Equal((2, 3, 0, 0), View(doorway));
        Assert.Equal((3, 3, 0, 3), View(distant));

        await stream.RequestAsync(new(6, 0, 0), 1);
        Assert.True(stream.TryApply());
        Assert.Equal((2, 3, 0, 0), View(inside)); // Missing walls cannot occlude.
        await stream.RequestAsync(default, 1);
        Assert.True(stream.TryApply());
        Assert.Equal((1, 3, 1, 0), View(inside));
        world.RestoreEdits(closed);
        Assert.Equal((0, 3, 2, 0), View(inside));
        Assert.Equal((2, 3, 1, 2), View(distant));

        (int Color, int Shadow, int Occluded, int Distant) View(float z)
        {
            Vector3 eye = new(.5f, 2.5f, z);
            var camera = Camera(eye, z > 0 ? -Vector3.UnitZ : Vector3.UnitZ);
            var baseline = new Scene { ViewProjection = camera, Lighting = Sun };
            reference.AppendVisible(baseline);
            var scene = new Scene { ViewProjection = camera, Lighting = Sun };
            walls.AppendVisible(scene);
            int first = scene.Batches.Count;
            var decisions = groups.Select(g => g.AppendVisible(scene, eye, walls)).ToArray();
            var actual = scene.Batches.Skip(first).ToArray();
            static bool Casts(Batch batch) => (batch.Passes & RenderPass.Shadow) != 0;
            Assert.Equal(baseline.Batches.Where(Casts).Select(b => (b.Mesh, b.Instances)),
                actual.Where(Casts).Select(b => (b.Mesh, b.Instances)));
            var colors = actual.Where(b => (b.Passes & RenderPass.Color) != 0).ToArray();
            int hidden = decisions.Count(d => d.Occluded);
            Assert.Equal(baseline.Batches.Count(b => (b.Passes & RenderPass.Color) != 0), colors.Length + hidden);
            return (colors.Length, actual.Count(Casts), hidden, colors.Count(b => b.Mesh == Proxy));
        }
    }

    private static byte[] Room(VoxelChunk chunk)
    {
        var data = new byte[VoxelChunk.Volume];
        for (int z = -5; z <= 0; z++)
            for (int y = 0; y <= 5; y++)
                for (int x = -5; x <= 4; x++)
                    if (VoxelChunk.FromCell(x, y, z) == chunk && (x is -5 or 4 || y is 0 or 5 || z is -5 or 0))
                        data[VoxelChunk.Index(x, y, z)] = 1;
        return data;
    }

    [Fact]
    public void InteriorSlitRemainsVisibleEvenWhenCenterAndCornerRaysHitTheWall()
    {
        var world = new VoxelWorld();
        for (int x = -4; x <= 4; x++)
            if (x != 1) world.Set(x, 0, 0, 1);
        using var walls = new VoxelGeometry(world, _ => Vector4.One);
        Vector3 eye = new(.5f, .5f, -4.5f), min = new(-3.5f, .25f, 4.25f), max = new(4.5f, .75f, 4.75f);
        var scene = new Scene { ViewProjection = Camera(eye, Vector3.UnitZ) };
        Assert.True(world.Raycast(eye, Vector3.UnitZ, 9, out _));
        foreach (float x in new[] { min.X, max.X })
            foreach (float y in new[] { min.Y, max.Y })
                foreach (float z in new[] { min.Z, max.Z })
                    Assert.True(world.Raycast(eye, new Vector3(x, y, z) - eye, 12, out _));
        Assert.False(world.Raycast(eye, new(1.8f, 0, 9), 12, out _));
        Assert.False(walls.Occludes(scene, eye, min, max));
        world.Set(1, 0, 0, 1);
        Assert.True(walls.Occludes(scene, eye, min, max));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(0, -1)]
    [InlineData(1, 1)]
    [InlineData(1, -1)]
    [InlineData(2, 1)]
    [InlineData(2, -1)]
    public void ScaledGridUsesExposedOpaqueFacesInAllDirections(int axis, int side)
    {
        var world = new VoxelWorld(.5f);
        using var walls = new VoxelGeometry(world, m => m == 1 ? Vector4.One : new(1, 1, 1, .5f));
        Vector3 eye = new(-.25f, .25f, -.25f), direction = default;
        direction[axis] = side;
        var scene = new Scene { ViewProjection = Camera(eye, direction) };
        var cell = world.CellAt(eye + direction * 1.5f);
        var center = eye + direction * 4;
        bool Hidden() => walls.Occludes(scene, eye, center - new Vector3(.25f), center + new Vector3(.25f));
        world.Set(cell.X, cell.Y, cell.Z, 1);
        Assert.True(Hidden());
        world.Set(cell.X, cell.Y, cell.Z, 2);
        Assert.False(Hidden());
        // The nearer transparent solid hides the next cell's front face from the mesher.
        var behind = world.CellAt(eye + direction * 2);
        world.Set(behind.X, behind.Y, behind.Z, 1);
        Assert.False(Hidden());
        world.Set(cell.X, cell.Y, cell.Z, 0);
        Assert.True(Hidden());
        scene.Texture = new Atlas(1, 1, [255, 255, 255, 0]);
        Assert.False(Hidden());
    }

    [Fact]
    public void NearClippingParallelViewsAndUnsearchedWallsFailOpen()
    {
        var world = new VoxelWorld();
        using var walls = new VoxelGeometry(world, _ => Vector4.One);
        world.Set(0, 0, 0, 1);
        Vector3 eye = new(.5f, .5f, -.025f), min = new(.25f, .25f, 3), max = new(.75f, .75f, 4);
        var scene = new Scene { ViewProjection = Camera(eye, Vector3.UnitZ) };
        Assert.False(walls.Occludes(scene, eye, min, max));
        scene.ViewProjection = Camera(eye, Vector3.UnitZ, .01f);
        Assert.True(walls.Occludes(scene, eye, min, max));
        Assert.False(walls.Occludes(scene, eye - Vector3.UnitZ, min, max));
        scene.ViewProjection = Matrix4x4.CreateOrthographic(5, 5, .01f, 100);
        Assert.False(walls.Occludes(scene, eye, min, max));
        eye.Z = -40;
        scene.ViewProjection = Camera(eye, Vector3.UnitZ);
        Assert.False(walls.Occludes(scene, eye, min, max));
    }

    [Fact]
    public void NearestBoundSelectsDetailAndReusesBuffersWithoutChangingPassPolicy()
    {
        Instance[] placements = [new(Matrix4x4.CreateScale(-2, 1, 4) * Matrix4x4.CreateTranslation(0, 0, 8), Vector4.One),
            At(0, 0, 30)];
        var group = new LodGroup(new(Geometry.Cube, placements), Proxy, 6);
        var scene = new Scene { ViewProjection = Camera(default, Vector3.UnitZ), Lighting = Sun };
        Assert.Equal(6, group.Min.Z);
        Assert.Equal(new VisibilityDecision(RenderPass.Both, true, false), group.AppendVisible(scene, default));
        Assert.Collection(scene.Batches,
            b => Assert.Equal(new Batch(Proxy, placements) { Passes = RenderPass.Color }, b),
            b => Assert.Equal(new Batch(Geometry.Cube, placements) { Passes = RenderPass.Shadow }, b));
        scene.Batches.Clear();
        scene.ViewProjection = Camera(Vector3.UnitZ, Vector3.UnitZ);
        Assert.Equal(new VisibilityDecision(RenderPass.Both, false, false), group.AppendVisible(scene, Vector3.UnitZ));
        Assert.Equal(new Batch(Geometry.Cube, placements), Assert.Single(scene.Batches));
        scene.Batches.Clear();
        scene.Lighting = null;
        Assert.Equal(RenderPass.Color, group.AppendVisible(scene, Vector3.UnitZ).Passes);
        var caster = new LodGroup(new(Geometry.Cube, placements) { Passes = RenderPass.Shadow });
        Assert.Equal(RenderPass.None, caster.AppendVisible(scene, Vector3.UnitZ).Passes);
        scene.Lighting = Sun;
        Assert.Equal(RenderPass.Shadow, caster.AppendVisible(scene, Vector3.UnitZ).Passes);
        var water = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Water };
        Assert.Equal(RenderPass.Color, new LodGroup(new(water, placements)).AppendVisible(scene, Vector3.UnitZ).Passes);
    }

    [Fact]
    public void SteadySubmissionAllocatesNothingAndChangedVerticesCannotReuseStaleBounds()
    {
        var world = new VoxelWorld();
        world.Set(0, 0, 0, 1);
        using var walls = new VoxelGeometry(world, _ => Vector4.One);
        var full = new Mesh(Geometry.Cube.Vertices.ToArray(), Geometry.Cube.Indices);
        var group = new LodGroup(new(full, [At(.5f, .5f, 5)]), Proxy, 4);
        Vector3 eye = new(.5f, .5f, -3);
        var scene = new Scene { ViewProjection = Camera(eye, Vector3.UnitZ), Lighting = Sun };
        Assert.True(group.AppendVisible(scene, eye, walls).Occluded);
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 50; i++)
        {
            scene.Batches.Clear();
            group.AppendVisible(scene, eye, walls);
            group.AppendVisible(scene, eye);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        Assert.Equal(0, allocated);
        full.MarkVerticesChanged();
        Assert.Throws<InvalidOperationException>(() => group.AppendVisible(scene, eye, walls));
    }
}
