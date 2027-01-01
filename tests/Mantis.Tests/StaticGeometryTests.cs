using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

[Collection(nameof(AllocationTests))]
public class StaticGeometryTests
{
    private static Instance At(float x, float z = .5f) =>
        new(Matrix4x4.CreateScale(.2f) * Matrix4x4.CreateTranslation(x, 0, z), Vector4.One);

    private static Lighting Light(float x = 0) =>
        new(Matrix4x4.CreateTranslation(-x, 0, 0), default, default, default, default);

    [Fact]
    public void IndependentTestsKeepOffscreenCastersAndRespectExplicitPasses()
    {
        var mesh = Geometry.Cube;
        var source = new Batch(mesh, [At(0)]);
        var (originalMesh, originalInstances) = source;
        Assert.Same(mesh, originalMesh);
        Assert.Equal(RenderPass.Both, source.Passes);
        var geometry = new StaticGeometry([
            source, new(mesh, [At(2)]), new(mesh, [At(1)]), new(mesh, [At(6)]),
            new(mesh, [At(2)]) { Passes = RenderPass.Color },
            new(mesh, [At(0)]) { Passes = RenderPass.Shadow }
        ]);
        var scene = new Scene { Lighting = Light(2) };
        geometry.AppendVisible(scene);
        Assert.Collection(scene.Batches,
            b => Assert.Equal(RenderPass.Color, b.Passes),
            b => Assert.Equal(RenderPass.Shadow, b.Passes),
            b => Assert.Equal(RenderPass.Both, b.Passes));
        Assert.Same(originalInstances, scene.Batches[0].Instances);
        scene.Lighting = null;
        scene.Batches.Clear();
        geometry.AppendVisible(scene);
        Assert.Equal(2, scene.Batches.Count);
        Assert.All(scene.Batches, b => Assert.Equal(RenderPass.Color, b.Passes));
    }

