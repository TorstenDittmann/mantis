using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class LodHierarchyTests
{
    private static readonly BatchBounds Origin = new(Vector3.Zero, Vector3.Zero);
    private static Batch Box(float x, int count = 1) => new(Geometry.Cube, Enumerable.Repeat(
        new Instance(Matrix4x4.CreateTranslation(x, 0, 0), Vector4.One), count).ToArray());

    [Fact]
    public void NestedDecisionsPartitionEachBranchIncludingBoundariesAndPicking()
    {
        var lod = new LodHierarchy();
        var child = lod.Add(Box(0, 65) with { Id = "near" });
        var mid = lod.Group([child], 3, _ => Box(0) with { Id = "middle" }, Origin);
        var offset = new Vector3(0, 0, 1);
        lod.Group([mid, lod.Add(Box(1))], 5, _ => Box(0) with { Id = "far" }, new(offset, offset), until: 10);
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(new(0, 0, 4), Vector3.Zero, Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(1, 1, .1f, 20),
            Lighting = new Lighting()
        };
        lod.AppendTo(scene);
        var packed = scene.Batches.ToArray();
        foreach (var (z, expected, id) in new[] { (2.99f, 66, "near"), (3, 2, "middle"),
            (5.99f, 2, "middle"), (6, 1, "far"), (10.5f, 0, null), (2, 66, "near") })
        {
            var eye = new Vector3(0, 0, z);
            scene.Lighting = new Lighting { EyeTime = new(eye, 0) };
            scene.Batches.Clear();
            lod.AppendTo(scene);
            Assert.Equal(packed, scene.Batches);
            int visible = 0;
            foreach (var batch in scene.Batches)
            {
                var page = batch.Resident!;
                var runs = new (int First, int Count)[page.BlockCount];
                int n = page.Visible(Matrix4x4.Identity, eye, false, runs);
                visible += runs.Take(n).Sum(r => r.Count);
            }
            Assert.Equal(expected, visible);
            Assert.Equal(id, ScenePicker.Pick(scene, 16, 16, 8, 8).Hit?.Object.ObjectId);
        }
    }

    [Fact]
    public void EditsRebuildOnlyDependentProxiesAndRemoveEmptyGroups()
    {
        var lod = new LodHierarchy();
        int[] calls = [0, 0, 0];
        Batch Proxy(int i, IReadOnlyList<Batch> children)
        {
            calls[i]++;
            return LodProxy.Clustered(children, 10);
        }
        var a = lod.Add(Box(1));
        var b = lod.Add(Box(2));
        var left = lod.Group([a], 5, items => Proxy(0, items));
        var right = lod.Group([b], 5, items => Proxy(1, items));
        var root = lod.Group([left, right], 20, items => Proxy(2, items));
        var scene = new Scene { Lighting = new Lighting() };
        lod.AppendTo(scene);
        Assert.Equal([1, 1, 1], calls);
        var page = scene.Batches.Single().Resident!;
        Assert.Equal(5, page.BlockCount);
        Assert.True(page.Blocks.Length > page.BlockCount);
        lod.Replace(a, Box(5));
        lod.Replace(a, Box(4));
        scene.Batches.Clear();
        lod.AppendTo(scene);
        Assert.Equal([2, 1, 2], calls);
        var proxy = scene.Batches.Single().Instances.Last();
        Assert.Equal(3, proxy.Model.M41);
        Assert.Equal(3, proxy.Model.M11);
        Assert.True(lod.Remove(a));
        Assert.False(lod.Remove(left));
        scene.Batches.Clear();
        lod.AppendTo(scene);
        Assert.Equal([2, 1, 3], calls);
        Assert.Equal(3, scene.Batches.Single().Instances.Length);
        Assert.True(lod.Remove(root));
        Assert.False(lod.Remove(b));
        scene.Batches.Clear();
        lod.AppendTo(scene);
        Assert.Empty(scene.Batches);
    }

    [Fact]
    public void RemovingDeepBranchRestoresNestingCapacity()
    {
        var lod = new LodHierarchy();
        int deep = lod.Add(Box(0));
        for (int i = 1; i < 16; i++) deep = lod.Group([deep], i, items => items[0]);
        var root = lod.Group([deep, lod.Add(Box(1))], 16, items => items[0]);
        Assert.Throws<ArgumentException>(() => lod.Group([root], 17, items => items[0]));
        Assert.True(lod.Remove(deep));
        lod.Group([root], 17, items => items[0]);
        var scene = new Scene { Lighting = new Lighting() };
        lod.AppendTo(scene);
        Assert.Equal(3, scene.Batches.Single().Instances.Length);
    }

    [Fact]
    public void InvalidGroupingAndReplacementLeaveExistingTreeUsable()
    {
        var lod = new LodHierarchy();
        int a = lod.Add(Box(0));
        Assert.Throws<ArgumentException>(() => lod.Group([a, a], 1, items => items[0]));
        Assert.Throws<ArgumentException>(() => lod.Group([a, 0], 1, items => items[0]));
        Assert.Throws<ArgumentOutOfRangeException>(() => lod.Group([a], float.NaN, items => items[0]));
        Assert.Throws<ArgumentException>(() => lod.Replace(a, Box(0) with { Data = [] }));
        int group = lod.Group([a], 1, items => items[0]);
        Assert.Throws<ArgumentException>(() => lod.Group([a], 1, items => items[0]));
        Assert.Throws<ArgumentOutOfRangeException>(() => lod.Replace(group, Box(0)));
        Assert.Throws<ArgumentException>(() => LodProxy.Clustered([Box(1), Box(2) with { Data = [default] }], 2));
        var scene = new Scene { Lighting = new Lighting() };
        lod.AppendTo(scene);
        Assert.Equal(2, scene.Batches.Single().Instances.Length);
    }
}
