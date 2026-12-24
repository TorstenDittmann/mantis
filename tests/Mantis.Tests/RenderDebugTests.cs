using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class RenderDebugTests
{
    [Fact]
    public void PassNamesFollowTheViewsAndRejectUnknownNames()
    {
        Assert.Equal(["albedo", "normals", "roughness", "depth", "ids", "direct", "indirect", "reflections", "shadows",
            "motion", "overdraw", "probes"], RenderDebug.Passes);
        for (int i = 0; i < RenderDebug.Passes.Count; i++)
        {
            var view = (DebugView)(i + 1);
            Assert.Equal(view, RenderDebug.Parse(RenderDebug.Passes[i]));
            Assert.Equal(RenderDebug.Passes[i], RenderDebug.Name(view));
        }
        Assert.Equal(DebugView.ObjectIds, RenderDebug.Parse("object-ids"));
        Assert.Contains("Expected albedo", Assert.Throws<ArgumentException>(() => RenderDebug.Parse("albedos")).Message);
    }

    [Fact]
    public void EveryDrawHasItsOwnColorAndDecodesBack()
    {
        var seen = new HashSet<(byte, byte, byte)>();
        for (int draw = 0; draw <= RenderDebug.MaxDraws; draw++)
        {
            var (r, g, b) = RenderDebug.DrawColor(draw);
            Assert.True(seen.Add((r, g, b)));
            Assert.NotEqual((0, 0, 0), (r, g, b));
            Assert.Equal(draw, RenderDebug.DrawOf(r, g, b));
        }
        // Neighboring draws differ in every channel, so a capture shows them apart.
        var (r0, g0, b0) = RenderDebug.DrawColor(0);
        var (r1, g1, b1) = RenderDebug.DrawColor(1);
        Assert.True(r0 != r1 && g0 != g1 && b0 != b1);
        Assert.Equal((0x9e, 0x37, 0x79), RenderDebug.DrawColor(0));
        Assert.Equal(-1, RenderDebug.DrawOf(0, 0, 0));
        // Most colors belong to no draw, such as a filtered edge between two.
        Assert.Equal(-1, RenderDebug.DrawOf(1, 2, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderDebug.DrawColor(RenderDebug.MaxDraws + 1));
    }

    [Fact]
    public void DepthAndMotionDecodeToWorldAndPixelUnits()
    {
        Assert.Equal(float.PositiveInfinity, RenderDebug.Distance(0));
        Assert.Equal(0, RenderDebug.Distance(255), 4);
        Assert.Equal(RenderDebug.FarDistance, RenderDebug.Distance(1) * 1.03f, RenderDebug.FarDistance * .03f);
        // Ten units away: 255 (1 - log2 11 / log2 1025).
        Assert.Equal(10, RenderDebug.Distance(166), 0);

        // On a 3 × 1 frame half an NDC unit right is 0.75 pixels and a quarter up 0.125 pixels,
        // four NDC units left 6 pixels. Each pixel moves its channel by eight steps.
        float[] vectors = [.5f, .25f, .3f, 1, 0, 0, 1, .5f, -4, 0, 0, 0];
        var rgba = new byte[12];
        RenderDebug.EncodeMotion(vectors, 3, 1, rgba);
        Assert.Equal([134, 127, 255, 255, 128, 128, 128, 255, 80, 128, 0, 255], rgba);
        Assert.Throws<ArgumentException>(() => RenderDebug.EncodeMotion(vectors, 4, 1, rgba));
    }

    [Fact]
    public void ApplyClearsPresentationEffectsAndRestoreReturnsThem()
    {
        var atmosphere = new Atmosphere();
        var scene = new Scene
        {
            Lighting = new Lighting(), HdrExposure = 1, Bloom = new Bloom(), Lens = new Lens(4), PostTint = new(.5f, .5f, .5f),
            Atmosphere = atmosphere, Temporal = new TemporalAntialiasing(.8f), ClearColor = new(.1f, .2f, .3f, 1)
        };
        var saved = RenderDebug.Apply(scene, DebugView.Normals);
        Assert.Null(scene.HdrExposure);
        Assert.Null(scene.Bloom);
        Assert.Null(scene.Lens);
        Assert.Null(scene.Atmosphere);
        Assert.Null(scene.Temporal);
        Assert.Equal(Vector3.One, scene.PostTint);
        Assert.Equal(new Vector4(0, 0, 0, 1), scene.ClearColor);
        var plan = RenderGraph.ForScene(scene);
        Assert.Equal([FrameStage.Shadow, FrameStage.Opaque, FrameStage.PostProcess], plan.Stages.ToArray());
        saved.Restore(scene);
        Assert.Equal(1, scene.HdrExposure);
        Assert.Equal(new Lens(4), scene.Lens);
        Assert.Same(atmosphere, scene.Atmosphere);
        Assert.Equal(.8f, scene.Temporal!.Value.Feedback);
        Assert.Equal(new Vector4(.1f, .2f, .3f, 1), scene.ClearColor);

        // Motion keeps a history without blending it.
        saved = RenderDebug.Apply(scene, DebugView.Motion);
        Assert.Equal(0, scene.Temporal!.Value.Feedback);
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.Motion));
        saved.Restore(scene);
        Assert.Throws<ArgumentException>(() => RenderDebug.Apply(new Scene(), DebugView.Albedo));
        Assert.Throws<ArgumentException>(() => RenderDebug.Apply(scene, DebugView.None));
    }

    // A resolve function paints over the picture, so a debug view leaves it out together with the layer it reads.
    [Fact]
    public void ApplyLeavesOutTheResolveFunction()
    {
        var resolve = new ResolveShader("plain", [], [], "@fragment\nfn main() -> @location(0) vec4<f32> { return vec4(1.0); }", "void main() {}").CreateEffect();
        var scene = new Scene { Lighting = new Lighting(), HdrExposure = 1, Resolve = resolve };
        scene.Batches.Add(new(Geometry.Cube, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Accumulate });
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.Resolve));
        var saved = RenderDebug.Apply(scene, DebugView.Normals);
        var plan = RenderGraph.ForScene(scene);
        Assert.False(plan.Has(FrameStage.Resolve) || plan.Has(FrameStage.Accumulate));
        saved.Restore(scene);
        Assert.Same(resolve, scene.Resolve);
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.Accumulate));
        scene.Resolve = null;
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
    }

    [Fact]
    public void DescribeDrawNamesTheSourceOfAnyDraw()
    {
        var mesh = new Mesh(Geometry.Cube.Vertices.ToArray(), Geometry.Cube.Indices.ToArray());
        mesh.Describe(new MeshSource("crate", "Box", "Oak"));
        var scene = new Scene { Lighting = new Lighting() };
        scene.Batches.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Sky },
            [new(Matrix4x4.Identity, Vector4.One)]));
        scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One), new(Matrix4x4.Identity, Vector4.One)]) { Id = "door" });
        var sky = ScenePicker.DescribeDraw(scene, 0);
        Assert.Equal(("draw-0", "sky"), (sky.ObjectId, sky.Stage));
        var door = ScenePicker.DescribeDraw(scene, 1, 1);
        Assert.Equal((1, 1, "door", "world"), (door.Draw, door.Instance, door.ObjectId, door.Stage));
        Assert.Equal(new MeshSource("crate", "Box", "Oak"), door.Source);
        Assert.Throws<ArgumentOutOfRangeException>(() => ScenePicker.DescribeDraw(scene, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => ScenePicker.DescribeDraw(scene, 1, 2));
    }
}