    [Fact]
    public void GroupedSelectionMatchesTheSameDrawsSubmittedIndividually()
    {
        var sky = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Sky };
        var draws = Enumerable.Range(-135, 271).Select(i => i switch
        {
            0 => new Batch(sky, [At(0, -100)]) { Passes = RenderPass.Color },
            _ => new Batch(Geometry.Cube, [At(i)]) { Passes = (i % 3) switch
            {
                0 => RenderPass.Transparent | RenderPass.Shadow,
                1 => RenderPass.Color,
                _ => RenderPass.Both
            } }
        }).ToArray();
        var grouped = new StaticGeometry(draws);
        var separate = draws.Select(b => new StaticGeometry([b])).ToArray();
        var scene = new Scene { LocalLights = [LocalLight.Point(new(95, 0, 0), Vector3.One, 4, shadows: true)] };
        for (int i = -120; i <= 120; i += 5)
        {
            scene.ViewProjection = Matrix4x4.CreateTranslation(-i, 0, 0);
            scene.Lighting = Light(-i);
            scene.LiveReflections.Clear();
            if (i % 2 == 0) scene.LiveReflections.Add(new(new(i, 0, 0), new(2), size: 32));
            scene.Batches.Clear();
            foreach (var draw in separate) draw.AppendVisible(scene);
            var expected = scene.Batches.ToArray();
            scene.Batches.Clear();
            grouped.AppendVisible(scene);
            Assert.Equal(expected, scene.Batches);
        }
    }

    [Fact]
    public void PartitionRetainsStableBuffersWithoutChangingSourceOrderOrAllocatingOnRedraw()
    {
        Instance[] instances = [At(20), At(0), At(21), At(.2f)];
        var geometry = new StaticGeometry([new Batch(Geometry.Cube, instances)], clusterSize: 2);
        Assert.Equal(2, geometry.ClusterCount);
        Assert.Equal(At(20), instances[0]);
        var scene = new Scene();
        geometry.AppendVisible(scene);
        var visible = Assert.Single(scene.Batches).Instances;
        Assert.Equal(new[] { At(0), At(.2f) }, visible);
        scene.Batches.Clear();
        long start = GC.GetAllocatedBytesForCurrentThread();
        geometry.AppendVisible(scene);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        Assert.Equal(0, allocated);
        Assert.Same(visible, Assert.Single(scene.Batches).Instances);
    }

    [Fact]
    public void SplitDataFollowsItsTransformIncludingChangesWhileHidden()
    {
        Instance[] items = [At(20), At(0), At(21), At(.2f)];
        Vector4[] data = [new(1), new(2), new(3), new(4)];
        var batch = new Batch(Geometry.Cube, items) { Data = data, Passes = RenderPass.Color };
        var geometry = new StaticGeometry([batch], 2);
        var scene = new Scene();
        Batch Show(float x)
        {
            scene.Batches.Clear();
            scene.ViewProjection = Matrix4x4.CreateTranslation(-x, 0, 0);
            geometry.AppendVisible(scene);
            RenderGraph.ForScene(scene);
            return Assert.Single(scene.Batches);
        }

        var near = Show(0);
        Assert.Equal(new[] { items[1], items[3] }, near.Instances);
        Assert.Equal(new[] { data[1], data[3] }, near.Data);
        var far = Show(20);
        Assert.Equal(new[] { items[2], items[0] }, far.Instances);
        Assert.Equal(new[] { data[2], data[0] }, far.Data);
        Assert.Equal(new[] { new Vector4(1), new(2), new(3), new(4) }, data);
        data[0] = new(99);
        data[3] = new(55);
        InstanceData.MarkChanged(data);
        Assert.Same(near.Data, Show(0).Data);
        Assert.Equal(new[] { data[1], data[3] }, near.Data);
        Assert.Equal(1ul, InstanceData.RevisionOf(near.Data!));
        Assert.Equal(0ul, InstanceData.RevisionOf(far.Data!));
        Assert.Same(far.Data, Show(20).Data);
        Assert.Equal(new[] { data[2], data[0] }, far.Data);
        Assert.Equal(1ul, InstanceData.RevisionOf(far.Data!));
        scene.Batches.Clear();
        long before = GC.GetAllocatedBytesForCurrentThread();
        geometry.AppendVisible(scene);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0, bytes);
        Assert.Equal(1ul, InstanceData.RevisionOf(far.Data!));
        Assert.Throws<ArgumentException>(() => new StaticGeometry([batch with { Data = [Vector4.One] }], 2));
        scene.Batches.Clear();
        new StaticGeometry([batch]).AppendVisible(scene);
        Assert.Same(data, Assert.Single(scene.Batches).Data);
    }

    [Fact]
    public void SwitchingVisibleClustersNeverReusesAnotherClustersPose()
    {
        var geometry = new StaticGeometry([new Batch(Geometry.Cube, [At(0), At(20)])], 1);
        var scene = new Scene();
        var history = new TemporalHistory();
        foreach (int x in new[] { 0, 20, 0 })
        {
            scene.Batches.Clear();
            scene.ViewProjection = Matrix4x4.CreateTranslation(-x, 0, 0);
            geometry.AppendVisible(scene);
            Assert.Equal(At(x), Assert.Single(Assert.Single(scene.Batches).Instances));
            history.Begin(scene, 128, 128, 0);
            Assert.Null(Assert.Single(history.ReplacedInstances));
            history.End(true);
        }
    }

    [Fact]
    public void ExplicitVertexBoundsAndOverlayAreIndependentOfTransformBounds()
    {
        var moved = new Batch(Geometry.Cube, [At(20), At(22)]) { Bounds = new(Vector3.Zero, Vector3.One) };
        var scene = new Scene();
        new StaticGeometry([moved], 1).AppendVisible(scene);
        Assert.Equal(2, scene.Batches.Count);
        scene.Batches.Clear();
        new StaticGeometry([moved]).AppendVisible(scene);
        Assert.Same(moved.Instances, Assert.Single(scene.Batches).Instances);

        scene.Batches.Clear();
        scene.ViewProjection = Matrix4x4.CreateTranslation(20, 0, 0);
        var overlay = new Batch(Geometry.Cube, [.. Enumerable.Range(0, 20).Select(i => At(i % 2 == 0 ? .3f : -.3f))])
            { Passes = RenderPass.Color | RenderPass.Overlay };
        new StaticGeometry([overlay], 1).AppendVisible(scene);
        Assert.Equal(overlay.Instances, scene.Batches.SelectMany(b => b.Instances));
        Assert.All(scene.Batches, b => Assert.Equal(RenderPass.Overlay, b.Passes));
    }

    [Fact]
    public void CameraOnlyTreeKeepsOrderAcrossEnclosedPartialAndRejectedGroups()
    {
        var input = Enumerable.Range(-80, 160).Select(i =>
            new Batch(Geometry.Cube, [At(i / 4f)]) { Passes = RenderPass.Color }).ToArray();
        var world = new StaticGeometry(input);
        var scene = new Scene();
        foreach (var scale in new[] { .01f, .06f, .2f, 1f, 5f })
        {
            scene.ViewProjection = Matrix4x4.CreateScale(scale, 1, 1);
            scene.Batches.Clear();
            scene.Batches.Add(input[0]);
            world.AppendVisible(scene);
            var separate = new Scene { ViewProjection = scene.ViewProjection };
            separate.Batches.Add(input[0]);
            foreach (var b in input) new StaticGeometry([b]).AppendVisible(separate);
            Assert.Equal(separate.Batches, scene.Batches);
        }
    }

    [Fact]
    public void BoundsIncludeOffCenterMeshAfterNonUniformScaleAndRotation()
    {
        var original = Geometry.Cube;
        var translated = original.Vertices.Select(v => v with { Position = v.Position + new Vector3(2, 0, 0) }).ToArray();
        var mesh = new Mesh(translated, original.Indices);
        // World center is above the frustum at y=1.7, but the long side reaches down to y=0.7.
        var model = Matrix4x4.CreateScale(-2, .15f, .1f) * Matrix4x4.CreateRotationZ(MathF.PI / 2)
            * Matrix4x4.CreateTranslation(0, 5.7f, .5f);
        var geometry = new StaticGeometry([new Batch(mesh, [new(model, Vector4.One)])]);
        var scene = new Scene();
        geometry.AppendVisible(scene);
        Assert.Same(mesh, Assert.Single(scene.Batches).Mesh);
    }

    [Theory]
    [InlineData(Surface.Water)]
    [InlineData(Surface.Smoke)]
    [InlineData(Surface.Sky)]
    public void NonCastersNeverEnterTheShadowPass(Surface surface)
    {
        var mesh = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = surface };
        var scene = new Scene { Lighting = Light() };
        new StaticGeometry([new(mesh, [At(0)])]).AppendVisible(scene);
        Assert.Equal(RenderPass.Color, Assert.Single(scene.Batches).Passes);
    }

    [Fact]
    public void WindPaddingCoversLeavesJustOutsideBothFrusta()
    {
        var cube = Geometry.Cube;
        var leaf = new Mesh(cube.Vertices, cube.Indices) { Surface = Surface.Foliage };
        var scene = new Scene { Lighting = Light() };
        new StaticGeometry([new(cube, [At(1.16f)]), new(leaf, [At(1.16f)])]).AppendVisible(scene);
        var visible = Assert.Single(scene.Batches);
        Assert.Same(leaf, visible.Mesh);
        Assert.Equal(RenderPass.Both, visible.Passes);
    }

    [Fact]
    public void PerspectiveCullsBehindNearAndBeyondFarPlanes()
    {
        var scene = new Scene { ViewProjection = Matrix4x4.CreatePerspectiveFieldOfView(1, 1, 1, 10) };
        var geometry = new StaticGeometry([new(Geometry.Cube, [At(0, 3), At(0, -.6f), At(0, -3), At(0, -12)])], 1);
        geometry.AppendVisible(scene);
        Assert.Equal(At(0, -3), Assert.Single(Assert.Single(scene.Batches).Instances));
    }
}
