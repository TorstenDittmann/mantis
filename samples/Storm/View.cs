using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the storm from the state and the records of the game. Everything follows the storm's own clock, so a repeat looks the same.</summary>
internal sealed class View
{
    // The picture is exposed for dusk, so flames need less light than at noon.
    private const float Fires = .3f;
    private static readonly VisualEffect Fire = Burning(1), SmallFire = Burning(.6f), Smoke = EffectLibrary.Smoke(2.6f, .05f);
    private static readonly ImpactEffect Blast = Sooty(EffectLibrary.Explosion(5.2f, floor: 0)).Brighten(Fires), Spark = EffectLibrary.Sparks(.5f).Brighten(Fires);
    private static readonly VisualEffect[] Flares = [SmallFire, Fire, Burning(1.7f)];

    // Burning oil turns to soot soon after the blast.
    private static ImpactEffect Sooty(ImpactEffect blast) => blast with
    {
        Particles = [.. blast.Particles.Select(p => p.Effect.Heat.Max > 0 ? p with { Effect = p.Effect with { Heat = new(1, .04f, 0, 0), StartColor = new(.03f), EndColor = new(.08f) } } : p)]
    };

    private static VisualEffect Burning(float size)
    {
        // Heat haze would need a copy of the picture for every fire, and the storm hides it.
        var fire = EffectLibrary.Fire(size, shadows: size > 1.5f);
        return (fire with { Layers = [.. fire.Layers.Where(l => l.Effect.Look != ParticleLook.Haze)], Light = fire.Light! with { Intensity = fire.Light!.Intensity * 2.2f, Range = 12 + 9 * size } }).Brighten(Fires);
    }

    /// <summary>Water thrown up: heavy drops that fall back and mist that the wind takes along.</summary>
    private static readonly ParticleEffect Drops = new()
    {
        Capacity = 220, Bursts = [new(0, 120), new(.07f, 70), new(.15f, 30)], Lifetime = new(.7f, 1.5f), Shape = ParticleShape.Disc, ShapeSize = new(.9f), Spread = .75f,
        Speed = new(2.5f, 8.5f), Drag = .5f, Size = new(.03f, .11f), SizeCurve = ParticleCurve.Line(.8f, 1.5f), Opacity = new(.75f, .6f, .35f, 0),
        StartColor = new(.8f, .86f, .9f), EndColor = new(.7f, .78f, .82f), Look = ParticleLook.Lit, Stretch = .03f
    };
    private static readonly ParticleEffect Mist = new()
    {
        Capacity = 26, Bursts = [new(0, 18), new(.1f, 8)], Lifetime = new(.8f, 1.9f), Shape = ParticleShape.Disc, ShapeSize = new(.9f), Spread = .7f, Speed = new(1.5f, 5.5f),
        Gravity = new(0, -4.5f, 0), Drag = 1.6f, Size = new(.7f, 1.5f), SizeCurve = new(.5f, 1.2f, 1.7f, 2.2f), Opacity = new(.6f, .42f, .2f, 0),
        StartColor = new(.8f, .85f, .88f), EndColor = new(.75f, .8f, .84f), Look = ParticleLook.Puff, Erosion = .85f, Billows = 2.6f, Translucency = .85f
    };
    /// <summary>Foam torn off a crest.</summary>
    private static readonly ParticleEffect Torn = Mist with
    {
        Capacity = 9, Bursts = [new(0, 9)], Speed = new(.4f, 1.8f), Gravity = new(0, -1.6f, 0), Size = new(.5f, 1.2f), ShapeSize = new(1.6f), Opacity = new(0, .34f, .16f, 0), Lifetime = new(.9f, 1.7f)
    };
    private static readonly ParticleEffect Steam = Mist with
    {
        Capacity = 40, Bursts = [], Rate = 26, Duration = 1.3f, Gravity = new(0, 1.2f, 0), Speed = new(.8f, 2.4f), Lifetime = new(1.4f, 2.8f), Opacity = new(0, .6f, .3f, 0)
    };

