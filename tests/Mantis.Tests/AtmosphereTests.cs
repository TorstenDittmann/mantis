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
            new() { Volumes = [.. Enumerable.Repeat(new FogVolume(Vector3.Zero, 1, 1, Vector3.One), Atmosphere.VolumeLimit + 1)] },
            new() { Volumes = [new FogVolume(Vector3.Zero, 1, 1, Vector3.One) { Billows = 1.1f }] },
            new() { Volumes = [new FogVolume(Vector3.Zero, 1, 1, Vector3.One) { Drift = new(0, float.NaN, 0) }] },
            new() { Volumes = [FogVolume.Box(Vector3.Zero, new(1, 0, 1), 1, Vector3.One)] },
            new() { Volumes = [FogVolume.Box(Vector3.Zero, new(1, float.NaN, 1), 1, Vector3.One)] },
            new() { Volumes = [FogVolume.Box(Vector3.Zero, Vector3.One, 1, Vector3.One, -1)] },
            new() { Volumes = [FogVolume.Box(Vector3.Zero, Vector3.One, 1, Vector3.One) with { Rotation = default }] },
            new() { Volumes = [new FogVolume(Vector3.Zero, 0, 1, Vector3.One)] },
            new() { Volumes = [new FogVolume(Vector3.Zero, 1, 1, new(2, 0, 0))] },
            new() { Clouds = new CloudLayer { Coverage = 1.5f } },
            new() { Clouds = new CloudLayer { Thickness = 0 } },
            new() { Clouds = new CloudLayer { Wind = new(float.NaN, 0) } },
            new() { Clouds = new CloudLayer { Shadow = 2 } },
            new() { Clouds = new CloudLayer { Towers = 1.1f } },
            new() { Clouds = new CloudLayer { Travel = new(0, float.PositiveInfinity) } },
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
    public void TheMapOfCloudShadowsFollowsTheEyeAndTheClouds()
    {
        var buffer = new AtmosphereBuffer();
        (Vector2 Corner, float Texel, float Strength) Map(Vector3 eye, Vector2 travel, Vector3 sun, CloudLayer? layer = null)
        {
            var scene = Lit(new Atmosphere { Height = 0, Clouds = (layer ?? new()) with { Travel = travel } });
            scene.Lighting = new Lighting(Matrix4x4.Identity, new(eye, 0), new(Vector3.Normalize(sun), 0), default, default);
            buffer.Update(scene);
            var c = buffer.CloudShadow;
            return (new(c[2], c[3]), 1 / c[4], c[7]);
        }
        const int half = AtmosphereBuffer.CloudMapSide / 2;
        var (corner, texel, strength) = Map(new(500, 2, -300), default, Vector3.UnitY);
        Assert.Equal(1, strength);
        Assert.InRange(corner.X + half * texel, 500 - texel, 500);
        Assert.InRange(corner.Y + half * texel, -300 - texel, -300);
        // A low sun shades the ground from clouds that stand in its direction.
        Assert.InRange(Map(new(500, 2, -300), default, new(1, 1, 0)).Corner.X + half * texel, 1100 - texel, 1100.01f);
        // A step of the eye keeps the map in place, and clouds carry it with them.
        Assert.Equal(Map(new(490, 2, -300), default, Vector3.UnitY).Corner, Map(new(491, 2, -300), default, Vector3.UnitY).Corner);
        var moved = Map(new(503, 2, -300), new(3, 0), Vector3.UnitY).Corner;
        Assert.Equal(corner.X + 3, moved.X, .01f);
        // No shadows after sunset, without cover or when the layer casts none.
        Assert.Equal(0, Map(default, default, new(1, 0, 0)).Strength);
        Assert.Equal(0, Map(default, default, Vector3.UnitY, new() { Coverage = 0 }).Strength);
        Assert.False(buffer.HasClouds);
        Assert.Equal(0, Map(default, default, Vector3.UnitY, new() { Shadow = 0 }).Strength);
        Assert.True(buffer.HasClouds);
    }

    [Fact]
    public void WeatherShapesTheClouds()
    {
        var fair = new CloudLayer();
        Assert.Equal(fair with { Coverage = .3f }, fair.Under(new(.3f)));
        var storm = fair.Under(new(.9f) { Storm = 1 });
        Assert.Equal((.9f, 1f, 2 * fair.Thickness, 2 * fair.Density), (storm.Coverage, storm.Towers, storm.Thickness, storm.Density));
        Assert.Equal(1, SkyWeather.From(new(1, 0, 1, default, 12, 0)).Storm);
    }

    [Fact]
    public void ACloudLayerAsksForPreparedSurfaces()
    {
        var shader = new SurfaceShader("old", [], [], "@fragment fn main() {}", "void surface(inout Surface s, SurfaceInput i) {}");
        Scene With(CloudLayer? clouds)
        {
            var scene = Lit(new Atmosphere { Clouds = clouds });
            scene.Add(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = shader.CreateMaterial(new(Vector4.One, 0, 1)) }, Matrix4x4.Identity, Vector4.One);
            return scene;
        }
        RenderGraph.ForScene(With(null));
        RenderGraph.ForScene(With(new() { Shadow = 0 }));
        Assert.Contains("mantis prepare", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(With(new()))).Message);
    }

    [Fact]
    public void TheBufferMatchesTheShaderLayout()
    {
        var atmosphere = new Atmosphere
        {
            Density = .03f, Height = 2, Falloff = .5f, Albedo = new(.7f, .8f, .9f), Anisotropy = -.2f,
            SunIntensity = 3, Ambient = new(.1f, .2f, .3f), LocalLights = .5f, Distance = 40,
            Volumes = [new FogVolume(new(1, 2, 3), 4, 5, new(.1f, .2f, .3f)) { Drift = new(6, 7, 8) },
                       FogVolume.Box(new(-1, -2, -3), new(2, 3, 6), 2, Vector3.One, .5f) with { Rotation = new(0, .6f, 0, .8f) }],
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
        Assert.Equal(4 * 76, AtmosphereBuffer.Floats);
        ReversedDepth.Inverse(scene.ViewProjection, out var inverse);
        Assert.Equal(inverse, MemoryMarshal.Cast<float, Matrix4x4>(d.AsSpan())[0]);
        Assert.Equal(new[] { 1f, 2, 3, 4.5f, 0, 1, 0, .8f }, d[32..40]);
        Assert.Equal(new[] { .7f, .8f, .9f, .03f, 2, .5f, -.2f, 40, 3, .5f, 0, 0, .1f, .2f, .3f, 2 }, d[40..56]);
        // The clouds have moved by their wind for 4.5 seconds. The sun is up, so there is a map of their shadows.
        Assert.True(buffer.HasClouds);
        Assert.Equal(new[] { 100f, 50, .25f, .02f, 13.5f, -18, 90, .75f }, d[56..64]);
        Assert.Equal(new[] { .4f, 22.5f / 90, 24 * 140, 0 }, d[AtmosphereBuffer.CloudShapeOffset..(AtmosphereBuffer.CloudShapeOffset + 4)]);
        Assert.Equal(new[] { 100f, 50 }, buffer.CloudShadow[..2]);
        Assert.Equal(d[(AtmosphereBuffer.CloudShapeOffset + 8)..(AtmosphereBuffer.CloudShapeOffset + 11)], buffer.CloudShadow[2..5]);
        Assert.Equal(.75f, buffer.CloudShadow[7]);
        Assert.Equal(new[] { 1f, 2, 3, 4, .1f, .2f, .3f, 5, 6, 7, 8, 1, 0, 0, 0, 0, 0, 0, 0, 0 }, d[64..84]);
        Assert.Equal(new[] { -1f, -2, -3, 7, 1, 1, 1, 2, 0, .3f, 0, 0, 0, -.6f, 0, .8f, 2, 3, 6, .5f }, d[84..104]);

        buffer.Configure("review", linear: true);
        Assert.Equal(12, d[AtmosphereBuffer.StepsOffset]);
        Assert.Equal(1, d[AtmosphereBuffer.LinearOffset]);
        buffer.Update(Lit(atmosphere with { Steps = 7 }));
        buffer.Configure("cinematic", linear: false);
        Assert.Equal(7, buffer.Data[AtmosphereBuffer.StepsOffset]);
        Assert.Equal(48, Atmosphere.StepsFor("cinematic"));
        Assert.Equal(24, Atmosphere.StepsFor("auto"));
        // The host picks the pass. A round of temporal frames visits every eighth of a step once.
        Assert.Equal(AtmosphereBuffer.MistOffset - 1, AtmosphereBuffer.PassOffset);
        Assert.Equal(0, d[AtmosphereBuffer.PassOffset]);
        Assert.Equal(new[] { 0f, .5f, .25f, .75f, .125f, .625f, .375f, .875f },
            Enumerable.Range(8, 8).Select(AtmosphereBuffer.PhaseOf));

        scene.Atmosphere = null;
        buffer.Update(scene);
        Assert.False(buffer.Active);
        Assert.All(buffer.Data, v => Assert.Equal(0, v));
    }

    private static Scene Looking(Vector3 eye, float yaw, FogVolume[] volumes)
    {
        var ahead = new Vector3(MathF.Sin(yaw), 0, -MathF.Cos(yaw));
        var scene = Lit(new Atmosphere { Volumes = volumes });
        scene.Lighting = new Lighting(Matrix4x4.Identity, new(eye, 0), new(0, 1, 0, 1), default, default);
        scene.ViewProjection = Matrix4x4.CreateLookAt(eye, eye + ahead, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .1f, 200);
        return scene;
    }

    // Density of each volume in the frame, zero for those left out.
    private static float[] Drawn(FogVolumeSlots slots, Scene scene)
    {
        slots.Update(scene, scene.Atmosphere!);
        var result = new float[scene.Atmosphere!.Volumes.Length];
        for (int i = 0; i < slots.Count; i++) result[slots.Drawn[i]] = slots.Strength[i];
        return result;
    }

    // Rooms on both sides of a street, each a little different.
    private static FogVolume[] Rooms(int count) => [.. Enumerable.Range(0, count).Select(i => FogVolume.Box(
        new(i % 2 == 0 ? -6 : 6, 1.5f, -4 * i), new(2 + .1f * (i % 5), 1.5f, 2), .2f + .02f * (i % 7), Vector3.One))];

    [Fact]
    public void ALongListKeepsTheVolumesThatMatterMostOnScreen()
    {
        var slots = new FogVolumeSlots();
        var few = Drawn(slots, Looking(new(0, 1.6f, 6), 0, Rooms(Atmosphere.MaxVolumes)));
        Assert.All(few, v => Assert.Equal(1, v));

        var many = Drawn(slots, Looking(new(0, 1.6f, 6), 0, Rooms(40)));
        Assert.InRange(slots.Count, 5, Atmosphere.MaxVolumes);
        Assert.Equal(1, many[0]);
        Assert.Equal(1, many[1]);
        Assert.All(many[12..], v => Assert.Equal(0, v));

        // The room around the eye wins, wherever the eye looks.
        var inside = Looking(new(-6, 1.5f, -80), 2, Rooms(40));
        Assert.Equal(1, Drawn(slots, inside)[20]);

        // Rooms behind the camera or beyond the fog's reach are not drawn.
        Assert.All(Drawn(slots, Looking(new(0, 1.6f, 6), MathF.PI, Rooms(40))), v => Assert.Equal(0, v));
        Assert.All(Drawn(slots, Looking(new(0, 1.6f, 100), 0, Rooms(40))), v => Assert.Equal(0, v));
    }

    [Fact]
    public void VolumesFadeInsteadOfPoppingAndASeekAgrees()
    {
        var rooms = Rooms(40);
        var slots = new FogVolumeSlots();
        float[]? last = null;
        // Walk down the street at 3 units per second and look around.
        for (int tick = 0; tick < 1800; tick++)
        {
            var scene = Looking(new(0, 1.6f, 6 - tick / 20f), .7f * MathF.Sin(tick / 60f), rooms);
            var now = Drawn(slots, scene);
            if (last != null)
                for (int i = 0; i < now.Length; i++)
                    // A volume may only appear or vanish at once while it lies outside the view.
                    if (now[i] > 0 && last[i] > 0 || Math.Max(now[i], last[i]) < .1f || InView(scene, rooms[i]))
                        Assert.True(MathF.Abs(now[i] - last[i]) < .15f, $"Room {i} went from {last[i]} to {now[i]} at tick {tick}.");
            if (tick % 100 == 0) Assert.Equal(now, Drawn(new FogVolumeSlots(), scene));
            last = now;
        }

        // Well inside the view, away from the planes where the sphere around a room begins to show.
        static bool InView(Scene scene, FogVolume v)
        {
            var clip = Vector4.Transform(new Vector4(v.Center, 1), scene.ViewProjection);
            return clip.W > 0 && MathF.Abs(clip.X) < clip.W && MathF.Abs(clip.Y) < clip.W;
        }
    }
}
