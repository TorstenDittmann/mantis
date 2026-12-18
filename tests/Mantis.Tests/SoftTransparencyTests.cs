using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class SoftTransparencyTests
{
    private static Batch Mist(float soft, RenderPass passes = RenderPass.Transparent) =>
        new(Geometry.Cube, [new Instance(Matrix4x4.Identity, new(1, 1, 1, .4f))]) { Passes = passes, SoftDistance = soft };

    private static Scene Lit(params Batch[] batches)
    {
        var scene = new Scene { Lighting = new Lighting() };
        scene.Batches.Add(new(Geometry.Cube, [new Instance(Matrix4x4.Identity, Vector4.One)]));
        scene.Batches.AddRange(batches);
        return scene;
    }

    [Fact]
    public void SoftTransparentDrawsScheduleTheCameraDepthOfEveryOpaqueSurface()
    {
        var hard = RenderGraph.ForScene(Lit(Mist(0)));
        Assert.False(hard.Has(FrameStage.Depth));

        var scene = Lit(Mist(.5f));
        var plan = RenderGraph.ForScene(scene);
        Assert.Equal(new[] { FrameStage.Shadow, FrameStage.Depth, FrameStage.Opaque, FrameStage.Transparent },
            plan.Stages.ToArray());
        Assert.True(plan.Produces(FrameResource.SceneDepth));
        Assert.True(RenderGraph.DepthCoversOpaque(scene));
        // Contact shadows alone keep the shadow casters only. Both share one cached plan.
        var contact = Lit(Mist(0));
        contact.SunShadows = new SunShadows { ContactLength = .3f };
        Assert.Same(plan, RenderGraph.ForScene(contact));
        Assert.False(RenderGraph.DepthCoversOpaque(contact));
    }

    [Fact]
    public void EmptySoftBatchesNeedNoDepth()
    {
        var empty = new Batch(Geometry.Cube, []) { Passes = RenderPass.Transparent, SoftDistance = 1 };
        var scene = Lit(empty);
        Assert.False(RenderGraph.ForScene(scene).Has(FrameStage.Depth));
        Assert.False(RenderGraph.DepthCoversOpaque(scene));
        Assert.True(RenderGraph.DepthCoversOpaque(new Scene { Lighting = new Lighting(), Atmosphere = new Atmosphere() }));
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(Batch.MaxSoftDistance * 2)]
    public void InvalidDistancesAreRejected(float soft) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(Lit(Mist(soft))));

    [Fact]
    public void SoftEdgesRequireTransparentLitDraws()
    {
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(Lit(Mist(.5f, RenderPass.Both))));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(Lit(Mist(.5f, RenderPass.Overlay))));
        var unlit = new Scene();
        unlit.Batches.Add(Mist(.5f));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(unlit));
        // The largest distance still fits the packed WebGL draw in millimeters.
        Assert.True(RenderGraph.ForScene(Lit(Mist(Batch.MaxSoftDistance))).Has(FrameStage.Depth));
        Assert.True(MathF.Round(Batch.MaxSoftDistance * 1000) * 256 < int.MaxValue);
    }
}
