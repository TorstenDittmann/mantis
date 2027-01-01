using static MantisProject.Foundry.Finish;

namespace MantisProject;

/// <summary>Everything one frame shows, blended between two ticks.</summary>
internal struct Frame
{
    public Rider[] Riders;
    public Phase Phase;
    public float Ticks, Clock, Time, Film, Chase, ChaseHeight, Surge, Shake, Throttle;
    public int View, Cuts;
    public bool LookBack;
    public readonly bool Inside => View == 2 && Phase == Phase.Race && !LookBack && Riders[Race.Player].Down <= 0;
}

// The race on the film's set. The bridge, the city and the machine are drawn by the film's own code at the story's
// clock. The bikes, the cars, the camera and the rain follow the race.
internal sealed partial class Stage
{
    private const int FieldLights = 34;
    // One tint for each rival. The player rides the film's black and red machine.
    public static readonly Vector3[] Colors =
        [V(.96f, .42f, .2f), V(.42f, .72f, 1), V(1, .84f, .22f), V(.25f, 1, .62f), V(.78f, .8f, .86f), V(1, .32f, .74f)];
    private LocalLight[] raceLights = [];
    private Rig[] pack = [];
    private Rig packShade = null!, cellCore = null!, cellHalo = null!, burner = null!;
    private Rig dashboard = null!, needles = null!;
    private Mesh sleeves = null!;
    private ParticleEmitter[] tires = [];
    private readonly List<(int Id, ParticleEmitter Burst)> bursts = [];
    private ParticleEmitter[]? raceEffects;
    private int shotBase = 100;

    private void Equip()
    {
        // Rivals ride the same machine in their own colors. The livery swaps the film's red for the instance color.
        var livery = Kit.Own.Surface("livery");
        Mesh Repaint(Mesh m)
        {
            // Treads and visors have shaders of their own that ignore the tint.
            if (m.Shading?.Shader.Name is not (null or "paint" or "fabric")) return m;
            return new Mesh(m.Vertices, m.Indices)
            {
                Maps = m.Maps ?? new SurfaceMaps(), Uv1 = m.Uv1 ?? [.. m.Vertices.Select(v => v.UV)],
                Shading = livery.CreateMaterial(m.Material ?? new PbrMaterial(Vector4.One, 0, .5f))
            };
        }
        Mesh[] Dress(params Mesh[] meshes) => [.. meshes.Select(Repaint)];
        // The leathers are fitted to the player's arms on every frame. Rivals wear a copy in the riding position.
        leathers.Flex(Identity, Identity, Identity, Identity, Identity);
        var still = new Mesh([.. leathers.Mesh.Vertices], leathers.Mesh.Indices)
            { Maps = leathers.Mesh.Maps, Uv1 = leathers.Mesh.Uv1, Shading = leathers.Mesh.Shading, Material = leathers.Mesh.Material };
        sleeves = Sleeves(leathers.Mesh);
        const int n = Race.Rivals;
        pack =
        [
            new("rivalFrame", Dress(frame.Meshes), n), new("rivalFork", Dress(fork.Meshes), n), new("rivalRear", wheels.Meshes, n), new("rivalFront", front.Meshes, n),
            new("rivalSuit", Dress([still, .. rider.Meshes[1..], .. spine.Meshes, .. upperArm.Meshes, .. forearm.Meshes,
                .. bars.Meshes, .. clutch.Meshes, .. throttle.Meshes]), n),
            new("rivalHelmet", Dress(helmet.Meshes), n)
        ];
        packShade = traffic.Shadows(3 * Race.Field);
        var core = new Model();
        core.Oval(Ice, Ivory, Vector3.Zero, V(.13f, .13f, .13f), 16);
        core.Tube(Plasma, Blue, -.3f * X, .3f * X, .045f, 12);
        foreach (int s in Sides) core.Tube(Alloy, Gun, X * (.24f * s), X * (.36f * s), .13f, 16);
        cellCore = new("chargeCell", core.Build([]), 24);
        var halo = new Model();
        halo.Ring(Plasma, Blue, Vector3.Zero, .46f, .035f, .03f, 48);
        halo.Ring(Teal, Blue, Vector3.Zero, .55f, .012f, .05f, 48);
        cellHalo = new("chargeHalo", halo.Build([]), 24);
        var flame = new Model();
        flame.Oval(Ice, Ivory, V(-.36f, 0, 0), V(.42f, .028f, .028f), 14);
        flame.Oval(Plasma, Blue, V(-.62f, 0, 0), V(.72f, .05f, .05f), 14);
        burner = new("boostFlame", flame.Build([]), 2 * Race.Field);
        EquipDashboard();
        tires = [Spray(3, 0, 0), Spray(4, 0, 0)];
    }