    private static readonly Vector3 Overhead = Vector3.Normalize(new(-.35f, .8f, .5f));
    private readonly DaySky _sky = new(new DaySkySettings { Latitude = 56, DayOfYear = 290, North = 2.2f, Ground = new(.05f, .07f, .08f), Stars = 0 });
    private readonly WaterGeometry _water;
    private readonly Batch[] _shore = [.. Models.Shore()];
    private readonly (Mesh Mesh, bool Glows)[] _boat = Models.Boat();
    private readonly (Mesh Mesh, int[] Pieces)[] _pier = Models.Pier();
    private readonly Mesh _drum = Models.Drum(), _red = Models.Buoy(true), _green = Models.Buoy(false), _ball = new Shapes().Ball(default, Vector3.One, Vector3.One).Build(Models.Glow(Vector3.One));
    private readonly Dictionary<Vector3, Mesh> _bulbs = [];
    private readonly ImpactEffects _impacts = new();
    private readonly Dictionary<int, List<ParticleEmitter>> _sprays = [];
    private readonly List<VisualEmitter> _flames = [], _smoke = [];
    private readonly Panel _panel = new();
    private int _take = -1;
    private float _last;

    public View(ProjectGame game)
    {
        _water = new(game.Water) { Distance = 1400, Sea = new WaterLook(new(.4f, .16f, .14f), new(.018f, .05f, .056f), .05f, 1, .4f) };
    }

    private static Matrix4x4 Place(JointPose pose) => CreateFromQuaternion(pose.Rotation) * CreateTranslation(pose.Position);

    public Scene Draw(ProjectGame game, float blend, float aspect)
    {
        float seconds = game.Seconds(blend), tick = seconds * 60;
        if (_take != game.Take || seconds < _last - .5f)
        {
            _take = game.Take;
            _impacts.Clear();
            _sprays.Clear();
            _flames.Clear();
            _smoke.Clear();
        }
        _last = seconds;
        var camera = game.Camera(blend);
        var weather = game.Weather.Render(game.Clock);
        var wind = new Vector3(weather.Wind.X, 0, weather.Wind.Y);

        // Lightning lights the scene from where it strikes.
        var bolts = Bolts(game, tick, camera.Eye);
        float flash = 0;
        Vector3 source = default;
        foreach (var bolt in bolts)
        {
            flash += bolt.Flash;
            source += (bolt.Foot + new Vector3(0, bolt.Height * .5f, 0) - camera.Eye) * bolt.Flash;
        }

        var scene = new Scene
        {
            ViewProjection = camera.ViewProjection(aspect, .12f, 1500),
            Lighting = new(Identity, new(camera.Eye, seconds), new(Vector3.UnitY, 1), default, default),
            CameraShot = game.Take,
            SunShadows = new SunShadows { Distance = 90, Softness = .06f },
            Atmosphere = new Atmosphere { Density = .0036f, Falloff = .035f, Height = 0, Distance = 420, Anisotropy = .5f, LocalLights = .06f, Clouds = new CloudLayer { Base = 220, Thickness = 160, FeatureSize = 210, Density = .02f, Wind = new(-14, 5) } },
            Reflections = new ScreenReflections(),
            Bloom = new Bloom(Threshold: 1.15f, Intensity: .4f),
            Temporal = new TemporalAntialiasing(),
            Grading = new ColorGrading(Temperature: -.1f, Contrast: 1.12f, Saturation: 1.05f),
        };
        _sky.At(16.5, new SkyWeather(.97f, .1f)).Apply(scene, -.55f);
        // What light is left comes down through the clouds, cold and from no clear direction.
        scene.Lighting = scene.Lighting!.Value with { SunExposure = new(Overhead, 1) };
        scene.SunLight = new(.0105f, .0125f, .0135f);
        scene.Atmosphere = scene.Atmosphere with { Ambient = new(.0055f, .0066f, .0069f), Clouds = scene.Atmosphere.Clouds! with { Coverage = .7f } };
        scene.Weather = weather with { Lightning = flash * .075f, LightningColor = new(.75f, .84f, 1), Wetness = 1, Puddles = .3f, Streaks = weather.Rain * .55f };
        if (flash > .05f)
        {
            var toward = Vector3.Normalize(source with { Y = Max(source.Y, .35f * new Vector2(source.X, source.Z).Length()) });
            scene.Lighting = scene.Lighting!.Value with { SunExposure = new(toward, 1) };
            scene.SunLight = Vector3.Max(scene.SunLight, new Vector3(.62f, .74f, 1) * (flash * .38f));
        }

        var lights = new List<LocalLight>();
        scene.Batches.AddRange(_shore);
        DrawBoat(scene, game, blend, lights);
        DrawPier(scene, game, blend, seconds, lights);
        DrawLights(scene, game, blend, seconds, lights);
        foreach (var bolt in bolts) DrawBolt(scene, bolt, camera.Eye, lights);
        DrawEffects(scene, game, blend, seconds, wind, lights);
        scene.LocalLights = [.. lights];
        _water.Append(scene, blend);
        scene.SortTransparent(camera.Eye);
        _panel.Draw(scene, game, aspect, blend);
        return scene;
    }

