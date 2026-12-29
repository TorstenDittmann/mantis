using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    enum Detail { Low, Medium, High, Ultra }
    Detail _detail = Detail.High;
    bool blur = true;
    int preferenceAt = -300;
    static readonly string[] QualityNames = ["LOW", "MEDIUM", "HIGH", "ULTRA"];
    static readonly string[] AssistNames = ["STANDARD", "REDUCED", "OFF"];
    static readonly int[] FogSteps = [8, 12, 16, 32];
    // On WebGPU, copying the cached tiles trades some bandwidth for a single
    // depth binding layout. This removes the second set of lit and fog programs
    // and the shader transition when all static cascades are invalidated.
    static readonly bool Layered = !OperatingSystem.IsBrowser();
    // Blend beyond the previous sun cutoff. On High the last 32 m fade
    // through the trees, with the same three depth tiles as before.
    static readonly SunShadows[] Sun =
    [
        new() { ReuseTiles = true, LayeredDepth = Layered, Cascades = 2, Distance = 76, CasterReach = 42,
            Resolution = 512, ContactLength = 0, SplitBlend = .68f, Transition = .40f },
        new() { ReuseTiles = true, LayeredDepth = Layered, Cascades = 2, Distance = 94, CasterReach = 48,
            Resolution = 1024, ContactLength = .18f, SplitBlend = .68f, Transition = .43f },
        new() { ReuseTiles = true, LayeredDepth = Layered, Cascades = 3, Distance = 116, CasterReach = 58,
            Resolution = 1024, Softness = .067f, CacheMargin = .16f, SplitBlend = .50f, Transition = .43f },
        new() { ReuseTiles = true, LayeredDepth = Layered, Cascades = 4, Distance = 148, CasterReach = 72,
            Resolution = 2048, Softness = .067f, SplitBlend = .63f, Transition = .44f }
    ];
    static readonly TemporalAntialiasing temporal = new(.84f) { ShareDepth = true };
    static readonly AmbientOcclusion contact = new(.55f, 1.35f, 10) { HalfResolution = true }, fullOcclusion = new(.55f, 1.35f, 16);
    static readonly ScreenReflections rays = new(.6f, 21, 12, MaxRoughness: .34f) { VarySteps = true },
        fineRays = new(.66f, 30, 28, MaxRoughness: .43f) { VarySteps = true };
    static readonly Bloom glow = new(Threshold: 1.6f, Intensity: .11f);
    static readonly DepthOfField focus = new(8.1f, 4.3f, .003f);
    readonly DetailStream surfaces = new() { Ahead = 110, Loads = 4 };
    static readonly ColorGrading NormalGrade = new(Temperature: .035f, Contrast: 1.055f, Saturation: .89f)
        { Lift = new(.004f, .006f, .009f) };
    static readonly ColorGrading RainGrade = new(Temperature: .065f, Contrast: 1.13f, Saturation: 1.2f)
        { Lift = new(.002f, .003f, .006f) };
    readonly Scene world = new()
    {
        Lens = new Lens(Vignette: .18f),
        Grading = NormalGrade,
        LiveReflectionBudget = 1
    };

    // Prepare the actual mirror, water and cabin materials. An empty camera
    // view used to prepare the shaders but left the first switch to build and
    // upload the dashboard, hands and windscreen while audio was running.
    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        if (!OperatingSystem.IsBrowser() || world.Batches.Count == 0) yield break;
        var weather = world.Weather;
        var motion = world.MotionBlur;
        int batches = world.Batches.Count;
        int views = world.Views.Count;
        try
        {
            world.Weather = Rainfall;
            world.MotionBlur = new MotionBlur(.155f);
            PrepareCockpit();
            // Build deformation buffers once. Share materials, never live vertices.
            for (int model = 0; model < Garage.Length; model++)
                if (model != car.Model)
                    foreach (var panel in Coachwork(model).Panels)
                        world.Batches.Add(bodyPose.Bind(panel, panel.Maps?.Translucent == true ? RenderPass.Transparent : RenderPass.Both));
            PrepareStarts();
            // Shade the map and sample all three profiles before the first
            // region click competes with the browser audio refill.
            _ = HoodRelief.Value;
            _ = HoodPlots.Value;
            yield return world;
        }
        finally
        {
            world.Weather = weather;
            world.MotionBlur = motion;
            world.Batches.RemoveRange(batches, world.Batches.Count - batches);
            world.Views.RemoveRange(views, world.Views.Count - views);
            mirrorTick = -2;
        }
    }

    void PrepareStarts()
    {
        // Borrow only the drawing inputs, restoring them before yielding to
        // the host. No commands, markers, times or records advance here.
        var saved = car;
        try
        {
            car.Camera = 5;
            for (int stage = 0; stage < starts.Length; stage++)
            {
                car.Stage = stage;
                if (built != stage) BuildPass();
                if (stage != saved.Stage)
                {
                    world.Batches.Add(SkyFor(stage).Dome());
                    AppendRoad(world, 0, true);
                    if (stage >= 3) HoodHorizon(world);
                }
            }
            mirrorTick = -2;
            Cockpit(world, Identity, 1);
        }
        finally
        {
            car = saved;
            if (built != saved.Stage) BuildPass();
        }
    }

    static readonly Weather Rainfall = new()
    {
        // Keep standing water distinct from the thinner film on foliage and gravel.
        Rain = .32f, Wetness = .48f, Puddles = .26f, PuddleSize = 1.63f,
        StreakWeight = .31f, Wind = new(-1, 1)
    };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        if (built != car.Stage)
        {
            mirrorTick = -2;
            BuildPass();
        }
        float Mix(float a, float b) => a + (b - a) * blend;
        float s = Mix(last.S, car.S), x = Mix(last.X, car.X), heading = Mix(last.Heading, car.Heading);
        bool mountain = car.Stage >= 3 && !inGarage;
        float yawAtCar = mountain ? HoodYaw(car.Stage, s) : 0;
        Vector3 pos = MapPoint(new(x, Height(s) + .025f, -s));
        float slope = Atan((Height(s + 1) - Height(s - 1)) * .5f);
        var current = car;
        if (!current.Settled) current.Settle();
        var before = last.Settled && car.Hits == last.Hits ? last : current;
        var chassis = MapPose(CreateRotationY(-heading) * CreateTranslation(x, 0, -s));
        float rollAngle = Mix(before.Roll, current.Roll), pitch = Mix(before.Pitch, current.Pitch);
        if (current.Tumbling != before.Tumbling) rollAngle = current.Roll;
        var frame = CreateTranslation(0, -.61f, 0) * CreateRotationZ(rollAngle) * CreateRotationX(pitch) * CreateTranslation(0, Mix(before.BodyY, current.BodyY) + .61f, 0) * chassis;
        if (inGarage)
        {
            // Floor of the inspection bay is level. Never transfer the opening
            // road's gradient to the hub mounts, or mutate simulation state.
            before.Hubs = current.Hubs = new Vector4(-.013f);
            frame = CreateTranslation(0, -.013f, 0);
            chassis = Identity;
        }
        float angle = yawAtCar + car.Course + .23f * Sin(Atan(Slope(s)) - car.Course);
        Vector3 axis = new(Sin(angle), 0, -Cos(angle));
        bool showroom = countdown < 0 && (!cameraChosen || inGarage);
        bool wide = car.Camera == 1;
        float back = wide ? 9.4f : 6.82f;
        var eye = pos - axis * back + Vector3.UnitY * ((wide ? 4.03f : 2.63f) - slope * back);
        var target = pos + axis * 8 + Vector3.UnitY * ((wide ? .34f : .8f) + 8 * slope);
        float fov = (wide ? .91f : .818f) + Min(48, Abs(car.Speed)) * .00325f;
        bool casualChase = car.Casual && car.Camera == 0 && !showroom;
        if (showroom)
        {
            PreviewCamera(aspect, blend, out eye, out target, out fov);
            if (mountain)
            {
                var origin = CreateRotationY(-yawAtCar) * CreateTranslation(pos);
                eye = Vector3.Transform(eye, origin);
                target = Vector3.Transform(target, origin);
            }
        }
        else if (casualChase && !car.Tumbling)
        {
            // Follow the path of travel so the tail can swing across the frame.
            // Aim a little into the turn without banking the horizon.
            float pace = Min(1, Abs(Mix(last.Speed, car.Speed)) / 40);
            float course = Mix(last.Course, car.Course);
            float slip = Sin(heading - course);
            float follow = course + .15f * slip + .2f * Sin(Atan(Slope(s)) - course);
            Vector3 along = new(Sin(follow + yawAtCar), 0, -Cos(follow + yawAtCar));
            Vector3 right = new(-along.Z, 0, along.X);
            float bend = Sin((mountain ? HoodYaw(car.Stage, s + 8 + 7 * pace) - yawAtCar : Atan(Slope(s + 8 + 7 * pace))) - follow);
            float lead = Math.Clamp(2.6f * bend + .66f * slip + .52f * pace * Mix(previousWheelTurn, wheelTurn), -1.6f, 1.6f);
            back = 6.31f + .42f * pace;
            eye = pos - along * back + Vector3.UnitY * (2.53f - slope * back);
            target = pos + along * 8 + right * lead + Vector3.UnitY * (.82f + 8 * slope);
            fov = .82f + .19f * pace;
        }
        else if (car.Camera == 6)
        {
            float phase = (Tick - cameraChanged + blend) * .0065f;
            eye = Vector3.Transform(new(-5.26f * Sin(phase + .81f), 1.52f + .42f * Sin(phase), -5.26f * Cos(phase + .81f)), frame);
            target = Vector3.Transform(new(0, .79f, 0), frame);
            fov = .68f;
        }
        else if (car.Camera >= 2)
        {
            Vector3 anchor = car.Camera switch
            {
                2 => car.Model == 4 ? new(0, 2.035f, .23f) : new(0, 1.805f, .63f),
                3 => new(0, 1.19f, -.89f),
                4 => new(0, .49f, car.Model >= 2 ? -2.44f : -2.12f),
                _ => DriverEye(before, current, blend)
            };
            eye = Vector3.Transform(anchor, frame);
            target = eye + Vector3.TransformNormal(new(0, car.Camera == 4 ? -.01f : -.085f, -1), frame);
            fov = car.Camera == 5 ? 1.108f : 1.005f;
        }
        if (car.Tumbling && car.Camera is 0 or 1 or 6)
        {
            var center = Vector3.Transform(new(0, .61f, 0), frame);
            float a = yawAtCar + Atan(Slope(s));
            eye = center + new Vector3(-6 * Sin(a), 2.6f, 6 * Cos(a));
            target = center;
        }
        var up = !showroom && car.Camera is >= 2 and <= 5 ? Vector3.TransformNormal(Vector3.UnitY, frame) : Vector3.UnitY;
        if (casualChase)
        {
            float phase = Tick - 1 + blend;
            eye += new Vector3(Sin(phase * .93f), Cos(phase * .71f), 0) * Mix(last.Impact, car.Impact) * .028f;
        }
        else if (car.Camera != 5) eye += new Vector3(Sin(Tick * 3.6f), Cos(Tick * 2.7f), 0) * car.Impact * .09f;
        // Keep the fitted cascade matrices between draws. A fresh Scene forces every
        // tile to follow every small camera movement, even with ReuseTiles enabled.
        Scene scene = world;
        scene.Batches.Clear();
        // Native captures wait for complete mips. Web file exports promote their
        // previews independently through the browser's texture workers.
        surfaces.Wait = blend == 1;
        scene.Details = surfaces;
        scene.Views.Clear();
        scene.LiveReflections.Clear();
        scene.ViewProjection = CreateLookAt(eye, target, up) * CreatePerspectiveFieldOfView(fov, aspect, .035f, car.Stage >= 3 && !inGarage ? 34500 : 960);
        scene.CameraShot = (inGarage ? 1600 + inspection : showroom ? 8 : car.Camera) + 10 * car.Stage + 10 * Names.Length * (car.Model + Garage.Length * (int)_detail);
        scene.SunShadows = Sun[(int)_detail];
        scene.Weather = car.Stage switch
        {
            2 when car.Camera == 5 => Rainfall with
            {
                Shelters = [new(pos + new Vector3(-.82f, 1.52f, -1.4f), pos + new Vector3(.82f, 1.62f, 1.28f))]
            },
            2 => Rainfall,
            _ => null
        };
        scene.Grading = car.Stage == 2 ? RainGrade : NormalGrade;
        scene.Temporal = temporal;
        scene.MotionBlur = blur && _detail != Detail.Low && Abs(car.Speed) > 14 ? new MotionBlur(.155f) : null;
        scene.Atmosphere = new Atmosphere
        {
            Density = car.Stage switch { 1 => .0019f, 2 => .0023f, >= 3 => .00166f, _ => .0051f },
            Falloff = car.Stage >= 3 ? .0095f : .028f, Distance = 670, Height = Height(s), SunIntensity = car.Stage switch { 4 => .46f, 5 => .72f, _ => 1.14f },
            Anisotropy = car.Stage >= 4 ? .30f : .48f, HalfResolution = true, Steps = FogSteps[(int)_detail]
        };
        scene.Reflections = _detail switch
        {
            Detail.Ultra => fineRays,
            Detail.High => rays,
            Detail.Medium when car.Stage == 2 => rays,
            _ => null
        };
        scene.AmbientOcclusion = _detail switch
        {
            Detail.Low => null, Detail.Ultra => fullOcclusion, _ => contact
        };
        scene.Bloom = _detail == Detail.Low ? null : glow;
        scene.DepthOfField = showroom && _detail >= Detail.High ? focus : null;
        var light = SkyFor(car.Stage);
        scene.Lighting = new(Lighting.DirectionalShadow(pos, light.LightDirection, 56), new(eye, Tick / 60f), new(Vector3.UnitY, 1), default, default);
        light.Apply(scene, car.Stage switch { 1 => .49f, 2 => .27f, >= 3 => .54f, _ => .55f });
        scene.LocalLights = [];
        if (inGarage) BayLighting(scene, eye);
        else if (showroom && _detail != Detail.Low) scene.LiveReflections.Add(mountain ? routeLight[0] : garage);
        else if (_detail >= Detail.High && car.Camera is 0 or 1 or 2 or 3 or 6)
        {
            // Fade to the sky and screen-space reflection at a cell boundary.
            // Capture scenery only. The moving car would occlude its own probe.
            var cell = Math.Max((int)Round(s / LightSpacing), 0);
            scene.LiveReflections.Add(Probe(cell));
        }
        bool reverseView = car.Tumbling || car.Camera is 5 or 6 || showroom;
        if (!inGarage)
        {
            AppendRoad(scene, s, reverseView);
            if (car.Stage >= 3) HoodHorizon(scene);
        }
        int vehicleStart = scene.Batches.Count;
        if (car.Camera == 5 && !showroom)
        {
            Instruments(library!, cockpitFinish);
            Cockpit(scene, frame, blend);
        }
        else
        {
            mirrorTick = -2;
            Shell(scene, frame);
            Fragments(scene, frame);
            Badges(scene, frame);
            Wheels(scene, frame, chassis, before, current, blend);
            if (car.Speed > 8 && !car.Done && !car.Tumbling && car.Camera is 0 or 1 or 6)
                Spray(scene, blend, pos, axis, eye, up, slope);
        }
        for (int i = vehicleStart; i < scene.Batches.Count; i++)
            scene.Batches[i] = scene.Batches[i] with
            {
                Layers = 2,
                // High's first blend starts at 11.2 m, beyond the car in
                // the close driving views. Keep the next tile static.
                ShadowCascades = _detail == Detail.High && !car.Tumbling && !showroom && car.Camera is 0 or 2 or 3 or 4 or 5
                    ? 1 : car.Camera == 1 ? Batch.AllCascades : 3
            };
        if (!inGarage) DrawTrackside(scene);
        scene.SortTransparent(eye);
        Display(scene, aspect);
        return scene;
    }

    static string Time(int t) => $"{t / 3600:00}:{t / 60 % 60:00}.{t % 60 * 100 / 60:00}";
}
