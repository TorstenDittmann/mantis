using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;
using Stage = Mantis.Rendering.FrameStage;

namespace Mantis.Tests;

public sealed class WeatherTests
{
    private static readonly WeatherKey Sunny = new(0) { Sun = 1, Temperature = 15 };

    [Fact]
    public void PlaybackAndSeeksAgreeWithIndividualSteps()
    {
        var keys = Enumerable.Range(0, 43).Select(i => new WeatherKey(37 + i * 113)
        {
            Wind = new((i % 7 - 2) * .7f, (i % 3 - 1) * 1.3f), Gusts = .6f, Storm = .9f,
            Temperature = i % 9 - 4, Snow = i % 4 * .25f, Rain = i % 5 * .2f
        }).ToArray();
        var timeline = new WeatherTimeline(73, keys);
        var states = new WeatherSurfaces[5200];
        for (int i = 0; i < states.Length - 1; i++)
        {
            var c = timeline.Conditions(i);
            var wind = timeline.Wind(i).At(Vector3.Zero);
            Assert.Equal(new Vector2(wind.X, wind.Z), c.Wind);
            states[i + 1] = timeline.Step(states[i], c);
            Assert.Equal(states[i + 1], timeline.Surfaces(i + 1));
        }
        var direct = new WeatherTimeline(73, keys);
        foreach (int tick in new[] { 5199, 599, 600, 601, 601, 0, 37, 4900, 77, 4900 })
        {
            Assert.Equal(states[tick], timeline.Surfaces(tick));
            Assert.Equal(states[tick], direct.Surfaces(tick));
        }
    }

    [Fact]
    public void StormWindowsStayWithinTheTickRange()
    {
        var storm = new WeatherTimeline(3, new WeatherKey(0) { Storm = 1 });
        List<WeatherEvent> all = [], positive = [];
        storm.Events(int.MinValue, 6000, all);
        storm.Events(-1, 6000, positive);
        Assert.NotEmpty(positive);
        Assert.Equal(positive, all);
        Assert.Null(storm.Strike(long.MaxValue));
        int last = int.MaxValue / WeatherTimeline.StrikeWindow;
        for (int seed = 0; seed < 256; seed++)
        {
            var t = new WeatherTimeline(seed, storm.Keys.ToArray());
            if (t.Strike(last) is { } s) Assert.InRange(s.Tick, last * WeatherTimeline.StrikeWindow, int.MaxValue);
            Assert.Null(t.Strike(last + 1));
        }
    }

    [Fact]
    public void ReplacingARewoundTrackUsesTheNewSnowLevel()
    {
        var weather = new WeatherTimeline(4, new WeatherRates { SnowSeconds = 60 },
            new WeatherKey(0) { Snow = 1, Temperature = -3 });
        var tracks = new SnowTracks(weather, 256);
        tracks.Press(new(100, default, default, .2f));
        Assert.Equal(.5f, tracks.Depth(default, 1900), 4);
        tracks.Rewind(0);
        tracks.Press(new(1900, default, default, .2f));
        Assert.Equal(1, tracks.Depth(default, 1900));
        tracks.Update(1900, Vector3.Zero);
        Assert.Equal(1, tracks.Levels[0].X - tracks.Renewed, 4);
    }

    // Dry, a minute of heavy rain with a thunderstorm from tick 600, then sun from tick 4800.
    private static WeatherTimeline Storm(int seed = 3) => new(seed,
        Sunny,
        Sunny with { Tick = 599 },
        new WeatherKey(600) { Rain = 1, Storm = 1, Sun = 0, Wind = new(6, 2), Gusts = .5f, Temperature = 12 },
        new WeatherKey(4799) { Rain = 1, Storm = 1, Sun = 0, Wind = new(6, 2), Gusts = .5f, Temperature = 12 },
        new WeatherKey(4800) { Sun = 1, Temperature = 15 });