    private void DrawBoat(Scene scene, ProjectGame game, float blend, List<LocalLight> lights)
    {
        var at = Place(game.Pose(game.Boat, blend));
        foreach (var (mesh, glows) in _boat) scene.Batches.Add(new(mesh, [new(at, Vector4.One)]) { Passes = glows ? RenderPass.Color : RenderPass.Both });
        for (int i = 0; i < Models.Lamps.Length; i++)
        {
            var (place, color, size) = Models.Lamps[i];
            var here = Vector3.Transform(place, at);
            Bulb(scene, here, color * (i < 2 ? 3 : 2.5f), size);
            lights.Add(LocalLight.Point(here, color * (i == 0 ? 5 : i == 1 ? 1.6f : .5f), i == 0 ? 12 : i == 1 ? 5 : 3) with { Scatter = .3f });
        }
        // The searchlight on the roof looks over the bow.
        var lamp = Vector3.Transform(new Vector3(-.8f, 3.12f, 0), at);
        var ahead = Vector3.TransformNormal(new Vector3(1, -.1f, 0), at);
        ahead.Y = ahead.Y * .35f - .09f;
        Bulb(scene, lamp, new Vector3(1, .93f, .8f) * 4, .12f);
        lights.Add(LocalLight.Spot(lamp + ahead * .3f, new Vector3(1, .9f, .72f) * 900, 80, ahead, .07f, .22f, shadows: true) with { Scatter = .35f });
    }

    // Emission belongs to the material, so each color of lamp has its own ball.
    private void Bulb(Scene scene, Vector3 at, Vector3 color, float size)
    {
        if (!_bulbs.TryGetValue(color, out var mesh)) _bulbs.Add(color, mesh = new(_ball.Vertices, _ball.Indices) { Material = Models.Glow(color) });
        scene.Batches.Add(new(mesh, [new(CreateScale(size) * CreateTranslation(at), Vector4.One)]) { Passes = RenderPass.Color });
    }

