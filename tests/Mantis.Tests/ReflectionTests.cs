using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ReflectionTests
{
    private static readonly Mesh Cube = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(Vector4.One, 0, .5f)
    };

    private static EnvironmentMap Uniform(Vector3 color, int size = 4) =>
        EnvironmentMap.Bake(2, 1, [color, color], size, 4);

    private static Scene Lit()
    {
        var scene = new Scene { Lighting = new Lighting() };
        scene.Add(Cube, Matrix4x4.Identity, Vector4.One);
        return scene;
    }

    [Fact]
    public void OcclusionRunsAfterTheDepthPrepassAndOnlyTheOpaquePassReadsIt()
    {
        var scene = Lit();
        scene.AmbientOcclusion = new AmbientOcclusion();
        var plan = RenderGraph.ForScene(scene);
        Assert.Equal(new[] { FrameStage.Shadow, FrameStage.Depth, FrameStage.Occlusion, FrameStage.Opaque },
            plan.Stages.ToArray());
        Assert.Equal(0x2a61L, plan.PackedStages);
        Assert.Equal(FrameResource.SceneDepth, plan.Nodes[2].Reads);
        Assert.Equal(FrameResource.AmbientOcclusion, plan.Nodes[2].Writes);
        Assert.True((plan.Nodes[3].Reads & FrameResource.AmbientOcclusion) != 0);
        Assert.True(plan.Produces(FrameResource.AmbientOcclusion));

        // Transparent draws and the atmosphere never read the occlusion.
        scene.Batches.Add(new(Cube, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Transparent });
        scene.Atmosphere = new Atmosphere();
        plan = RenderGraph.ForScene(scene);
        foreach (var node in plan.Nodes)
            if (node.Stage != FrameStage.Opaque) Assert.Equal(FrameResource.None, node.Reads & FrameResource.AmbientOcclusion);

        scene.AmbientOcclusion = null;
        Assert.False(RenderGraph.ForScene(scene).Has(FrameStage.Occlusion));
    }

    [Fact]
    public void ReflectionsAddTheDepthPrepassAndPostProcessing()
    {
        var scene = Lit();
        scene.Reflections = new ScreenReflections();
        var plan = RenderGraph.ForScene(scene);
        Assert.Equal(new[] { FrameStage.Shadow, FrameStage.Depth, FrameStage.Opaque, FrameStage.PostProcess },
            plan.Stages.ToArray());
        Assert.False(plan.Has(FrameStage.Occlusion));
        scene.AmbientOcclusion = new AmbientOcclusion();
        scene.Temporal = new TemporalAntialiasing();
        Assert.Equal(0x492a61L, RenderGraph.ForScene(scene).PackedStages);
    }

    [Fact]
    public void SettingsAreValidated()
    {
        var scene = Lit();
        foreach (var bad in new AmbientOcclusion[] { new(0), new(.5f, -1), new(.5f, 5), new(.5f, 1, 17), new(float.NaN) })
        {
            scene.AmbientOcclusion = bad;
            Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
        }
        scene.AmbientOcclusion = new AmbientOcclusion(2, AmbientOcclusion.MaxIntensity, AmbientOcclusion.MaxSamples);
        RenderGraph.ForScene(scene);
        foreach (var bad in new ScreenReflections[] { new(-.1f), new(1.5f), new(1, 0), new(1, 20, 65), new(1, 20, 0, 0),
            new(1, 20, 0, .3f, 0) })
        {
            scene.Reflections = bad;
            Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
        }
        scene.Reflections = new ScreenReflections(0, 1, ScreenReflections.MaxSteps, .01f, 1);
        RenderGraph.ForScene(scene);

        scene.Lighting = null;
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        scene.AmbientOcclusion = null;
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
    }

    [Fact]
    public void ProbesNeedAnEnvironmentOfTheSameSizeAndAreLimited()
    {
        var scene = Lit();
        var sky = Uniform(Vector3.One);
        scene.ReflectionProbes.Add(new(Uniform(Vector3.UnitX), Vector3.Zero, Vector3.One));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        scene.Environment = new EnvironmentLighting(sky);
        RenderGraph.ForScene(scene);

        scene.ReflectionProbes.Add(new(Uniform(Vector3.UnitY, 8), Vector3.Zero, Vector3.One));
        Assert.Contains("size 4", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene)).Message);
        scene.ReflectionProbes.RemoveAt(1);
        foreach (var bad in new ReflectionProbe[]
        {
            new(sky, Vector3.Zero, new(1, 0, 1)), new(sky, new(float.NaN, 0, 0), Vector3.One),
            new(sky, Vector3.Zero, Vector3.One, -1), new(sky, Vector3.Zero, Vector3.One, 1, float.PositiveInfinity)
        })
        {
            scene.ReflectionProbes.Add(bad);
            Assert.ThrowsAny<ArgumentException>(() => RenderGraph.ForScene(scene));
            scene.ReflectionProbes.Remove(bad);
        }
        for (int i = 1; i < ReflectionProbe.Limit; i++) scene.ReflectionProbes.Add(new(sky, Vector3.Zero, Vector3.One));
        RenderGraph.ForScene(scene);
        scene.ReflectionProbes.Add(new(sky, Vector3.Zero, Vector3.One));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
    }

    [Fact]
    public void ProbeWeightsFadeInsideTheBoxAndEarlierProbesTakePrecedence()
    {
        var sky = Uniform(Vector3.One);
        var room = new ReflectionProbe(sky, new(0, 2, 0), new(4, 2, 3), 1);
        Assert.Equal(1, room.Weight(new(0, 2, 0)));
        Assert.Equal(1, room.Weight(new(3, 2, 0)));
        Assert.Equal(.5f, room.Weight(new(3.5f, 2, 0)), 5);
        Assert.Equal(.25f, room.Weight(new(0, 3.75f, 0)), 5);
        Assert.Equal(0, room.Weight(new(4, 2, 0)));
        Assert.Equal(0, room.Weight(new(9, 2, 0)));
        Assert.Equal(1, (room with { Blend = 0 }).Weight(new(3.99f, 2, 0)));

        var street = new ReflectionProbe(sky, Vector3.Zero, new(20, 20, 20), 2);
        var weights = new float[2];
        Assert.Equal(0, ReflectionProbe.Weights([room, street], new(0, 2, 0), weights));
        Assert.Equal([1f, 0f], weights);
        Assert.Equal(0, ReflectionProbe.Weights([room, street], new(3.5f, 2, 0), weights), 5);
        Assert.Equal(.5f, weights[0], 5);
        Assert.Equal(.5f, weights[1], 5);
        Assert.Equal(.75f, ReflectionProbe.Weights([room, street], new(19.5f, 0, 0), weights), 5);
        Assert.Equal([0f, .25f], weights);
        Assert.Throws<ArgumentException>(() => ReflectionProbe.Weights([room, street], Vector3.Zero, new float[1]));
    }

    [Fact]
    public void BoxProjectionLooksUpWhereTheRayLeavesTheBox()
    {
        var probe = new ReflectionProbe(Uniform(Vector3.One), new(0, 2, 0), new(5, 2, 5));
        // From the capture point the direction is unchanged.
        var diagonal = Vector3.Normalize(probe.Project(new(0, 2, 0), Vector3.Normalize(new Vector3(1, 1, 0))));
        Assert.Equal(MathF.Sqrt(.5f), diagonal.X, 5);
        Assert.Equal(MathF.Sqrt(.5f), diagonal.Y, 5);
        // Near the +X wall a sideways ray hits that wall, a meter from the capture point's view of it.
        var near = probe.Project(new(4, 1, 0), Vector3.UnitX);
        Assert.Equal(new Vector3(5, -1, 0), near);
        // A ray up from a corner meets the ceiling straight above that corner.
        Assert.Equal(new Vector3(-3, 2, 4), probe.Project(new(-3, 1, 4), Vector3.UnitY));
        Assert.Equal(new Vector3(0, -2, 0), probe.Project(new(0, 2, 0), -Vector3.UnitY));
    }

    [Fact]
    public void AtlasStacksProbeMapsBelowTheEnvironmentAndIsReusedUntilAMapChanges()
    {
        var buffer = new ReflectionBuffer();
        var scene = Lit();
        Assert.Null(buffer.Atlas(scene));
        var sky = Uniform(new(.1f, .2f, .3f));
        scene.Environment = new EnvironmentLighting(sky);
        var plain = buffer.Atlas(scene)!;
        Assert.Same(sky.Pixels, plain.Pixels);
        Assert.Equal(1, plain.Layers);

        var warm = Uniform(new(1, .5f, 0));
        scene.ReflectionProbes.Add(new(warm, Vector3.Zero, Vector3.One));
        var stacked = buffer.Atlas(scene)!;
        Assert.Equal(2, stacked.Layers);
        Assert.Equal(sky.Width, stacked.Width);
        Assert.Equal(2 * sky.Height, stacked.Height);
        Assert.True(stacked.Pixels.AsSpan(0, sky.Pixels.Length).SequenceEqual(sky.Pixels));
        Assert.True(stacked.Pixels.AsSpan(sky.Pixels.Length).SequenceEqual(warm.Pixels));
        // Moving a probe only changes uniforms.
        scene.ReflectionProbes[0] = scene.ReflectionProbes[0] with { Center = Vector3.One };
        Assert.Same(stacked, buffer.Atlas(scene));
        scene.ReflectionProbes[0] = new(Uniform(Vector3.One), Vector3.Zero, Vector3.One);
        Assert.NotSame(stacked, buffer.Atlas(scene));
    }

    [Fact]
    public void HalfResolutionOcclusionTracesEverySecondPixel()
    {
        var buffer = new ReflectionBuffer();
        var scene = Lit();
        scene.AmbientOcclusion = new AmbientOcclusion(.25f) { HalfResolution = true };
        buffer.Begin(scene, 8, 8, 0, null);
        Assert.Equal(2, buffer.Occlusion[39]);
    }

    [Fact]
    public void HistoryResetsOnStartResizeFormatCutRequestAndSettings()
    {
        var buffer = new ReflectionBuffer();
        var scene = Lit();
        scene.Reflections = new ScreenReflections();
        scene.ViewProjection = Matrix4x4.CreateLookAt(new(0, 1, 5), Vector3.Zero, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, 2, .1f, 100);
        string? Step(int width = 8, int format = 0)
        {
            int before = buffer.Resets;
            buffer.Begin(scene, width, 8, format, "review");
            buffer.End(true);
            return buffer.Resets == before ? null : buffer.LastReason;
        }
        Assert.Equal("start", Step());
        Assert.False(buffer.Tracing);
        Assert.Null(Step());
        Assert.True(buffer.Tracing);
        Assert.Equal(1, buffer.Frame);
        Assert.Equal("resize", Step(width: 16));
        Assert.Equal("format", Step(width: 16, format: 1));
        scene.CameraShot++;
        Assert.Equal("cut", Step(width: 16, format: 1));
        buffer.Invalidate();
        Assert.Equal("request", Step(width: 16, format: 1));
        scene.Reflections = null;
        Step(width: 16, format: 1);
        Assert.False(buffer.Requested);
        scene.Reflections = new ScreenReflections(Steps: 0);
        Assert.Equal("settings", Step(width: 16, format: 1));
        Assert.Equal(16, (int)buffer.Data[66]);

        // A host that can read history of another size keeps tracing when only the size changes.
        int resets = buffer.Resets;
        buffer.Begin(scene, 12, 8, 1, "review", rescaled: true);
        Assert.True(buffer.Tracing);
        buffer.End(true);
        Assert.Equal(resets, buffer.Resets);
        Assert.Null(Step(width: 12, format: 1));
        Assert.Equal("resize", Step(width: 16, format: 1));

        // A failed frame starts over. A host that just created its images discards the frame.
        buffer.Begin(scene, 16, 8, 1, "cinematic");
        Assert.True(buffer.Tracing);
        Assert.Equal(48, (int)buffer.Data[66]);
        buffer.End(false);
        Assert.Equal("failure", Step(width: 16, format: 1));
        buffer.Begin(scene, 16, 8, 1, null);
        Assert.Equal(0, (int)buffer.Data[66]);
        buffer.Discard();
        Assert.False(buffer.Tracing);
        Assert.Equal(0, buffer.Data[70]);
        buffer.End(true);
    }

    [Fact]
    public void BufferCarriesBothCamerasProbesAndPassFlags()
    {
        var buffer = new ReflectionBuffer();
        var scene = Lit();
        var first = Matrix4x4.CreateLookAt(new(0, 1, 5), Vector3.Zero, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, 2, .1f, 100);
        var second = Matrix4x4.CreateLookAt(new(1, 1, 5), Vector3.Zero, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, 2, .1f, 100);
        scene.Reflections = new ScreenReflections();
        scene.AmbientOcclusion = new AmbientOcclusion(.25f, 2);
        scene.Environment = new EnvironmentLighting(Uniform(Vector3.One));
        scene.ReflectionProbes.Add(new(Uniform(Vector3.UnitX), new(1, 2, 3), new(4, 5, 6), .5f, 2));
        scene.ViewProjection = first;
        buffer.Begin(scene, 8, 8, 0, "standard");
        buffer.End(true);
        scene.ViewProjection = second;
        buffer.Begin(scene, 8, 8, 0, "standard");
        var matrices = MemoryMarshal.Cast<float, Matrix4x4>(buffer.Data.AsSpan(0, 64));
        Assert.Equal(ReversedDepth.Of(second), matrices[0]);
        Assert.Equal(ReversedDepth.Of(first), matrices[2]);
        Assert.True(Matrix4x4.Invert(first, out var inverse));
        Assert.Equal(inverse.M11, matrices[3].M11, 4);
        Assert.Equal([1f, 2f], buffer.Data.AsSpan(72, 2).ToArray());
        Assert.Equal([1f, 2f, 3f, .5f, 4f, 5f, 6f, 2f], buffer.Data.AsSpan(80, 8).ToArray());
        Assert.Equal(12, (int)buffer.Occlusion[34]);
        Assert.Equal(.25f, buffer.Occlusion[32]);
        Assert.Equal(1, buffer.Occlusion[39]);

        buffer.SetPass(occlusion: true, reflections: true);
        Assert.Equal([1f, 1f], buffer.Data.AsSpan(ReflectionBuffer.FlagsOffset, 2).ToArray());
        buffer.SetPass(occlusion: false, reflections: true);
        Assert.Equal([0f, 1f], buffer.Data.AsSpan(ReflectionBuffer.FlagsOffset, 2).ToArray());
        buffer.End(true);
        Assert.Equal(ReflectionBuffer.Floats, buffer.Data.Length);
    }
}