    [Fact]
    public void CloudsTravelWithTheMeanWind()
    {
        var weather = new WeatherTimeline(1,
            new WeatherKey(60) { Wind = new(6, 0) }, new WeatherKey(180) { Wind = new(0, 6) }, new WeatherKey(600) { Wind = new(0, 6), Storm = 1 });
        var layer = new CloudLayer();
        Assert.Equal(new Vector2(6, 0), weather.Clouds(60, layer, 1).Travel);
        // Two seconds of turning wind add the middle of both winds.
        var turned = weather.Clouds(180, layer, 1);
        Assert.Equal(new Vector2(12, 6), turned.Travel);
        Assert.Equal(new Vector2(0, 6), turned.Wind);
        Assert.Equal(new Vector2(24, 12), weather.Clouds(180, layer).Travel);
        Assert.Equal(new Vector2(12, 6 + 120), weather.Clouds(1380, layer, 1).Travel);
        // The path never jumps, and only the wind and its path change.
        for (double tick = 0; tick < 700; tick += .5)
            Assert.InRange(Vector2.Distance(weather.Clouds(tick, layer, 1).Travel!.Value, weather.Clouds(tick + .5, layer, 1).Travel!.Value), 0, .0502f);
        Assert.Equal(layer, turned with { Wind = layer.Wind, Travel = null });
        Assert.Throws<ArgumentOutOfRangeException>(() => weather.Clouds(-1, layer));
    }

    [Fact]
    public void RainWetsOpenGroundFirstThenFillsPuddlesAndSunDriesItAgain()
    {
        var t = Storm();
        Assert.Equal(default, t.Surfaces(0));
        Assert.Equal(default, t.Surfaces(600));
        var soon = t.Surfaces(600 + 10 * 60);
        Assert.InRange(soon.Wetness, .3f, .5f);
        Assert.True(soon.Puddles < .01f, $"Puddles before the ground is soaked: {soon.Puddles}");
        var soaked = t.Surfaces(4800);
        Assert.True(soaked.Wetness > .95f);
        Assert.InRange(soaked.Puddles, .3f, .7f);
        // Wind drives some rain under cover, which stays drier than open ground.
        Assert.InRange(soaked.ShelteredWetness, .05f, soaked.Wetness * .8f);

        // Sun dries open ground faster than sheltered ground. Puddles drain more slowly.
        var later = t.Surfaces(4800 + 120 * 60);
        Assert.True(later.Wetness < soaked.Wetness * .5f, $"{later.Wetness}");
        Assert.True(later.Wetness / soaked.Wetness < later.ShelteredWetness / soaked.ShelteredWetness);
        Assert.True(later.Puddles < soaked.Puddles && later.Puddles > 0, $"{soaked} {later}");
        var dry = t.Surfaces(4800 + 2400 * 60);
        Assert.True(dry.Wetness < .01f && dry.Puddles == 0, $"{dry}");
    }

    [Fact]
    public void SnowSettlesBelowFreezingMostlyInTheOpenAndMeltsIntoWetGround()
    {
        var t = new WeatherTimeline(1,
            new WeatherKey(0) { Snow = 1, Temperature = -3, Sun = 0, Wind = new(5, 0) },
            new WeatherKey(9000) { Snow = 1, Temperature = -3, Sun = 0, Wind = new(5, 0) },
            new WeatherKey(9060) { Temperature = 6, Sun = 1 });
        var snowed = t.Surfaces(9000);
        Assert.InRange(snowed.Snow, .95f, 1);
        Assert.InRange(snowed.ShelteredSnow, .1f, .3f);
        Assert.Equal(0, snowed.Wetness);

        var melting = t.Surfaces(9060 + 60 * 60);
        Assert.True(melting.Snow < snowed.Snow - .2f, $"{melting.Snow}");
        Assert.True(melting.Wetness > .5f, $"Meltwater wets the ground: {melting.Wetness}");
        // Without sun under cover, sheltered snow melts more slowly.
        var early = t.Surfaces(9060 + 20 * 60);
        Assert.True(snowed.Snow - early.Snow > 1.2f * (snowed.ShelteredSnow - early.ShelteredSnow));
        Assert.True(early.ShelteredSnow > 0);
        var thawed = t.Surfaces(9060 + 600 * 60);
        Assert.Equal(0, thawed.Snow);

        // Warm air turns the same snowfall into nothing on the ground.
        var warm = new WeatherTimeline(1, new WeatherKey(0) { Snow = 1, Temperature = 4 });
        Assert.Equal(0, warm.Surfaces(3000).Snow);
    }

    [Fact]
    public void SeekingMatchesAnUninterruptedRunAcrossCheckpoints()
    {
        var steps = Storm();
        var state = default(WeatherSurfaces);
        var seeked = Storm();
        for (int tick = 0; tick < 5000; tick++)
        {
            if (tick % 397 == 0) Assert.Equal(state, seeked.Surfaces(tick));
            state = steps.Step(state, steps.Conditions(tick));
        }
        Assert.Equal(state, seeked.Surfaces(5000));
        // Going back after the cache has grown returns the same values.
        Assert.Equal(Storm().Surfaces(1234), seeked.Surfaces(1234));
        Assert.Equal(Storm().Conditions(2500), seeked.Conditions(2500));
    }

