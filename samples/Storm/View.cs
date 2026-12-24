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
    private readonly Mesh[][] _boxes = [.. Enumerable.Range(0, 5).Select(i => Models.Part("cargo", $"container-{i}", ("container", Models.Shader("container"))))];
    /// <summary>Containers cast the shadow of a plain box, a little smaller, so that their ribs stay lit.</summary>
    private readonly Mesh _shade = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, 1) };
    private readonly Bridge _bridge = new();
    private readonly Surroundings _around = new();
    private readonly Effects _effects = new();
    private readonly Overlay _overlay = new();
    private readonly Mesh _eyes = Models.Quad(Models.Assets.Surface("glass").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1),
        new() { Blend = MaterialBlend.Premultiplied, DepthWrite = false, Cull = MaterialCull.None, Fog = false, Order = 9 }).With("foam", Ocean.Foam));
    private readonly Mesh _air = Models.Quad(Models.Assets.Surface("air").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1),
        new() { Blend = MaterialBlend.Premultiplied, DepthWrite = false, Cull = MaterialCull.None, Fog = false, Order = 4 }).With("billows", Ocean.Billows));
    private readonly Dictionary<Mood, EnvironmentMap> _light = [];
    public CameraPose Camera { get; private set; }

    private static readonly Vector3[] Paints = [new(.30f, .035f, .022f), new(.025f, .07f, .19f), new(.32f, .12f, .02f), new(.045f, .13f, .085f), new(.34f, .33f, .30f), new(.09f, .10f, .11f), new(.16f, .05f, .03f), new(.05f, .16f, .20f)];

    /// <summary>The light along the way: a night that gets darker toward the middle of the storm, and the first light of a dawn over the island.</summary>
    private static readonly (float X, Mood Mood)[] Moods =
    [
        (0, new(new(.030f, .040f, .050f), -.12f, 1.12f, .5f, 1, 1)), (900, new(new(.022f, .030f, .038f), -.10f, 1.15f, .55f, 1, 1)), (1750, new(new(.018f, .026f, .034f), -.05f, 1.15f, .5f, .9f, 1)),
        (2600, new(new(.012f, .018f, .024f), .05f, 1.2f, .7f, 1, 1)), (3100, new(new(.020f, .025f, .030f), .10f, 1.15f, .6f, 1, 1)), (3700, new(new(.040f, .038f, .037f), .12f, 1.10f, .5f, .9f, .9f)),
        (4150, new(new(.120f, .072f, .042f), .12f, 1.05f, .34f, .6f, .7f)), (4450, new(new(.26f, .135f, .055f), .12f, .98f, .16f, .15f, .5f))
    ];

    private static Mood MoodAt(float x)
    {
        for (int i = 1; i < Moods.Length; i++)
            if (x < Moods[i].X) return Mood.Lerp(Moods[i - 1].Mood, Moods[i].Mood, Math.Clamp((x - Moods[i - 1].X) / (Moods[i].X - Moods[i - 1].X), 0, 1));
        return Moods[^1].Mood;
    }

    /// <summary>The light of the nearest of a few steps along the way. A change between two is too small to see.</summary>
    private EnvironmentMap Light(float x)
    {
        var mood = MoodAt(Round(x / 230) * 230);
        if (!_light.TryGetValue(mood, out var map)) _light[mood] = map = mood.Bake();
        return map;
    }

    /// <summary>Works out the light of the whole way ahead of time.</summary>
    public void Prepare()
    {
        for (float x = -230; x <= 4830; x += 230) Light(x);
    }

    public void Forget() => _effects.Forget();

    public Scene Draw(ProjectGame game, float blend, float aspect)
    {
        ref readonly var now = ref game.Now;
        var pose = JointPose.Lerp(game.Before.Ship.Pose, now.Ship.Pose, blend);
        var at = Models.Place(pose);
        float clock = Max(0, now.Clock - 1 + blend), t = clock / 60;
        var sea = game.Waves with { Time = t };
        if (now.First.Height > 0) sea = sea with { First = now.First.After((blend - 1) / 60) };
        if (now.Second.Height > 0) sea = sea with { Second = now.Second.After((blend - 1) / 60) };
        var camera = Camera = Look(game, pose, at, t, blend, sea);
        var mood = MoodAt(pose.Position.X);

        var bolts = Lightning.Now(game, clock, camera.Eye);
        float flash = bolts.Sum(b => b.Flash);
        var forward = Vector3.Normalize(camera.Target - camera.Eye);
        var haze = Mood.Display(mood.Haze(forward));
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
            Lighting = new(Identity, new(camera.Eye, sea.Time), new(sun, 1), default, new(haze, float.Lerp(.00020f, .00085f, mood.Thick))),
            SunLight = glare, HazeAway = haze, HazeGlow = default,
            SunShadows = new SunShadows { Distance = 260, Cascades = 3, CasterReach = 60 },
            Environment = new EnvironmentLighting(Light(pose.Position.X)),
            AmbientOcclusion = new AmbientOcclusion(),
            Bloom = new Bloom(Threshold: 1.15f, Intensity: .4f),
            Temporal = new TemporalAntialiasing(),
            HdrExposure = 1.6f,
            Grading = new ColorGrading(Contrast: 1.08f),
            CameraShot = Shot(game),
        };
        bool inside = Inside(camera.Eye, pose);
        // The bridge stays dry. Its roof is a box in the ship's own frame, so follow it with a box in the world.
        var roof = Vector3.Transform(new Vector3(-68.2f, 31.2f, 0), at);
        scene.Weather = new Weather
        {
            Rain = .7f * mood.Rain, Streaks = inside ? 0 : .5f * mood.Rain, Wetness = inside ? 0 : .9f * mood.Rain, Puddles = inside ? 0 : .12f * mood.Rain, Ripples = 0, Wind = new(-16 * mood.Wind, 3),
            Lightning = Min(flash * .20f, 1) * (inside ? .3f : 1), Shelters = []
        };
        var globals = _ocean.Globals;
        globals["dawn"] = new(mood.Dawn, mood.Gap);
        globals["mood"] = new(mood.Dark, mood.Thick, mood.Rain, mood.Wind);
        globals["bolt"] = bolts.Count > 0 ? bolts[0].Cloud : default;
        globals["bolt2"] = bolts.Count > 1 ? bolts[1].Cloud : default;
        Hull(globals, at);
        float grid = now.Power ? Grid(now, clock) : 0;
        // The searchlight stands on the roof. It turns with the ship and takes up part of her pitching, but it always shines over the containers.
        float bow = float.Lerp(game.Before.Ship.BowUp, now.Ship.BowUp, blend), dip = Max(-.088f + .35f * bow, bow - .012f);
        float aim = game.Before.Ship.Heading + Sea.Wrap(now.Ship.Heading - game.Before.Ship.Heading) * blend + float.Lerp(game.Before.Unrest.Beam, now.Unrest.Beam, blend);
        Vector3 beam = Vector3.Transform(new Vector3(-63.2f, 33.6f, 3.2f), at), beamway = Vector3.Normalize(new(Cos(aim), dip, Sin(aim)));
        float search = 1.7f * grid * Sea.Smooth(4350, 3900, pose.Position.X);
        globals["search"] = new(beam, search);
        globals["searchway"] = new(beamway, .9985f);
        globals["fire"] = Effects.Blaze(now, t);
        globals["flood"] = new(.075f * grid, now.Power || now.IntroLeft > 0 ? 0 : .42f, 0, 0);
        if (!now.Power) globals["searchway"] = new(forward, 1);
        float over = (clock - now.RailAt) / 60 - .75f;
        globals["wash"] = new(now.Walker.Feet.X, now.Walker.Feet.Z < 0 ? -1 : 1, now.RailAt > 0 && over is > 0 and < 9 ? 1.05f * Sea.Smooth(0, .4f, over) * Exp(-over / 2.1f) : 0, 0);

        var lamps = new List<LocalLight>();
        _ocean.Append(scene, camera.Eye, sea);
        if (globals["wash"].Z > .03f) _ocean.Walkway(scene, globals["wash"].X, globals["wash"].Y, at);
        DrawShip(scene, at, t, now.Power);
        DrawCargo(scene, game, at);
        Lamps(lamps, game, at, t, grid, camera, forward);
        if (search > .01f) lamps.Add(LocalLight.Spot(beam, new Vector3(1, .97f, .90f) * (45000 * search), 900, beamway, .02f, .055f, shadows: false) with { Scatter = 0 });
        _around.Append(scene, lamps, game, at, sea, camera.Eye, t);
        if (inside || now.IntroLeft > 0) Room(scene, lamps, game, at, mood, t, grid, blend);
        _effects.Append(scene, lamps, game, at, camera.Eye, forward, inside, bolts, sea, t);
        Vector3 rain = new Vector3(-17 * mood.Wind, -9, 3) - new Vector3(now.Ship.Way.X, 0, now.Ship.Way.Y) * now.Ship.Ahead;
        Pane(scene, _air, camera, .3f, aspect, new(rain, inside ? .55f * mood.Rain : 0), new(.34f * grid, Min(flash, 2) * .10f, 0, 0));
        if (now.Walker.OnDeck && now.IntroLeft <= 0) Pane(scene, _eyes, camera, .128f, aspect, new(.5f * mood.Rain, 0, Splash(now, clock, out float age), 0), new(.10f, .13f, .14f, 100 + age * 1.7f));
        scene.LocalLights = [.. lamps];
        scene.SortTransparent(camera.Eye);
        _overlay.Draw(scene, game, aspect, blend);
        return scene;
    }

    private static bool Inside(Vector3 eye, JointPose pose)
    {
        var p = Vector3.Transform(eye - pose.Position, Quaternion.Conjugate(pose.Rotation));
        return p.X is > -75.5f and < -61.2f && p.Y is > 27.9f and < 31.2f && Abs(p.Z) < 16;
    }

    // Cameras

    private static int Shot(ProjectGame game)
    {
        ref readonly var now = ref game.Now;
        if (now.IntroLeft > 0) return Crossing.Intro - now.IntroLeft < 165 ? 1 : 2;
        if (now.Stage == Stage.Home && now.Clock > now.HomeAt + 150) return 20 + (now.Clock - now.HomeAt - 150) / 480;
        return now.Walker.OnDeck ? 11 : 10;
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
            if (s < 2.75f) return new(Dry(p - ahead * (215 - 10 * s) + side * (92 - 7 * s) + new Vector3(0, 46, 0)), p + ahead * 60 + new Vector3(0, 8, 0), .80f, .03f);
            // Close to the bow when it falls into the next wave.
            return new(Dry(p with { Y = 0 } + ahead * (150 - 7 * (s - 2.75f)) + side * 62 + new Vector3(0, 24, 0), 7), p with { Y = 0 } + ahead * 74 + new Vector3(0, 14, 0), .84f, -.04f);
        }
        if (now.Stage == Stage.Home && now.Clock > now.HomeAt + 150)
        {
            float s = (now.Clock - now.HomeAt - 150 + blend) / 60;
            if (s < 8) return new(Dry(p - ahead * (210 - 5 * s) - side * (70 - 3 * s) + new Vector3(0, 46 + s, 0)), p + ahead * 130 + new Vector3(0, 8, 0), .85f);
            if (s < 16) return new(Dry(p + ahead * (185 - 3 * (s - 8)) - side * 58 + new Vector3(0, 7, 0), 3), p + ahead * 10 + new Vector3(0, 20, 0), .80f, .02f);
            return new(Dry(p + ahead * 40 - side * (150 + 2 * (s - 16)) + new Vector3(0, 60, 0)), p + ahead * 60 + side * 60 + new Vector3(0, 10, 0), .85f);
        }

        var walker = now.Walker;
        var before = game.Before.Walker;
        bool jumped = before.OnDeck != walker.OnDeck;
        var eye = jumped ? walker.Eye : Vector3.Lerp(before.Eye, walker.Eye, blend);
        float yaw = walker.Yaw, pitch = walker.Pitch, stride = walker.Stride, down = walker.Down;
        if (!jumped)
        {
            yaw = before.Yaw + Sea.Wrap(walker.Yaw - before.Yaw) * blend;
            (pitch, stride, down) = (float.Lerp(before.Pitch, pitch, blend), float.Lerp(before.Stride, stride, blend), float.Lerp(before.Down, down, blend));
        }
        // Steps rock the head a little.
        stride *= 4.1f;
        eye += new Vector3(0, .028f * Sin(stride * 2), .018f * Sin(stride) * Cos(yaw));
        eye += Vector3.Lerp(game.Before.Unrest.Sway, now.Unrest.Sway, blend);
        float shake = float.Lerp(game.Before.Shake, now.Shake, blend);
        shake *= shake;
        yaw += shake * .035f * (Sin(t * 47) + .6f * Sin(t * 71 + 1));
        pitch += shake * .040f * (Sin(t * 53 + 2) + .6f * Sin(t * 83));
        Vector3 to = new(Cos(pitch) * Cos(yaw), Sin(pitch), Cos(pitch) * Sin(yaw));
        var forward = Vector3.TransformNormal(to, at);
        // Every pull at the lashings goes through the body.
        static float Pull(float winch) => .035f * Pow(Abs(Sin(winch * 4 * PI)), 3);
        forward = Vector3.Normalize(forward - new Vector3(0, float.Lerp(Pull(game.Before.Winch), Pull(now.Winch), blend), 0));
        // The body takes up part of the roll.
        var up = Vector3.Normalize(Vector3.Lerp(Vector3.TransformNormal(Vector3.UnitY, at), Vector3.UnitY, .15f));
        var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
        float roll = Asin(Math.Clamp(Vector3.Dot(right, up), -1, 1)) + down * .22f + shake * .03f * Sin(t * 61);
        var place = Vector3.Transform(eye, at);
        return new(place, place + forward, 1.2f, roll);
    }

    // The ship

    /// <summary>The sea gives way to the hull, and only a wave higher than the deck runs over it.</summary>
    private static void Hull(MaterialGlobals globals, Matrix4x4 at)
    {
        var top = Vector3.Transform(new Vector3(0, Plan.Deck, 0), at);
        Vector3 along = Vector3.TransformNormal(Vector3.UnitX, at), across = Vector3.TransformNormal(Vector3.UnitZ, at);
        var flat = Vector2.Normalize(new(along.X, along.Z));
        globals["hull"] = new(top.X, top.Z, flat.X, flat.Y);
        globals["hulltop"] = new(top.Y, along.Y / new Vector2(along.X, along.Z).Length(), across.Y / new Vector2(across.X, across.Z).Length(), 1);
    }

    private void DrawShip(Scene scene, Matrix4x4 at, float t, bool power)
    {
        Instance[] here = [new(at, Vector4.One)];
        foreach (var mesh in _ship) scene.Batches.Add(new(mesh, here));
        float light = power ? .55f : .004f;
        foreach (var mesh in _cabins) scene.Batches.Add(new(mesh, [new(at, new(light, light * .74f, light * .42f, 1))]));
        var frames = new Instance[Plan.Bays + 1];
        for (int i = 0; i <= Plan.Bays; i++) frames[i] = new(CreateTranslation(Plan.Bay(i) - 7.1f, 0, 0) * at, Vector4.One);
        foreach (var mesh in _lashing) scene.Batches.Add(new(mesh, frames));
        Instance[] turning = [new(CreateRotationY(t * 2.4f) * CreateTranslation(-67.1f, 38.6f, 0) * at, Vector4.One), new(CreateRotationY(-t * 3.1f + 1) * CreateTranslation(-67f, 36.3f, 0) * at, Vector4.One)];
        foreach (var mesh in _antenna) scene.Batches.Add(new(mesh, turning));
    }

    private void DrawCargo(Scene scene, ProjectGame game, Matrix4x4 at)
    {
        var boxes = new List<Instance>[5];
        for (int i = 0; i < 5; i++) boxes[i] = [];
        var shades = new List<Instance>();
        var plain = CreateScale(Plan.BoxLength - .16f, Plan.BoxHeight - .12f, Plan.BoxWidth - .14f);
        var down = CreateTranslation(0, -Plan.BoxHeight / 2, 0);
        void Put(int id, Matrix4x4 m)
        {
            int kind = Plan.Chance(id, 2) < .16f ? 4 : (int)(Plan.Chance(id, 3) * 4);
            var paint = kind == 4 ? new Vector3(.46f, .46f, .43f) : Paints[(int)(Plan.Chance(id, 1) * 8)] * (.8f + .4f * Plan.Chance(id, 4));
            shades.Add(new(plain * m, Vector4.One));
            boxes[kind].Add(new(down * (Plan.Chance(id, 5) > .5f ? CreateRotationY(PI) * m : m), new(paint, 1)));
        }
        for (int i = 0; i < game.Cargo.Boxes.Length; i++)
        {
            ref readonly var box = ref game.Cargo.Boxes[i];
            if (box.Hold is Hold.None or Hold.Sunk) continue;
            if (box.Hold == Hold.Afloat && Abs(box.At.X - game.Now.Ship.Place.X) > 850) continue;
            var m = CreateFromQuaternion(box.Turn) * CreateTranslation(box.At);
            Put(i, box.Hold == Hold.Afloat ? m : m * at);
        }
        // Two that came down with the lightning stand between the deck and the frames.
        if (game.Now.StruckAt > 0)
            for (int i = 0; i < Walker.Blocks.Length; i++)
            {
                float side = Walker.Blocks[i].Z > 0 ? 1 : -1;
                Put(900 + i, CreateRotationY(PI / 2) * CreateRotationX(side * .96f) * CreateRotationY(.12f * side) * CreateTranslation(Walker.Blocks[i] + new Vector3(0, .9f, side * .7f)) * at);
            }
        for (int i = 0; i < 5; i++)
            if (boxes[i].Count > 0)
                foreach (var mesh in _boxes[i]) scene.Batches.Add(new(mesh, [.. boxes[i]]) { Passes = RenderPass.Color });
        scene.Batches.Add(new(_shade, [.. shades]) { Passes = RenderPass.Shadow });
    }

    private static void Lamps(List<LocalLight> lamps, ProjectGame game, Matrix4x4 at, float t, float grid, in CameraPose camera, Vector3 forward)
    {
        ref readonly var now = ref game.Now;
        Vector3 L(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), at);
        // Eyes get used to the bright breaker close by.
        float used = Math.Clamp(Vector3.Distance(now.Walker.Feet, Walker.Breaker) / 6, .15f, 1);
        if (now.Power)
        {
            // After the breaker the lamps come back one after the other.
            float back = now.PowerAt > 0 ? (now.Clock - now.PowerAt) / 60f : 99;
            foreach (float z in new[] { -10.5f, -4, 4, 10.5f })
                if (back > 1.2f)
                    lamps.Add(LocalLight.Spot(L(-61.2f, 27.4f, z), new Vector3(1, .80f, .55f) * (420 * grid), 170, Vector3.TransformNormal(Vector3.Normalize(new(1, -.16f, z * .008f)), at), .3f, .62f, shadows: z is -4 or 4) with { Scatter = .5f });
            // The lamp at the foremast shows what the sea does to the bow.
            if (back > 1.8f) lamps.Add(LocalLight.Spot(L(86, 25.5f, 0), new Vector3(1, .93f, .82f) * (330 * grid), 60, Vector3.TransformNormal(Vector3.Normalize(new(.35f, -1, 0)), at), .5f, 1.2f, shadows: false) with { Scatter = .4f });
            for (int b = 0; b < 8; b++)
                foreach (float z in new[] { -13.4f, 13.4f })
                    if (back > .25f + .1f * Abs(b - 5)) lamps.Add(LocalLight.Point(L(Plan.Bay(b) + 5.2f, 12.1f, z), new Vector3(1, .70f, .38f) * (5.5f * grid), 11) with { Scatter = .4f });
        }
        else
        {
            // Only the emergency lamps burn.
            float beat = .55f + .45f * Sin(t * 5);
            for (int b = 0; b < 8; b += 2)
                foreach (float z in new[] { -13.4f, 13.4f }) lamps.Add(LocalLight.Point(L(Plan.Bay(b) + 5.2f, 12.1f, z), new Vector3(1, .07f, .03f) * (2.6f * beat), 9));
            var near = Walker.Breaker;
            lamps.Add(LocalLight.Point(L(near.X, 12.0f, near.Z - .4f), new Vector3(1, .55f, .12f) * (3.2f * beat * used), 8));
        }
        // The captain has a torch.
        if ((!now.Power || now.Walker.OnDeck) && now.IntroLeft <= 0)
        {
            var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
            lamps.Add(LocalLight.Spot(camera.Eye + right * .22f - Vector3.UnitY * .25f + forward * .2f, new Vector3(1, .93f, .80f) * (now.Power ? 13 : 46 * used * used), 48, Vector3.Normalize(forward + right * -.01f), .02f, now.Power ? .60f : .42f) with { Scatter = .5f });
        }
    }

    private void Room(Scene scene, List<LocalLight> lamps, ProjectGame game, Matrix4x4 at, Mood mood, float t, float grid, float blend)
    {
        ref readonly var now = ref game.Now;
        Vector3 L(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), at);
        float power = now.Power ? now.PowerAt > 0 && now.Clock < now.PowerAt + 100 ? .3f : grid : 0;
        void Red(float x, float z, float light, float range) => lamps.Add(LocalLight.Point(L(x, 30.7f, z), new Vector3(1, .12f, .05f) * light, range));
        float red = power > 0 ? .55f * power : .45f * (.6f + .4f * Sin(t * 5));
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
            Hanging(Bridge.Lamp, Bridge.Down(game.Before.Unrest.Lamp, now.Unrest.Lamp, blend), .85f);
            Hanging(Bridge.Table, Bridge.Down(game.Before.Unrest.Table, now.Unrest.Table, blend), 2);
            lamps.Add(LocalLight.Point(L(-63.4f, 29.5f, -1), new Vector3(.15f, 1, .5f) * .14f, 3));
            lamps.Add(LocalLight.Point(L(-63.4f, 29.5f, 1), new Vector3(.3f, .7f, 1) * .14f, 3));
        }
        // Signs of the doors to the deck.
        foreach (float z in new[] { -14.4f, 14.4f }) lamps.Add(LocalLight.Point(L(-68.5f, 30.55f, z), new Vector3(.15f, 1, .35f) * (now.Stage == Stage.Dark ? .9f : .3f), 5));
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
