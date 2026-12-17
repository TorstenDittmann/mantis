using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class TransparentCullingTests
{
    private const RenderPass Casting = RenderPass.Transparent | RenderPass.Shadow;

    private static Instance At(float x, float y = 0, float z = .5f) =>
        new(Matrix4x4.CreateScale(.2f) * Matrix4x4.CreateTranslation(x, y, z), new(1, 1, 1, .5f));

    [Fact]
    public void StaticClustersKeepBlendingOrderAndCullLightAndCameraIndependently()
    {
        Instance[] order = [At(.8f), At(-.8f), At(2), At(-3), At(0)];
        var geometry = new StaticGeometry([new(Geometry.Cube, order) { Passes = Casting }], clusterSize: 1);
        var scene = new Scene
        {
            Lighting = new Lighting(Matrix4x4.CreateTranslation(-1.5f, 0, 0), default, default, default, default)
        };
        geometry.AppendVisible(scene);
        Assert.Equal(new[] { Casting, RenderPass.Transparent, RenderPass.Shadow, RenderPass.Transparent },
            scene.Batches.Select(b => b.Passes));
        Assert.Equal(new[] { At(.8f), At(-.8f), At(2), At(0) }, scene.Batches.SelectMany(b => b.Instances));

        var first = scene.Batches[0].Instances;
        scene.Batches.Clear();
        scene.Lighting = null;
        geometry.AppendVisible(scene);
        Assert.All(scene.Batches, b => Assert.Equal(RenderPass.Transparent, b.Passes));
        Assert.Equal(new[] { At(.8f), At(-.8f), At(0) }, scene.Batches.SelectMany(b => b.Instances));
        Assert.Same(first, scene.Batches[0].Instances);
    }

    [Theory]
    [InlineData(RenderPass.Transparent)]
    [InlineData(Casting)]
    public void WallEditsAndDistanceChangeOnlyTheRequestedCameraDraw(RenderPass mask)
    {
        var world = new VoxelWorld();
        world.Set(0, 0, 0, 1);
        using var walls = new VoxelGeometry(world, _ => Vector4.One);
        var full = new Batch(Geometry.Cube, [At(.5f, .5f, 5)]) { Passes = mask };
        var distant = new Mesh(Geometry.Cube.Vertices[..3], [0, 1, 2]);
        var group = new LodGroup(full, distant, switchDistance: 4);
        var scene = new Scene { Lighting = new Lighting(Matrix4x4.CreateScale(.1f), default, default, default, default) };
        var shadow = mask & RenderPass.Shadow;
        Batch[] casters = shadow == RenderPass.None ? [] : [full with { Passes = shadow }];

        Assert.Equal(new VisibilityDecision(shadow, false, true), Draw(-3));
        Assert.Equal(casters, scene.Batches);
        Assert.False(RenderGraph.ForScene(scene).Has(FrameStage.Transparent));
        world.Set(0, 0, 0, 0);
        Assert.Equal(new VisibilityDecision(mask, true, false), Draw(-3));
        Assert.Equal(new Batch(distant, full.Instances) { Passes = RenderPass.Transparent }, scene.Batches[0]);
        Assert.Equal(casters, scene.Batches.Skip(1));
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.Transparent));
        Assert.Equal(new VisibilityDecision(mask, false, false), Draw(4));
        Assert.Equal(full, Assert.Single(scene.Batches));

        VisibilityDecision Draw(float z)
        {
            Vector3 eye = new(.5f, .5f, z);
            scene.Batches.Clear();
            scene.ViewProjection = new CameraPose(eye, eye + Vector3.UnitZ, MathF.PI / 2).ViewProjection(1);
            return group.AppendVisible(scene, eye, walls);
        }
    }

    [Theory]
    [InlineData(Surface.Smoke)]
    [InlineData(Surface.Water)]
    public void NonCastingSurfacesKeepOnlyTheTransparentPass(Surface surface)
    {
        var mesh = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = surface };
        var source = new Batch(mesh, [At(0)]) { Passes = Casting };
        var scene = new Scene { Lighting = new Lighting(Matrix4x4.Identity, default, default, default, default) };
        new StaticGeometry([source]).AppendVisible(scene);
        new LodGroup(source).AppendVisible(scene, Vector3.Zero);
        Assert.Equal(2, scene.Batches.Count);
        Assert.All(scene.Batches, b => Assert.Equal(source with { Passes = RenderPass.Transparent }, b));
    }

    [Theory]
    [InlineData(RenderPass.Color | RenderPass.Transparent)]
    [InlineData(RenderPass.Overlay | RenderPass.Transparent)]
    [InlineData(RenderPass.Both | RenderPass.Transparent)]
    public void RejectMixedCameraOrOverlayPassesBeforeCulling(RenderPass mask)
    {
        var source = new Batch(Geometry.Cube, [At(10)]) { Passes = mask };
        Assert.Throws<ArgumentException>(() => new StaticGeometry([source]));
        Assert.Throws<ArgumentException>(() => new LodGroup(source));
    }
}
