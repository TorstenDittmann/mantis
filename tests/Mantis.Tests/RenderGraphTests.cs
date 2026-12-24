using System.Numerics;
using Mantis.Rendering;
using Xunit;
using Resource = Mantis.Rendering.FrameResource;
using Stage = Mantis.Rendering.FrameStage;

namespace Mantis.Tests;

[Collection(nameof(AllocationTests))]
public sealed class RenderGraphTests
{
    private const Resource External = Resource.Geometry | Resource.Atlas;
    private const Resource Colors = Resource.OpaqueColor | Resource.TransparentColor | Resource.GradedColor | Resource.HudColor;

    [Fact]
    public void CompilingReversedDeclarationsOrdersDependenciesAndOwnsAnIndependentCopy()
    {
        RenderNode[] forward =
        [
            new(Stage.Shadow, External, Resource.ShadowDepth),
            new(Stage.Opaque, External | Resource.ShadowDepth, Resource.WorldDepth | Resource.OpaqueColor),
            new(Stage.Transparent, External | Resource.WorldDepth | Resource.OpaqueColor, Resource.TransparentColor),
            new(Stage.PostProcess, Resource.TransparentColor, Resource.GradedColor),
            new(Stage.Hud, External | Resource.GradedColor, Resource.HudColor)
        ];
        var reversed = forward.Reverse().ToArray();
        var original = reversed.ToArray();
        var plan = RenderGraph.Compile(reversed);
        Assert.Equal(original, reversed);
        reversed[0] = default;
        Assert.Equal(forward, plan.Nodes.ToArray());
        Assert.Equal(RenderGraph.Compile(forward).Stages.ToArray(), plan.Stages.ToArray());
        Assert.Equal(new[] { Stage.Shadow, Stage.Opaque, Stage.Transparent, Stage.PostProcess, Stage.Hud },
            plan.Stages.ToArray());
        Assert.Equal(0x54321, plan.PackedStages);
        Assert.False(plan.Has((Stage)33)); // A shift by 33 would otherwise alias stage 1.
    }

    [Fact]
    public void IndependentReadyPassesKeepDeclarationOrder()
    {
        var a = new RenderNode(Stage.Opaque, External, Resource.OpaqueColor);
        var b = new RenderNode(Stage.Shadow, Resource.Geometry, Resource.ShadowDepth);
        var dependent = new RenderNode(Stage.PostProcess, Resource.OpaqueColor | Resource.ShadowDepth,
            Resource.GradedColor);
        Assert.Equal(new[] { a, b, dependent }, RenderGraph.Compile(dependent, a, b).Nodes.ToArray());
        Assert.Equal(new[] { b, a, dependent }, RenderGraph.Compile(dependent, b, a).Nodes.ToArray());
    }

    [Fact]
    public void InvalidGraphsFailWithoutReorderingTheInput()
    {
        static void Reject(params RenderNode[] nodes)
        {
            var original = nodes.ToArray();
            Assert.ThrowsAny<ArgumentException>(() => RenderGraph.Compile(nodes));
            Assert.Equal(original, nodes);
        }

        var world = new RenderNode(Stage.Opaque, External, Resource.OpaqueColor | Resource.WorldDepth);
        Reject();
        Reject(world, new(Stage.Opaque, Resource.Geometry, Resource.ShadowDepth)); // duplicate stage
        Reject(world, new(Stage.Hud, Resource.OpaqueColor, Resource.WorldDepth | Resource.HudColor)); // shared depth
        Reject(world, new(Stage.Hud, Resource.GradedColor, Resource.HudColor)); // missing producer
        Reject(new RenderNode(Stage.Opaque, Resource.OpaqueColor, Resource.OpaqueColor)); // self-cycle
        Reject(world,
            new(Stage.PostProcess, Resource.TransparentColor, Resource.GradedColor),
            new(Stage.Transparent, Resource.GradedColor, Resource.TransparentColor)); // cycle after a valid root
        Reject(new RenderNode(Stage.Opaque, External, Resource.None));
        Reject(new RenderNode(Stage.Opaque, Resource.Geometry, Resource.Atlas));
        Reject(new RenderNode((Stage)0, External, Resource.OpaqueColor));
        Reject(new RenderNode((Stage)99, External, Resource.OpaqueColor));
        Reject(new RenderNode(Stage.Opaque, (Resource)(1 << 17), Resource.OpaqueColor));
        Reject(new RenderNode(Stage.Opaque, External, (Resource)(1 << 17)));
        Reject(new RenderNode((Stage)13, External, Resource.OpaqueColor));
    }

