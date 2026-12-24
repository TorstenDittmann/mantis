using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class StormEffectTests
{
    private static Scene Lit(Vector3 eye, float seconds = 0) => new()
    {
        Lighting = new Lighting(Matrix4x4.Identity, new(eye, seconds), new(0, 1, 0, .5f), default, default),
        ViewProjection = Matrix4x4.CreateLookAt(eye, eye - Vector3.UnitZ, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1, .1f, 5000)
    };

    [Fact]
    public void ABoltFollowsFromItsStrike()
    {
        var strike = new LightningStrike(100, new(400, 3, -700), 9) { Top = 800 };
        Vertex[] Draw(LightningBolts bolts, double tick)
        {
            var scene = Lit(new(5, 2, 5));
            bolts.Draw(scene, tick, [strike]);
            return [.. Assert.Single(scene.Batches).Mesh.Vertices];
        }
        var bolts = new LightningBolts();
        var first = Draw(bolts, 100);
        Draw(bolts, 104);
        Assert.Equal(first, Draw(bolts, 100));
        Assert.Equal(first, Draw(new(), 100));
        Assert.InRange(first.Min(v => v.Position.Y), -10, 3.1f);
        Assert.InRange(first.Max(v => v.Position.Y), 795, 815);
        // It is dark before the strike and once the flash is over.
        foreach (double tick in new[] { 99.0, 100 + WeatherTimeline.FlashTicks })
        {
            var scene = Lit(default);
            bolts.Draw(scene, tick, [strike]);
            Assert.Empty(scene.Batches);
            Assert.Empty(scene.LocalLights);
        }
    }

    [Fact]
    public void ABoltLightsTheGroundAroundTheEye()
    {
        var scene = Lit(new(5, 2, 5));
        var lamp = LocalLight.Point(Vector3.UnitY, Vector3.One, 5);
        scene.LocalLights = [lamp];
        new LightningBolts().Draw(scene, 100, [new LightningStrike(100, new(400, 0, -700), 9)]);
        Assert.Equal(2, scene.LocalLights.Length);
        Assert.Equal(lamp, scene.LocalLights[0]);
        var light = scene.LocalLights[1];
        Assert.True(light.Shadows && light.IsSpot && light.Near > 100);
        // The cone holds the eye and nearly the whole radius around it.
        float Angle(Vector3 p) => MathF.Acos(Vector3.Dot(Vector3.Normalize(p - light.Position), Vector3.Normalize(light.Direction)));
        Assert.True(Angle(new(5, 2, 5)) < light.InnerAngle);
        Assert.True(Angle(new(60, 0, 5)) < light.OuterAngle);
        RenderGraph.ForScene(scene);
        scene = Lit(default);
        new LightningBolts { Light = default }.Draw(scene, 100, [new LightningStrike(100, new(400, 0, -700), 9)]);
        Assert.Empty(scene.LocalLights);
    }

    [Fact]
    public void StrikesOfTheTimelineStandWhereTheirThunderComesFrom()
    {
        var weather = new WeatherTimeline(3, new WeatherKey(0) { Storm = 1 });
        var events = new List<WeatherEvent>();
        weather.Events(0, 6000, events);
        var e = events.First(e => e.Kind == WeatherEventKind.Lightning);
        var strike = LightningStrike.From(e, new(10, 5, 20));
        Assert.Equal(e.Tick, strike.Tick);
        Assert.Equal(5, strike.Ground.Y);
        Assert.Equal(e.Distance, Vector3.Distance(strike.Ground, new(10, 5, 20)), .01f * e.Distance);
        Assert.Equal(1, WeatherTimeline.Glow(0), 1e-6f);
        Assert.Equal(0, WeatherTimeline.Glow(-.01));
    }

    [Fact]
    public void ALightKeepsItsNearDistance()
    {
        var scene = Lit(default);
        scene.LocalLights = [LocalLight.Spot(new(0, 500, 0), Vector3.One, 1500, -Vector3.UnitY, .1f, .2f, true) with { Near = 400 }];
        var buffer = new LocalLightBuffer();
        buffer.Update(scene, false);
        var clip = Vector4.Transform(new Vector4(0, 100, 0, 1), buffer.Matrix(buffer.Tiles[0]));
        Assert.Equal(0, clip.Z / clip.W, 1e-4f);
        scene.LocalLights = [LocalLight.Point(default, Vector3.One, 5) with { Near = 5 }];
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
    }

    private static readonly Mesh Slab = new([.. Geometry.Cube.Vertices], [.. Geometry.Cube.Indices]);

    // A wide floor at height zero and a flat roof of 6 by 6 at a height of 3.
    private static Scene Yard(Weather weather, Vector3 eye, float seconds, RainMap map)
    {
        var scene = Lit(eye, seconds);
        scene.Weather = weather;
        scene.Add(Slab, Matrix4x4.CreateScale(60, 1, 60) * Matrix4x4.CreateTranslation(0, -.5f, 0), Vector4.One);
        scene.Add(Slab, Matrix4x4.CreateScale(6, .2f, 6) * Matrix4x4.CreateTranslation(0, 2.9f, 0), Vector4.One);
        map.Update(scene, wait: true);
        return scene;
    }

    private static List<(Vector3 At, float Birth, float Life, Vector3 Velocity)> Drops(Batch batch) =>
        [.. batch.Instances.Where(i => i.Color.W > 0).Select(i => (new Vector3(i.Model.M11, i.Model.M12, i.Model.M13), i.Model.M14,
            i.Model.M24, new Vector3(i.Model.M21, i.Model.M22, i.Model.M23)))];

    [Fact]
    public void RainSplashesWhereItLands()
    {
        var map = new RainMap(512, .125f);
        var splashes = new RainSplashes { DripRate = 0 };
        var scene = Yard(new Weather { Rain = 1 }, new(0, 1.7f, 0), 12.3f, map);
        splashes.Draw(scene);
        var drops = Drops(scene.Batches[^1]);
        Assert.InRange(splashes.Splashes, 800, 1050);
        Assert.Equal(4 * splashes.Splashes, drops.Count);
        foreach (var d in drops)
        {
            bool roof = MathF.Abs(d.At.X) < 2.9f && MathF.Abs(d.At.Z) < 2.9f, open = MathF.Abs(d.At.X) > 3.2f || MathF.Abs(d.At.Z) > 3.2f;
            if (roof) Assert.Equal(3.01f, d.At.Y, .02f);
            if (open) Assert.Equal(.01f, d.At.Y, .02f);
            Assert.InRange(12.3f - d.Birth, -.001f, .301f);
        }
        // The same moment shows the same drops, whatever was drawn before and wherever the eye came from.
        var again = Yard(new Weather { Rain = 1 }, new(0, 1.7f, 0), 12.3f, map);
        var other = new RainSplashes { DripRate = 0 };
        other.Draw(Yard(new Weather { Rain = 1 }, new(4, 1.7f, 3), 40, new RainMap(512, .125f)));
        other.Draw(again);
        Assert.Equal(scene.Batches[^1].Instances, again.Batches[^1].Instances);
        // Half the rain, about half the drops. None without rain.
        splashes.Draw(Yard(new Weather { Rain = .5f }, new(0, 1.7f, 0), 12.3f, map));
        Assert.InRange(splashes.Splashes, 350, 600);
        splashes.Draw(Yard(new Weather(), new(0, 1.7f, 0), 12.3f, map));
        Assert.Equal(0, splashes.Splashes);
    }

    [Fact]
    public void WaterDripsFromTheEdgesOfARoof()
    {
        var map = new RainMap(512, .125f);
        var splashes = new RainSplashes();
        var scene = Yard(new Weather { Rain = 1, Wetness = 1 }, new(0, 1.7f, 0), 12.3f, map);
        splashes.Draw(scene);
        // 24 units of edge with a texel every 0.125 units, of which a quarter drips.
        Assert.InRange(splashes.Edges, 30, 70);
        foreach (var d in Drops(scene.Batches[^1]).Where(d => d.Velocity == Vector3.Zero))
        {
            Assert.InRange(MathF.Max(MathF.Abs(d.At.X), MathF.Abs(d.At.Z)), 2.95f, 3.3f);
            Assert.InRange(d.At.Y, 2.9f, 3);
            // It falls to the floor.
            Assert.Equal(0, d.At.Y - 4.9f * d.Life * d.Life, .02f);
        }
        // Wet roofs drip on after the rain, and dry ones do not. The map keeps its heights in dry weather.
        scene = Yard(new Weather { Wetness = 1 }, new(0, 1.7f, 0), 14, map);
        splashes.Draw(scene);
        Assert.Equal(0, splashes.Splashes);
        Assert.True(splashes.Edges > 0);
        splashes.Draw(Yard(new Weather(), new(0, 1.7f, 0), 14, map));
        Assert.Equal(0, splashes.Edges);
    }
}
