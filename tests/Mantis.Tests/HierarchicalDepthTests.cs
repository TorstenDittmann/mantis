using System.Numerics;
using Mantis.Graphics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class HierarchicalDepthTests
{
    [Fact]
    public void OnlyLitReceiversRequestAnExtraDepthPass()
    {
        var scene = new Scene { HierarchicalDepth = true };
        var walls = new ResidentScene { Occluder = true };
        var detail = new ResidentScene();
        var cell = new Batch(Geometry.Cube, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color };
        walls.Add(cell);
        detail.Add(cell);
        walls.AppendTo(scene);
        detail.AppendTo(scene);
        Assert.False(RenderGraph.ForScene(scene).Has(FrameStage.Depth));
        scene.Lighting = new(Matrix4x4.Identity, default, default, default, default);
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.Depth));
        scene.HierarchicalDepth = false;
        Assert.False(RenderGraph.ForScene(scene).Has(FrameStage.Depth));
        scene.HierarchicalDepth = true;
        scene.Batches.Clear();
        walls.AppendTo(scene);
        Assert.False(RenderGraph.ForScene(scene).Has(FrameStage.Depth));
    }

    [Theory]
    [InlineData(1, 1, 8)]
    [InlineData(5, 3, 6 + 2 + 6)]
    [InlineData(1600, 900, 480257)]
    public void PackedLevelsRoundUpAtEveryEdge(int width, int height, int texels) =>
        Assert.Equal(4 * (18 + texels), GpuHost.HierarchySize(width, height));
}