    private static Batch MakeBatch(RenderPass passes) =>
        new(Geometry.Cube, [new Instance(Matrix4x4.Identity, Vector4.One)]) { Passes = passes };

    private static void Configure(Scene scene, int mask)
    {
        scene.Batches.Clear();
        scene.Lighting = (mask & 1) != 0 ? new Lighting() : null;
        scene.PostTint = (mask & 4) != 0 ? new Vector3(0, .5f, 1) : null;
        // Submit in reverse draw order. The graph must leave game-owned lists and instances alone.
        if ((mask & 8) != 0) scene.Batches.Add(MakeBatch(RenderPass.Overlay));
        if ((mask & 2) != 0) scene.Batches.Add(MakeBatch(RenderPass.Transparent | RenderPass.Shadow));
        scene.Batches.Add(MakeBatch(RenderPass.Both));
    }

    [Fact]
    public void AllSixteenSceneVariantsRouteTheLatestColorAndReusePlansAcrossChanges()
    {
        var scene = new Scene();
        var plans = new RenderPlan[16];
        for (int mask = 0; mask < plans.Length; mask++)
        {
            Configure(scene, mask);
            var batches = scene.Batches.ToArray();
            var expected = new List<Stage>();
            if ((mask & 1) != 0) expected.Add(Stage.Shadow);
            expected.Add(Stage.Opaque);
            if ((mask & 2) != 0) expected.Add(Stage.Transparent);
            if ((mask & 4) != 0) expected.Add(Stage.PostProcess);
            if ((mask & 8) != 0) expected.Add(Stage.Hud);

            var plan = plans[mask] = RenderGraph.ForScene(scene);
            Assert.Equal(batches, scene.Batches.ToArray());
            Assert.Equal(expected.ToArray(), plan.Stages.ToArray());
            Assert.Equal(expected.Count, plan.Nodes.Length);
            foreach (var stage in Enum.GetValues<Stage>())
                Assert.Equal(expected.Contains(stage), plan.Has(stage));
            var available = External;
            var lastColor = Resource.None;
            int packed = 0;
            for (int i = 0; i < expected.Count; i++)
            {
                var node = plan.Nodes[i];
                Assert.Equal(expected[i], node.Stage);
                Assert.Equal(Resource.None, node.Reads & ~available);
                Assert.Equal(Resource.None, node.Writes & available);
                Assert.Equal(lastColor, node.Reads & Colors);
                if (node.Stage is Stage.Opaque or Stage.Transparent)
                {
                    Assert.Equal((mask & 1) != 0, node.Reads.HasFlag(Resource.ShadowDepth));
                    Assert.True(node.Reads.HasFlag(External));
                }
                if (node.Stage == Stage.Opaque) Assert.True(node.Writes.HasFlag(Resource.WorldDepth));
                if (node.Stage == Stage.Transparent)
                    Assert.True(node.Reads.HasFlag(Resource.WorldDepth));
                lastColor = node.Stage switch
                {
                    Stage.Shadow => Resource.None,
                    Stage.Opaque => Resource.OpaqueColor,
                    Stage.Transparent => Resource.TransparentColor,
                    Stage.PostProcess => Resource.GradedColor,
                    Stage.Hud => Resource.HudColor,
                    _ => throw new InvalidOperationException()
                };
                Assert.Equal(lastColor, node.Writes & Colors);
                available |= node.Writes;
                packed |= (int)node.Stage << (4 * i);
            }
            Assert.Equal(packed, plan.PackedStages);
        }
        for (int mask = 15; mask >= 0; mask--)
        {
            Configure(scene, mask);
            Assert.Same(plans[mask], RenderGraph.ForScene(scene));
            var fresh = new Scene();
            Configure(fresh, mask);
            Assert.Same(plans[mask], RenderGraph.ForScene(fresh));
        }
    }