    private void DrawPier(Scene scene, ProjectGame game, float blend, float seconds, List<LocalLight> lights)
    {
        var pier = game.Pier;
        float burnt = game.Struck < 0 ? float.NegativeInfinity : game.Flame;
        foreach (var (mesh, pieces) in _pier)
        {
            var items = new Instance[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                int p = pieces[i];
                var pose = pier.State(p) == StructurePieceState.Loose ? game.Pose(pier.Body(p), blend) : new(pier.Pose(p).Position, pier.Pose(p).Orientation);
                float tone = .8f + .35f * Harbour.Chance(p, 5);
                // Soot where a store blew up.
                if (Harbour.Parts[p] is not Harbour.Part.Pile)
                    foreach (var store in Harbour.Stores)
                        if (burnt >= store.X) tone *= 1 - .72f * Exp(-Pow((Harbour.Pier.Pieces[p].Position.X - store.X) / 5, 2));
                items[i] = new(Place(pose), new(tone, tone, tone, 1));
            }
            scene.Batches.Add(new(mesh, items));
        }
        // Lamps along the seaward edge of the deck. They go out when their planks fall.
        int lamp = 0;
        for (int p = 0; p < Harbour.Parts.Count; p++)
        {
            if (Harbour.Parts[p] != Harbour.Part.Deck || lamp++ % 6 != 2) continue;
            bool on = pier.State(p) == StructurePieceState.Standing;
            var at = Place(on ? new(pier.Pose(p).Position, pier.Pose(p).Orientation) : game.Pose(pier.Body(p), blend));
            _posts ??= new Shapes().Tube(default, new(0, 2.7f, 0), .05f, .04f, new(.05f, .05f, .05f), 8).Tube(new(0, 2.7f, 0), new(0, 2.7f, .5f), .03f, .03f, new(.05f, .05f, .05f), 6)
                .Tube(new(0, 2.62f, .5f), new(0, 2.75f, .5f), .2f, .05f, new(.05f, .06f, .05f), 12).Build(new(Vector4.One, .3f, .6f));
            scene.Batches.Add(new(_posts, [new(CreateTranslation(0, .1f, Harbour.PierHalf - .1f) * at, Vector4.One)]));
            var bulb = Vector3.Transform(new Vector3(0, 2.62f, Harbour.PierHalf + .4f), at);
            float flicker = .85f + .15f * Sin(seconds * 31 + p) * Sin(seconds * 7.3f + 2 * p);
            if (!on) continue;
            Bulb(scene, bulb, new(6, 3.4f, 1.3f), .1f);
            lights.Add(LocalLight.Point(bulb, new Vector3(16, 8.6f, 3.2f) * flicker, 13) with { Scatter = .25f });
        }
        scene.Batches.Add(new(_drum, [.. game.Drums.Select(id => new Instance(Place(game.Pose(id, blend)), Vector4.One))]));
    }
    private Mesh? _posts;

    private void DrawLights(Scene scene, ProjectGame game, float blend, float seconds, List<LocalLight> lights)
    {
        for (int i = 0; i < game.Buoys.Count; i++)
        {
            bool red = Harbour.Buoys[i].Y < 0;
            var at = Place(game.Pose(game.Buoys[i], blend));
            scene.Batches.Add(new(red ? _red : _green, [new(at, Vector4.One)]));
            // Each buoy blinks at its own moment of a three second beat.
            float beat = (seconds + .4f * i) % 3, on = beat < .8f ? Sin(beat / .8f * PI) : 0;
            var top = Vector3.Transform(new Vector3(0, 2.24f, 0), at);
            var color = red ? new Vector3(1, .06f, .03f) : new(.05f, 1, .3f);
            Bulb(scene, top, on > .3f ? color * 8 : color * .3f, .15f);
            if (on > 0) lights.Add(LocalLight.Point(top, color * (4 * on), 9));
        }
        var tower = Models.Light(0);
        Bulb(scene, tower, new(14, 11, 7), .42f);
        float turn = seconds * .75f;
        for (int k = 0; k < 2; k++)
        {
            var way = new Vector3(Cos(turn + k * PI), -.035f, Sin(turn + k * PI));
            lights.Add(LocalLight.Spot(tower + way * 1.6f, new Vector3(1, .86f, .6f) * 2600, 190, way, .035f, .085f) with { Scatter = .55f, Specular = .3f });
        }
        lights.Add(LocalLight.Point(tower + new Vector3(0, -2.4f, 3), new(16, 12, 7), 14) with { Scatter = 0 });
        Bulb(scene, Models.Light(1), new(.4f, 9, 2.4f), .3f);
        lights.Add(LocalLight.Point(Models.Light(1), new(2, 22, 7), 18) with { Scatter = .4f });
    }

