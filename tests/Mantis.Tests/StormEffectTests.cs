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
    public void DripsReturnAfterADryFrameAtTheSameEye()
    {
        var map = new RainMap(256);
        var splashes = new RainSplashes();
        var rain = new Weather { Rain = 1 };
        var eye = new Vector3(0, 1.7f, 0);
        var first = Yard(rain, eye, 12, map);
        splashes.Draw(first);
        int edges = splashes.Edges;
        Assert.True(edges > 0);
        var drops = Drops(first.Batches[^1]);
        long tiles = map.DrawnTiles;
        splashes.Draw(Yard(new Weather(), eye, 15, map));
        Assert.Equal(0, splashes.Edges);
        var again = Yard(rain, eye, 12, map);
        splashes.Draw(again);
        Assert.Equal(tiles, map.DrawnTiles);
        Assert.Equal(edges, splashes.Edges);
        Assert.Equal(drops, Drops(again.Batches[^1]));
    }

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

    private static WeatherTimeline Snowy() => new(1, new WeatherRates { SnowSeconds = 60 },
        new WeatherKey(0) { Temperature = -5, Snow = 1 }, new WeatherKey(1200) { Temperature = -5, Snow = 1 },
        new WeatherKey(1201) { Temperature = -5 }, new WeatherKey(6000) { Temperature = -5 }, new WeatherKey(6001) { Temperature = -5, Snow = 1 });

    [Fact]
    public void NewSnowFillsTracks()
    {
        var weather = Snowy();
        Assert.Equal(1200 / 3600.0, weather.SnowRenewed(1200), 1e-3);
        Assert.Equal(weather.SnowRenewed(1201), weather.SnowRenewed(6000), 1e-9);
        Assert.Equal(Snowy().SnowRenewed(9000), weather.SnowRenewed(9000));
        var tracks = new SnowTracks(weather);
        tracks.Press(new(2000, new(1, 0, 1), new(1, 0, 1.3f), .12f, .8f));
        var heel = new Vector3(1, 0, 1.1f);
        Assert.Equal(0, tracks.Depth(heel, 1999));
        Assert.Equal(.8f, tracks.Depth(heel, 2000), 1e-4f);
        Assert.Equal(.8f, tracks.Depth(heel, 6000), 1e-4f);
        Assert.Equal(0, tracks.Depth(new(1.2f, 0, 1.1f), 2000));
        // The floor above does not show the print.
        Assert.Equal(0, tracks.Depth(new(1, 3, 1.1f), 2000));
        // A minute of heavy snow is a full cover, so 24 seconds leave half of it.
        Assert.Equal(.4f, tracks.Depth(heel, 6001 + 24 * 60), .01f);
        Assert.Equal(0, tracks.Depth(heel, 6001 + 60 * 60));
        Assert.Throws<ArgumentException>(() => tracks.Press(new(1999, heel, heel, .1f)));
        Assert.Throws<ArgumentException>(() => tracks.Press(new(2001, heel, heel, 0)));
    }

    [Fact]
    public void TheMapOfTracksDoesNotDependOnThePath()
    {
        var weather = Snowy();
        var tracks = new SnowTracks(weather, 256, .05f);
        SnowTrack Step(int i) => new(100 + 10 * i, new(.2f * i, 0, i % 2 * .2f), new(.2f * i + .25f, 0, i % 2 * .2f), .1f);
        for (int i = 0; i < 100; i++)
        {
            tracks.Press(Step(i));
            tracks.Update(100 + 10 * i, new(.2f * i, 1.7f, 0));
        }
        var direct = new SnowTracks(weather, 256, .05f);
        for (int i = 0; i < 60; i++) direct.Press(Step(i));
        // Seek back to the step 59 and compare with a map that never went further.
        tracks.Rewind(100 + 590);
        Assert.Equal(60, tracks.Tracks.Count);
        tracks.Update(700, new(11, 1.7f, 0));
        direct.Update(700, new(11, 1.7f, 0));
        Assert.Equal(direct.Corner, tracks.Corner);
        Assert.Equal(direct.Levels, tracks.Levels);
        Assert.Equal(direct.Renewed, tracks.Renewed);
        // The map and the direct answer agree.
        int x = (int)MathF.Floor(10.1f / tracks.Spacing), z = 0, mask = tracks.Texels - 1;
        var at = new Vector3((x + .5f) * tracks.Spacing, 0, (z + .5f) * tracks.Spacing);
        Assert.True(tracks.Depth(at, 700) > .5f);
        Assert.Equal(tracks.Depth(at, 700), tracks.Levels[(z & mask) * tracks.Texels + (x & mask)].X - tracks.Renewed, 1e-4f);
        // Nothing changes, so nothing redraws.
        long version = tracks.Version;
        tracks.Update(701, new(11, 1.7f, 0));
        Assert.Equal(version, tracks.Version);
    }

    [Fact]
    public void TracksMeltWithTheSnow()
    {
        var weather = new WeatherTimeline(1, new WeatherRates { SnowSeconds = 60, MeltSeconds = 60 },
            new WeatherKey(0) { Temperature = -5, Snow = 1 }, new WeatherKey(3600) { Temperature = -5, Snow = 1 },
            new WeatherKey(3601) { Temperature = 5 }, new WeatherKey(9000) { Temperature = 5 }, new WeatherKey(9001) { Temperature = -5, Snow = 1 });
        var tracks = new SnowTracks(weather);
        tracks.Press(new(3500, default, default, .2f));
        Assert.True(tracks.Depth(default, 3600) > .9f);
        Assert.Equal(0, weather.Surfaces(9000).Snow);
        // New snow after the thaw starts without the old track.
        Assert.Equal(0, tracks.Depth(default, 10000));
    }

    // A surface function may paint snow of its own and read the tracks there.
    [Fact]
    public void TracksReachTheShadersWithoutACoverOfSnow()
    {
        var tracks = new SnowTracks(Snowy());
        tracks.Press(new(10, default, new(0, 0, .2f), .12f));
        var scene = new Scene
        {
            Weather = new Weather(),
            Lighting = new(Matrix4x4.Identity, new(0, 1.7f, 0, 0), new(0, 1, 0, 1), default, default)
        };
        var buffer = new WeatherBuffer();
        buffer.Update(scene);
        Assert.Null(buffer.Tracks);
        tracks.Update(scene, 20);
        buffer.Update(scene);
        Assert.Same(tracks, buffer.Tracks);
    }
}
