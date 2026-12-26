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
    private static readonly bool Still = (Studio.Stage != null || Studio.Eye != null) && Environment.GetEnvironmentVariable("OATH_STILL") != "0";

    private readonly ShaderMaterial _sky;
    private readonly ScreenEffect _film;
    // What steel mirrors, painted by Art/night/rooms.cs: the open night and the dawn, the hall when the sun is in it, and the last step between.
    private readonly EnvironmentMap _open, _day, _lit; private (int Step, EnvironmentMap Open, ReflectionProbe Hall) _morning;
    private readonly ReflectionProbe[] _rooms;
    private readonly Fires _fires;
    private readonly Effects _effects;
    private readonly Snowfall _snow;
    private readonly Mist _mist;
    private readonly Shade _shade = new();
    private readonly Storm _storm = new();
    private readonly Prints _prints = new();
    private WindField _wind = WindField.Steady(default, 0, 0);


    public Night()
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _sky = assets.Surface("night_sky").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Opaque, Fog = false, DepthWrite = false })
            .With("vapour", new TextureMap(Skies.Clouds(512), Anisotropy: 8)).With("lunar", new TextureMap(Skies.Moon(512), WrapS: 33071, WrapT: 33071, Anisotropy: 4));
        _fires = new(assets); _effects = new(assets); _snow = new(assets, Roofs); _mist = new(assets);
        _film = assets.Screen("night_film").CreateEffect();
        (_open, _day, _lit) = (assets.Environment("night_open"), assets.Environment("night_dawn"), assets.Environment("night_hall_dawn"));
        _rooms =
        [
            Room("crypt", new(VaultWest - 1, CryptFloor - 1, CryptNorth - 1), new(CryptEast + 1, CryptCeiling + .4f, StairSouth - 4), 1.2f), Room("chapel", new(-ChapelHalf - .6f, -.6f, ChapelNorth - .6f), new(ChapelHalf + .6f, ChapelTall + .6f, ChapelSouth + .5f), 1),
            Room("hall", new(-HallHalf - .6f, HallFloor - .6f, HallNorth - .6f), new(HallHalf + .6f, HallTall + 2.6f, HallSouth + .4f), 1), Room("gate", new(-GateHalf - .4f, -1, GateNorth - .5f), new(GateHalf + .4f, GateTall + .5f, GateSouth + .5f), 1.5f),
        ];
        ReflectionProbe Room(string name, Vector3 min, Vector3 max, float blend) => new(assets.Environment("night_" + name), (min + max) / 2, (max - min) / 2, blend);
    }

    // Roofs that keep the snow off.
    private static readonly WeatherShelter[] Roofs =
    [
        new(new(-13.5f, GateTall, GateNorth), new(13.5f, GateTop, GateSouth)),
        // The chapel's roof has a hole above the eastern half of its nave. The roof of the stairs behind it is one with its two northern pieces.
        new(new(-ChapelHalf - 1, ChapelTall - 1, AnteNorth), new(-1.2f, ChapelTall, ChapelSouth + 1)), new(new(7.4f, ChapelTall - 1, -27.4f), new(ChapelHalf + 1, ChapelTall, -20.4f)),
        new(new(-1.2f, ChapelTall - 1, AnteNorth), new(ChapelHalf + 1, ChapelTall, -27.4f)), new(new(-1.2f, ChapelTall - 1, -20.4f), new(ChapelHalf + 1, ChapelTall, ChapelSouth + 1)),
        new(new(-HallHalf - 1, HallTall - 1, HallNorth - 1), new(HallHalf + 1, HallTall, HallSouth + 1)),
        new(new(VaultWest - 1, CryptCeiling, CryptNorth - 6), new(CryptEast + 1, CryptCeiling + .8f, StairNorth)), new(new(TowerWest, TowerTop - 1, TowerNorth), new(TowerEast, TowerTop, TowerSouth)),
    ];

    // Everything the player sees while walking north is lit from behind. Past the gate the moonlight therefore comes in higher and from
    // the side, and in the great hall straight down the middle through the rose window. The light sinks to nothing where it turns, which
    // happens in the gate's passage and on the dark stairs, so no shadow is seen to jump.
    /// <summary>To the moon as the ward and the chapel see it, high in the north-east. It falls through the chapel's eastern windows onto the
    /// floor of its nave.</summary>
    public static readonly Vector3 ToSide = Vector3.Normalize(new(.57f, .70f, -.43f));
    /// <summary>To the moon as the great hall sees it, through the rose window. The hall's stone takes the color of the panes along this way.</summary>
    public static readonly Vector3 ToRose = Vector3.Normalize(new(.10f, .36f, -.93f));
    // Once the hall's doors stand open it turns before them, so that whoever comes near sees the light from the rose window at the end of the stairs.
    private static (Vector3 To, float Open) Key(Vector3 eye, World world)
    {
        const float gate = (GateNorth + GateSouth) / 2; bool wide = world.Facts.Contains("hall-open"); if (world.Staged?.Name == "doors") return (ToRose, 1); float stairs = wide ? ChapelNorth + 3.5f : (AnteNorth + ChapelNorth) / 2;
        bool low = eye.Y < GateTall + 1; float south = low ? gate : GateSouth + 8;
        var to = eye.Z > south ? ToMoon : eye.Z < stairs && MathF.Abs(eye.X) < HallHalf + 4 ? ToRose : ToSide;
        float dip = MathF.Min(low && MathF.Abs(eye.X) < GateHalf + 1 ? MathF.Abs(eye.Z - gate) / 4.5f : 1, MathF.Abs(eye.X) < (wide ? HallHalf + 4 : AnteHalf + 1) && eye.Y > -1 ? MathF.Abs(eye.Z - stairs) / 3.5f : 1);
        return (to, Skies.Smooth(.05f, 1, dip));
    }

    /// <summary>The layer of everybody who fights, for lights that shine on nothing else.</summary>
    public const int Fighters = 2;

    /// <summary>Whether a roof keeps the snow off this point.</summary>
    public static bool Sheltered(Vector3 at)
    {
        foreach (var roof in Roofs) if (at.X > roof.Min.X && at.X < roof.Max.X && at.Z > roof.Min.Z && at.Z < roof.Max.Z && at.Y < roof.Max.Y - .1f) return true;
        return false;
    }

    public void Reset() { _effects.Reset(); _snow.Reset(); _mist.Reset(); _shade.Reset(); _storm.Reset(); _prints.Reset(); }

    /// <summary>The wind that somebody who stands here feels in a tick.</summary>
    public static WindField Air(Vector3 feet, int tick) { var mood = Mood.At(feet + new Vector3(0, 1.6f, 0)); return WindField.Steady(mood.Wind, mood.Gusts, tick / 60.0); }

    /// <summary>Called after every tick with what happened in it.</summary>
    public void Tick(World world)
    {
        var at = world.Hero.Feet + new Vector3(0, 1.6f, 0); var mood = Mood.At(at); var wind = Air(world.Hero.Feet, world.Tick);
        _effects.Tick(world); _effects.Drift(world, wind, mood.Snow); _snow.Tick(wind.At(at)); _mist.Tick(world); _shade.Tick(world); _storm.Tick(world); _prints.Tick(world);
    }

    /// <summary>Called when everything solid is in the picture: flames, effects and the lamps, then the order of what one can see through.</summary>
    public void Finish(Scene scene, World world, in Sight sight)
    {
        var mood = Mood.At(sight.Eye); var holes = world.Level.Holes;
        _shade.Draw(scene, sight.Eye, sight.Blend); if (world.Hero.Feet.Z < HallSouth) _shade.Beam(sight.Lights, 2.4f * (1 - Skies.Smooth(0, .3f, world.Dawn.Up)));
        _effects.Bats(scene, sight); _effects.Ground(scene, sight); _mist.Draw(scene, world, sight, 1);
        _snow.Draw(scene, sight, _wind.At(sight.Eye), holes.Count > 0 && sight.Eye.Z < HallSouth ? .7f : mood.Snow, holes, Roofs); _snow.Dust(scene, sight, mood.Dust);
        _fires.Draw(scene, sight, _wind); _effects.Air(scene, sight, _wind); Accompany(sight, world, mood.Company);
        Edges(sight, world, mood.Edge * (1 - Skies.Smooth(.1f, .5f, world.Dawn.Up)));
        if (sight.Eye.Z < HallSouth + 14) Blind.Draw(scene);
        if (sight.Eye.Z < HallSouth + 14) Vault(sight.Lights, 1 - Skies.Smooth(0, .4f, world.Dawn.Up));
        Naveshine(sight, scene.SunLight * (1 - Skies.Smooth(0, .3f, world.Dawn.Up)));
        Belfry(sight, scene.SunLight);
        Snowlight(sight, scene.SunLight * (24 * (1 - Skies.Smooth(0, .3f, world.Dawn.Up))));
        scene.LocalLights = [.. sight.Lights];
        _storm.Draw(scene, sight);
        scene.SortTransparent(sight.Eye);
    }

    // The moon stands ahead of the knight for most of the way, so his back would be black. A weak wide light over the eye's left shoulder shows cloak and
    // steel. It reaches him and whoever fights him, and no wall. A cutscene gives it to the one it looks at.
    private static void Accompany(in Sight sight, World world, Vector3 light)
    {
        Fighter subject = world.Hero; if (world.Staged != null) { float best = -1; foreach (var f in world.Fighters) { var at = f.PlacementAt(sight.Blend).Translation + new Vector3(0, 1.4f, 0) - sight.Eye; float ahead = Vector3.Dot(Vector3.Normalize(at), sight.Forward) - .01f * at.Length(); if (ahead > best) (best, subject) = (ahead, f); } }
        var to = subject.PlacementAt(sight.Blend).Translation + new Vector3(0, 1.3f, 0); float far = Vector3.Distance(sight.Eye, to), near = 1 - Skies.Smooth(5, 9, far); if (near <= 0 || far < .4f) return;
        var left = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, sight.Forward) + new Vector3(0, 1e-4f, 0)); var from = sight.Eye + left * .9f + new Vector3(0, 1.0f, 0); var way = to - from; float length = way.Length();
        sight.Lights.Add(LocalLight.Spot(from, light * (near * length * length), length + 3, way / length, .16f, .62f) with { Layers = Fighters, Scatter = 0, Specular = .45f });
    }

    // Helmets, shoulders and blades catch a cold light from behind and above, seen from the eye. It leaves the ground dark. The nearest
    // foes have it, and in a cutscene everybody.
    private static void Edges(in Sight sight, World world, Vector3 light)
    {
        int left = 4;
        foreach (var fighter in world.Fighters)
        {
            if (!fighter.Alive || left == 0 || fighter == world.Hero && world.Staged == null) continue; var feet = fighter.PlacementAt(sight.Blend).Translation; float near = 1 - Skies.Smooth(12, 17, Vector3.Distance(feet, sight.Eye)), tall = fighter.Kind.Scale; if (near <= 0) continue; left--;
            var back = feet - sight.Eye; back.Y = 0; back = back.LengthSquared() > .01f ? Vector3.Normalize(back) : Vector3.UnitZ; var from = feet + back * (1.35f * tall) + new Vector3(0, 3.1f * tall, 0);
            // A broken guard exposes the warm lining of the armour. Let it catch the light
            // for the same interval as the brass mark, even on a foe without a lock.
            float open = fighter.Open ? 1 - Skies.Smooth(0, fighter.Kind.BrokenFor, fighter.Since - 1 + sight.Blend) : 0;
            var rim = light * Vector3.Lerp(Vector3.One, new(2.2f, 1.3f, .68f), open);
            var way = Vector3.Normalize(feet + new Vector3(0, 1.25f * tall, 0) - from); bool lord = Shade.Leads(fighter); sight.Lights.Add(LocalLight.Spot(from, rim * (near * tall * tall * (lord ? 1.7f : 1)), 3.3f * tall, way, .5f, .9f) with { Layers = Fighters, Scatter = 0 });
            if (!lord) continue;
            // The lord wears black, so the candles find his feathers and his gold from the other side.
            var side = Vector3.Cross(Vector3.UnitY, back); from = feet + back * 1.0f - side * 1.5f + new Vector3(0, .75f * tall, 0); way = Vector3.Normalize(feet + new Vector3(0, 1.75f * tall, 0) - from);
            sight.Lights.Add(LocalLight.Spot(from, new Vector3(3.6f, 1.6f, .55f) * (near * light.Z / 4.3f), 3.4f, way, .35f, .75f) with { Layers = Fighters, Scatter = 0 });
        }
    }

    // What the moon's picture on the hall's floor and the crowns of candles give back to the vault. Without it the ribs drown in the dark.
    private static void Vault(List<LocalLight> lights, float night)
    {
        var patch = RoseWindow - ToRose * ((RoseWindow.Y - HallFloor) / ToRose.Y); if (night > 0) lights.Add(LocalLight.Spot(patch, new Vector3(9, 8.8f, 11.5f) * night, 34, Vector3.Normalize(new(.08f, 1, -.05f)), .75f, 1.40f) with { Scatter = 0, Specular = 0 });
        foreach (float z in (ReadOnlySpan<float>)[-60, -76]) lights.Add(LocalLight.Point(new(0, HallFloor + 9.2f, z), new(5.6f, 2.6f, 1.0f), 17) with { Scatter = 0, Specular = 0 });
    }

    // The moonlight on the chapel's floor and western wall comes back to the piers, the galleries and the beams of the roof.
    private static void Naveshine(in Sight sight, Vector3 light)
    {
        float near = 1 - Skies.Smooth(0, 5, Vector3.Distance(sight.Eye, Vector3.Clamp(sight.Eye, new(-ChapelHalf, 0, ChapelNorth), new(ChapelHalf, ChapelTall, ChapelSouth)))); if (near <= 0) return;
        foreach (var (at, k) in (ReadOnlySpan<(Vector3, float)>)[(new(0, -4.5f, -20), 14), (new(0, -4.5f, -33), 14), (new(-15, 10.5f, -19), 13), (new(-15, 10.5f, -32), 13)]) sight.Lights.Add(LocalLight.Point(at, light * (near * k), 27) with { Scatter = 0, Specular = 0 });
    }

    // Moonlight falls past the bell, through the hole in its floor, onto the place where the ringer waits.
    private static void Belfry(in Sight sight, Vector3 light)
    {
        const float x = (TowerWest + TowerEast) / 2, z = (TowerNorth + TowerSouth) / 2; float near = 1 - Skies.Smooth(1, 6, Vector3.Distance(sight.Eye, Vector3.Clamp(sight.Eye, new(TowerWest, Walk, TowerNorth), new(TowerEast, TowerTop, TowerSouth)))); if (near <= 0) return;
        var from = new Vector3(x + .8f, TowerTop - 3, z - .6f); var way = Vector3.Normalize(new Vector3(x - .3f, Walk, z + .3f) - from);
        sight.Lights.Add(LocalLight.Spot(from, light * (near * 420), 24, way, .09f, .17f, true) with { Scatter = 1.1f });
        sight.Lights.Add(LocalLight.Point(new(x, Walk - 3.2f, z), light * (near * 15), 18) with { Scatter = 0, Specular = 0 });
    }

    // The ward's snow throws the moonlight back up at the walls, brightest at their feet. Its lamps lie deep below the ground, so nobody comes near one, and
    // what faces upward gets nothing from them.
    private static void Snowlight(in Sight sight, Vector3 light)
    {
        float near = 1 - Skies.Smooth(2, 14, Vector3.Distance(sight.Eye, Vector3.Clamp(sight.Eye, new(-WardHalf - 2, 0, WardNorth), new(WardHalf + 2, 16, GateNorth)))); if (near <= 0) return;
        foreach (var at in (ReadOnlySpan<Vector3>)[new(-13, -5.5f, 5), new(1, -5.5f, 3), new(-7, -5.5f, 19)]) sight.Lights.Add(LocalLight.Point(at, light * near, 26) with { Scatter = 0, Specular = 0 });
    }

    private static float Noise(float x) { float i = MathF.Floor(x), f = x - i; f = f * f * (3 - 2 * f); return Hash(i) + (Hash(i + 1) - Hash(i)) * f; static float Hash(float n) { float s = MathF.Sin(n * 127.1f) * 43758.547f; return s - MathF.Floor(s); } }

    private (int, EnvironmentMap, ReflectionProbe) Morning(float day, int step)
    {
        return (step, Skies.Between(_open, _day, day), _rooms[2] with { Map = Skies.Between(_rooms[2].Map, _lit, day) });
    }

    /// <summary>Called first: the light, the air and the sky at the eye.</summary>
    public void Light(Scene scene, World world, in Sight sight)
    {
        var mood = Mood.At(sight.Eye); float time = sight.Seconds; var (toKey, open) = Key(sight.Eye, world);
        scene.ClearColor = new(.004f, .006f, .012f, 1);
        // The sun takes over from the moon while its light is still nothing, so no shadow jumps.
        float up = float.Lerp(world.Dawn.Before, world.Dawn.Up, sight.Blend), day = Skies.Smooth(.06f, .7f, up);
        if (up > 0)
        {
            toKey = up < .06f ? toKey : Daybreak.ToSun(up); open = 1; var sun = Vector3.Lerp(new(3.4f, 1.25f, .38f), new(5.4f, 3.7f, 2.2f), Skies.Smooth(.2f, 1, up)); bool late = up > 1;
            // In the endings two people kneel in the sunlight, and the colors of the glass lie around them, so there is less of it.
            if (late) sun *= .5f;
            mood = mood with
            {
                Moon = up < .06f ? mood.Moon * (1 - up / .06f) : sun * Skies.Smooth(.06f, .34f, up), Exposure = float.Lerp(mood.Exposure, .30f, day), Air = Vector3.Lerp(mood.Air, new(.045f, .028f, .020f), day), Shafts = float.Lerp(mood.Shafts, late ? .52f : .30f, day),
                Fog = float.Lerp(mood.Fog, .026f, day), Red = mood.Red * (1 - day), Warmth = float.Lerp(mood.Warmth, .10f, day), Contrast = float.Lerp(mood.Contrast, 1.05f, day), Vignette = mood.Vignette * (1 - .4f * day),
            };
        }
        // Clouds pass before the moon.
        float veil = Noise(time * .055f) * .65f + Noise(time * .13f + 40) * .35f; if (up <= 0) mood = mood with { Moon = mood.Moon * (1.06f - .42f * Skies.Smooth(.48f, .80f, veil)) };
        scene.HdrExposure = mood.Exposure;
        // Lightning is seen through every window, and under a roof its light comes in the way that the moon's does.
        float flash = _storm.Flash(sight.Tick); if (Sheltered(sight.Eye)) mood = mood with { Moon = mood.Moon * (1 + 2 * flash) };
        scene.SunLight = mood.Moon * open; (scene.Globals ??= MantisProject.Finish.Shared())["panelight"] = new(open, flash, 0, 0);
        scene.Lighting = new(Lighting.DirectionalShadow(sight.Eye + sight.Forward * 14, toKey, 60), new(sight.Eye, time), new(toKey, 1), default, default);
        // The moon stands low and the castle tall, so casters reach far.
        // What the picture may cost is the player's choice. The light and what one can see through it stay the same.
        int detail = Studio.Detail ?? world.Settings.Detail; bool plain = detail <= 0, full = detail >= 2;
        scene.SunShadows = new SunShadows { Cascades = plain ? 3 : 4, Distance = plain ? 55 : 90, Resolution = plain ? 1024 : 2048, Softness = .035f, ContactLength = plain ? 0 : .3f, CasterReach = 130, ReuseTiles = true, SplitBlend = .82f };
        var hall = _rooms[2]; var around = _open;
        if (up > 0)
        {
            int step = (int)MathF.Round(day * 24); if (_morning.Step != step || _morning.Open == null) _morning = Morning(step / 24f, step);
            (around, hall) = (_morning.Open, _morning.Hall);
        }
        scene.Environment = new EnvironmentLighting(around, 0, mood.Fill);
        scene.ReflectionProbes.Clear(); scene.ReflectionProbes.AddRange([_rooms[0], _rooms[1], hall, _rooms[3]]);
        (scene.LocalShadowBudget, scene.LocalShadowSize) = plain ? (12, 128) : full ? (24, 512) : (18, 256);

        var wind = WindField.Steady(mood.Wind, mood.Gusts, time); scene.Wind = _wind = wind;
        var here = wind.At(sight.Eye);
        scene.Weather = new Weather { Wind = new(here.X, here.Z), SteadyWind = mood.Wind, Shelters = Roofs, DropColor = new(1.6f) };
        _prints.Draw(scene, world.Tick);
        scene.Atmosphere = new Atmosphere
        {
            Density = mood.Fog, Height = mood.Floor, Falloff = mood.Thin, Distance = mood.Reach, Ambient = mood.Air, SunIntensity = mood.Shafts, LocalLights = mood.Halos,
            Anisotropy = .62f, Albedo = new(.88f, .92f, .97f), HalfResolution = !Still, Steps = Still ? 64 : plain ? 16 : 0,
        };
        scene.AmbientOcclusion = new AmbientOcclusion(.8f, 1.5f, plain ? 6 : full ? 0 : 10) { HalfResolution = true };
        // Wet stone, polished tiles and black water mirror flames and windows.
        scene.Reflections = plain ? null : new ScreenReflections(.9f, 20, full ? 32 : 18, .4f, .62f) { VarySteps = true };
        float smear = MathF.Max(.42f * _effects.Jolt, world.Staged != null ? .4f : 0); scene.MotionBlur = plain || Still || smear <= 0 ? null : new MotionBlur(smear);
        scene.Bloom = new Bloom(1.05f, .42f, .74f, .55f);
        scene.Grading = new ColorGrading(mood.Warmth, 0, mood.Contrast, mood.Saturation) { Lift = new(.002f, .004f, .010f) };
        scene.Temporal = Still || world.Settings.Edges != 0 ? null : new TemporalAntialiasing(.9f) { ShareDepth = true };
        // Wounds close in from the rim, faster than the heart can calm down, and near death the color drains away.
        float low = 1 - Skies.Smooth(.12f, .42f, world.Hero.Health / world.Hero.HealthMost), beat = MathF.Pow(.5f + .5f * MathF.Sin(time * 7.2f), 3) * low;
        if (up > 0 && !world.Hero.Alive) low = 0;
        scene.Lens = new Lens { Screen = _film.With("look", new Vector4(.022f, mood.Vignette, 0, 0)).With("hurt", new Vector4(MathF.Min(1, (.5f + .4f * low) * _effects.Hurt + .34f * low + .20f * beat), .75f * low, .8f * _effects.Hurt + .5f * _effects.Shine, 0)), Time = time };

        var sky = _sky.With("moon", new Vector4(ToMoon, .0785f)).With("rise", new Vector4(Daybreak.ToSun(up), Skies.Smooth(0, .5f, up))).With("tide", new Vector4(mood.Red, mood.Cover, 1, 1));
        scene.Batches.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Sky, Shading = sky }, [new(Matrix4x4.CreateScale(100), Vector4.One)]) { Passes = RenderPass.Color, Id = "sky" });
    }
}
