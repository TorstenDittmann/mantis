using System.Numerics;
using Mantis.Graphics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ResidentShadowTests
{
    private static Batch Caster(float x = 0) => new(Geometry.Cube,
        [new(Matrix4x4.CreateTranslation(x, 0, .5f), Vector4.One)]) { Passes = RenderPass.Shadow };

    [Fact]
    public void ShadowOnlyPagesKeepMasksAndNeverRequestCameraDepth()
    {
        var scene = new Scene { Lighting = new Lighting(), HierarchicalDepth = true };
        var pages = new ResidentScene();
        pages.Add(Caster());
        pages.Add(Caster(1) with { ShadowCascades = 2 });
        pages.Add(Caster(2) with { ShadowMotion = ShadowVertexMotion.Eye });
        pages.AppendTo(scene);
        Assert.Equal(3, scene.Batches.Count);
        Assert.Equal(2, scene.Batches[1].ShadowCascades);
        Assert.Equal(ShadowVertexMotion.Eye, scene.Batches[2].ShadowMotion);
        Assert.All(scene.Batches, batch => Assert.Equal(RenderPass.Shadow, batch.Passes));
        Assert.False(RenderGraph.ForScene(scene).Has(FrameStage.Depth));
    }

    [Fact]
    public void LightPageBoundsIncludeEveryCellAndExplicitDisplacement()
    {
        var scene = new Scene();
        var pages = new ResidentScene { RefineVertexBounds = true };
        pages.Add(Caster(-30));
        pages.Add(Caster(0));
        pages.Add(Caster(0) with { Bounds = new(new(20), new(23)) });
        pages.AppendTo(scene);
        var first = scene.Batches[0].Resident!;
        Assert.True(first.Intersects(Matrix4x4.Identity));
        Assert.True(first.Intersects(Matrix4x4.CreateTranslation(30, 0, 0)));
        var displaced = scene.Batches[1].Resident!;
        Assert.False(displaced.Intersects(Matrix4x4.Identity));
        Assert.False(displaced.Refine);
    }

    [Fact]
    public void CellReachAndMeshSwitchMustBothPassAndReplacementIsAtomic()
    {
        var origin = new BatchBounds(Vector3.Zero, Vector3.Zero);
        var center = new BatchBounds(new(8, 0, 0), new(8, 0, 0));
        var pages = new ResidentScene();
        int handle = pages.Add(Caster(), [new(origin, 4, 9), new(center, 1, 5)]);
        var scene = new Scene { Lighting = new Lighting() };
        pages.AppendTo(scene);
        var batch = scene.Batches.Single();
        var page = batch.Resident!;
        Assert.False(GpuHost.CanCache(batch, false));
        Assert.True(GpuHost.CanCache(batch, true));
        var runs = new (int First, int Count)[1];
        foreach (var (x, count) in new[] { (3, 0), (4, 1), (7, 1), (8, 0), (9, 0), (-4, 0) })
            Assert.Equal(count, page.Visible(Matrix4x4.Identity, new(x, 0, 0), true, runs));
        Assert.Throws<ArgumentException>(() => pages.Replace(handle, Caster(), [new(origin), new(center, 3, 2)]));
        Assert.Throws<ArgumentException>(() => pages.Add(Caster(), new ResidentRange[17]));
        scene.Batches.Clear();
        pages.AppendTo(scene);
        Assert.Same(page, scene.Batches.Single().Resident);
        pages.Replace(handle, Caster(), [new(origin, 0, 2)]);
        scene.Batches.Clear();
        pages.AppendTo(scene);
        Assert.NotSame(page, scene.Batches.Single().Resident);
    }

    [Fact]
    public void CustomMotionClaimsDoNotFreezeDynamicArraysOrBuiltInWind()
    {
        var dynamic = new DynamicInstances(1).Bind(Geometry.Cube) with { ShadowMotion = ShadowVertexMotion.Fixed };
        Assert.False(GpuHost.CanCache(dynamic, true));
        var grass = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Foliage };
        Assert.False(GpuHost.CanCache(Caster() with { Mesh = grass, ShadowMotion = ShadowVertexMotion.Eye }, true));
    }
}
