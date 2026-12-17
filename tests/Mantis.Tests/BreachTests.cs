using System.Runtime.CompilerServices;
using Mantis.Breach;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class BreachTests
{
    private const float Aspect = 16f / 9;

    [Fact]
    public void BreachChangesCollisionAndTheRenderedStonesTogether()
    {
        var ruins = new BreachScene(1);
        Assert.False(ruins.CanCross);
        Assert.True(ruins.IsBlocked(0, 1));
        CheckWall();

        ruins.Breach();
        Assert.True(ruins.CanCross);
        Assert.False(ruins.IsBlocked(0, 1));
        Assert.True(ruins.IsBlocked(3, 1));
        Assert.True(ruins.IsBlocked(0, 3.4f));
        CheckWall();

        void CheckWall()
        {
            var blocks = ruins.Draw(Aspect, 0).Batches.SelectMany(b => b.Instances)
                .Where(b => b.Model.Translation.Z == 0 && b.Model.M11 == 1 && b.Model.M22 == .45f)
                .ToArray();
            for (int row = 0; row < 8; row++)
                for (int x = -4; x <= 4; x++)
                {
                    float y = (row + .5f) * .45f;
                    bool rendered = blocks.Any(b =>
                        b.Model.Translation.X == x && Math.Abs(b.Model.Translation.Y - y) < .001f);
                    Assert.Equal(rendered, ruins.IsBlocked(x, y));
                }
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void OnlyOneRetainedInstanceBufferChangesAcrossABreach(int scale)
    {
        var ruins = new BreachScene(scale);
        var before = ruins.Draw(Aspect, 0).Batches.ToArray();
        Assert.Equal(0, ruins.RebuiltChunks);
        Assert.Equal(0, ruins.LastUploadBytes);
        Assert.Equal(before, ruins.Draw(Aspect, 0).Batches);

        ruins.Breach();
        var after = ruins.Draw(Aspect, 0).Batches.ToArray();
        Assert.Equal(1, ruins.RebuiltChunks);
        Assert.Equal(before.Length, after.Length);
        var change = Assert.Single(before.Zip(after), pair => pair.First != pair.Second);
        Assert.Same(change.First.Mesh, change.Second.Mesh);
        Assert.NotSame(change.First.Instances, change.Second.Instances);
        Assert.Equal(change.Second.Instances.Length * Unsafe.SizeOf<Instance>(), ruins.LastUploadBytes);

        ruins.Breach();
        Assert.Equal(0, ruins.RebuiltChunks);
        Assert.Equal(0, ruins.LastUploadBytes);
        Assert.Equal(after, ruins.Draw(Aspect, 0).Batches);
    }

    [Fact]
    public void CullingFollowsTheCameraAndLeavesGeometryIntact()
    {
        var ruins = new BreachScene(4);
        Assert.Equal(81, ruins.TotalChunks);
        var front = ruins.Draw(Aspect, 0).Batches.ToArray();
        Assert.InRange(ruins.VisibleChunks, 1, ruins.TotalChunks - 1);
        Assert.Equal(front.Sum(b => b.Instances.Length), ruins.VisibleInstances);
        Assert.True(ruins.VisibleInstances < ruins.TotalInstances);
        // Every wall shares one stone mesh. The pair of towers shares a second mesh.
        Assert.Equal(2, front.Select(batch => batch.Mesh).Distinct().Count());
        var back = ruins.Draw(Aspect, MathF.PI).Batches;
        Assert.NotEmpty(front.Except(back));
        Assert.Equal(front, ruins.Draw(Aspect, 0).Batches);
    }

    [Fact]
    public void TwoRunsProduceIdenticalBreachedGeometry()
    {
        var a = new BreachScene(1);
        var b = new BreachScene(1);
        a.Breach();
        b.Breach();
        var first = a.Draw(Aspect, 0).Batches;
        var second = b.Draw(Aspect, 0).Batches;
        Assert.Equal(first.Count, second.Count);
        for (int i = 0; i < first.Count; i++)
            Assert.Equal(first[i].Instances, second[i].Instances);
    }
}
