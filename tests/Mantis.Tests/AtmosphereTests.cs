using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using Xunit;
using Stage = Mantis.Rendering.FrameStage;

namespace Mantis.Tests;

public sealed class AtmosphereTests
{
    private static Scene Lit(Atmosphere? atmosphere = null)
    {
        var scene = new Scene
        {
            Lighting = new Lighting(Matrix4x4.Identity, new(1, 2, 3, 4.5f), new(0, 1, 0, .8f), default, default),
            ViewProjection = Matrix4x4.CreateLookAt(new(1, 2, 3), Vector3.Zero, Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .1f, 100),
            Atmosphere = atmosphere ?? new Atmosphere()
        };
        scene.Add(Geometry.Cube, Matrix4x4.Identity, Vector4.One);
        return scene;
    }

    [Fact]
    public void FogSchedulesTheDepthPrepassAndRunsAfterTransparentDrawsBeforeGrading()
    {
        var scene = Lit();
        // Fog reads depth after the world, so the opaque pass provides it without a prepass.
        Assert.Equal(new[] { Stage.Shadow, Stage.Opaque, Stage.Atmosphere },
            RenderGraph.ForScene(scene).Stages.ToArray());
        Assert.True((RenderGraph.ForScene(scene).Nodes[1].Writes & FrameResource.SceneDepth) != 0);

        var physical = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, 1) };
        scene.Batches.Clear();
        scene.Add(physical, Matrix4x4.Identity, Vector4.One);
        scene.Batches.Add(new(physical, [new Instance(Matrix4x4.Identity, new(1, 1, 1, .5f))])
            { Passes = RenderPass.Transparent });
        scene.Batches.Add(new(Geometry.Cube, [new Instance(Matrix4x4.Identity, Vector4.One)])
            { Passes = RenderPass.Overlay });
        scene.HdrExposure = 0;
        var plan = RenderGraph.ForScene(scene);
        Assert.Equal(new[] { Stage.Shadow, Stage.Opaque, Stage.Transparent, Stage.Atmosphere,
            Stage.PostProcess, Stage.Hud }, plan.Stages.ToArray());
        var fog = plan.Nodes[3];
        Assert.True(fog.Reads.HasFlag(FrameResource.SceneDepth));
        Assert.True(fog.Reads.HasFlag(FrameResource.ShadowDepth));
        Assert.True(fog.Reads.HasFlag(FrameResource.TransparentColor));
        Assert.Equal(FrameResource.FoggedColor, fog.Writes);
        Assert.Equal(FrameResource.FoggedColor, plan.Nodes[4].Reads);
        Assert.Equal(0x548321, plan.PackedStages);

        // Contact shadows bring the prepass back, and fog reads it.
        scene.SunShadows = new SunShadows { ContactLength = .3f };
        plan = RenderGraph.ForScene(scene);
        Assert.Equal(new[] { Stage.Shadow, Stage.Depth, Stage.Opaque, Stage.Transparent, Stage.Atmosphere,
            Stage.PostProcess, Stage.Hud }, plan.Stages.ToArray());
        Assert.Equal(0x5483261, plan.PackedStages);

        // All eight stages fit in the packed nibbles.
        scene.Views.Add(new CameraView(new RenderTexture(8, 8), scene.ViewProjection, Vector3.One));
        plan = RenderGraph.ForScene(scene);
        Assert.Equal(8, plan.Stages.Length);
        Assert.Equal(0x54832671, plan.PackedStages);
        Assert.Same(plan, RenderGraph.ForScene(scene));

        scene.Atmosphere = null;
        Assert.False(RenderGraph.ForScene(scene).Has(Stage.Atmosphere));
        Assert.True(RenderGraph.ForScene(scene).Has(Stage.Depth));
        scene.SunShadows = null;
        Assert.False(RenderGraph.ForScene(scene).Has(Stage.Depth));
        Assert.False(RenderGraph.ForScene(scene).Produces(FrameResource.SceneDepth));
    }

    [Fact]
    public void FogRequiresLightingAndValidatesItsSettings()
    {
        var scene = Lit();
        scene.Lighting = null;
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        Atmosphere[] invalid =
        [
            new() { Density = -1 }, new() { Density = float.NaN }, new() { Falloff = -.1f },
            new() { Albedo = new(1.1f, 0, 0) }, new() { Anisotropy = .95f }, new() { Distance = 0 },
            new() { Steps = 257 }, new() { Ambient = new(-1, 0, 0) }, new() { Height = float.PositiveInfinity },
            new() { Volumes = new FogVolume[9] },
            new() { Volumes = [new FogVolume(Vector3.Zero, 0, 1, Vector3.One)] },
            new() { Volumes = [new FogVolume(Vector3.Zero, 1, 1, new(2, 0, 0))] },
            new() { Clouds = new CloudLayer { Coverage = 1.5f } },
            new() { Clouds = new CloudLayer { Thickness = 0 } },
            new() { Clouds = new CloudLayer { Wind = new(float.NaN, 0) } },
            new() { Clouds = new CloudLayer { Shadow = 2 } },
        ];
        foreach (var atmosphere in invalid)
            Assert.ThrowsAny<ArgumentException>(() => RenderGraph.ForScene(Lit(atmosphere)));
        RenderGraph.ForScene(Lit(new Atmosphere
        {
            Density = 0, Volumes = [new FogVolume(Vector3.One, 2, 3, new(.5f, .5f, .5f))],
            Clouds = new CloudLayer { Coverage = 1, Shadow = 0 }
        }));
    }

    [Fact]
    public void TheBufferMatchesTheShaderLayout()
    {
        var atmosphere = new Atmosphere
        {
            Density = .03f, Height = 2, Falloff = .5f, Albedo = new(.7f, .8f, .9f), Anisotropy = -.2f,
            SunIntensity = 3, Ambient = new(.1f, .2f, .3f), LocalLights = .5f, Distance = 40,
            Volumes = [new FogVolume(new(1, 2, 3), 4, 5, new(.1f, .2f, .3f)) { Drift = new(6, 7, 8) },
                       new FogVolume(new(-1, -2, -3), 1, 2, Vector3.One)],
            Clouds = new CloudLayer
            {
                Base = 100, Thickness = 50, Coverage = .25f, Density = .02f, Wind = new(3, -4), FeatureSize = 90, Shadow = .75f
            }
        };
        var scene = Lit(atmosphere);
        var buffer = new AtmosphereBuffer();
        buffer.Update(scene);
        Assert.True(buffer.Active);
        var d = buffer.Data;
        Assert.Equal(164, AtmosphereBuffer.Floats);
        Matrix4x4.Invert(scene.ViewProjection, out var inverse);
        Assert.Equal(inverse, MemoryMarshal.Cast<float, Matrix4x4>(d.AsSpan())[0]);
        Assert.Equal(new[] { 1f, 2, 3, 4.5f, 0, 1, 0, .8f }, d[32..40]);
        Assert.Equal(new[] { .7f, .8f, .9f, .03f, 2, .5f, -.2f, 40, 3, .5f, 0, 0, .1f, .2f, .3f, 2 }, d[40..56]);
        Assert.Equal(new[] { 100f, 50, .25f, .02f, 3, -4, 90, .75f }, buffer.Clouds.ToArray());
        Assert.Equal(new[] { 1f, 2, 3, 4, .1f, .2f, .3f, 5, 6, 7, 8, 0 }, d[64..76]);
        Assert.Equal(new[] { -1f, -2, -3, 1, 1, 1, 1, 2, 0, .3f, 0, 0 }, d[76..88]);

        buffer.Configure("review", linear: true);
        Assert.Equal(12, d[AtmosphereBuffer.StepsOffset]);
        Assert.Equal(1, d[AtmosphereBuffer.LinearOffset]);
        buffer.Update(Lit(atmosphere with { Steps = 7 }));
        buffer.Configure("cinematic", linear: false);
        Assert.Equal(7, buffer.Data[AtmosphereBuffer.StepsOffset]);
        Assert.Equal(48, Atmosphere.StepsFor("cinematic"));
        Assert.Equal(24, Atmosphere.StepsFor("auto"));
        // The host picks the pass. A round of temporal frames visits every eighth of a step once.
        Assert.Equal(AtmosphereBuffer.Floats - 1, AtmosphereBuffer.PassOffset);
        Assert.Equal(0, d[AtmosphereBuffer.PassOffset]);
        Assert.Equal(new[] { 0f, .5f, .25f, .75f, .125f, .625f, .375f, .875f },
            Enumerable.Range(8, 8).Select(AtmosphereBuffer.PhaseOf));

        scene.Atmosphere = null;
        buffer.Update(scene);
        Assert.False(buffer.Active);
        Assert.All(buffer.Data, v => Assert.Equal(0, v));
    }
}