    // The helmet camera is behind the rider's collar. Keep the moving sleeves without
    // drawing the inside of the chest across the gauges. UV1 holds the standing suit's XY.
    private static Mesh Sleeves(Mesh suit)
    {
        var keep = new List<uint>();
        var flat = suit.Uv1!;
        var indices = suit.Indices;
        for (int i = 0; i < indices.Length; i += 3)
        {
            uint a = indices[i], b = indices[i + 1], c = indices[i + 2];
            var p = (flat[a] + flat[b] + flat[c]) / 3;
            if (Abs(p.X) > .2f && p.Y is > -.18f and < .4f) keep.AddRange([a, b, c]);
        }
        // Sharing the vertex buffer also shares every update from Leathers.Flex.
        return new(suit.Vertices, [.. keep]) { Maps = suit.Maps, Uv1 = flat, Shading = suit.Shading, Material = suit.Material };
    }

    // Both dials tilt toward the rider under the lip of the fairing.
    private static readonly Vector3 DialCenter = V(1.098f, .731f, 0), DialNormal = Unit(V(-1, .54f, 0));
    private static readonly Vector3 DialUp = Vector3.Cross(DialNormal, Z);
    private const float Sweep = 2.32f;

    private void EquipDashboard()
    {
        var m = new Model();
        var n = DialNormal;
        m.Loft(Alloy, Gun, DialUp, 48, (DialCenter - n * .104f, .035f, .122f),
            (DialCenter - n * .014f, .057f, .126f), (DialCenter, .052f, .118f));
        foreach (int side in Sides)
        {
            var p = DialCenter + Z * (.048f * side);
            m.Tube(Steel, Edge, p, p + n * .004f, .041f, 40);
            m.Tube(Rubber, Dark, p + n * .004f, p + n * .005f, .038f, 40);
            m.Tube(Alloy, Edge, p + n * .005f, p + n * .010f, .005f, 12);
            for (int tick = 0; tick <= 12; tick++)
            {
                float angle = Sweep * (tick / 6f - 1);
                var radial = DialUp * Cos(angle) + Z * Sin(angle);
                var tangent = Z * Cos(angle) - DialUp * Sin(angle);
                bool warning = side < 0 ? tick >= 10 : tick <= 2;
                m.Panel(warning ? Amber : Teal, warning ? Brass : Blue, p + radial * .031f + n * .006f,
                    tangent * -.003f, radial * (tick % 3 == 0 ? .009f : .005f));
            }
        }
        // A matte housing keeps the blue headlight reflections off the dial faces.
        dashboard = new("instruments", m.Build([], (finish, mesh) => finish is Rubber or Alloy or Steel
            ? new Mesh(mesh.Vertices, mesh.Indices) { Material = new PbrMaterial(Vector4.One, .05f, .91f) } : mesh));
        var pointer = new Model();
        pointer.Panel(Ice, Ivory, DialUp * .012f, Z * -.003f, DialUp * .032f);
        needles = new("needles", pointer.Build([]), 2);
    }

    private void Instruments(in Ride bike, in Rider me)
    {
        dashboard.Put(bike.Chassis);
        dashboard.Draw(scene, RenderPass.Color);
        for (int i = 0; i < 2; i++)
        {
            float fraction = Math.Clamp(i == 0 ? me.Speed / Rider.BoostTop : me.Charge, 0, 1);
            var pivot = DialCenter + Z * (.048f * Sides[i]) + DialNormal * .008f;
            needles.Put(CreateFromAxisAngle(DialNormal, Sweep * (1 - 2 * fraction)) * CreateTranslation(pivot) * bike.Chassis, i);
        }
        needles.Draw(scene, RenderPass.Color);
    }

