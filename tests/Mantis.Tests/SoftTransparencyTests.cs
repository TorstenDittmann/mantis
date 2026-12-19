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

        // Soft edges read depth after the opaque pass, so the opaque pass provides it without a prepass.
        var scene = Lit(Mist(.5f));
        var plan = RenderGraph.ForScene(scene);
        Assert.Equal(new[] { FrameStage.Shadow, FrameStage.Opaque, FrameStage.Transparent }, plan.Stages.ToArray());
        Assert.True(plan.Produces(FrameResource.SceneDepth));
        Assert.True((plan.Nodes[1].Writes & FrameResource.SceneDepth) != 0);
        Assert.True((plan.Nodes[2].Reads & FrameResource.SceneDepth) != 0);
        Assert.True(RenderGraph.DepthCoversOpaque(scene));
        // Contact shadows read depth during the opaque pass and keep the shadow casters only.
        var contact = Lit(Mist(0));
        contact.SunShadows = new SunShadows { ContactLength = .3f };
        var early = RenderGraph.ForScene(contact);
        Assert.Equal(new[] { FrameStage.Shadow, FrameStage.Depth, FrameStage.Opaque, FrameStage.Transparent },
            early.Stages.ToArray());
        Assert.Equal(0, (int)(early.Nodes[2].Writes & FrameResource.SceneDepth));
        Assert.False(RenderGraph.DepthCoversOpaque(contact));
        // With both, the prepass serves soft edges too.
        contact.Batches[0] = Mist(.5f);
        Assert.Equal(early.Nodes.ToArray(), RenderGraph.ForScene(contact).Nodes.ToArray());
        Assert.True(RenderGraph.DepthCoversOpaque(contact));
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
        Assert.True(RenderGraph.ForScene(Lit(Mist(Batch.MaxSoftDistance))).Produces(FrameResource.SceneDepth));
        Assert.True(MathF.Round(Batch.MaxSoftDistance * 1000) * 256 < int.MaxValue);
    }
}
