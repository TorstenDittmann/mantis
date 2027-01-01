using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class InstanceBlocksTests
{
    private static Mesh Box(Surface surface = Surface.Standard) => new(
    [
        new(new(-.5f, -.5f, -.5f), Vector3.UnitY, Vector4.One, default),
        new(new(.5f, .5f, .5f), Vector3.UnitY, Vector4.One, default),
        new(new(.5f, -.5f, .5f), Vector3.UnitY, Vector4.One, default)
    ], [0, 1, 2]) { Surface = surface };

    // One instance per unit along X.
    private static Instance[] Row(int count) =>
        Enumerable.Range(0, count).Select(i => new Instance(Matrix4x4.CreateTranslation(i, 0, 0), Vector4.One)).ToArray();

    // Looks down -Z at x from left to right.
    private static Matrix4x4 Window(float left, float right) =>
        Matrix4x4.CreateLookAt(new(0, 0, 10), Vector3.Zero, Vector3.UnitY)
        * Matrix4x4.CreateOrthographicOffCenter(left, right, -2, 2, 1, 20);

    private static (int, int)[] Runs(InstanceBlocks blocks, Matrix4x4 volume, int instances)
    {
        var runs = new (int, int)[(blocks.Count + 1) / 2];
        return runs[..blocks.Visible(volume, instances, runs)];
    }

    [Fact]
    public void BlocksCoverSixtyFourInstancesAndTheLastRunEndsAtTheArray()
    {
        var batch = new Batch(Box(), Row(200));
        var blocks = InstanceBlocks.Of(batch);
        Assert.Equal(4, blocks.Count);
        Assert.Equal(new Vector3(-.5f), blocks.Min(0));
        Assert.Equal(new Vector3(63.5f, .5f, .5f), blocks.Max(0));
        Assert.Equal(new Vector3(191.5f, -.5f, -.5f), blocks.Min(3));

        Assert.Equal([(0, 200)], Runs(blocks, Window(-1, 300), 200));
        Assert.Equal([(64, 64)], Runs(blocks, Window(70, 120), 200));
        Assert.Equal([(64, 136)], Runs(blocks, Window(100, 195), 200));
        Assert.Empty(Runs(blocks, Window(-50, -10), 200));
    }

    [Fact]
    public void AnArrayOfOnePictureLeavesNothingBehindAndALastingOneIsMeasuredOnce()
    {
        var mesh = Box();
        var lasting = new Batch(mesh, Row(3));
        InstanceBlocks.Of(lasting);
        InstanceBlocks.EndPicture();
        var blocks = InstanceBlocks.Of(lasting);
        var gone = Enumerable.Range(0, 20).Select(_ => Picture(mesh)).ToArray();
        Assert.Same(blocks, InstanceBlocks.Of(lasting));
        InstanceBlocks.EndPicture();
        InstanceBlocks.EndPicture();
        // Once is enough if the tables let go. An entry with a handle would keep its blocks until the oldest generation goes.
        GC.Collect();
        Assert.DoesNotContain(gone, array => array.IsAlive);

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static WeakReference Picture(Mesh mesh)
        {
            var array = Row(70);
            Assert.Equal(2, InstanceBlocks.Of(new Batch(mesh, array)).Count);
            InstanceBlocks.EndPicture();
            return new(array);
        }
    }

    [Fact]
    public void GroupedRunsMatchTestingEachBlockAfterChanges()
    {
        const int count = 137 * InstanceBlocks.Size + 17;
        var live = new DynamicInstances(Row(count));
        var mesh = Box();
        var random = new Random(36);
        for (int frame = 0; frame < 100; frame++)
        {
            if (frame == 20) live[0] = new(Matrix4x4.CreateTranslation(count, 0, 0), Vector4.One);
            if (frame == 40) live[count - 1] = new(Matrix4x4.CreateTranslation(-100, 0, 0), Vector4.One);
            var blocks = InstanceBlocks.Of(live.Bind(mesh));
            float left = random.Next(-200, count);
            var view = frame switch
            {
                0 => Window(-100, count + 100),
                20 => Window(count - 1, count + 1),
                40 => Window(-110, -90),
                _ => Window(left, left + random.Next(1, 2000))
            };
            var expected = new List<(int First, int Count)>();
            for (int i = 0; i < blocks.Count; i++)
            {
                if (!Geometry.Visible(blocks.Min(i), blocks.Max(i), view)) continue;
                int first = i * InstanceBlocks.Size, length = Math.Min(InstanceBlocks.Size, count - first);
                if (expected.Count > 0 && expected[^1].First + expected[^1].Count == first)
                    expected[^1] = (expected[^1].First, expected[^1].Count + length);
                else expected.Add((first, length));
            }
            Assert.Equal(expected, Runs(blocks, view, count));
        }
    }

    [Fact]
    public void SparseEditsMatchFreshBoundsAfterGrowthShrinkageAndHistoryLoss()
    {
        const int count = 37 * InstanceBlocks.Size + 17;
        var row = Row(count);
        var live = new DynamicInstances(row);
        var mesh = Box();
        var mirror = Matrix4x4.CreateScale(-1, 1, 1);
        Check();

        // Two runs in the first block, a run crossing a block boundary and a partial last block.
        live[0] = new(mirror * Matrix4x4.CreateTranslation(-100, 0, 0), Vector4.One);
        live[5] = live[0];
        live[63] = live[64] = live[count - 1] = new(Matrix4x4.CreateTranslation(count + 100, 0, 0), Vector4.One);
        Check();
        foreach (int i in new[] { 0, 5, 63, 64, count - 1 }) live[i] = row[i];
        Check();

        // Lose the first edit from the ring, then change winding repeatedly in
        // another block. Refitting must include both, even on the return trip.
        live[count - 1] = new(Matrix4x4.CreateTranslation(-100, 0, 0), Vector4.One);
        for (int i = 0; i < 513; i++)
            live[64] = i % 2 == 0 ? row[64] with { Model = mirror * row[64].Model } : row[64];
        Check();
        live[64] = row[64];
        for (int i = 0; i < 513; i++)
            live[count - 1] = i % 2 == 0 ? row[count - 1] : row[0];
        Check();

        // A reader that missed the edit history must refresh even the earliest changed blocks.
        for (int i = 0; i < count; i++) live[i] = row[i] with { Model = mirror * row[i].Model };
        Check();
        live[7] = row[7];
        Check();

        // Neither a vertex edit nor a change of sway is confined to the blocks that moved.
        mesh.Vertices[1] = mesh.Vertices[1] with { Position = new(.5f, 3, .5f) };
        mesh.MarkVerticesChanged();
        live[2] = row[2];
        Check();
        mesh = new(mesh.Vertices, mesh.Indices) { Surface = Surface.Foliage };
        live[9] = row[9];
        Check();

        void Check()
        {
            var batch = live.Bind(mesh);
            var copy = new Batch(mesh, batch.Instances.ToArray());
            var actual = InstanceBlocks.Of(batch);
            var fresh = InstanceBlocks.Of(copy);
            Assert.Equal(fresh.Orientation, actual.Orientation);
            Assert.Equal(fresh.Box, actual.Box);
            Assert.Equal(TransparentOrder.Position(copy), TransparentOrder.Position(batch));
            for (int i = 0; i < fresh.Count; i++)
            {
                Assert.Equal(fresh.Min(i), actual.Min(i));
                Assert.Equal(fresh.Max(i), actual.Max(i));
            }
            foreach (var view in new[] { Window(-120, -80), Window(65, 201), Window(count + 80, count + 120) })
                Assert.Equal(Runs(fresh, view, count), Runs(actual, view, count));
        }
    }

    [Fact]
    public void SeparateVisibleBlocksBecomeSeparateRuns()
    {
        // Instances 0-63 and 128-191 sit together near the origin; 64-127 and 192-255 far away.
        var instances = Enumerable.Range(0, 256).Select(i => new Instance(
            Matrix4x4.CreateTranslation(i / 64 % 2 == 0 ? i % 64 * .1f : 500 + i, 0, 0), Vector4.One)).ToArray();
        var blocks = InstanceBlocks.Of(new Batch(Box(), instances));
        Assert.Equal([(0, 64), (128, 64)], Runs(blocks, Window(-1, 10), 256));
    }

    [Fact]
    public void DynamicInstancesAndVertexChangesRefreshTheBounds()
    {
        var mesh = Box();
        var live = new DynamicInstances(Row(10));
        var blocks = InstanceBlocks.Of(live.Bind(mesh));
        Assert.Equal(new Vector3(9.5f, .5f, .5f), blocks.Max(0));

        live[9] = new Instance(Matrix4x4.CreateTranslation(40, 0, 0), Vector4.One);
        Assert.Equal(new Vector3(40.5f, .5f, .5f), InstanceBlocks.Of(live.Bind(mesh)).Max(0));

        mesh.Vertices[1] = mesh.Vertices[1] with { Position = new(.5f, 3, .5f) };
        mesh.MarkVerticesChanged();
        Assert.Equal(new Vector3(40.5f, 3, .5f), InstanceBlocks.Of(live.Bind(mesh)).Max(0));
    }

    [Fact]
    public void FoliageBoundsIncludeTheWindSway()
    {
        var blocks = InstanceBlocks.Of(new Batch(Box(Surface.Foliage), Row(1)));
        Assert.Equal(new Vector3(.585f, .5f, .546f), blocks.Max(0));
        Assert.Equal(new Vector3(-.585f, -.5f, -.546f), blocks.Min(0));
    }

    [Fact]
    public void ScaledAndRotatedInstancesKeepTheirCorners()
    {
        var model = Matrix4x4.CreateScale(2, 1, 1) * Matrix4x4.CreateRotationY(MathF.PI / 2)
            * Matrix4x4.CreateTranslation(5, 0, 0);
        var blocks = InstanceBlocks.Of(new Batch(Box(), [new Instance(model, Vector4.One)]));
        Assert.Equal(4.5f, blocks.Min(0).X, 4);
        Assert.Equal(5.5f, blocks.Max(0).X, 4);
        Assert.Equal(-1, blocks.Min(0).Z, 4);
        Assert.Equal(1, blocks.Max(0).Z, 4);
    }

    [Fact]
    public void OrientationTellsWhetherInstancesMirrorTheMesh()
    {
        var mirror = Matrix4x4.CreateScale(-1, 1, 1);
        Assert.Equal(1, InstanceBlocks.Of(new Batch(Box(), Row(3))).Orientation);
        var mirrored = Row(3).Select(i => i with { Model = mirror * i.Model }).ToArray();
        Assert.Equal(-1, InstanceBlocks.Of(new Batch(Box(), mirrored)).Orientation);
        // A rotation by 180 degrees keeps the winding, two mirrors cancel and one mirror among many mixes the batch.
        Assert.Equal(1, InstanceBlocks.Of(new Batch(Box(), [new Instance(Matrix4x4.CreateRotationY(MathF.PI), Vector4.One),
            new Instance(mirror * Matrix4x4.CreateScale(1, -1, 1), Vector4.One)])).Orientation);
        var mixed = Row(100);
        mixed[70] = mixed[70] with { Model = mirror * mixed[70].Model };
        Assert.Equal(0, InstanceBlocks.Of(new Batch(Box(), mixed)).Orientation);
    }

    [Fact]
    public void OrientationFollowsTheInstanceRevision()
    {
        var instances = new DynamicInstances(Row(2));
        var mesh = Box();
        Assert.Equal(1, InstanceBlocks.Of(instances.Bind(mesh)).Orientation);
        instances[1] = new Instance(Matrix4x4.CreateScale(1, 1, -1), Vector4.One);
        Assert.Equal(0, InstanceBlocks.Of(instances.Bind(mesh)).Orientation);
    }
}