    /// <summary>A rider's place and lean in the terms of the film's bike.</summary>
    private static Ride Pose(in Rider a, float film, float seconds)
    {
        // The bike tips and turns in first and the line follows. Coming out, it stands up without rolling past upright.
        float tip = a.Drift + a.Lean / Rider.Answer;
        float bank = .94f * Atan(.12f * tip), yaw = a.Speed > 3 ? -Atan(1.5f * tip / Max(20, a.Speed)) : 0;
        float pitch = Atan(a.Nose), side = a.Drift >= 0 ? 1 : -1, lift = 0;
        if (a.Slide > .01f)
        {
            // Down on one side, turning around the tank.
            bank += side * 1.36f * a.Slide;
            yaw += side * a.Slide * (1.7f - a.Down) * 1.9f;
            lift = .1f * a.Slide;
        }
        float road = a.Air ? 0 : .008f + a.Speed / 58 * (.0026f * Sin(31 * seconds) + .0017f * Sin(47 * seconds)) + .015f * Load(bank);
        float height = a.Y + Radius + lift - (a.Air ? 0 : .2f * (1 - Cos(bank)));
        // The film's rider ducks behind the screen between 51.7 and 52.5 s. Borrow that for full throttle.
        float tuck = a.Burning ? 52.53f : 51.6f + .55f * S(30, 58, a.Speed);
        return new(tuck, seconds, new(a.X, height, a.Z), pitch, a.Fork + road, 1, 0, a.Z, a.Air, yaw, bank);
    }