    [Fact]
    public void GustsAreSeededSmoothAndBoundedByTheMeanWind()
    {
        var a = Storm(5);
        var b = Storm(5);
        var c = Storm(6);
        bool differs = false;
        float largest = 0;
        for (int tick = 900; tick < 4200; tick++)
        {
            var wind = a.Conditions(tick).Wind;
            Assert.Equal(wind, b.Conditions(tick).Wind);
            differs |= wind != c.Conditions(tick).Wind;
            float mean = new Vector2(6, 2).Length();
            Assert.InRange(wind.Length(), .74f * mean, 1.26f * mean);
            // Direction stays with the mean wind and speed changes gradually between ticks.
            Assert.Equal(0, Vector2.Normalize(wind).X - Vector2.Normalize(new(6, 2)).X, 4);
            largest = MathF.Max(largest, (a.Conditions(tick + 1).Wind - wind).Length());
        }
        Assert.True(differs);
        Assert.True(largest < .06f, $"{largest}");
    }

    [Fact]
    public void ThunderArrivesAfterItsLightningAtTheSpeedOfSound()
    {
        var t = Storm();
        var events = new List<WeatherEvent>();
        t.Events(0, 6000, events);
        var strikes = events.Where(e => e.Kind == WeatherEventKind.Lightning).ToArray();
        // About nine strikes a minute in a full storm.
        Assert.InRange(strikes.Length, 4, 20);
        Assert.All(strikes, s => Assert.InRange(s.Tick, 600, 4800));
        foreach (var strike in strikes)
        {
            Assert.InRange(strike.Distance, WeatherTimeline.NearestStrike, WeatherTimeline.FarthestStrike);
            Assert.Equal(1, strike.Direction.Length(), 4);
            Assert.True(strike.Direction.Y > 0);
            var thunder = Assert.Single(events, e => e.Kind == WeatherEventKind.Thunder && e.Strike == strike.Strike);
            Assert.Equal(strike.Tick + (int)MathF.Round(strike.Distance / 343 * 60), thunder.Tick);
            Assert.Equal(strike.Direction, thunder.Direction);
            Assert.True(t.Flash(strike.Tick) > 0);
            Assert.True(t.Flash(strike.Tick + 1) < t.Flash(strike.Tick));
        }
        Assert.Equal(events.OrderBy(e => e.Tick).ThenBy(e => e.Strike).Select(e => e.Tick), events.Select(e => e.Tick));

        // Any split of the range lists the same events, so a seek never repeats or drops thunder.
        var stepped = new List<WeatherEvent>();
        for (int tick = 1; tick <= 6000; tick++) stepped.AddRange(t.Events(tick));
        Assert.Equal(events, stepped);
        var halves = new List<WeatherEvent>();
        t.Events(0, 2345, halves);
        t.Events(2345, 6000, halves);
        Assert.Equal(events, halves);

        // Calm weather has no strikes and no flash.
        var calm = new WeatherTimeline(3, Sunny);
        var none = new List<WeatherEvent>();
        calm.Events(0, 20000, none);
        Assert.Empty(none);
        Assert.Equal(0, calm.Flash(100));
    }

