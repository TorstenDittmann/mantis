using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the crossing: chooses the camera, lights the ship, and puts sea, sky, cargo and effects into one scene.</summary>
internal sealed class View
{
    private readonly Ocean _ocean = new(Models.Assets);
    private readonly Mesh[] _ship = Models.Part("ship", "ship", ("hull", Models.Shader("hull", 0, .5f)));
    private readonly Mesh[] _lashing = Models.Part("ship", "lashing"), _cabins = [.. Models.Part("ship", "cabins").Select(m => Models.With(m, Models.Shader("glow")))], _antenna = Models.Part("ship", "antenna");
    /// <summary>Five kinds of long containers, one that is open at both ends, a short one and a tank in its frame.</summary>
    private readonly Mesh[][] _boxes = [.. new[] { "container-0", "container-1", "container-2", "container-3", "container-4", "through", "short", "tank" }.Select(name => Models.Part("cargo", name, ("container", Models.Shader("container"))))];
    private readonly Mesh[] _set = Models.Part("way", "set"), _posts = [.. Models.Part("way", "lamps").Select(m => Models.With(m, Models.Shader("glow")))], _bottle = Models.Part("way", "bottle"), _case = Models.Part("way", "case");
    /// <summary>Containers cast the shadow of a plain box, a little smaller, so that their ribs stay lit.</summary>
    private readonly Mesh _shade = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, 1) };
    private readonly Bridge _bridge = new();
    private readonly Surroundings _around = new();
    private readonly Effects _effects = new();
    private readonly Overlay _overlay = new();
    private readonly Below _below = new();
    private readonly Hands _hands = new();
    private readonly Flight _flight = new();
    private readonly Mesh _eyes = Models.Quad(Models.Assets.Surface("glass").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1),
        new() { Blend = MaterialBlend.Premultiplied, DepthWrite = false, Cull = MaterialCull.None, Fog = false, Order = 9 }).With("foam", Ocean.Foam));
    private readonly Mesh _air = Models.Quad(Models.Assets.Surface("air").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1),
        new() { Blend = MaterialBlend.Premultiplied, DepthWrite = false, Cull = MaterialCull.None, Fog = false, Order = 4 }).With("billows", Ocean.Billows));
    private readonly Dictionary<Mood, EnvironmentMap> _light = [];
    public CameraPose Camera { get; private set; }

    private static readonly Vector3[] Paints = [new(.30f, .035f, .022f), new(.025f, .07f, .19f), new(.32f, .12f, .02f), new(.045f, .13f, .085f), new(.34f, .33f, .30f), new(.09f, .10f, .11f), new(.16f, .05f, .03f), new(.05f, .16f, .20f)];

    /// <summary>The light of each place on the way. A gap opens in the clouds before the helicopter comes, and over the island it is dawn.</summary>
    private static readonly (float Place, Mood Mood)[] Moods =
    [
        (0, new(new(.030f, .040f, .050f), -.12f, 1.12f, .5f, 1, 1)), (1, new(new(.018f, .034f, .046f), -.10f, 1.12f, .5f, 1, 1)), (2, new(new(.014f, .020f, .026f), -.05f, 1.2f, .65f, 1, 1)),
        (3, new(new(.026f, .024f, .024f), 0, 1.15f, .55f, .8f, 1)), (5, new(new(.014f, .032f, .030f), .05f, 1.15f, .5f, 1, 1)), (6, new(new(.030f, .034f, .036f), .08f, 1.12f, .5f, .9f, .9f)),
        (6.6f, new(new(.110f, .070f, .044f), .10f, 1.02f, .32f, .35f, .7f)), (7, new(new(.26f, .135f, .055f), .12f, .98f, .16f, .12f, .5f))
    ];

    private static Mood MoodAt(float place)
    {
        for (int i = 1; i < Moods.Length; i++)
            if (place < Moods[i].Place) return Mood.Lerp(Moods[i - 1].Mood, Moods[i].Mood, Math.Clamp((place - Moods[i - 1].Place) / (Moods[i].Place - Moods[i - 1].Place), 0, 1));
        return Moods[^1].Mood;
    }

    /// <summary>The light of the nearest of a few steps along the way. A change between two is too small to see.</summary>
    private EnvironmentMap Light(float place)
    {
        var mood = MoodAt(Round(place * 5) / 5);
        if (!_light.TryGetValue(mood, out var map)) _light[mood] = map = mood.Bake();
        return map;
    }

    /// <summary>The hold is a dark steel box.</summary>
    private static readonly EnvironmentMap Dungeon = EnvironmentMap.Bake(8, 4, [.. Enumerable.Repeat(new Vector3(.0030f, .0022f, .0020f), 32)], size: 16, samples: 4);

    /// <summary>Works out the light of the whole way ahead of time.</summary>
    public void Prepare()
    {
        for (int i = 0; i <= 35; i++) Light(i / 5f);
    }

    public void Forget() => _effects.Forget();

    public Scene Draw(ProjectGame game, float blend, float aspect)
    {
        ref readonly var now = ref game.Now;
        // The ship jumps once, when the picture goes to the island.
        bool moved = Vector2.DistanceSquared(game.Before.Ship.Place, now.Ship.Place) > 2500;
        var pose = moved ? now.Ship.Pose : JointPose.Lerp(game.Before.Ship.Pose, now.Ship.Pose, blend);
        var at = Models.Place(pose);
        float clock = Max(0, now.Clock - 1 + blend), t = clock / 60;
        var sea = game.Waves with { Time = t };
        if (now.First.Height > 0) sea = sea with { First = now.First.After((blend - 1) / 60) };
        if (now.Second.Height > 0) sea = sea with { Second = now.Second.After((blend - 1) / 60) };
        bool film = Film(now), below = now.Walker.Area == Area.Hold && !film;
        var camera = Look(game, pose, at, t, blend, sea);
        // Keep the tool in view as the viewport narrows.
        if (!film && aspect < 1.35f)
            camera = camera with { FieldOfView = 2 * Atan(Tan(camera.FieldOfView / 2) * Min(1.45f, 1.35f / aspect)) };
        Camera = camera;
        var forward = Vector3.Normalize(camera.Target - camera.Eye);
        var lamps = new List<LocalLight>();
        var globals = _ocean.Globals;
        Hull(globals, at, now.Stage is Stage.Fallen or Stage.Fire);
        float splash = Splash(now, clock, out float age);
        Scene scene;
        if (below)
        {
            // Before the lightning there is light.
            float power = now.StruckAt > 0 ? now.Clock < now.StruckAt ? 1 : clock - now.StruckAt is < 26 and var dying ? .7f * Plan.Chance((int)(dying / 3), 5) : 0 : 1;
            scene = new Scene
            {
                ViewProjection = camera.ViewProjection(aspect, .12f, 200),
                Lighting = new(Identity, new(camera.Eye, sea.Time), new(0, 1, 0, 1), default, new(new(.045f, .020f, .018f), .010f)),
                SunLight = default, HazeAway = new(.045f, .020f, .018f), HazeGlow = default, Globals = globals,
                Environment = new EnvironmentLighting(Dungeon), AmbientOcclusion = new AmbientOcclusion(), Bloom = new Bloom(Threshold: 1.1f, Intensity: .5f), Temporal = new TemporalAntialiasing(),
                HdrExposure = 1.7f, Grading = new ColorGrading(Contrast: 1.08f), CameraShot = Shot(game)
            };
            _below.Append(scene, lamps, game, at, clock, blend, power);
            _hands.Append(scene, game, camera, at, blend, true, out var beam);
            Torch(lamps, camera, forward, beam, 20, .05f, .46f, true);
            Pane(scene, _eyes, camera, .128f, aspect, new(.10f, 0, splash, 0), new(.10f, .13f, .14f, 100 + age * 1.7f));
        }
        else scene = Outside(game, pose, at, camera, forward, sea, lamps, clock, blend, aspect, film, splash, age);
        scene.LocalLights = [.. lamps];
        scene.SortTransparent(camera.Eye);
        _overlay.Draw(scene, game, aspect, blend);
        return scene;
    }

    private Scene Outside(ProjectGame game, JointPose pose, Matrix4x4 at, in CameraPose camera, Vector3 forward, in SeaState sea, List<LocalLight> lamps, float clock, float blend, float aspect, bool film, float splash, float age)
    {
        ref readonly var now = ref game.Now;
        float t = clock / 60, place = float.Lerp(game.Before.Light, now.Light, blend);
        var mood = MoodAt(place);
        var bolts = Lightning.Now(game, clock, camera.Eye);
        float flash = bolts.Sum(b => b.Flash);
        var haze = Mood.Display(mood.Haze(forward));
        // The last wave goes over the captain's head.
        float under = now.Stage == Stage.Bow && now.CalmAt == 0 ? Sea.Smooth(-.1f, .5f, Sea.Height(new(camera.Eye.X, camera.Eye.Z), sea) - camera.Eye.Y) : 0;
        haze = Vector3.Lerp(haze, new(.018f, .075f, .080f), under);
        // A strike is the sun for a moment, so frames and containers throw hard shadows.
        var sun = Vector3.Normalize(new(Cos(mood.Gap), .22f, Sin(mood.Gap)));
        var glare = mood.Dawn * .16f;
        if (flash > .02f)
        {
            sun = Vector3.Normalize(bolts[0].Foot + new Vector3(0, 230, 0) - camera.Eye);
            if (sun.Y < .16f) sun = Vector3.Normalize(sun with { Y = .16f });
            glare = new Vector3(.62f, .74f, 1) * Min(flash * 1.9f, 4);
        }
        var scene = new Scene
        {
            ViewProjection = camera.ViewProjection(aspect, .12f, 14000),
            Lighting = new(Identity, new(camera.Eye, sea.Time), new(sun, 1), default, new(haze, float.Lerp(float.Lerp(.00020f, .00085f, mood.Thick), .30f, under))),
            SunLight = glare, HazeAway = haze, HazeGlow = default,
            SunShadows = new SunShadows { Distance = 260, Cascades = 3, CasterReach = 60 },
            Environment = new EnvironmentLighting(Light(place)),
            AmbientOcclusion = new AmbientOcclusion(),
            Bloom = new Bloom(Threshold: 1.15f, Intensity: .4f),
            Temporal = new TemporalAntialiasing(),
            HdrExposure = 1.6f,
            Grading = new ColorGrading(Contrast: 1.08f),
            CameraShot = Shot(game),
        };
        bool inside = Inside(camera.Eye, pose), boxed = !film && now.Walker.OnDeck && now.Walker.Feet.X is > -22 and < -19.8f && now.Walker.Feet.Z is > -1.2f and < 10.6f;
        float wet = inside ? 0 : 1, falls = inside || boxed ? 0 : 1;
        scene.Weather = new Weather
        {
            Rain = .7f * mood.Rain, Streaks = falls * .5f * mood.Rain, Wetness = wet * .9f * mood.Rain, Puddles = wet * .12f * mood.Rain, Ripples = 0, Wind = new(-16 * mood.Wind, 3),
            Lightning = Min(flash * .20f, 1) * (inside ? .3f : 1), Shelters = []
        };
        var globals = _ocean.Globals;
        globals["dawn"] = new(mood.Dawn, mood.Gap);
        globals["mood"] = new(mood.Dark, mood.Thick, mood.Rain, mood.Wind);
        globals["bolt"] = bolts.Count > 0 ? bolts[0].Cloud : default;
        globals["bolt2"] = bolts.Count > 1 ? bolts[1].Cloud : default;
        float grid = now.Power ? Grid(now, clock) : 0;
        // The searchlight stands on the roof. It turns with the ship and takes up part of her pitching, but it always shines over the containers.
        float bow = float.Lerp(game.Before.Ship.BowUp, now.Ship.BowUp, blend), dip = Max(-.088f + .35f * bow, bow - .012f);
        float aim = game.Before.Ship.Heading + Sea.Wrap(now.Ship.Heading - game.Before.Ship.Heading) * blend + float.Lerp(game.Before.Unrest.Beam, now.Unrest.Beam, blend);
        Vector3 beam = Vector3.Transform(new Vector3(-63.2f, 33.6f, 3.2f), at), beamway = Vector3.Normalize(new(Cos(aim), dip, Sin(aim)));
        float search = 1.7f * grid;
        globals["search"] = new(beam, search);
        globals["searchway"] = new(beamway, .9985f);
        globals["fire"] = Effects.Blaze(game, t, blend);
        globals["flood"] = new((now.Stage == Stage.Home ? .055f : .040f) * grid, now.Power || film ? 0 : .42f, 0, 0);
        if (!now.Power) globals["searchway"] = new(forward, 1);
        float over = now.RailAt > 0 ? (clock - now.RailAt) / 60 : 99;
        bool hatch = now.Stage == Stage.Open;
        var wash = hatch ? new Vector4(now.Walker.Feet.X, 1, over, 1)
            : new(now.Walker.Feet.X, now.Walker.Feet.Z < 0 ? -1 : 1, over is > .75f and < 10 ? 1.05f * Sea.Smooth(.75f, 1.15f, over) * Exp((.75f - over) / 2.1f) : 0, 0);
        globals["wash"] = wash;
        _ocean.Append(scene, camera.Eye, sea, game.Swash, blend);
        if (now.Walker.OnDeck && !film && (hatch ? over < 6 : now.Stage < Stage.Hold && now.Walker.Feet.Y < Plan.Hatch - 1 && wash.Z > .03f)) _ocean.OnDeck(scene, wash.X, wash.Y, hatch, at);
        DrawShip(scene, at, t, now.Power);
        DrawCargo(scene, game, at, blend);
        Lamps(lamps, game, at, t, grid);
        if (search > .01f) lamps.Add(LocalLight.Spot(beam, new Vector3(1, .97f, .90f) * (45000 * search), 900, beamway, .02f, .055f, shadows: false) with { Scatter = 0 });
        var way = moved(game) ? now.Ship.Way : Vector2.Normalize(Vector2.Lerp(game.Before.Ship.Way, now.Ship.Way, blend));
        _around.Append(scene, lamps, game, at, sea, camera.Eye, t, blend);
        _flight.Append(scene, lamps, game, at, way, clock);
        if (inside || now.IntroLeft > 0) Room(scene, lamps, game, at, mood, t, grid, blend);
        Vector3? nozzle = null;
        if (!film)
        {
            nozzle = _hands.Append(scene, game, camera, at, blend, now.Walker.OnDeck && (!now.Power || now.Stage == Stage.Fallen), out var torchBeam);
            if (now.Walker.OnDeck && !(now.Stage == Stage.Fire && now.Armed))
                Torch(lamps, camera, forward, torchBeam, now.Stage == Stage.Fallen ? 7 : now.Power ? 2.5f : 9, .02f, now.Power ? .60f : .46f, false);
        }
        _effects.Append(scene, lamps, game, at, camera.Eye, forward, inside, bolts, sea, t, blend, nozzle);
        Vector3 rain = new Vector3(-17 * mood.Wind, -9, 3) - new Vector3(now.Ship.Way.X, 0, now.Ship.Way.Y) * now.Ship.Ahead;
        Pane(scene, _air, camera, .3f, aspect, new(rain, inside || boxed ? .55f * mood.Rain : 0), new(.34f * grid, Min(flash, 2) * .10f, 0, 0));
        if (now.Walker.OnDeck && !film) Pane(scene, _eyes, camera, .128f, aspect, new(boxed ? .1f : .5f * mood.Rain, 0, splash, 0), new(.10f, .13f, .14f, 100 + age * 1.7f));
        return scene;

        static bool moved(ProjectGame game) => Vector2.DistanceSquared(game.Before.Ship.Place, game.Now.Ship.Place) > 2500;
    }

    /// <summary>The light of a torch falls off slowly, so that a wall close by does not turn white.</summary>
    private static void Torch(List<LocalLight> lamps, in CameraPose camera, Vector3 forward, Matrix4x4 beam, float power, float inner, float outer, bool shadows)
    {
        // Carry the beam with the right wrist through pitch and roll. A longer shadow near plane
        // gives the far wall of the hold enough depth precision to stay smooth in the spotlight.
        var lamp = Vector3.Transform(Vector3.UnitY * Tools.Lens, beam);
        var direction = Vector3.TransformNormal(Vector3.UnitY, beam);
        lamps.Add(LocalLight.Spot(lamp, new Vector3(1, .93f, .80f) * power, 38, direction, inner, outer, shadows: shadows)
            with { Scatter = .5f, Layers = 1, ShadowLayers = 1, Near = .26f, Falloff = 1.1f });
        // Light that comes back from the walls shows the hands.
        lamps.Add(LocalLight.Point(camera.Eye + forward * .17f, new Vector3(1, .92f, .82f) * .22f, 1.6f)
            with { Layers = 2, Scatter = 0, Specular = .35f });
    }

    private static bool Inside(Vector3 eye, JointPose pose)
    {
        var p = Vector3.Transform(eye - pose.Position, Quaternion.Conjugate(pose.Rotation));
        return p.X is > -75.5f and < -61.2f && p.Y is > 27.9f and < 31.2f && Abs(p.Z) < 16;
    }

    // Cameras

    /// <summary>Pictures from outside: the start, and the end from the moment that the case is on its way.</summary>
    public static bool Film(in Crossing now) => now.IntroLeft > 0 || now.Stage == Stage.Home;

    private static int Shot(ProjectGame game)
    {
        ref readonly var now = ref game.Now;
        if (now.IntroLeft > 0) return Crossing.Intro - now.IntroLeft < 165 ? 1 : 2;
        if (now.Stage == Stage.Home) return (now.Clock - now.HomeAt) switch { < Rescue.Leaves => 20, < Rescue.Island => 21, _ => 22 };
        return 10 + (int)now.Walker.Area;
    }

    public static CameraPose Look(ProjectGame game, JointPose pose, Matrix4x4 at, float t, float blend, in SeaState sea)
    {
        ref readonly var now = ref game.Now;
        var p = pose.Position;
        var way = Vector2.Normalize(Vector2.Lerp(game.Before.Ship.Way, now.Ship.Way, blend));
        Vector3 ahead = new(way.X, 0, way.Y), side = new(-way.Y, 0, way.X);
        var seas = sea;
        // Cameras outside stay above the water.
        Vector3 Dry(Vector3 e, float over = 3.5f) => e with { Y = Max(e.Y, Sea.Height(new(e.X, e.Z), seas) + over) };
        if (now.IntroLeft > 0)
        {
            float s = (Crossing.Intro - now.IntroLeft + blend) / 60;
            // The whole ship from the side, and then her bow when it falls into the next wave.
            if (s < 2.75f) return new(Dry(p + ahead * (74 - 9 * s) + side * (158 - 5 * s) + new Vector3(0, 27, 0), 9), p + ahead * 3 + new Vector3(0, 31, 0), .86f, .02f);
            return new(Dry(p with { Y = 0 } + ahead * (152 - 7 * (s - 2.75f)) + side * 70 + new Vector3(0, 25, 0), 7), p with { Y = 0 } + ahead * 58 + new Vector3(0, 12, 0), .86f, -.03f);
        }
        if (now.Stage == Stage.Home)
        {
            float clock = now.Clock - 1 + blend, s = (clock - now.HomeAt) / 60;
            var heli = Flight.At(now, clock, p, way);
            // The basket goes up from the bow.
            if (now.Clock - now.HomeAt < Rescue.Leaves)
            {
                var hook = Flight.Hook(now, clock, heli, at);
                var eye0 = Vector3.Transform(new Vector3(89.6f, Plan.Fore + 2.1f, 5.6f), at);
                return new(eye0, Vector3.Lerp(hook - new Vector3(0, 1.1f, 0), heli.At, .02f + .30f * Sea.Smooth(.8f, 4.5f, s)), 1.0f, .02f);
            }
            // The ship falls behind while the helicopter flies past.
            s -= Rescue.Leaves / 60f;
            if (now.Clock - now.HomeAt < Rescue.Island) return new(Dry(p + ahead * (146 + 3 * s) + side * (112 - 2 * s) + new Vector3(0, 29, 0), 9), p + ahead * 26 + new Vector3(0, 24 + 1.2f * s, 0), .86f, -.015f);
            s -= (Rescue.Island - Rescue.Leaves) / 60f;
            return new(new(4096 + 9 * s, 50 + .3f * s, -118 + 2 * s), new(4640, 20, 96), .74f, 0);
        }

        var walker = now.Walker;
        var before = game.Before.Walker;
        bool jumped = before.Area != walker.Area;
        var eye = jumped ? walker.Eye : Vector3.Lerp(before.Eye, walker.Eye, blend);
        float brace = jumped ? walker.Brace : float.Lerp(before.Brace, walker.Brace, blend);
        if (brace > 0)
        {
            var lean = jumped ? Hands.Lean(walker) : Vector3.Lerp(Hands.Lean(before), Hands.Lean(walker), blend);
            eye += (lean - Vector3.UnitY * .195f) * Sea.Smooth(0, 1, brace);
        }
        float yaw = walker.Yaw, pitch = walker.Pitch, stride = walker.Stride, down = walker.Down;
        if (!jumped)
        {
            yaw = before.Yaw + Sea.Wrap(walker.Yaw - before.Yaw) * blend;
            (pitch, stride, down) = (float.Lerp(before.Pitch, pitch, blend), float.Lerp(before.Stride, stride, blend), float.Lerp(before.Down, down, blend));
        }
        // Settle back to eye level when stopping to work a valve or brace on a rail.
        stride *= 4.1f;
        float gait = Sea.Smooth(0, 4.5f, float.Lerp(before.Speed.Length(), walker.Speed.Length(), blend));
        eye += new Vector3(-Sin(yaw) * .014f * Sin(stride), .02f * Sin(stride * 2), Cos(yaw) * .014f * Sin(stride)) * gait;
        eye += Vector3.Lerp(game.Before.Unrest.Sway, now.Unrest.Sway, blend);
        float shake = float.Lerp(game.Before.Shake, now.Shake, blend);
        shake *= shake * .72f;
        yaw += shake * .035f * (Sin(t * 47) + .6f * Sin(t * 71 + 1));
        pitch += shake * .040f * (Sin(t * 53 + 2) + .6f * Sin(t * 83));
        Vector3 to = new(Cos(pitch) * Cos(yaw), Sin(pitch), Cos(pitch) * Sin(yaw));
        var forward = Vector3.TransformNormal(to, at);
        // Every pull at the wheel goes through the body.
        static float Pull(float door) => door < 1 ? .035f * Pow(Abs(Sin(door * 6 * PI)), 3) : 0;
        forward = Vector3.Normalize(forward - new Vector3(0, float.Lerp(Pull(game.Before.Door), Pull(now.Door), blend), 0));
        // The body takes up part of the roll.
        var up = Vector3.Normalize(Vector3.Lerp(Vector3.TransformNormal(Vector3.UnitY, at), Vector3.UnitY, .15f));
        var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
        float roll = Asin(Math.Clamp(Vector3.Dot(right, up), -1, 1)) + down * .22f + shake * .03f * Sin(t * 61);
        var place = Vector3.Transform(eye, at);
        return new(place, place + forward, 1.2f, roll);
    }

    // The ship

    /// <summary>The sea gives way to the hull, and only a wave higher than the deck runs over it. While no waves are called, the deck stays free of it.</summary>
    private static void Hull(MaterialGlobals globals, Matrix4x4 at, bool dry)
    {
        var top = Vector3.Transform(new Vector3(0, Plan.Deck, 0), at);
        Vector3 along = Vector3.TransformNormal(Vector3.UnitX, at), across = Vector3.TransformNormal(Vector3.UnitZ, at);
        var flat = Vector2.Normalize(new(along.X, along.Z));
        globals["hull"] = new(top.X, top.Z, flat.X, flat.Y);
        globals["hulltop"] = new(top.Y, along.Y / new Vector2(along.X, along.Z).Length(), across.Y / new Vector2(across.X, across.Z).Length(), dry ? 2 : 1);
    }

    private void DrawShip(Scene scene, Matrix4x4 at, float t, bool power)
    {
        Instance[] here = [new(at, Vector4.One)];
        foreach (var mesh in _ship) scene.Batches.Add(new(mesh, here));
        float light = power ? .55f : .004f;
        foreach (var mesh in _cabins) scene.Batches.Add(new(mesh, [new(at, new(light, light * .74f, light * .42f, 1))]));
        // The storm has taken the frames beside the empty hatches.
        Instance[] frames = [.. from gap in new[] { 0, 1, 2, 4, 5, 6, 7 } select new Instance(CreateTranslation(Plan.Bay(gap) - 7.1f, 0, 0) * at, Vector4.One)];
        foreach (var mesh in _lashing) scene.Batches.Add(new(mesh, frames));
        foreach (var mesh in _set) scene.Batches.Add(new(mesh, here));
        float glow = .75f + .25f * Sin(t * 5);
        foreach (var mesh in _posts) scene.Batches.Add(new(mesh, [new(at, new(5 * glow, 2.6f * glow, .55f * glow, 1))]));
        Instance[] turning = [new(CreateRotationY(t * 2.4f) * CreateTranslation(-67.1f, 38.6f, 0) * at, Vector4.One), new(CreateRotationY(-t * 3.1f + 1) * CreateTranslation(-67f, 36.3f, 0) * at, Vector4.One)];
        foreach (var mesh in _antenna) scene.Batches.Add(new(mesh, turning));
    }

    /// <summary>What the storm has thrown about on the hatches and the walk: where, how it lies, and which kind of container.</summary>
    private static readonly (Matrix4x4 At, int Kind, int Paint)[] Wreck = Thrown();

    private static (Matrix4x4, int, int)[] Thrown()
    {
        static Matrix4x4 Lies(float x, float y, float z, float yaw, float pitch = 0, float roll = 0) => CreateRotationX(roll) * CreateRotationZ(pitch) * CreateRotationY(yaw) * CreateTranslation(x, y, z);
        const float H = Plan.Hatch + .02f, Across = PI / 2;
        return
        [
            // Side by side across the third hatch. The way goes through the one that is open.
            (Lies(-20.9f, H, 4.65f, Across), 5, 2), (Lies(-23.55f, H, 5.6f, Across + .012f), 1, 1), (Lies(-26.15f, H, 5.2f, Across - .02f), 0, 5), (Lies(-18.25f, H, 5.7f, Across), 2, 3), (Lies(-15.6f, H, 5.3f, Across + .015f), 3, 0),
            (Lies(-22.4f, H + 2.62f, 4.9f, Across + .10f, .012f), 3, 4), (Lies(-25.4f, H + 2.62f, 4.4f, Across - .16f, 0, .03f), 2, 7), (Lies(-17.4f, H + 2.62f, 6.0f, Across - .12f, -.02f), 0, 1),
            (Lies(-20.6f, H + 5.5f, 2.6f, .62f, .13f, .06f), 1, 0), (Lies(-25.5f, H, -4.5f, Across + .07f), 6, 6),
            // Over the walk to starboard and beyond the hut to port.
            (CreateRotationY(Across) * CreateRotationX(.96f) * CreateRotationY(.12f) * CreateTranslation(-19.7f, 14.1f, 15.4f), 1, 0),
            (CreateRotationY(Across) * CreateRotationX(-.96f) * CreateRotationY(-.10f) * CreateTranslation(31.4f, 14.1f, -15.4f), 0, 3), (Lies(34.5f, Plan.Deck + .2f, -14.2f, .06f, .10f, .2f), 6, 7),
            // One hangs over the edge of the last hatch.
            (Lies(63.8f, H - .2f, -12.4f, .10f, .03f, -.42f), 2, 2), (Lies(80.2f, Plan.Fore, -8.3f, 1.1f, 0, .02f), 6, 0)
        ];
    }

    private void DrawCargo(Scene scene, ProjectGame game, Matrix4x4 at, float blend)
    {
        ref readonly var now = ref game.Now;
        var boxes = new List<Instance>[_boxes.Length];
        for (int i = 0; i < boxes.Length; i++) boxes[i] = [];
        var shades = new List<Instance>();
        var plain = CreateScale(Plan.BoxLength - .16f, Plan.BoxHeight - .12f, Plan.BoxWidth - .14f);
        var small = CreateScale(5.5f, Plan.BoxHeight - .12f, Plan.BoxWidth - .14f);
        var down = CreateTranslation(0, -Plan.BoxHeight / 2, 0);
        void Put(int id, int kind, Vector3 paint, Matrix4x4 m)
        {
            if (kind != 5) shades.Add(new((kind == 6 ? small : plain) * m, Vector4.One));
            if (kind == 7) foreach (float x in new[] { -3.04f, 3.04f }) boxes[kind].Add(new(down * CreateTranslation(x, 0, 0) * m, new(paint, 1)));
            else boxes[kind].Add(new(down * (Plan.Chance(id, 5) > .5f ? CreateRotationY(PI) * m : m), new(paint, 1)));
        }
        for (int i = 0; i < game.Cargo.Boxes.Length; i++)
        {
            ref readonly var box = ref game.Cargo.Boxes[i];
            if (box.Hold is Hold.None or Hold.Sunk) continue;
            var m = CreateFromQuaternion(box.Turn) * CreateTranslation(box.At);
            if (box.Hold != Hold.Afloat) m *= at;
            else m.M42 += game.Swash.Height(new(box.At.X, box.At.Z), blend);
            var (bay, row, _) = Cargo.Where(i);
            float shade = .8f + .4f * Plan.Chance(i, 4);
            if (Cargo.Tank(bay, row)) Put(i, 7, Plan.Chance(i, 1) > .4f ? new Vector3(.40f, .41f, .40f) * shade : new(.42f, .15f, .02f), m);
            else if (Cargo.Reefer(bay) || Plan.Chance(i, 2) < .10f) Put(i, 4, new Vector3(.46f, .47f, .46f) * shade, m);
            else Put(i, (int)(Plan.Chance(i, 3) * 4), Paints[(int)(Plan.Chance(i, 1) * 8)] * shade, m);
        }
        var lift = CreateTranslation(0, Plan.BoxHeight / 2, 0);
        for (int i = 0; i < Wreck.Length; i++) Put(900 + i, Wreck[i].Kind, Paints[Wreck[i].Paint], lift * Wreck[i].At * at);
        // The two that slide.
        bool loose = now.Stage >= Stage.Fallen;
        float a = loose ? float.Lerp(game.Before.SlideA.Z, now.SlideA.Z, blend) : 10, b = loose ? float.Lerp(game.Before.SlideB.Z, now.SlideB.Z, blend) : 9.5f;
        if (game.Before.Stage < Stage.Fallen) (a, b) = (10, 9.5f);
        Put(950, 6, new(.42f, .19f, .012f), lift * CreateTranslation(Route.FirstSlide, Plan.Hatch + .02f, a) * at);
        Put(951, 6, new(.30f, .035f, .022f), lift * CreateTranslation(Route.SecondSlide, Plan.Hatch + .02f, b) * at);
        for (int i = 0; i < boxes.Length; i++)
            if (boxes[i].Count > 0)
                foreach (var mesh in _boxes[i]) scene.Batches.Add(new(mesh, [.. boxes[i]]) { Passes = i == 5 ? RenderPass.Both : RenderPass.Color });
        scene.Batches.Add(new(_shade, [.. shades]) { Passes = RenderPass.Shadow });
        // The case waits on the bridge, and the extinguisher in its box.
        if (!now.Carrying && now.Stage == Stage.Bridge) foreach (var mesh in _case) scene.Batches.Add(new(mesh, [new(CreateRotationY(PI / 2 + .12f) * CreateTranslation(Route.Case) * at, Vector4.One)]));
        if (!now.Armed) foreach (var mesh in _bottle) scene.Batches.Add(new(mesh, [new(CreateRotationY(PI) * CreateTranslation(3.2f, Plan.Deck + .86f, -12.98f) * at, Vector4.One)]) { Passes = RenderPass.Color });
    }

    private static void Lamps(List<LocalLight> lamps, ProjectGame game, Matrix4x4 at, float t, float grid)
    {
        ref readonly var now = ref game.Now;
        Vector3 L(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), at);
        Vector3 Way(float x, float y, float z) => Vector3.TransformNormal(Vector3.Normalize(new(x, y, z)), at);
        if (now.Power)
        {
            foreach (float z in new[] { -10.5f, -4, 4, 10.5f })
                lamps.Add(LocalLight.Spot(L(-61.2f, 27.4f, z), new Vector3(1, .80f, .55f) * (420 * grid), 170, Way(1, -.16f, z * .008f), .3f, .62f, shadows: z is -4 or 4) with { Scatter = .5f });
            // The lamp at the foremast shows what the sea does to the bow.
            lamps.Add(LocalLight.Spot(L(86, 25.5f, 0), new Vector3(1, .93f, .82f) * (330 * grid), 60, Way(.35f, -1, 0), .5f, 1.2f, shadows: false) with { Scatter = .4f });
            // White light where the cargo has to stay cold, and yellow light everywhere else.
            for (int b = 0; b < 7; b++)
                foreach (float z in new[] { -13.4f, 13.4f })
                    lamps.Add(LocalLight.Point(L(Plan.Bay(b) + 5.2f, 12.1f, z), (Cargo.Reefer(b) ? new Vector3(.62f, .95f, 1) * 9 : new Vector3(1, .70f, .38f) * (b is 2 or 3 ? 2.5f : 5.5f)) * grid, Cargo.Reefer(b) ? 14 : 11) with { Scatter = .4f });
            foreach (float x in new[] { -58.8f, -49.4f, -38 }) lamps.Add(LocalLight.Point(L(x, 12.2f, 13.3f), new Vector3(.58f, .95f, 1) * (7 * grid), 12) with { Scatter = .4f });
            if (now.Stage is Stage.Cold or Stage.Fallen)
            {
                // Two floodlights on the fourth frame look aft over the hatches. One lamp still swings in the open container.
                foreach (float z in new[] { -7.5f, 7.5f }) lamps.Add(LocalLight.Spot(L(.4f, 20.6f, z), new Vector3(1, .86f, .62f) * (430 * grid), 46, Way(-1, -.72f, -z * .02f), .35f, .80f, shadows: true) with { Scatter = .7f });
                lamps.Add(LocalLight.Point(L(-20.9f + .22f * Sin(t * 1.3f), 14.75f, 3.2f + .3f * Sin(t * 1.1f + 1)), new Vector3(1, .66f, .30f) * (2.6f * (Plan.Chance((int)(t * 9), 6) > .12f ? 1 : .2f)), 9));
                lamps.Add(LocalLight.Point(L(-22.4f, 14.6f, 12.4f), new Vector3(1, .70f, .38f) * (5 * grid), 9));
            }
        }
        else
        {
            // Only the emergency lamps burn, and those on the posts.
            float beat = .55f + .45f * Sin(t * 5), glow = .75f + .25f * Sin(t * 5);
            for (int b = 0; b < 7; b += 2)
                foreach (float z in new[] { -13.4f, 13.4f }) lamps.Add(LocalLight.Point(L(Plan.Bay(b) + 5.2f, 12.1f, z), new Vector3(1, .07f, .03f) * (2.6f * beat), 9));
            foreach (var post in Route.Posts) lamps.Add(LocalLight.Point(L(post.X, post.Y + 2.3f, post.Z), new Vector3(1, .52f, .12f) * (6.5f * glow), 12) with { Scatter = .8f });
            lamps.Add(LocalLight.Point(L(45.8f, 15, 3), new Vector3(1, .60f, .25f) * 4, 8));
            // The lamp at the foremast has a battery.
            lamps.Add(LocalLight.Spot(L(86, 25.5f, 0), new Vector3(1, .80f, .55f) * 210, 46, Way(.05f, -1, 0), .4f, 1.1f, shadows: false) with { Scatter = .6f });
        }
    }

    private void Room(Scene scene, List<LocalLight> lamps, ProjectGame game, Matrix4x4 at, Mood mood, float t, float grid, float blend)
    {
        ref readonly var now = ref game.Now;
        Vector3 L(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), at);
        float power = now.Power ? grid : 0;
        void Red(float x, float z, float light, float range) => lamps.Add(LocalLight.Point(L(x, 30.7f, z), new Vector3(1, .12f, .05f) * light, range));
        float red = power > 0 ? 1.1f * power : .45f * (.6f + .4f * Sin(t * 5));
        Red(-64.4f, -3.6f, red, 6);
        Red(-64.4f, 3.6f, red, 6);
        Red(-68.3f, 0, red, 7);
        if (power > 0)
        {
            // The lamps swing, and the shadows with them.
            void Hanging(Vector3 hook, Vector3 down, float light)
            {
                var bulb = Vector3.Transform(hook + down * .53f, at);
                var way = Vector3.TransformNormal(down, at);
                lamps.Add(LocalLight.Spot(bulb, new Vector3(1, .60f, .27f) * (light * power), 9, way, .55f, 1.22f, shadows: true));
                lamps.Add(LocalLight.Point(bulb, new Vector3(1, .60f, .27f) * (.10f * light * power), 3.5f));
            }
            Hanging(Bridge.Lamp, Bridge.Down(game.Before.Unrest.Lamp, now.Unrest.Lamp, blend), 1.5f);
            Hanging(Bridge.Table, Bridge.Down(game.Before.Unrest.Table, now.Unrest.Table, blend), 2);
            // Small lamps along the wall show the floor and the way out.
            foreach (float z in new[] { -9.5f, 2.5f, 9.5f }) lamps.Add(LocalLight.Point(L(-67.6f, 30.2f, z), new Vector3(1, .66f, .36f) * (2.2f * power), 9));
            lamps.Add(LocalLight.Point(L(-63.4f, 29.5f, -1), new Vector3(.15f, 1, .5f) * .14f, 3));
            lamps.Add(LocalLight.Point(L(-63.4f, 29.5f, 1), new Vector3(.3f, .7f, 1) * .14f, 3));
        }
        // Signs of the doors to the deck.
        foreach (float z in new[] { -14.4f, 14.4f }) lamps.Add(LocalLight.Point(L(-68.5f, 30.55f, z), new Vector3(.15f, 1, .35f) * (now.Carrying ? 1.6f : .3f), 5));
        // The case has a small green lamp.
        if (!now.Carrying) lamps.Add(LocalLight.Point(L(-62.3f, 29.55f, 5.6f), new Vector3(1, .60f, .27f) * (.9f + .3f * Sin(t * 4)), 2.6f));
        var ship = now.Ship;
        var echoes = _around.Echoes(game, t);
        _bridge.Append(scene, at, new(ship.Ahead * 1.94f, ship.Rudder, now.Lever, ship.Engine, ship.Heel, ship.BowUp, 62 + 9 * Sin(t * .31f) + 5 * Sin(t * 1.3f), ship.Turning * 25,
            power, mood.Rain, Splash(now, t * 60, out float age), age, game.WallBearing, ship.Place, ship.Way, t), game.Before.Unrest, now.Unrest, blend, echoes);
    }

    /// <summary>How hard water hit the glass or the captain's eyes, and the seconds since.</summary>
    private static float Splash(in Crossing now, float clock, out float age)
    {
        age = Max(0, clock - now.SheetAt) / 60;
        return now.SheetAt > 0 && age < 5 ? now.SheetPower : 0;
    }

    /// <summary>A pane that covers the whole view, for a shader that draws what hangs in the air.</summary>
    private static void Pane(Scene scene, Mesh mesh, in CameraPose camera, float near, float aspect, Vector4 instance, Vector4 data)
    {
        var forward = Vector3.Normalize(camera.Target - camera.Eye);
        var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
        var up = Vector3.Cross(right, forward);
        // Square, and big enough for a view that leans to any side.
        float high = 2 * Tan(camera.FieldOfView / 2) * near * Sqrt(1 + aspect * aspect) * 1.04f, wide = high;
        var middle = camera.Eye + forward * near;
        var m = new Matrix4x4(right.X * wide, right.Y * wide, right.Z * wide, 0, up.X * high, up.Y * high, up.Z * high, 0, forward.X, forward.Y, forward.Z, 0, middle.X, middle.Y, middle.Z, 1);
        scene.Batches.Add(new(mesh, [new(m, instance)]) { Data = [data], Passes = RenderPass.Transparent });
    }

    /// <summary>The lamps of the ship. They flicker after a stroke close by and after a hard blow.</summary>
    private static float Grid(in Crossing now, float clock)
    {
        float low = 0;
        foreach (ref readonly var stroke in now.Sky[..])
        {
            float age = clock - stroke.At;
            if (stroke.Power > 0 && !stroke.Hidden && age is > 2 and < 60) low = Max(low, Sea.Smooth(900, 450, Vector2.Distance(stroke.Place, now.Ship.Place)) * Sea.Smooth(60, 20, age));
        }
        low = Max(low, Sea.Smooth(.45f, .9f, now.Shake));
        return 1 - low * .8f * Plan.Chance((int)(clock / 4), 71);
    }
}