    public Scene DrawRace(in Frame f, Race race, float aspect)
    {
        if (pack.Length == 0) Equip();
        // The film leaves its last lamps on, and leaves them out altogether if it has not played yet.
        Array.Fill(lights, Unlit());
        ref var me = ref f.Riders[Race.Player];
        float x = me.X, seconds = f.Clock;
        int lap = Course.Lap(me.S);
        // The film keeps the machine's end of the bridge at the origin. Trade places where neither end is in view.
        float anchor = x < -930 ? -1700 : 0;
        if (anchor != origin)
        {
            origin = anchor;
            shotBase += 10;
            for (int i = 0; i < 155; i++)
                road.Put(CreateTranslation((i < 124 ? -38 - 20 * i : Gap + 20 * (i - 123)) - origin, 0, 0), i);
            skyline.Place(origin);
            traffic.PlaceSignals(origin);
            Ventilation();
        }
        // The pincers and the falling glass read the film's stunt clock. Long before the leap, they stay open and still.
        float idle = seconds - 5000;
        float film = f.Film;
        if (film >= Story.Broken - .01f) film = Story.Broken + .17f * Sin(.9f * seconds);
        else if (Abs(film - Story.Standing) < .02f) film = Story.Standing + .16f * Sin(1.1f * seconds);
        var bike = Pose(me, film, idle);
        bike = bike with { Rear = bike.Rear - X * origin };
        var actor = bike with { T = film, Fold = S(24.94f, 30, film) };
        var cam = View(f, bike);
        if (f.Inside && aspect < 1.25f)
        {
            // Preserve the span of the handlebars on a square display.
            float field = 2 * Atan(Tan(cam.FieldOfView * .5f) * Min(1.4f, 1.25f / aspect));
            cam = cam with { FieldOfView = field };
        }
        scene.Batches.Clear();
        // A crash takes the viewer out of the helmet, even without a view button press.
        scene.CameraShot = shotBase + 1000 * f.Cuts + (f.Inside ? 1 : 0);
        scene.ViewProjection = new CameraPose(cam.Eye, cam.Target, cam.FieldOfView, cam.Roll).ViewProjection(aspect, f.Inside ? .18f : .103f, 930);
        // The film's helpers ask which shot they are in. Shot 3 is the ride behind the bike.
        var camera = new Camera(cam.Eye, cam.Target, cam.FieldOfView * 180 / PI, 3);
        var forward = Unit(cam.Target - cam.Eye);

        float lightning = Lightning(seconds) + race.Flash(seconds);
        var sun = Unit(V(.51f, .66f, -.74f));
        Vector3 hero = bike.World(V(.72f, .51f, 0));
        float speed = me.Down > 0 ? me.Speed * .4f : me.Speed;
        scene.Temporal = temporal ? new TemporalAntialiasing(.86f) { JitterScale = 0, ShareDepth = true } : null;
        scene.MotionBlur = fast ? null : new MotionBlur(f.Inside ? .11f : .2f);
        scene.Lighting = new(CreateTranslation(-hero) * Lighting.DirectionalShadow(Vector3.Zero, sun, 14), new(cam.Eye, seconds),
            new(sun, .546f), default, new(.067f, .11f, .184f, .0021f));
        scene.HdrExposure = -.7f;
        float run = Math.Clamp((speed - 12) / 42, 0, 1.25f) + .35f * f.Surge;
        var travel = new Vector4(forward.Z * run, run, f.LookBack ? -1 : 1, seconds);
        scene.DepthOfField = null;
        scene.Environment = new(skyLight, 0, .92f);
        scene.Weather = new Weather { Lightning = lightning * 3.3f };
        scene.Atmosphere = new Atmosphere
        {
            Density = .0071f, Steps = fast ? 4 : 8, Distance = 98, Albedo = V(.61f, .67f, .89f), Ambient = V(.033f, .069f, .146f),
            Anisotropy = .37f, LocalLights = .64f, SunIntensity = .4f, Falloff = .039f, HalfResolution = true
        };
        scene.Reflections = fast ? null : new ScreenReflections(.43f, 11, 9);
        dome[0] = new(CreateScale(810) * CreateTranslation(cam.Eye), Vector4.One);
        var clouds = lightning < .001f ? sky : new Mesh(sky.Vertices, sky.Indices) { Shading = squall.With("strike", lightning) };

        frame.Put(bike.Chassis); fork.Put(bike.Axles);
        var spin = CreateRotationZ(-(x + 6000) / Radius);
        wheels.Put(spin * bike.Axles);
        front.Put(spin * CreateTranslation(Wheelbase, 0, 0) * bike.Axles);
        wheels.Draw(scene); front.Draw(scene); frame.Draw(scene); fork.Draw(scene);
        // At walking speed the bars turn well into a bend. At speed the
        // rider steers mainly by leaning, with much smaller corrections.
        float steer = -me.Bars * float.Lerp(.109f, .033f, S(3, 34, me.Speed));
        PoseRider(bike, f.Inside, steer, f.Throttle);
        if (f.Inside)
        {
            int suit = scene.Batches.FindIndex(b => b.Mesh == leathers.Mesh);
            scene.Batches[suit] = scene.Batches[suit] with { Mesh = sleeves };
            Instruments(bike, me);
        }
        Heat(bike);
        DrawPack(f, bike);
        traffic.DrawQueue(scene, race, f.Time, me.S, lights, origin);
        traffic.DrawCity(scene, seconds, x, origin);
        if (Array.FindIndex(Stations, a => Abs(cam.Eye.X + origin - a.X0) < 450) is >= 0 and var stop)
        {
            // A service every eleven seconds, on the film's own viaducts.
            float phase = (seconds + 4) % 11 - 5.5f;
            TransitTraffic(actor with { Seconds = Stunt.Clock(Stations[stop].Arrival) + phase }, camera);
        }
        StreetWake(Course.FilmTime(x), camera);
        DrawCells(f, race, lap, me.S);
        if (origin == 0)
        {
            Roadway(actor);
            Chase(actor);
            Mantis(actor, camera);
            TornSteel(film);
        }
        else
        {
            lights[8] = lights[9] = Unlit();
            lights.AsSpan(^22).Fill(Unlit());
            pressure = default;
        }
        Suspension(film);
        scene.Lens = new Lens(Vignette: .24f)
        {
            Screen = grade.With("travel", travel).With("pressure", pressure).With("well", Vector4.Zero).With("foreground", Vector4.Zero), Time = seconds
        };
        road.Draw(scene, RenderPass.Color);
        skyline.Draw(scene);
        scene.Batches.Add(dome.Bind(clouds, RenderPass.Color));
        vapor.Draw(scene, RenderPass.Transparent);
        DrawRain(seconds, f.LookBack ? -speed : speed, cam.Eye, forward, lightning);

        lights[0] = LocalLight.Point(bike.World(V(-.34f, .615f, 0)), V(1.76f, .044f, .017f) * (me.Burning ? .6f : 1.4f), 1.7f);
        lights[1] = LocalLight.Spot(bike.World(V(1.61f, .467f, 0)), V(41, 79, 107) * 1.6f, 34, Unit(V(1, -.14f + bike.Pitch, 0)), .114f, .43f);
        lights[2] = LocalLight.Point(hero + V(-1.14f, 1.54f, -1.4f), V(13.5f, 1.97f, 3.16f), 5);
        lights[3] = LocalLight.Point(hero + V(1.17f, 1.52f, 1.44f), V(7.5f, 13.5f, 20.1f), 5);
        for (int i = 0; i < 4; i++)
        {
            float at = Floor((x - 5) / 20) * 20 + 5 + 20 * (i / 2);
            float level = 1 - S(13, 20, Abs(x - at));
            lights[4 + i] = LocalLight.Point(V(at - origin, 6.9f, i % 2 == 0 ? 3.9f : -3.9f), V(14, 42, 68) * level, 14);
        }
        // Let the reflected blue light grow and die with the camera's boost, even after the jets cut out.
        float glow = f.Surge;
        lights[12] = LocalLight.Point(bike.World(V(-.9f, .3f, 0)), Vector3.Lerp(V(3.21f, .69f, 3.62f), V(9, 34, 46), glow), 3.4f + 3 * glow);
        lights[13] = LocalLight.Point(bike.World(V(1.081f, .754f, .069f)), V(.019f, .167f, .282f), .75f);
        lights.CopyTo(raceLights, 0);
        // Fog tests each lamp once per pixel while there are at most 64, so leave out the ones that are off.
        scene.LocalLights = Array.FindAll(raceLights, l => l.Intensity != Vector3.Zero);

        foreach (var emitter in raceEffects ??= [cable, ripping, grinding, shear, ruptureDust, dustFall, skid, hammer, shockDust, concussion, hiss])
        {
            if (origin != 0) break;
            emitter.Advance(film);
            emitter.Draw(scene);
        }
        bool wet = !me.Air && me.Speed > 8;
        foreach (var emitter in tires)
        {
            emitter.Position = wet ? bike.Rear - Y * .235f - X * .107f : bike.Rear - Y * 40;
            emitter.Advance(seconds);
            emitter.Draw(scene);
        }
        Contact(race, seconds);
        return scene;
    }

