using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class HdrTests
{
    private static readonly Mesh Pbr = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(Vector4.One, 0, .5f, Emissive: new Vector3(4, 2, 1))
    };
    private static readonly Instance[] Instances = [new(Matrix4x4.Identity, Vector4.One)];

    [Fact]
    public void ZeroStopsEnablesPostWithoutTintAndNullRestoresTheOriginalPlan()
    {
        var scene = new Scene { Lighting = new Lighting() };
        scene.Add(Pbr, Instances);
        Assert.Null(scene.HdrExposure);
        var original = RenderGraph.ForScene(scene);
        Assert.False(original.Has(FrameStage.PostProcess));

        scene.HdrExposure = 0;
        Assert.Null(scene.PostTint);
        var hdr = RenderGraph.ForScene(scene);
        Assert.Equal(new[] { FrameStage.Shadow, FrameStage.Opaque, FrameStage.PostProcess }, hdr.Stages.ToArray());
        Assert.Equal(FrameResource.OpaqueColor, hdr.Nodes[^1].Reads);
        Assert.Equal(FrameResource.GradedColor, hdr.Nodes[^1].Writes);

        scene.HdrExposure = null;
        Assert.Same(original, RenderGraph.ForScene(scene));
    }

    [Fact]
    public void InvalidStopsAreRejectedEvenWithAnExistingTintPlan()
    {
        var scene = new Scene { Lighting = new Lighting(), PostTint = Vector3.One };
        scene.Add(Pbr, Instances);
        var plan = RenderGraph.ForScene(scene);
        float[] invalid = [MathF.BitDecrement(-12), MathF.BitIncrement(12),
            float.NaN, float.NegativeInfinity, float.PositiveInfinity];
        foreach (float stops in invalid)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                scene.HdrExposure = stops;
                RenderGraph.ForScene(scene);
            });
            scene.HdrExposure = null;
            Assert.Same(plan, RenderGraph.ForScene(scene));
        }
    }

    [Fact]
    public void HdrRequiresLightingEvenWithoutWorldBatches()
    {
        var scene = new Scene { HdrExposure = 0 };
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        scene.Lighting = new Lighting();
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.PostProcess));
        scene.Lighting = null;
        scene.HdrExposure = null;
        Assert.False(RenderGraph.ForScene(scene).Has(FrameStage.PostProcess));
    }

    [Theory]
    [InlineData(RenderPass.Color)]
    [InlineData(RenderPass.Both)]
    [InlineData(RenderPass.Transparent)]
    [InlineData(RenderPass.Transparent | RenderPass.Shadow)]
    public void EveryDrawableWorldBatchNeedsPbrWhenHdrIsActive(RenderPass pass)
    {
        var scene = new Scene { Lighting = new Lighting(), PostTint = Vector3.One };
        scene.Add(Pbr, Instances);
        scene.Batches.Add(new(Geometry.Cube, Instances) { Passes = pass });
        var legacy = RenderGraph.ForScene(scene);
        scene.HdrExposure = 0;
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        scene.Batches[1] = new(Pbr, Instances) { Passes = pass };
        Assert.Same(legacy, RenderGraph.ForScene(scene));
    }

    [Fact]
    public void LegacyHudShadowAndEmptyDrawsDoNotRequirePbr()
    {
        var scene = new Scene { Lighting = new Lighting(), HdrExposure = 1 };
        scene.Batches.Add(new(Geometry.Cube, Instances) { Passes = RenderPass.Overlay });
        scene.Batches.Add(new(Geometry.Cube, Instances) { Passes = RenderPass.Shadow });
        scene.Batches.Add(new(Geometry.Cube, Instances) { Passes = RenderPass.None });
        var plan = RenderGraph.ForScene(scene);
        Assert.Equal(new[] { FrameStage.Shadow, FrameStage.Opaque, FrameStage.PostProcess, FrameStage.Hud },
            plan.Stages.ToArray());
        var empty = new Mesh(Geometry.Cube.Vertices, []);
        foreach (var pass in new[] { RenderPass.Color, RenderPass.Both, RenderPass.Transparent })
        {
            scene.Batches.Add(new(Geometry.Cube, []) { Passes = pass });
            scene.Batches.Add(new(empty, Instances) { Passes = pass });
        }
        Assert.Same(plan, RenderGraph.ForScene(scene));
    }

    // Only the four lit post-processing combinations in the 16-plan cache can receive HDR.
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ExposureAndTintShareOnePostStageAndTheExistingPlan(bool transparent, bool hud)
    {
        var scene = new Scene { Lighting = new Lighting(), PostTint = Vector3.One };
        scene.Add(Pbr, Instances);
        if (transparent) scene.Batches.Add(new(Pbr, Instances) { Passes = RenderPass.Transparent });
        if (hud) scene.Batches.Add(new(Geometry.Cube, Instances) { Passes = RenderPass.Overlay });
        var plan = RenderGraph.ForScene(scene);
        var post = Assert.Single(plan.Nodes.ToArray(), n => n.Stage == FrameStage.PostProcess);
        Assert.Equal(transparent ? FrameResource.TransparentColor : FrameResource.OpaqueColor, post.Reads);
        if (hud) Assert.True(plan.Nodes[^1].Reads.HasFlag(FrameResource.GradedColor));

        foreach (float stops in new[] { -12f, -.25f, 0f, 2.5f, 12f })
        {
            scene.HdrExposure = stops;
            scene.PostTint = null;
            Assert.Same(plan, RenderGraph.ForScene(scene));
            scene.PostTint = new Vector3(.8f, .9f, 1);
            Assert.Same(plan, RenderGraph.ForScene(scene));
        }
        scene.HdrExposure = null;
        Assert.Same(plan, RenderGraph.ForScene(scene));
    }
}