    [Fact]
    public void EmptyBatchesDoNotActivateOptionalStagesAndRemovingTheLastDrawRestoresTheBasicPlan()
    {
        var scene = new Scene();
        var basic = RenderGraph.ForScene(scene);
        Assert.Equal(new[] { Stage.Opaque }, basic.Stages.ToArray());
        scene.Batches.Add(new(Geometry.Cube, []) { Passes = RenderPass.Transparent });
        scene.Batches.Add(new(Geometry.Cube, []) { Passes = RenderPass.Overlay });
        var empty = new Mesh(Geometry.Cube.Vertices, []);
        scene.Batches.Add(new(empty, MakeBatch(RenderPass.Color).Instances) { Passes = RenderPass.Transparent });
        scene.Batches.Add(new(empty, MakeBatch(RenderPass.Color).Instances) { Passes = RenderPass.Overlay });
        Assert.Same(basic, RenderGraph.ForScene(scene));
        scene.Batches.Clear();
        scene.Batches.Add(MakeBatch(RenderPass.Transparent));
        scene.Batches.Add(MakeBatch(RenderPass.Overlay));
        Assert.Equal(0x532, RenderGraph.ForScene(scene).PackedStages);
        scene.Batches.RemoveAt(0);
        Assert.Equal(0x52, RenderGraph.ForScene(scene).PackedStages);
        scene.Batches.RemoveAt(0);
        Assert.Same(basic, RenderGraph.ForScene(scene));
    }

    [Theory]
    [InlineData(RenderPass.Transparent | RenderPass.Color)]
    [InlineData(RenderPass.Transparent | RenderPass.Overlay)]
    [InlineData(RenderPass.Transparent | RenderPass.Both)]
    [InlineData((RenderPass)16)]
    public void ContradictoryPassesAreRejectedEvenAfterAllStagesAreActive(RenderPass passes)
    {
        var scene = new Scene();
        Configure(scene, 15);
        scene.Batches.Add(MakeBatch(passes));
        Assert.ThrowsAny<ArgumentException>(() => RenderGraph.ForScene(scene));
    }

    [Theory]
    [InlineData(-.01f, 0f, .5f)]
    [InlineData(1f, 1.01f, 0f)]
    [InlineData(.1f, .1f, float.NaN)]
    [InlineData(float.PositiveInfinity, .5f, .5f)]
    [InlineData(0f, float.NegativeInfinity, 1f)]
    public void PostTintRejectsOutOfRangeAndNonFiniteComponents(float red, float green, float blue)
    {
        Assert.ThrowsAny<ArgumentException>(() =>
        {
            var scene = new Scene { PostTint = new Vector3(red, green, blue) };
            RenderGraph.ForScene(scene);
        });
    }

    [Fact]
    public void RepeatedFramePlanningUsesNoManagedAllocations()
    {
        static int Visit(Scene[] scenes)
        {
            int sum = 0;
            for (int repeat = 0; repeat < 16; repeat++)
                foreach (var scene in scenes)
                {
                    var plan = RenderGraph.ForScene(scene);
                    sum += (int)plan.PackedStages + plan.Stages.Length + plan.Nodes.Length + (plan.Has(Stage.Hud) ? 1 : 0);
                }
            return sum;
        }

        var scenes = new Scene[16];
        for (int i = 0; i < scenes.Length; i++) Configure(scenes[i] = new Scene(), i);
        int expected = Visit(scenes);
        long start = GC.GetAllocatedBytesForCurrentThread();
        int actual = Visit(scenes);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        Assert.Equal(expected, actual);
        Assert.Equal(0, allocated);
    }
}