    private static LocalLight Unlit() => LocalLight.Point(Vector3.Zero, Vector3.Zero, 1);

    // The storm keeps its own time: a flash every seven seconds or so, each with a weaker second stroke.
    private static float Lightning(float seconds)
    {
        float cycle = Floor(seconds / 7.3f), age = seconds - 7.3f * cycle - 3 * Grain((int)cycle + 91);
        return .55f * Race.Flicker(age) + .3f * Race.Flicker(age - .21f);
    }

    private CameraPose View(in Frame f, in Ride p)
    {
        ref var me = ref f.Riders[Race.Player];
        float t = f.Clock, fast = Min(1, me.Speed / Rider.Top), boost = f.Surge;
        float shake = Min(1.6f, f.Shake);
        var jolt = V(0, .055f * Sin(61 * t) + .03f * Sin(97 * t), .05f * Sin(53 * t + 1)) * shake
            + V(0, .0035f * Sin(37 * t), .003f * Sin(29 * t)) * fast * fast;
        var ground = V(p.Rear.X, Radius + f.ChaseHeight, 0);
        float roll = .12f * p.Bank;
        if (f.LookBack)
            return new(V(p.Rear.X + 3.6f, ground.Y + 1.95f, f.Chase) + jolt, V(p.Rear.X - 9, ground.Y + 1.2f, f.Chase * .9f), 1.12f);
        // The road stays level while the bike leans. A little of the lean and of the line leaks into the camera.
        if (f.Inside)
        {
            // Set back from the visor to see both grips. Dampen the roll and suspension kick
            // so the rider can still read the road through corners and on landing.
            var head = p.World(V(.661f + .024f * boost, .957f - .032f * boost, 0));
            var gaze = V(10, -1.8f + 7 * Sin(p.Pitch) + me.Fork * 2, -4 * Sin(p.Yaw));
            return new(head + jolt * .28f, head + gaze, 1.24f + .04f * boost, .43f * p.Bank);
        }
        // High enough to see the traffic over the rider's head.
        bool far = f.View == 1;
        float back = (far ? 7.2f : 4.7f) + .4f * fast * fast + .15f * boost, high = far ? 3.35f : 2.25f;
        float z = float.Lerp(f.Chase, p.Rear.Z, .25f);
        var at = V(p.Rear.X - back + .72f * (far ? 0 : 1), ground.Y + high, z * .97f);
        // Do not look through the tunnel's end wall just after coming out of it.
        at.X = Max(at.X, Course.West + .6f - origin);
        var focus = V(p.Rear.X + 9, ground.Y + (far ? 1.7f : 1.42f) + .35f * p.Pitch * 9, float.Lerp(f.Chase, p.Rear.Z, .7f));
        // Look up at the machine while it stands over the road ahead.
        float ahead = Approach(f.Film) + 14 - me.X, lift = f.Film < 30 ? 0 : (1 - S(80, 190, ahead)) * S(2, 34, ahead);
        focus.Y += 1.4f * lift;
        float field = (far ? .96f : 1.0f) + .1f * fast * fast + .04f * boost + .08f * lift;
        var chase = new CameraPose(at + jolt, focus + jolt * .6f, field, roll);
        if (f.Phase != Phase.Grid) return chase;

        // Orbit the bike, then rise into the selected chase view before the lights change.
        // The last few ticks already use the race camera so the start doesn't jump.
        float u = S(0, Race.GridTicks - 15, f.Ticks), angle = 2.5f * (1 - u);
        float reach = float.Lerp(2.9f, 4.1f, u);
        var eye = V(p.Rear.X + .7f - reach * Cos(angle), Radius + float.Lerp(.35f, 1.14f, u), p.Rear.Z + reach * Sin(angle));
        var target = V(p.Rear.X + float.Lerp(.75f, 9, u), Radius + float.Lerp(.42f, .74f, u), p.Rear.Z * (1 - .3f * u));
        return CameraPose.Lerp(new(eye, target, 1.02f), chase, S(Race.GridTicks - 90, Race.GridTicks - 8, f.Ticks));
    }