    private void DrawEffects(Scene scene, ProjectGame game, float blend, float seconds, Vector3 wind, List<LocalLight> lights)
    {
        _impacts.Wind = wind * .45f;
        foreach (var mark in game.Marks)
        {
            float start = mark.Clock / 60f;
            var id = (ulong)mark.Id;
            switch (mark.Kind)
            {
                case MarkKind.Blast: _impacts.Record(new(id, start, mark.Position, Vector3.UnitY, Seed: (uint)mark.Id), Blast); continue;
                case MarkKind.Spark: _impacts.Record(new(id, start, mark.Position, Vector3.UnitY, Seed: (uint)mark.Id), Spark); continue;
            }
            if (_sprays.ContainsKey(mark.Id)) continue;
            ParticleEmitter Start(ParticleEffect effect, float size, uint salt)
            {
                // Bigger water flies higher and in bigger drops.
                float fast = Sqrt(size);
                return new(effect with
                {
                    Speed = new(effect.Speed.Min * fast, effect.Speed.Max * fast), Size = new(effect.Size.Min * (.5f + .5f * size), effect.Size.Max * (.5f + .5f * size)),
                    ShapeSize = effect.ShapeSize * size,
                }, (uint)mark.Id * 7 + salt, mark.Position, start) { Wind = wind * .6f };
            }
            _sprays.Add(mark.Id, mark.Kind switch
            {
                MarkKind.Crest => [Start(Torn, mark.Size, 1)],
                MarkKind.Hiss => [Start(Steam, mark.Size, 1)],
                _ => [Start(Mist, mark.Size, 1), Start(Drops, mark.Size, 2)],
            });
        }
        // The game forgets its marks after a while, and so do the emitters.
        foreach (int id in _sprays.Keys.ToArray())
        {
            var list = _sprays[id];
            if (list.TrueForAll(e => e.Finished(seconds)) && !game.Marks.Any(m => m.Id == id)) _sprays.Remove(id);
            else
                foreach (var emitter in list)
                {
                    emitter.Advance(Max(seconds, emitter.Start));
                    if (!emitter.Finished(seconds)) emitter.Draw(scene);
                }
        }
        _impacts.Advance(seconds);
        lights.AddRange(_impacts.Lights());

        for (int i = 0; i < game.Blazes.Count; i++)
        {
            var blaze = game.Blazes[i];
            float start = blaze.Start / 60f + .15f * (i % 5);
            int body = game.Pier.Body(blaze.Piece);
            var pose = game.Pier.State(blaze.Piece) == StructurePieceState.Loose ? game.Pose(body, blend) : new(game.Pier.Pose(blaze.Piece).Position, game.Pier.Pose(blaze.Piece).Orientation);
            var place = pose.Position + Vector3.Transform(blaze.Offset, pose.Rotation) + new Vector3(0, .15f, 0);
            if (_flames.Count == i) _flames.Add(new(blaze.Size > 1.8f ? Flares[2] : blaze.Size > 1.2f ? Flares[1] : Flares[0], (uint)i + 40, place, start));
            var fire = _flames[i];
            fire.Position = place;
            // The wind bends flames a little and takes the smoke along.
            foreach (var layer in fire.Emitters) layer.Wind = wind * (layer.Effect.Heat.Max > 0 ? .12f : .35f);
            if (blaze.End != int.MaxValue && fire.Emitters[0].Stopped == null) fire.Stop(Max(blaze.End / 60f, start));
            fire.Advance(Max(seconds, start));
            fire.Draw(scene);
            if (fire.Light() is { } light) lights.Add(light);
        }
        // Burning oil sends up a black column from each store.
        for (int i = 0; i < Harbour.Stores.Length && game.Flame >= Harbour.Stores[i].X && game.Marks.Any(m => m.Kind == MarkKind.Blast); i++)
        {
            float start = (game.Struck + 48) / 60f + (Harbour.Stores[i].X - Harbour.Stores[0].X) / ProjectGame.RunSpeed + .5f;
            if (_smoke.Count == i) _smoke.Add(new(Smoke, (uint)i + 90, Harbour.Stores[i] + new Vector3(0, -1.5f, 0), start) { Wind = wind * .4f });
            _smoke[i].Advance(Max(seconds, start));
            _smoke[i].Draw(scene);
        }
        _impacts.Draw(scene);
    }

    // Lightning

    /// <summary>A bolt that glows now: its foot on the sea, the height of the cloud, how bright it is, and a number for its shape.</summary>
    private readonly record struct Bolt(Vector3 Foot, float Height, float Flash, int Seed, float Distance);

