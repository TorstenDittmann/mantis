using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Light, air, weather and the finish of the picture. It follows <see cref="World.Air"/>, and <see cref="Palette"/> says how each chapter looks.</summary>
internal sealed class Heaven
{
    /// <summary>The picture is one frame taken for review, so nothing may rely on the frames before it.</summary>
    internal static readonly bool Still = (Studio.Stage != null || Studio.Eye != null) && Environment.GetEnvironmentVariable("MAD_STILL") != "0";
    /// <summary>What the picture needs. A game that only counts ticks never makes it.</summary>
    private sealed class Kit
    {
        /// <summary>Values that every surface function of the game can read, see Art/recipes/sky.json.</summary>
        public readonly MaterialGlobals Shared = Stock.Core.CreateGlobals(); public readonly ScreenEffect Film = Stock.Core.Screen("sky_film").CreateEffect(); public readonly Mesh Box = Geometry.Cube; public readonly Flurry Flurry = new(); public readonly Drifts Drifts = new(); public readonly Cover Cover; public readonly Banners Banners = new();
        public readonly ShaderMaterial Dome = Stock.Core.Surface("sky_dome").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Opaque, Fog = false, DepthWrite = false }).With("vapour", new TextureMap(Weave.Clouds(512), Anisotropy: 8));
        public Kit(Tracks tracks) { Cover = new(Drifts, tracks); Shared.SetTexture("crust", new TextureMap(Weave.Crust(512), Anisotropy: 8)); Shared.SetTexture("tread", tracks.Map); }
    }
    private float _focus = 12, _looked;
    private Kit Tools => field ??= new(Tracks);
    public Tracks Tracks { get; } = new();
    private Mist Mist { get; } = new();
    private Breath Breath { get; } = new();

    // How far the wind has carried the air since the chapter began. It adds up tick by tick, so a gust moves snow without a jump.
    private Vector3 _gone, _before; private Level? _level; private Vector3 _wind; private float _lee;
    // The light that skies throw on things takes a few milliseconds to work out, so it follows in steps on another thread.
    private (int, int, int, int) _state = (-1, 0, 0, 0); private EnvironmentMap? _around; private Task<EnvironmentMap>? _next; private (int, int, int, int) _wanted;

    /// <summary>The snow that only lies close to the eye, wherever this ground has any. See <see cref="Place.Every"/>.</summary>
    public void Every(Scene scene, World world) { Tools.Flurry.Every(scene); if (world.Level.Ground != null) Drifts.Every(scene); if (world.Level.Ground is { CellSize: <= 4 } && world.Air.Deep <= .6f) Tools.Cover.Every(scene); if (world.Air.Deep < .1f) Tools.Banners.Every(scene, world); }
    /// <summary>After every tick: wind, and what was pressed into the snow.</summary>
    /// <param name="reading">Somebody looks into the notebook: only the wind goes on.</param>
    public void Tick(World world, bool reading = false)
    {
        if (_level != world.Level) { _level = world.Level; Tracks.Clear(); }
        // Behind a wall the snow flies slower.
        if (world.Tick % 10 == 0) _lee += ((world.Level.Room(world.Hero.Eye) == null ? Gale.Lee(world, world.Hero.Feet) : 0) - _lee) * .25f;
        float gust = Gale.Gust(world, world.Hero.Eye) * (1 - .8f * _lee); _wind = new(world.Air.Wind.X * gust, 0, world.Air.Wind.Y * gust); _before = _gone; _gone += new Vector3(_wind.X, 1.15f, _wind.Z) * World.Dt; if (reading) return; int steps = Tracks.Steps; Tracks.Tick(world); if (Tracks.Steps != steps && Tracks.Boots.Count > 0) { var (print, _) = Tracks.Boots[^1]; var toe = Vector2.Normalize(print.B - print.A); if (world.Level.Ground is { } land && Trail.Holds(world, new(print.B.X, land.Height(print.B.X, print.B.Y), print.B.Y))) Breath.Dust(world, new(print.B.X, land.Height(print.B.X, print.B.Y) + .06f, print.B.Y), new Vector3(toe.X, 0, toe.Y) * (.5f + .2f * world.Hero.Speed), .30f + .10f * MathF.Min(5, world.Hero.Speed)); } Mist.Tick(world); Breath.Tick(world, _wind);
    }

    private EnvironmentMap Around(in Air air)
    {
        var state = ((int)MathF.Round(Math.Clamp(air.SunHeight, 0, 60)), (int)MathF.Round(air.Cloud * 10), (int)MathF.Round(air.Snow * 10), (int)MathF.Round(air.Lid * 10) + 11 * (int)MathF.Round(air.Thin * 10)); if (_around != null && state == _state) return _around;
        if (_around == null || Still) { (_state, _next) = (state, null); return _around = Make(state); }
        if (_next is { IsCompleted: true }) { (_around, _state, _next) = (_next.Result, _wanted, null); if (state == _state) return _around; }
        if (_next == null) { _wanted = state; if (OperatingSystem.IsBrowser()) (_around, _state) = (Make(state), state); else _next = Task.Run(() => Make(state)); }
        return _around;
        static EnvironmentMap Make((int Height, int Cloud, int Snow, int Lid) s) => Firmament.At(new Air { SunHeight = s.Height, Cloud = s.Cloud / 10f, Snow = s.Snow / 10f, Lid = s.Lid % 11 / 10f, Thin = s.Lid / 11 / 10f }).Bake();
    }

    /// <summary>Before anything is drawn: the sun, the sky, the fog.</summary>
    public void Light(Scene scene, World world, in Sight sight)
    {
        Cover.Follow(sight.Eye, sight.Seconds);
        var air = world.Air; var script = Palette.Of(world.Chapter.Number); var sky = Firmament.At(air); var toSun = Firmament.ToSun(air); float deep = air.Deep, dark = air.Dark * (1 - deep), day = (1 - deep) * (1 - deep) * MathF.Pow(2, -2.05f * dark); float seconds = MathF.Max(0, world.Tick + world.Idle - 1 + sight.Blend) / 60;
        // When the sun goes under it is gone from the ground first. The towers keep it for a while, see Art/city/wall.glsl.
        float sunk = Range.Smooth(0, .12f, air.Dusk) * (1 - deep), over = Range.Smooth(.45f, 1, air.Dusk) * (1 - deep); var last = sky.Sun * day * new Vector3(1.35f, .66f, .42f) * (2.2f * sunk * (1 - Range.Smooth(.93f, 1, air.Dusk)));
        if (sunk > 0) sky = sky with { Sun = sky.Sun * (1 - sunk), Glow = sky.Glow * (1 - .80f * over), Horizon = Vector3.Lerp(sky.Horizon, sky.Horizon * new Vector3(.42f, .40f, .54f), over), Zenith = Vector3.Lerp(sky.Zenith, sky.Zenith * new Vector3(.32f, .37f, .46f), over) };
        // At night a squall takes the last light with it, and only what burns is left.
        day *= 1 - .52f * MathF.Min(1, dark * 1.4f) * Gale.Within(world, seconds, sight.Eye); float gust = Gale.Gust(world, seconds, sight.Eye); int detail = world.Settings.Detail;
        var gone = Vector3.Lerp(_before, _gone, sight.Blend);

        // Exposure follows flat snow most of the way, as an eye does, so a storm stays darker than a clear noon. In the deep it opens for the torch.
        var flat = sky.Ground / .82f; float bright = Vector3.Dot(flat, new(.2126f, .7152f, .0722f)), stops = MathF.Log2(.74f / bright) * .78f; stops = float.Lerp(stops, .15f, deep) + script.Stops - (.85f * air.Lid + .22f * air.Thin) * (1 - deep) - 1.15f * Math.Clamp((air.Snow - .15f) / .6f, 0, 1) * (1 - deep);
        // A storm at night is blue and dark, and the eye does not brighten it again.
        var chill = Vector3.Lerp(Vector3.One, new(.80f, .95f, 1.14f), dark); sky = sky with { Sun = sky.Sun * chill, Zenith = sky.Zenith * chill, Horizon = sky.Horizon * chill };
        // What is left of the day stands low in the sky, and gives every stone one light edge.
        scene.HdrExposure = stops; scene.SunLight = sky.Sun * day; var toLight = toSun; if (over > 0) { toLight = Vector3.Normalize(toSun with { Y = .38f }); scene.SunLight = sky.Horizon * new Vector3(1.5f, .85f, .95f) * (1.3f * day * over); }
        // The light follows the sun in steps nobody sees. Shadows of what stands still are kept in between, and a sun that moves in every tick would have them all drawn anew for every picture.
        toLight = Firmament.Stepped(toLight, world.Chapter.Number == 7 ? .08f : .02f);
        scene.ClearColor = new(sky.Horizon * day, 1);
        scene.Lighting = new(Lighting.DirectionalShadow(sight.Eye + sight.Forward * 14, toLight, 60), new(sight.Eye, sight.Seconds), new(toLight, 1), default, default);
        // No sun reaches the deep, and in a storm nobody sees a shadow beyond the snow in the air. Those casters were more than half of all triangles.
        float shows = Gale.Thick(air, 1) > .01f ? MathF.Floor(Math.Clamp(2.2f / Gale.Thick(air, .5f), 24, 160) / 4) * 4 : 160;
        // Without them every surface needs another shader, and building those takes seconds. So only chapters that stay below do without. Where one goes in and
        // out, the shadows stay and have nothing to draw.
        bool below = deep > .995f, stays = below && world.Chapter is { Air.Deep: > .995f, Number: not 10 }; if (below) shows = 2;
        scene.SunShadows = stays ? null : new SunShadows { Cascades = !below && shows < 60 ? 2 : detail == 0 || shows < 110 ? 3 : 4, Distance = MathF.Min(shows, detail == 0 ? 80 : 160), Resolution = detail == 0 ? 1024 : 2048, Softness = .015f, ContactLength = detail == 0 ? 0 : .35f, CasterReach = below ? 2 : shows < 60 ? 60 : 220, SplitBlend = .85f, ReuseTiles = true, LayeredDepth = false };
        scene.Environment = new EnvironmentLighting(Around(air), -MathF.Atan2(toSun.Z, toSun.X), MathF.Max(.004f, day));

        // Under a roof the snow stays outside. The eye goes through a door in a quarter of a second, and not from one picture to the next.
        float under = world.Level.Room(sight.Eye)?.Shelter ?? 0, step = sight.Seconds - _entered; _entered = sight.Seconds; _roof = Still || MathF.Abs(step) > .5f ? under : _roof + (under - _roof) * (1 - MathF.Exp(-Math.Clamp(step, 0, .1f) * 9)); Tools.Flurry.Open = 1 - .85f * Range.Smooth(.8f, .92f, _roof);
        float thick = Gale.Thick(air, gust) * Tools.Flurry.Open; var mean = Vector3.Lerp(sky.Horizon, sky.Zenith, .35f); bool storm = thick > .0015f, curtains = Flurry.Storm(world, sight.Eye); if (curtains) thick *= 1 - Flurry.Share;
        scene.Atmosphere = new Atmosphere
        {
            Density = thick, Height = sight.Eye.Y - 200, Falloff = storm || deep > .5f ? 0 : 1f / 1300, Distance = curtains ? Math.Clamp(.35f / thick, 6, 4000) : Math.Clamp((storm || deep > .5f ? 5 : 2.2f) / thick, 40, 22000), Albedo = new(.97f, .98f, 1), Anisotropy = .72f, HalfResolution = !Still, Steps = Still ? 160 : detail == 0 ? 12 : 0,
            Ambient = mean * (day * (storm ? 1.02f : .80f)) + new Vector3(.0005f, .0006f, .0007f) * deep, SunIntensity = day * (storm ? .5f : .30f) * (1 - .8f * air.Lid), LocalLights = deep > .5f ? .7f : curtains ? 7f : .35f,
        };

        // Mist that lies low: whatever is tall stands out of it. Lamps make rooms of light in it.
        if (air.Mist > .02f && deep < .5f && scene.Atmosphere is { } haze) scene.Atmosphere = haze with { Height = air.Low > 0 ? 0 : haze.Height, Falloff = air.Low > 0 ? MathF.Pow(400f / 6, air.Low) / 400 : haze.Falloff, LocalLights = MathF.Max(haze.LocalLights, 5 * air.Mist) };
        Smoke.Banks(scene, world, sight, gone);

        // For everybody's surface functions.
        var shared = Tools.Shared; scene.Globals = shared; float speed = Gale.Speed(air); var way = speed > .01f ? air.Wind / speed : new Vector2(1, 0);
        shared["sunward"] = new(toSun, sky.Open * (1 - deep)); shared["sunshine"] = new(sky.Sun * day, deep); shared["skylight"] = new(mean * day, Math.Clamp((-air.Cold - 2) / 30, 0, 1));
        shared["dusk"] = new(last, float.Lerp(-103, 260, air.Dusk)); shared["starlit"] = new(over, 0, 0, 0);
        shared["windborne"] = new(gone.X, air.Drift * (1 - deep), gone.Z, air.Snow * (1 - deep)); shared["breeze"] = new(way.X, way.Y, speed, gust); Tracks.Update(sight.Eye, sight.Blend == 1); shared["treadat"] = new(1 / Tracks.Span, 1, sight.Eye.X, sight.Eye.Z);

        if (deep < .999f)
        {
            var dome = Tools.Dome.With("zenith", new Vector4(sky.Zenith * day, air.Cloud)).With("horizon", new Vector4(sky.Horizon * day, sky.Open)).With("glow", new Vector4(sky.Glow * day, Math.Clamp((-air.Cold - 8) / 22, 0, 1) * (.35f + .65f * Math.Clamp(air.Drift * 2 + air.Snow * 9, 0, 1)))).With("below", new Vector4(sky.Ground * day, air.Lid));
            scene.Batches.Add(new(new Mesh(Tools.Box.Vertices, Tools.Box.Indices) { Surface = Surface.Sky, Shading = dome }, [new(Matrix4x4.CreateScale(100), Vector4.One)]) { Passes = RenderPass.Color, Id = "sky" });
        }
        scene.Grading = script.Grade; scene.Temporal = Still ? null : new TemporalAntialiasing(Kept(air)) { ShareDepth = true };
        scene.AmbientOcclusion = new AmbientOcclusion(.85f, 1.3f, detail == 0 ? 6 : 10) { HalfResolution = true }; scene.Bloom = new Bloom(1.25f, .32f, .74f, .5f);
        // The eye rests on what lies before it. Only close things throw the rest out of focus, as when one holds a page or looks into a face.
        // Whoever walks looks at the ground and follows it with the eyes, so it must not run into stripes before the boots. In the air it may.
        // The shutter is open equally long for every picture. On a slow machine, or in a film of one picture a second, the world would run together.
        if (detail > 0 && !Still) scene.MotionBlur = new MotionBlur((world.Role is Fly ? .32f : .12f) * Math.Clamp(World.Dt / Math.Max(1e-3f, sight.Seconds - _looked), .001f, 1));
        float wants = world.Level.Rigid.CastRay(sight.Eye + sight.Forward * .3f, sight.Eye + sight.Forward * 12, out var seen) ? .3f + seen.Fraction * 11.7f : 12; bool fresh = Still || MathF.Abs(sight.Seconds - _looked) > .5f; float passed = Math.Clamp(sight.Seconds - _looked, 0, .1f); _looked = sight.Seconds; _focus = fresh ? wants : _focus + (wants - _focus) * (1 - MathF.Exp(-passed * 7));
        // The eye adapts to what the lamp lights. A wall close by keeps its shapes, and the dark around it gets darker. By day the lamp gives way instead, or the whole tent would go dim.
        float glare = world.Hero.Lit && !Reading ? Glare(world, sight) * MathF.Pow(2, stops) : 0, calm = float.Lerp(.8f, .55f, MathF.Max(deep, dark)), narrow = glare > calm ? 1.05f * MathF.Log2(glare / calm) : 0; _narrow = fresh ? narrow : _narrow + (narrow - _narrow) * (1 - MathF.Exp(-passed * (narrow > _narrow ? 6 : 1.8f))); float spares = world.Hero.Lit && !Reading ? Spares(world, sight, MathF.Pow(2, stops)) : 1; _spares = fresh ? spares : _spares + (spares - _spares) * (1 - MathF.Exp(-passed * 9)); float gives = 1 - .7f * MathF.Max(deep, dark); _dim = MathF.Pow(2, -_narrow * gives) * float.Lerp(.24f, 1, MathF.Max(deep, MathF.Max(air.Snow * .5f, dark)));
        // Deep inside, Dark opens the pupils of somebody without a lamp, until he sees by what shines faintly by itself.
        scene.HdrExposure = stops - _narrow * (1 - gives) + 3.2f * air.Dark * deep * (1 - world.Hero.Limbs.Torch);
        if (detail > 0 && _focus < 3.2f) scene.DepthOfField = new DepthOfField(MathF.Max(.4f, _focus), _focus * .55f, .0055f * Math.Clamp((3.2f - _focus) / 1.8f, .02f, 1));
        float shelter = world.Level.Room(sight.Eye)?.Shelter ?? 0, cold = shared["skylight"].W * (1 - shelter) * (1 - deep);
        var body = Reading ? default : world.Needs.Eyes(sight.Blend);
        scene.Lens = new Lens { Screen = Tools.Film.With("look", new Vector4(.020f + .012f * deep, script.Edge, MathF.Max(cold * script.Frost * (.5f + .3f * air.Drift + .3f * air.Snow), 1.6f * body.X * body.X), 0)).With("body", body), Time = sight.Seconds };
    }

    // How much of the last pictures stays in this one. A flake is in one place for a single picture, so where much snow flies less of the past may stay,
    // and the flakes shine as much brighter as the past would dim them.
    private static float Kept(in Air air) => .9f - .32f * Math.Clamp((air.Snow * 1.5f + air.Drift * air.Drift * .5f) * (1 - air.Deep) - .1f, 0, 1);

    // How many tiles of drifts lie to every side.
    private static int Reach(World world) => world.Settings.Detail switch { 0 => 2, 1 => 4, _ => 5 };
    /// <summary>What the weather has done to a place before anybody came.</summary>
    public IEnumerable<float> Load(World world) => Tools.Drifts.Load(world, Reach(world));

    /// <summary>After everything is drawn: lamps, snow in the air, and the order of what one can see through.</summary>
    public void Finish(Scene scene, World world, in Sight sight)
    {
        // The places have said by now which windows burn.
        if (Windows != default) { var stars = Tools.Shared["starlit"]; Tools.Shared["starlit"] = new(stars.X, Windows.X, Windows.Y, Windows.Z); Windows = default; }
        var air = world.Air; float seconds = MathF.Max(0, world.Tick + world.Idle - 1 + sight.Blend) / 60, shelter = MathF.Max(air.Deep, world.Level.Room(sight.Eye)?.Shelter ?? 0);
        if (Reading) Reader(world, sight); else if (world.Hero.Lit) Torch(world, sight, _dim, _spares);
        Tools.Banners.Draw(scene, world, sight, air.Wind); Mist.Draw(scene, world, sight, Lamp(world, sight), Beam(world, sight), _dim); Breath.Draw(scene, world, sight, _wind * (1 - shelter), Lamp(world, sight), Beam(world, sight)); Tools.Drifts.Draw(scene, world, sight.Eye, Reach(world), Still); Tools.Cover.Draw(scene, world, sight, world.Settings.Detail);
        Glitter.Draw(scene, world, sight); Tools.Flurry.Stream(scene, world, sight, seconds); float share = detailShare(world.Settings.Detail);
        Tools.Flurry.Snow(scene, sight, _wind, Vector3.Lerp(_before, _gone, sight.Blend), Math.Clamp(air.Snow * 1.5f + air.Drift * air.Drift * .55f + .02f * (1 - air.Deep), 0, 1) * (1 - shelter) * share, 0, world.Role is Fly ? 1.4f : 0, Still ? 1 : MathF.Min(2.6f, .8f / (1 - Kept(air)))); Tools.Flurry.Dust(scene, sight, world.Hero.Lit ? .55f * MathF.Max(shelter, .3f) * share : 0, air.Deep);
        Smoke.Lamps(scene, world, sight); if (world.Air.Deep > .5f) Lamps.Few(world, sight, world.Settings.Detail == 0 ? 4 : 8); scene.LocalLights = [.. sight.Lights]; scene.LocalShadowBudget = world.Settings.Detail == 0 ? 8 : 16; scene.LocalShadowSize = world.Settings.Detail == 0 ? 256 : 512; scene.SortTransparent(sight.Eye);
        static float detailShare(int detail) => detail == 0 ? .5f : 1;
    }

    private static Vector3 Right(in Sight sight) => Vector3.Normalize(Vector3.Cross(sight.Forward, Vector3.UnitY));
    // The left hand holds the lamp, and it shines at what lies nine metres before the eyes.
    private static Vector3 Lamp(World world, in Sight sight) => world.Hero.Limbs.Beam(world, sight).At;
    private static Vector3 Beam(World world, in Sight sight) => Vector3.Normalize(Vector3.Lerp(world.Hero.Limbs.Beam(world, sight).Way, Vector3.Normalize(sight.Eye + sight.Forward * 9 - Right(sight) * (4.5f * world.Hero.Stoop) - Lamp(world, sight)), .8f));

    /// <summary>The notebook is open, so the torch hangs from a buttonhole and lights the page instead of the way.</summary>
    public bool Reading { get; set; }
    private static void Reader(World world, in Sight sight)
    {
        if (!world.Hero.Lit) return; float beat = 1 - .05f * MathF.Max(0, MathF.Sin(sight.Seconds * 23) * MathF.Sin(sight.Seconds * 3.1f)); var up = Vector3.Cross(Right(sight), sight.Forward); var from = sight.Eye - Right(sight) * .17f - up * .10f + sight.Forward * .10f;
        sight.Lights.Add(LocalLight.Spot(from, new Vector3(1, .87f, .70f) * (.24f * beat), 6, Vector3.Normalize(sight.Forward * .24f + Right(sight) * .17f + up * .08f), .25f, 1.25f) with { Scatter = .1f }); sight.Lights.Add(LocalLight.Point(sight.Eye + sight.Forward * .6f - up * .5f, new Vector3(1, .82f, .60f) * (.10f * beat), 7) with { Scatter = 0, Specular = 0 });
    }

    /// <summary>Lit windows in the stones of the city, for this picture: how bright, how many metres far, and which share of them. Whoever wants them says so in every picture.</summary>
    public static Vector3 Windows { get; set; }
    // How bright the lamp makes what lies before it, over the middle of the view, for a wall of middling grey.
    private float _narrow, _dim = 1, _roof, _entered;
    private static float Glare(World world, in Sight sight)
    {
        var from = Lamp(world, sight); var way = Beam(world, sight); var side = Right(sight); var up = Vector3.Cross(side, way); float sum = 0;
        for (int k = 0; k < 5; k++)
        {
            var ray = Vector3.Normalize(way + (k == 1 ? side : k == 2 ? -side : k == 3 ? up : k == 4 ? -up : Vector3.Zero) * .16f); bool wall = world.Level.Rigid.CastRay(from, from + ray * 30, out var hit); float reach = wall ? hit.Fraction * 30 : 30, aim = wall ? .35f + .65f * MathF.Abs(Vector3.Dot(hit.Normal, ray)) : 0;
            if (aim == 0) continue; float far = MathF.Max(.4f, reach); sum += (k == 0 ? 126 : 63) * aim * .3f / MathF.PI / MathF.Pow(far, 1.3f);
        }
        return sum / 5;
    }

    // Whoever stands in the beam takes its hot middle away, or a friend and a white bird would burn out at some metres. The rim still lights the room. 1 is all of it.
    private float _spares = 1;
    private static float Spares(World world, in Sight sight, float bright)
    {
        var from = Lamp(world, sight); var way = Beam(world, sight); float most = 0;
        foreach (var being in world.Beings) { var to = Vector3.Lerp(being.Feet, being.Head, .7f) - from; float along = Vector3.Dot(to, way), beside = (to - way * along).Length(); if (along is > .3f and < 14) most = MathF.Max(most, 26 / (.3f + MathF.Pow(along, 1.3f)) * Math.Clamp(1.7f - beside / (.5f + .33f * along), 0, 1)); float near = to.Length(); if (being is Person && along > -.1f && near < 2.4f) most = MathF.Max(most, 60 / (.4f + near * near) * Math.Clamp((2.4f - near) / 1.2f, 0, 1)); }
        return 1 / MathF.Max(1, most * bright / .45f);
    }

    // A beam with a hot middle and a wide weak rim. What it hits sends light back into the room, so that shapes beside the beam come out of the black.
    private void Torch(World world, in Sight sight, float dim, float spares)
    {
        var from = Lamp(world, sight); var full = Math.Clamp(world.Needs.Battery * 4, 0, 1); var colour = Vector3.Lerp(new(.55f, .28f, .10f), new(1, .80f, .56f), full);
        // An old battery lamp is never quite steady, and one that dies flickers.
        float beat = dim * (1 - .05f * MathF.Max(0, MathF.Sin(sight.Seconds * 23) * MathF.Sin(sight.Seconds * 3.1f))); beat *= (.2f + .8f * full) * (full < .5f && MathF.Sin(sight.Seconds * 31) + MathF.Sin(sight.Seconds * 47.3f) > .6f + 2 * full ? .35f : 1); var way = Beam(world, sight);
        // The torch falls off more slowly than light does, or it would burn the wall white that one stands close to, and its carvings would be gone.
        // On the fastest quality one lamp does the work of the two that cast shadows.
        if (world.Settings.Detail == 0) sight.Lights.Add(LocalLight.Spot(from, colour * (78 * beat * spares), 50, way, .01f, .46f, shadows: true) with { Falloff = 1.3f, Scatter = .8f, Specular = .4f });
        else { sight.Lights.Add(LocalLight.Spot(from, colour * (58 * beat * spares), 55, way, .01f, .33f, shadows: true) with { Falloff = 1.3f, Scatter = .6f, Specular = .4f }); sight.Lights.Add(LocalLight.Spot(from, colour * (58 * beat * MathF.Pow(spares, .95f)), 34, way, .01f, .62f, shadows: true) with { Falloff = 1.35f, Scatter = .25f, Specular = .4f }); }
        sight.Lights.Add(LocalLight.Spot(from, colour * new Vector3(1, .88f, .72f) * (9.5f * beat * MathF.Pow(spares, .6f)), 24, way, .05f, 1.25f) with { Falloff = 1, Scatter = .12f, Specular = .5f });
        Glimmer(world, sight, from, way, colour * beat);
        bool hits = world.Level.Rigid.CastRay(from, from + way * 30, out var hit); float near = hits ? hit.Fraction * 30 : 30;
        // A little of it falls back on the hands, and the eye that gets used to the wall must not lose them.
        float falls = float.Lerp(1.5f, 2.2f, Range.Smooth(5, 1.2f, near)) * beat / MathF.Pow(MathF.Max(.02f, dim), .6f);
        sight.Lights.Add(LocalLight.Point(sight.Eye + sight.Forward * .62f + new Vector3(0, .22f, 0), colour * (falls * (.42f + .6f / (1 + .35f * near * near))), 1.6f) with { Scatter = 0 }); sight.Lights.Add(LocalLight.Point(from + way * .05f + new Vector3(0, .05f, 0), colour * (falls * .06f), .5f) with { Scatter = 0 }); if (!hits) return; float far = hit.Fraction * 30; var at = hit.Point + hit.Normal * MathF.Min(1.6f, far * .5f);
        sight.Lights.Add(LocalLight.Point(at, colour * (beat * 4.5f * far * far / (2 + far * far) * MathF.Min(1, 60 / (far * far + 20))), 11) with { Scatter = 0, Specular = 0 });
    }

    // Stone that the lamp lights sends some of it back. Four more patches around the beam do so, or everything beside it would be black.
    private readonly float[] _patches = [4, 4, 4, 4]; private float _patched;
    private void Glimmer(World world, in Sight sight, Vector3 from, Vector3 way, Vector3 light)
    {
        float passed = Math.Clamp(sight.Seconds - _patched, 0, .1f), keep = Still ? 0 : MathF.Exp(-passed * 9); _patched = sight.Seconds; if (world.Air.Deep < .3f && (world.Level.Room(sight.Eye)?.Shelter ?? 0) < .5f) return;
        var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var up = Vector3.Cross(side, way);
        for (int k = 0; k < (world.Settings.Detail == 0 ? 2 : 4); k++)
        {
            var ray = Vector3.Normalize(way + (k == 0 ? side : k == 1 ? -side : k == 2 ? up : -up) * .55f); float far = world.Level.Rigid.CastRay(from, from + ray * 12, out var hit) ? hit.Fraction * 12 : 12; far = _patches[k] = far + (_patches[k] - far) * keep;
            if (far < 11.5f) sight.Lights.Add(LocalLight.Point(from + ray * (far * .62f), light * (.9f * far * far / (1.5f + far * far)), 9) with { Scatter = 0, Specular = .3f });
        }
    }
}