    private void DrawPack(in Frame f, in Ride mine)
    {
        if (raceLights.Length == 0) raceLights = new LocalLight[lights.Length + FieldLights];
        int first = lights.Length;
        raceLights.AsSpan(first).Fill(Unlit());
        float idle = mine.Seconds;
        ref var me = ref f.Riders[Race.Player];
        var away = CreateScale(.001f) * CreateTranslation(0, -95, 0);
        bool any = false;
        float Fade(in Rider a) => a.Air ? Max(0, .5f - .2f * a.Y) : 1;
        Traffic.Shade(packShade, mine, Fade(me), 0);
        Jets(mine, me, 0, idle);
        for (int i = 1; i < Race.Field; i++)
        {
            ref var a = ref f.Riders[i];
            int n = i - 1;
            bool near = Math.Abs(a.S - me.S) < 280 && Course.Lap(a.S) == Course.Lap(me.S) && a.S < Course.Finish;
            if (!near)
            {
                foreach (var rig in pack) rig.Put(away, n);
                for (int j = 0; j < 3; j++) packShade.Put(away, 3 * i + j);
                burner.Put(away, 2 * i); burner.Put(away, 2 * i + 1);
                continue;
            }
            any = true;
            var p = Pose(a, 40, idle + 3 * i);
            p = p with { Rear = p.Rear - X * origin };
            var tint = new Vector4(Colors[i], 1);
            var spin = CreateRotationZ(-(a.X + 6000) / Radius);
            pack[0].Put(p.Chassis, tint, n);
            pack[1].Put(p.Axles, tint, n);
            pack[2].Put(spin * p.Axles, n);
            pack[3].Put(spin * CreateTranslation(Wheelbase, 0, 0) * p.Axles, n);
            pack[4].Put(p.Chassis, tint, n);
            pack[5].Put(CreateRotationX(-.5f * p.Bank, Skull) * CreateRotationY(1.3f * p.Yaw, Skull) * p.Chassis, tint, n);
            Traffic.Shade(packShade, p, Fade(a), 3 * i);
            Jets(p, a, i, idle);
            raceLights[first + 2 * n] = LocalLight.Point(p.World(V(-.36f, .62f, 0)), Colors[i] * (a.Burning ? 9 : 2.6f), 3.2f);
            raceLights[first + 2 * n + 1] = LocalLight.Spot(p.World(V(1.61f, .467f, 0)), V(41, 79, 107), 24, Unit(V(1, -.14f, 0)), .114f, .41f);
        }
        if (any) foreach (var rig in pack) rig.Draw(scene);
        packShade.Draw(scene, RenderPass.Transparent);
        burner.Draw(scene, RenderPass.Color);
    }