    /// <summary>Three fading pulses over 24 ticks, like the engine's own flashes.</summary>
    private static float Pulses(float age) => age is < 0 or >= WeatherTimeline.FlashTicks ? 0
        : Exp(-age / 1.5f) + (age >= 5 ? .7f * Exp(-(age - 5) / 2) : 0) + (age >= 11 ? .45f * Exp(-(age - 11) / 3) : 0);

    private static List<Bolt> Bolts(ProjectGame game, float tick, Vector3 eye)
    {
        var list = new List<Bolt>();
        if (game.Struck >= 0 && Pulses(tick - game.Struck) is > .004f and var near) list.Add(new(Harbour.CraneTop, 190, 2.4f * near, 1, Vector3.Distance(eye, Harbour.CraneTop)));
        for (long w = Math.Max(0, (long)tick / WeatherTimeline.StrikeWindow - 2); w <= (long)tick / WeatherTimeline.StrikeWindow; w++)
        {
            if (game.Weather.Strike(w) is not { } strike) continue;
            float pulse = Pulses(tick - strike.Tick);
            if (pulse <= .004f) continue;
            // Far strikes stand on the horizon. Their thunder still takes as long as their distance asks.
            var way = Vector3.Normalize(strike.Direction with { Y = 0 });
            float distance = Min(strike.Distance, 1000);
            list.Add(new(new Vector3(eye.X, 0, eye.Z) + way * distance, 170 + .2f * distance, 1.3f * strike.Strength * pulse, (int)w + 7, distance));
        }
        return list;
    }

    private static void DrawBolt(Scene scene, Bolt bolt, Vector3 eye, List<LocalLight> lights)
    {
        var bars = new List<Instance>();
        float width = Max(.07f, bolt.Distance * .0014f);
        int salt = 0;
        var top = bolt.Foot + new Vector3((Harbour.Chance(bolt.Seed, 1) - .5f) * .5f, 1, (Harbour.Chance(bolt.Seed, 2) - .5f) * .5f) * bolt.Height;
        Grow(top, bolt.Foot, 7, width, true);
        var glow = new Vector3(11, 13, 18) * Min(bolt.Flash, 2) * (1 + bolt.Distance / 500);
        scene.Batches.Add(new(new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = Models.Glow(glow) }, [.. bars]) { Passes = RenderPass.Color });
        if (bolt.Distance < 150) lights.Add(LocalLight.Point(bolt.Foot + new Vector3(0, 3, 0), new Vector3(.62f, .74f, 1) * (260 * bolt.Flash), 90, shadows: true) with { Scatter = .4f });

        // Break the line in two, push the middle aside and go on with both halves.
        void Grow(Vector3 a, Vector3 b, int depth, float wide, bool trunk)
        {
            if (depth == 0)
            {
                var along = b - a;
                float length = along.Length();
                var z = along / length;
                var x = Vector3.Normalize(Vector3.Cross(Vector3.Normalize(eye - a), z));
                var y = Vector3.Cross(z, x);
                bars.Add(new(new(x.X * wide, x.Y * wide, x.Z * wide, 0, y.X * wide, y.Y * wide, y.Z * wide, 0, along.X * 1.06f, along.Y * 1.06f, along.Z * 1.06f, 0,
                    (a.X + b.X) / 2, (a.Y + b.Y) / 2, (a.Z + b.Z) / 2, 1), Vector4.One));
                return;
            }
            float reach = Vector3.Distance(a, b) * .19f;
            Vector3 Off() => new(Harbour.Chance(bolt.Seed * 31 + 5, ++salt) - .5f, (Harbour.Chance(bolt.Seed * 31 + 6, salt) - .5f) * .5f, Harbour.Chance(bolt.Seed * 31 + 7, salt) - .5f);
            var middle = (a + b) / 2 + Off() * (2 * reach);
            Grow(a, middle, depth - 1, wide, trunk);
            Grow(middle, b, depth - 1, wide, trunk);
            if (trunk && depth is >= 2 and <= 5 && Harbour.Chance(bolt.Seed * 17 + depth, salt) > .45f)
                Grow(middle, middle + (b - a) * .55f + Off() * (3.4f * reach), Math.Max(depth - 2, 1), wide * .45f, false);
        }
    }
}