    [Fact]
    public void RenderedWeatherCarriesTheTickAndPacksTheSharedUniforms()
    {
        var t = Storm();
        var roof = new WeatherShelter(new(-1, 3, -1), new(1, 3.2f, 1));
        var w = t.Render(3000, [roof]);
        var s = t.Surfaces(3000);
        Assert.Equal(s.Wetness, w.Wetness);
        Assert.Equal(s.Puddles, w.Puddles);
        Assert.Equal(1, w.Rain);
        Assert.Equal(t.Conditions(3000).Wind, w.Wind);

        var scene = new Scene
        {
            Lighting = new Lighting(Matrix4x4.Identity, new(0, 2, 5, 1), new(0, 1, 0, 1), default, default),
            Weather = w with { Snow = .5f, Lightning = 2 }
        };
        var buffer = new WeatherBuffer();
        buffer.Update(scene);
        Assert.True(buffer.Active);
        Assert.Equal(88, WeatherBuffer.Floats);
        Assert.Equal([w.Wetness, w.Puddles, 0, 1, w.ShelteredWetness, w.ShelteredSnow, 2, 1], buffer.Data[..8]);
        Assert.Equal([w.Wind.X, w.Wind.Y, .5f, 2.5f, .75f, .82f, 1], buffer.Data[8..15]);
        Assert.Equal((Weather.RainSpeed + .5f * Weather.SnowSpeed) / 1.5f, buffer.Data[15], 5);
        Assert.Equal([-1, 3, -1, 0, 1, 3.2f, 1, 0], buffer.Data[16..24]);
        Assert.All(buffer.Data[24..80], v => Assert.Equal(0, v));
        Assert.All(buffer.Heights, v => Assert.Equal(0, v));
        // Streaks and rings follow the rain and flakes the snow until a game sets them.
        Assert.Equal([1, 1, 1, 1, 1, .5f, 0, 0], buffer.Data[80..]);
        scene.Weather = scene.Weather with { Streaks = 0, Flakes = .25f, Ripples = .75f, DropColor = new(2, 3, 4) };
        buffer.Update(scene);
        Assert.Equal([2, 3, 4, .75f, 0, .25f, 0, 0], buffer.Data[80..]);
        Assert.Equal((Weather.RainSpeed + .5f * Weather.SnowSpeed) / 1.5f, buffer.Data[15], 5);

        // Weather adds no stage of its own and needs lighting.
        scene.Add(Geometry.Cube, Matrix4x4.Identity, Vector4.One);
        Assert.Equal(new[] { Stage.Shadow, Stage.Opaque }, RenderGraph.ForScene(scene).Stages.ToArray());
        scene.Weather = null;
        buffer.Update(scene);
        Assert.False(buffer.Active);
        Assert.All(buffer.Data, v => Assert.Equal(0, v));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(new Scene { Weather = new Weather() }));
    }

    [Fact]
    public void SheltersCoverWhatLiesBelowThemAlongTheSlantOfTheRain()
    {
        var roof = new WeatherShelter(new(0, 3, 0), new(4, 3.2f, 4));
        var still = new Weather { Rain = 1, Shelters = [roof] };
        Assert.Equal(1, still.Cover(new(2, 0, 2)));
        Assert.Equal(0, still.Cover(new(6, 0, 2)));
        Assert.Equal(0, still.Cover(new(2, 3.5f, 2)));
        // The edge is soft and half covered on the footprint's boundary.
        Assert.Equal(.5f, still.Cover(new(4, 0, 2)), 5);
        Assert.InRange(still.Cover(new(4.1f, 0, 2)), .01f, .49f);

        // Wind of 9 units per second along X moves rain one unit per unit of fall at rain speed.
        var windy = still with { Wind = new(9, 0) };
        Assert.Equal(0, windy.Cover(new(1, 0, 2)));
        Assert.Equal(1, windy.Cover(new(5.5f, 0, 2)));
        // Snow falls slower, so the same wind slants it more.
        var snowy = windy with { Rain = 0, Snow = 1 };
        Assert.Equal(0, snowy.Cover(new(5.5f, 0, 2)));
        Assert.Equal(1, snowy.Cover(new(21, 0, 2)));
    }

    [Fact]
    public void InvalidWeatherIsRejectedBeforeItReachesAShader()
    {
        var lighting = new Lighting(Matrix4x4.Identity, default, new(0, 1, 0, 1), default, default);
        void Check(Weather weather) =>
            Assert.ThrowsAny<ArgumentException>(() => RenderGraph.ForScene(new Scene { Lighting = lighting, Weather = weather }));
        Check(new Weather { Rain = 1.5f });
        Check(new Weather { Wetness = -.1f });
        Check(new Weather { Streaks = 1.5f });
        Check(new Weather { StreakWeight = 1.5f });
        Check(new Weather { StreakDepth = 1.5f });
        Check(new Weather { FlakeVariety = -.1f });
        Check(new Weather { Strokes = 1.1f });
        Check(new Weather { Flakes = float.NaN });
        Check(new Weather { Ripples = -.1f });
        Check(new Weather { DropColor = new(1, -1, 1) });
        Check(new Weather { DropColor = new(float.PositiveInfinity, 1, 1) });
        Check(new Weather { Wind = new(float.NaN, 0) });
        Check(new Weather { Lightning = -1 });
        Check(new Weather { PuddleSize = 0 });
        Check(new Weather { Shelters = new WeatherShelter[Weather.MaxShelters + 1] });
        Check(new Weather { Shelters = [new(new(1, 0, 0), new(0, 1, 1))] });
        Assert.Throws<ArgumentException>(() => new WeatherTimeline(1));
        Assert.Throws<ArgumentException>(() => new WeatherTimeline(1, new WeatherKey(10), new WeatherKey(10)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WeatherTimeline(1, new WeatherKey(0) { Rain = 2 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WeatherTimeline(1, new WeatherRates { DrySeconds = 0 },
            new WeatherKey(0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => Storm().Surfaces(-1));
    }

    [Fact]
    public void AReplayAndARestoredCheckpointPlayThunderAndWindOnTheSameTicks()
    {
        var game = new StormGame();
        game.Reset();
        var first = Run(game, 0, 5400);
        game.Reset();
        Assert.Equal(first, Run(game, 0, 5400));
        Assert.Contains(first, e => e.Kind == "thunder");
        Assert.Contains(first, e => e.Kind == "lightning");

        // Restore a checkpoint taken mid-storm and play on: the same events and loops follow.
        game.Reset();
        Run(game, 0, 2000);
        var checkpoint = game.CaptureTimeline();
        var tail = Run(game, 2000, 5400);
        checkpoint.Restore();
        Assert.Equal(tail, Run(game, 2000, 5400));
        Assert.Equal(first.Where(e => e.Tick > 2000), tail);

        // Thunder plays as a positioned sound in the strike's direction, louder for near strikes.
        var thunder = first.First(e => e.Kind == "thunder");
        var sound = game.SpatialSoundFor(new GameEvent("thunder", thunder.Detail));
        Assert.True(sound.HasValue && sound.Value.Position.HasValue);
        Assert.Equal(AudioGroup.Ambience, sound.Value.Group);
    }

    private static List<(int Tick, string Kind, string Detail)> Run(StormGame game, int from, int to)
    {
        var log = new List<(int, string, string)>();
        var loops = new AudioLoops();
        for (int tick = from; tick < to; tick++)
        {
            game.Step();
            foreach (var e in game.Events) log.Add((game.Tick, e.Kind, e.ObjectId));
            loops.Clear();
            game.Loops(loops);
            // Rain and wind loops follow the weather. Record their levels every second.
            if (game.Tick % 60 == 0)
                for (int i = 0; i < loops.Count; i++)
                    log.Add((game.Tick, loops[i].Key, $"{loops[i].Sound.Volume:F4}/{loops[i].Sound.Pitch:F4}"));
        }
        return log;
    }

    // Plays lightning and thunder events from a timeline and keeps rain and wind loops.
    private sealed class StormGame : Game.Game
    {
        private static readonly SoundClip Clip = new([0, .5f, 0]);
        private readonly WeatherTimeline _weather = Storm(11);
        private readonly List<WeatherEvent> _events = [];
        public override string Title => "Storm";
        public override bool IsComplete => false;
        public override JsonObject State => new() { ["tick"] = Tick };
        public override Replay<GameInput> Replay { get; } = new([]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        protected override void OnReset() { }

        protected override void OnTick(GameInput input)
        {
            _events.Clear();
            _weather.Events(Tick - 1, Tick, _events);
            foreach (var e in _events)
                Emit(new(e.Kind == WeatherEventKind.Thunder ? "thunder" : "lightning", $"{e.Strike}:{e.Distance:F1}"));
        }

        public override SpatialSound? SpatialSoundFor(GameEvent item)
        {
            if (item.Kind != "thunder") return null;
            long strike = long.Parse(item.ObjectId.Split(':')[0]);
            var e = _weather.Strike(strike)!.Value;
            return new SpatialSound(Clip, e.Direction * 40, Volume: e.Strength, ReferenceDistance: 40, MaxDistance: 200,
                Group: AudioGroup.Ambience);
        }

        public override void Loops(AudioLoops loops)
        {
            var c = _weather.Conditions(Tick);
            if (c.Rain > 0) loops.Add("rain", new SpatialSound(Clip, Volume: c.Rain, Group: AudioGroup.Ambience));
            float wind = c.Wind.Length();
            loops.Add("wind", new SpatialSound(Clip, Volume: MathF.Min(wind / 12, 1), Group: AudioGroup.Ambience,
                Pitch: .8f + wind / 30));
        }
    }
}