    // Blue flames out of both pipes while a bike burns charge.
    private void Jets(in Ride p, in Rider a, int i, float t)
    {
        for (int j = 0; j < 2; j++)
        {
            float length = a.Burning ? .85f + .25f * Sin(71 * t + j) + .16f * Sin(113 * t) : .001f;
            var basis = LinkBasis(Lip(Sides[j]), -PipeAxis, Z);
            burner.Put(CreateScale(length, .6f + .4f * length, .6f + .4f * length) * basis * p.Chassis, 2 * i + j);
        }
    }

    private void DrawCells(in Frame f, Race race, int lap, double near)
    {
        int n = 0, light = lights.Length + 2 * Race.Rivals;
        var away = CreateScale(.001f) * CreateTranslation(0, -95, 0);
        for (int i = 0; i < race.Cells.Length && n < 24; i++)
        {
            var (s, z) = race.Cells[i];
            if (race.Taken[i] || s < near - 12 || s > near + 320 || Course.Lap(s) != lap) continue;
            var at = V(Course.X(s) - origin, .82f + .07f * Sin(2.6f * f.Clock + i), z);
            cellCore.Put(CreateScale(1.25f) * CreateRotationZ(.5f) * CreateRotationY(2.4f * f.Clock + i) * CreateTranslation(at), n);
            cellHalo.Put(CreateRotationY(PI / 2 + .5f * Sin(1.7f * f.Clock + i)) * CreateTranslation(at), n);
            if (light < raceLights.Length) raceLights[light++] = LocalLight.Point(at, V(2.2f, 11, 15), 5);
            n++;
        }
        if (n == 0) return;
        for (int i = n; i < 24; i++) { cellCore.Put(away, i); cellHalo.Put(away, i); }
        cellCore.Draw(scene, RenderPass.Color);
        cellHalo.Draw(scene, RenderPass.Color);
    }

    // Sparks belong to the moment and the place where metal met metal, so a seek shows the same shower.
    private void Contact(Race race, float seconds)
    {
        bursts.RemoveAll(b => !race.Strikes.Any(s => s.Id == b.Id) || seconds < b.Burst.Start);
        foreach (var strike in race.Strikes)
        {
            if (strike.Id < 0 || seconds < strike.At || seconds > strike.At + 1.6f) continue;
            if (!bursts.Any(b => b.Id == strike.Id))
                bursts.Add((strike.Id, new(new ParticleEffect
                {
                    Capacity = 420, Bursts = [new(0, 150), new(.05f, 110), new(.13f, 90)], Lifetime = new(.16f, .9f), Speed = new(3, 17 * strike.Force),
                    Direction = Unit(V(-.7f, .75f, -strike.Side)), Spread = 1.1f, Size = new(.012f, .055f), Drag = .8f, Stretch = .03f, Gravity = -9.8f * Y,
                    StartColor = V(14, 5.2f, .6f), EndColor = V(2.4f, .2f, 0), Collision = ParticleCollision.Floor(0)
                }, (uint)strike.Id, Vector3.Zero, strike.At)));
        }
        foreach (var (id, burst) in bursts)
        {
            var strike = race.Strikes.First(s => s.Id == id);
            if (seconds > strike.At + 1.6f) continue;
            burst.Position = V(Course.X(strike.S) - origin, strike.Height, strike.Z);
            burst.Advance(seconds);
            burst.Draw(scene);
        }
    }
}
