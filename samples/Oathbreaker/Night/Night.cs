using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>Moon, sky, fog, weather, exposure and grade for the whole picture.</summary>
internal sealed class Night
{
    /// <summary>The picture is one frame taken for review, so nothing may rely on the frames before it.</summary>
    private static readonly bool Still = Studio.Stage != null || Studio.Eye != null;

    private readonly ShaderMaterial _sky;
    private readonly ScreenEffect _film;
    private readonly EnvironmentMap _open = Skies.Bake(Skies.Night);
    // The morning: its light outside and in the hall, made on the first step of the dawn, and the last step between night and day.
    private EnvironmentMap? _day, _lit; private (int Step, EnvironmentMap Open, ReflectionProbe Hall) _morning;
    private readonly ReflectionProbe[] _rooms;
    private readonly Fires _fires;
    private readonly Effects _effects;
    private readonly Snowfall _snow;
    private readonly Mist _mist;
    private readonly Shade _shade = new();
    private WindField _wind = WindField.Steady(default, 0, 0);

    public Night()
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _sky = assets.Surface("night_sky").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Opaque, Fog = false, DepthWrite = false })
            .With("vapour", new TextureMap(Skies.Clouds(512), Anisotropy: 8)).With("lunar", new TextureMap(Skies.Moon(512), WrapS: 33071, WrapT: 33071, Anisotropy: 4));
        _fires = new(assets); _effects = new(assets); _snow = new(assets, Roofs); _mist = new(assets);
        _film = assets.Screen("night_film").CreateEffect();
        Vector3 cold = new(.16f, .20f, .30f), ember = new(.060f, .030f, .012f);
        _rooms =
        [
            Room(new(VaultWest - 1, CryptFloor - 1, CryptNorth - 1), new(CryptEast + 1, CryptCeiling + .4f, StairSouth - 4), 1.2f, Skies.Room(new(.020f, .015f, .011f), new(.012f, .013f, .017f), (new(.6f, .5f, 1), .5f, cold * .5f))),
            Room(new(-ChapelHalf - .6f, -.6f, ChapelNorth - .6f), new(ChapelHalf + .6f, ChapelTall + .6f, ChapelSouth + .5f), 1,
                Skies.Room(new(.030f, .022f, .018f), new(.018f, .021f, .031f), (new(-1, .45f, -.3f), .45f, new(.22f, .16f, .34f)), (new(1, .5f, .1f), .4f, new(.10f, .13f, .22f)), (new(0, .4f, -1), .35f, new(.26f, .10f, .08f)))),
            Room(new(-HallHalf - .6f, HallFloor - .6f, HallNorth - .6f), new(HallHalf + .6f, HallTall + .6f, HallSouth + .4f), 1,
                Skies.Room(new(.030f, .021f, .017f), new(.017f, .018f, .026f), (new(0, .45f, -1), .32f, new(.62f, .62f, .80f)), (new(-1, .3f, 0), .4f, ember * 1.6f), (new(1, .3f, 0), .4f, ember * 1.6f))),
            Room(new(-GateHalf - .4f, -1, GateNorth - .5f), new(GateHalf + .4f, GateTall + .5f, GateSouth + .5f), 1.5f, Skies.Room(new(.022f, .024f, .034f), new(.009f, .010f, .015f), (new(0, .1f, 1), .5f, cold * .8f), (new(0, .1f, -1), .5f, cold))),
        ];
        static ReflectionProbe Room(Vector3 min, Vector3 max, float blend, Func<Vector3, Vector3> light) => new(Skies.Bake(light), (min + max) / 2, (max - min) / 2, blend);
    }

    // Roofs that keep the snow off.
    private static readonly WeatherShelter[] Roofs =
    [
        new(new(-13.5f, GateTall, GateNorth), new(13.5f, GateTop, GateSouth)), new(new(-ChapelHalf - 1, ChapelTall - 1, ChapelNorth), new(ChapelHalf + 1, ChapelTall, ChapelSouth + 1)),
        new(new(-AnteHalf - 1, 8, AnteNorth), new(AnteHalf + 1, 9, ChapelNorth)), new(new(-HallHalf - 1, HallTall - 1, HallNorth - 1), new(HallHalf + 1, HallTall, HallSouth + 1)),
        new(new(VaultWest - 1, CryptCeiling, CryptNorth - 6), new(CryptEast + 1, CryptCeiling + .8f, StairNorth)), new(new(TowerWest, TowerTop - 1, TowerNorth), new(TowerEast, TowerTop, TowerSouth)),
    ];

    // Everything the player sees while walking north is lit from behind. Past the gate the moonlight therefore comes in higher and from
    // the side, and in the great hall straight down the middle through the rose window. The light sinks to nothing where it turns, which
    // happens in the gate's passage and on the dark stairs, so no shadow is seen to jump.
    private static readonly Vector3 ToSide = Vector3.Normalize(new(.70f, .56f, -.45f)); internal static readonly Vector3 ToRose = Vector3.Normalize(new(.10f, .36f, -.93f));
    private static (Vector3 To, float Open) Key(Vector3 eye)
    {
        const float gate = (GateNorth + GateSouth) / 2, stairs = (AnteNorth + ChapelNorth) / 2;
        bool low = eye.Y < GateTall + 1; float south = low ? gate : GateSouth + 8;
        var to = eye.Z > south ? ToMoon : eye.Z < stairs && MathF.Abs(eye.X) < HallHalf + 4 ? ToRose : ToSide;
        float dip = MathF.Min(low && MathF.Abs(eye.X) < GateHalf + 1 ? MathF.Abs(eye.Z - gate) / 4.5f : 1, MathF.Abs(eye.X) < AnteHalf + 1 ? MathF.Abs(eye.Z - stairs) / 3.5f : 1);
        return (to, Skies.Smooth(.05f, 1, dip));
    }

    /// <summary>Whether a roof keeps the snow off this point.</summary>
    public static bool Sheltered(Vector3 at)
    {
        foreach (var roof in Roofs) if (at.X > roof.Min.X && at.X < roof.Max.X && at.Z > roof.Min.Z && at.Z < roof.Max.Z && at.Y < roof.Max.Y - .1f) return true;
        return false;
    }

    public void Reset() { _effects.Reset(); _snow.Reset(); _mist.Reset(); _shade.Reset(); }

    /// <summary>The wind that somebody who stands here feels in a tick.</summary>
    public static WindField Air(Vector3 feet, int tick) { var mood = Mood.At(feet + new Vector3(0, 1.6f, 0)); return WindField.Steady(mood.Wind, mood.Gusts, tick / 60.0); }

    /// <summary>Called after every tick with what happened in it.</summary>
    public void Tick(World world)
    {
        var at = world.Hero.Feet + new Vector3(0, 1.6f, 0); var mood = Mood.At(at); var wind = Air(world.Hero.Feet, world.Tick);
        _effects.Tick(world); _effects.Drift(world, wind, mood.Snow); _snow.Tick(wind.At(at)); _mist.Tick(world); _shade.Tick(world);
    }

    /// <summary>Called when everything solid is in the picture: flames, effects and the lamps, then the order of what one can see through.</summary>
    public void Finish(Scene scene, World world, in Sight sight)
    {
        var mood = Mood.At(sight.Eye); var holes = world.Level.Holes;
        _shade.Draw(scene, sight.Blend); if (world.Hero.Feet.Z < HallSouth) _shade.Beam(sight.Lights, 2.4f * (1 - Skies.Smooth(0, .3f, world.Dawn.Up)));
        _effects.Bats(scene, sight); _effects.Ground(scene, sight); _mist.Draw(scene, world, sight, 1);
        _snow.Draw(scene, sight, _wind.At(sight.Eye), holes.Count > 0 && sight.Eye.Z < HallSouth ? .7f : mood.Snow, holes, Roofs);
        _fires.Draw(scene, sight, _wind); _effects.Air(scene, sight, _wind); Accompany(sight, world, mood.Company);
        scene.LocalLights = [.. sight.Lights];
        scene.SortTransparent(sight.Eye);
    }

    // The moon stands ahead of him for most of the way, so his back would be black. A weak wide light over the eye's left shoulder shows cloak and
    // steel. It reaches him and whoever fights him, and hardly the walls. Far from him, as in a cutscene, there is none.
    private static void Accompany(in Sight sight, World world, Vector3 light)
    {
        var to = world.Hero.PlacementAt(sight.Blend).Translation + new Vector3(0, 1.3f, 0); float far = Vector3.Distance(sight.Eye, to), near = 1 - Skies.Smooth(5, 9, far); if (near <= 0 || far < .4f) return;
        var left = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, sight.Forward) + new Vector3(0, 1e-4f, 0)); var from = sight.Eye + left * .9f + new Vector3(0, 1.0f, 0); var way = to - from; float length = way.Length();
        sight.Lights.Add(LocalLight.Spot(from, light * (near * length * length), length + 5.5f, way / length, .16f, .62f) with { Scatter = 0, Specular = .45f });
    }

    private (int, EnvironmentMap, ReflectionProbe) Morning(float day, int step)
    {
        _day ??= Skies.Bake(Skies.Dawn); _lit ??= Skies.Bake(Skies.Room(new(.16f, .095f, .060f), new(.12f, .11f, .13f), (new(.1f, .45f, -1), .45f, new(2.2f, 1.15f, .55f)), (new(.1f, 1, -.3f), .5f, new(.55f, .50f, .55f))));
        return (step, Skies.Between(_open, _day, day), _rooms[2] with { Map = Skies.Between(_rooms[2].Map, _lit, day) });
    }

    /// <summary>Called first: the light, the air and the sky at the eye.</summary>
    public void Light(Scene scene, World world, in Sight sight)
    {
        var mood = Mood.At(sight.Eye); float time = sight.Seconds; var (toKey, open) = Key(sight.Eye);
        scene.ClearColor = new(.004f, .006f, .012f, 1);
        // The sun takes over from the moon while its light is still nothing, so no shadow jumps.
        float up = float.Lerp(world.Dawn.Before, world.Dawn.Up, sight.Blend), day = Skies.Smooth(.06f, .7f, up);
        if (up > 0)
        {
            toKey = up < .06f ? toKey : Daybreak.ToSun(up); open = 1; var sun = Vector3.Lerp(new(3.4f, 1.25f, .38f), new(5.4f, 3.7f, 2.2f), Skies.Smooth(.2f, 1, up));
            mood = mood with
            {
                Moon = up < .06f ? mood.Moon * (1 - up / .06f) : sun * Skies.Smooth(.06f, .34f, up), Exposure = float.Lerp(mood.Exposure, .30f, day), Air = Vector3.Lerp(mood.Air, new(.045f, .028f, .020f), day), Shafts = float.Lerp(mood.Shafts, .30f, day),
                Fog = float.Lerp(mood.Fog, .026f, day), Red = mood.Red * (1 - day), Warmth = float.Lerp(mood.Warmth, .10f, day), Contrast = float.Lerp(mood.Contrast, 1.05f, day), Vignette = mood.Vignette * (1 - .4f * day),
            };
        }
        scene.HdrExposure = mood.Exposure;
        scene.SunLight = mood.Moon * open;
        scene.Lighting = new(Lighting.DirectionalShadow(sight.Eye + sight.Forward * 14, toKey, 60), new(sight.Eye, time), new(toKey, 1), default, default);
        // The moon stands low and the castle tall, so casters reach far.
        scene.SunShadows = new SunShadows { Cascades = 4, Distance = 90, Resolution = 2048, Softness = .035f, ContactLength = .3f, CasterReach = 130, ReuseTiles = true, SplitBlend = .82f };
        var hall = _rooms[2]; var around = _open;
        if (up > 0)
        {
            int step = (int)MathF.Round(day * 24); if (_morning.Step != step || _morning.Open == null) _morning = Morning(step / 24f, step);
            (around, hall) = (_morning.Open, _morning.Hall);
        }
        scene.Environment = new EnvironmentLighting(around, 0, mood.Fill);
        scene.ReflectionProbes.Clear(); scene.ReflectionProbes.AddRange([_rooms[0], _rooms[1], hall, _rooms[3]]);
        scene.LocalShadowBudget = 36; scene.LocalShadowSize = 512;

        var wind = WindField.Steady(mood.Wind, mood.Gusts, time); scene.Wind = _wind = wind;
        var here = wind.At(sight.Eye);
        scene.Weather = new Weather { Wind = new(here.X, here.Z), SteadyWind = mood.Wind, Shelters = Roofs, DropColor = new(1.6f) };
        scene.Atmosphere = new Atmosphere
        {
            Density = mood.Fog, Height = mood.Floor, Falloff = mood.Thin, Distance = mood.Reach, Ambient = mood.Air, SunIntensity = mood.Shafts, LocalLights = mood.Halos,
            Anisotropy = .62f, Albedo = new(.88f, .92f, .97f), HalfResolution = !Still, Steps = Still ? 64 : 0,
        };
        scene.AmbientOcclusion = new AmbientOcclusion(.8f, 1.5f) { HalfResolution = true };
        scene.Bloom = new Bloom(1.05f, .42f, .74f, .55f);
        scene.Grading = new ColorGrading(mood.Warmth, 0, mood.Contrast, mood.Saturation) { Lift = new(.002f, .004f, .010f) };
        scene.Temporal = Still ? null : new TemporalAntialiasing(.9f) { ShareDepth = true };
        // Wounds close in from the rim, faster than the heart can calm down, and near death the color drains away.
        float low = 1 - Skies.Smooth(.12f, .42f, world.Hero.Health / world.Hero.HealthMost), beat = MathF.Pow(.5f + .5f * MathF.Sin(time * 7.2f), 3) * low;
        if (up > 0 && !world.Hero.Alive) low = 0;
        scene.Lens = new Lens { Screen = _film.With("look", new Vector4(.022f, mood.Vignette, 0, 0)).With("hurt", new Vector4(MathF.Min(1, (.5f + .4f * low) * _effects.Hurt + .34f * low + .20f * beat), .75f * low, .8f * _effects.Hurt + .5f * _effects.Shine, 0)), Time = time };

        var sky = _sky.With("moon", new Vector4(ToMoon, .0785f)).With("rise", new Vector4(Daybreak.ToSun(up), Skies.Smooth(0, .5f, up))).With("tide", new Vector4(mood.Red, mood.Cover, 1, 1));
        scene.Batches.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Sky, Shading = sky }, [new(Matrix4x4.CreateScale(100), Vector4.One)]) { Passes = RenderPass.Color, Id = "sky" });
    }
}
