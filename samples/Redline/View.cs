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
    readonly DetailStream surfaces = new() { Ahead = 28 };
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
            // Split the second car's deformable panels and upload its paint
            // along with the selected one. Do not share live vertex arrays.
            foreach (var panel in Coachwork(!car.Coupe).Panels)
                world.Batches.Add(bodyPose.Bind(panel, panel.Maps?.Translucent == true ? RenderPass.Transparent : RenderPass.Both));
            PrepareStarts();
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
        Vector3 pos = new(x, Height(s) + .025f, -s);
        float slope = Atan((Height(s + 1) - Height(s - 1)) * .5f);
        var current = car;
        if (!current.Settled) current.Settle();
        var before = last.Settled && car.Hits == last.Hits ? last : current;
        var chassis = CreateRotationY(-heading) * CreateTranslation(x, 0, -s);
        float rollAngle = Mix(before.Roll, current.Roll), pitch = Mix(before.Pitch, current.Pitch);
        if (current.Tumbling != before.Tumbling) rollAngle = current.Roll;
        var frame = CreateTranslation(0, -.61f, 0) * CreateRotationZ(rollAngle) * CreateRotationX(pitch) * CreateTranslation(0, Mix(before.BodyY, current.BodyY) + .61f, 0) * chassis;
        float angle = car.Course + .23f * Sin(Atan(Slope(s)) - car.Course);
        Vector3 axis = new(Sin(angle), 0, -Cos(angle));
        bool showroom = countdown < 0 && !cameraChosen;
        bool wide = car.Camera == 1;
        float back = wide ? 9.4f : 6.82f;
        var eye = pos - axis * back + Vector3.UnitY * ((wide ? 4.03f : 2.63f) - slope * back);
        var target = pos + axis * 8 + Vector3.UnitY * ((wide ? .34f : .8f) + 8 * slope);
        float fov = (wide ? .91f : .818f) + Min(48, Abs(car.Speed)) * .00325f;
        bool casualChase = car.Casual && car.Camera == 0 && !showroom;
        if (showroom)
        {
            eye = new(-6.05f, 1.27f, 5.41f);
            target = new(-1.08f, .96f, -.36f);
            fov = .559f;
        }
        else if (casualChase && !car.Tumbling)
        {
            // Follow the path of travel so the tail can swing across the frame.
            // Aim a little into the turn without banking the horizon.
            float pace = Min(1, Abs(Mix(last.Speed, car.Speed)) / 40);
            float course = Mix(last.Course, car.Course);
            float slip = Sin(heading - course);
            float follow = course + .15f * slip + .2f * Sin(Atan(Slope(s)) - course);
            Vector3 along = new(Sin(follow), 0, -Cos(follow));
            Vector3 right = new(-along.Z, 0, along.X);
            float bend = Sin(Atan(Slope(s + 8 + 7 * pace)) - follow);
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
                2 => new(0, 1.805f, .63f),
                3 => new(0, 1.19f, -.89f),
                4 => new(0, .49f, -2.12f),
                _ => DriverEye(before, current, blend)
            };
            eye = Vector3.Transform(anchor, frame);
            target = eye + Vector3.TransformNormal(new(0, car.Camera == 4 ? -.01f : -.085f, -1), frame);
            fov = car.Camera == 5 ? 1.108f : 1.005f;
        }
        if (car.Tumbling && car.Camera is 0 or 1 or 6)
        {
            var center = Vector3.Transform(new(0, .61f, 0), frame);
            float a = Atan(Slope(s));
            eye = center + new Vector3(-6 * Sin(a), 2.6f, 6 * Cos(a));
            target = center;
        }
        var up = car.Camera is >= 2 and <= 5 ? Vector3.TransformNormal(Vector3.UnitY, frame) : Vector3.UnitY;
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
        scene.ViewProjection = CreateLookAt(eye, target, up) * CreatePerspectiveFieldOfView(fov, aspect, .035f, 550);
        scene.CameraShot = (showroom ? 8 : car.Camera) + 10 * car.Stage + (car.Coupe ? 30 : 0) + 60 * (int)_detail;
        scene.SunShadows = Sun[(int)_detail];
        scene.Weather = car.Stage switch
        {
            1 => new Weather { Snow = .29f, FlakeVariety = .85f, Wind = new(2.4f, .7f) },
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
            Density = car.Stage switch { 1 => .007f, 2 => .0023f, _ => .0051f },
            Falloff = .034f, Distance = 360, Height = Height(s), SunIntensity = 1.14f,
            Anisotropy = .48f, HalfResolution = true, Steps = FogSteps[(int)_detail]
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
        light.Apply(scene, car.Stage switch { 1 => .22f, 2 => .27f, _ => .55f });
        if (showroom && _detail != Detail.Low) scene.LiveReflections.Add(garage);
        else if (_detail >= Detail.High && car.Camera is 0 or 1 or 2 or 3 or 6)
        {
            // Fade to the sky and screen-space reflection at a cell boundary.
            // Capture scenery only. The moving car would occlude its own probe.
            var cell = Math.Clamp((int)Round(s / LightSpacing), 0, routeLight.Count - 1);
            scene.LiveReflections.Add(routeLight[cell]);
        }
        bool reverseView = car.Tumbling || car.Camera is 5 or 6 || showroom;
        AppendRoad(scene, s, reverseView);
        int vehicleStart = scene.Batches.Count;
        if (car.Camera == 5)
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
        DrawTrackside(scene);
        scene.SortTransparent(eye);
        Display(scene, aspect);
        return scene;
    }

    static string Time(int t) => $"{t / 3600:00}:{t / 60 % 60:00}.{t % 60 * 100 / 60:00}";
    // Keep one layout per label slot. The clock and changing readouts
    // replace their old layout rather than growing a cache for every value.
    readonly List<TextLayout> hudLines = [];
    readonly List<(HudRect Rect, string Action)> menuTargets = [];
    public override string? PointerAction(float x, float y)
    {
        if (countdown >= 0) return null;
        var point = hud.Point(new(x, y));
        foreach (var target in menuTargets)
            if (target.Rect.Contains(point)) return target.Action;
        return null;
    }

    void Display(Scene scene, float aspect)
    {
        hud.Begin(aspect);
        float w = hud.Width, h = hud.Height, m = w / 2;
        Vector4 dark = Coal with { W = .91f }, gold = new(1, .72f, .053f, 1);
        int slot = 0;
        void Text(string label, float x, float y, float size, Vector4 color, bool center = false)
        {
            var line = slot < hudLines.Count ? hudLines[slot] : null;
            if (line == null || line.Text != label || line.Style.Size != size || line.Style.Typeface != face)
            {
                line = TextLayout.Create(label, new TextStyle(face, size));
                if (slot == hudLines.Count) hudLines.Add(line);
                else hudLines[slot] = line;
            }
            slot++;
            hud.Text(line, x - (center ? line.Width / 2 : 0), y, color);
        }
        menuTargets.Clear();
        if (countdown < 0)
        {
            float left = 20, top = h * .5f - 154, x = left + 12, y = top;
            var muted = new Vector4(.67f, .72f, .73f, 1);
            var key = new Vector4(.17f, .20f, .21f, 1);
            var rule = Snow with { W = .23f };
            void Button(float bx, float by, float width, float height, string action, Vector4 tint)
            {
                HudRect rect = new(bx, by, width, height);
                menuTargets.Add((rect, action));
                hud.Fill(rect, tint);
            }
            hud.Fill(new(left, y, 218, 271), Coal with { W = .94f });
            hud.Fill(new(left, y, 218, 2), Ember);
            for (int stage = 0; stage < Names.Length; stage++)
                hud.Fill(new(x + 66 * stage, y + 45, 62, 2), stage == car.Stage ? gold : rule);
            Button(x, y + 57, 24, 24, "Left", key);
            Button(x + 170, y + 57, 24, 24, "Right", key);
            hud.Fill(new(x, y + 119, 194, 1), rule);
            Button(x, y + 126, 194, 26, "Vault", key);
            Button(x, y + 155, 194, 26, "Sprint", key);
            bool cabin = !cameraChosen || car.Camera == 5;
            Button(x, y + 184, 125, 26, "Interact", key);
            Button(x + 128, y + 184, 66, 26, cabin ? "Reload" : "Crouch", key);
            Button(x, y + 221, 194, 37, "Forward", gold);
            hud.Fill(new(x + 7, y + 227, 25, 25), Coal);
            float foot = top + 284;
            Button(left, foot, 86, 26, "Inventory", dark);
            Button(left + 88, foot, 92, 26, "Aim", dark);
            Button(left + 182, foot, 138, 26, "Prone", dark);
            hud.Fill(new(left + 322, foot, 278, 26), dark);

            Text("REDLINE", x, y + 7, 26, Snow);
            Text("RALLY", x + 114, y + 7, 26, Ember);
            Text("A", x + 12, y + 60, 13, Snow, true);
            Text($"STAGE   0{car.Stage + 1}   /   03", x + 97, y + 61, 11, gold, true);
            Text("D", x + 182, y + 60, 13, Snow, true);
            Text(Names[car.Stage], x + 97, y + 78, 20, Snow, true);
            string surface = car.Stage switch { 1 => "SNOW", 2 => "WET CLAY", _ => "GRAVEL" };
            string record = Best > 0 ? $"    /    BEST  {Time(Best)}" : "";
            Text($"1.80 KM    /    {surface}{record}", x + 97, y + 103, 9, muted, true);
            Text("V", x + 9, y + 132, 11, gold);
            Text("CAR", x + 48, y + 133, 10, muted);
            Text(car.Coupe ? "KESTREL GT" : "LYNX RS", x + 94, y + 131, 12, Snow);
            Text("SHIFT", x + 9, y + 161, 11, gold);
            Text("MODE", x + 48, y + 162, 10, muted);
            Text(car.Casual ? "CASUAL" : "SIMULATION", x + 94, y + 160, 12, Snow);
            Text("F", x + 9, y + 190, 11, gold);
            Text(Cameras[cameraChosen ? car.Camera : 5], x + 48, y + 189, 12, Snow);
            Text(cabin ? "R" : "C", x + 136, y + 190, 11, gold);
            Text(cabin ? "CHASE" : "CABIN", x + 151, y + 191, 10, Snow);
            Text("W", x + 19, y + 230, 14, gold, true);
            Text("START STAGE", x + 112, y + 228, 17, Coal, true);
            Text($"G    {QualityNames[(int)_detail]}", left + 43, foot + 6, 10, Snow, true);
            Text($"B    BLUR  {(blur && _detail != Detail.Low ? "ON" : "OFF")}", left + 134, foot + 6, 10, Snow, true);
            Text($"Z    ASSIST  {AssistNames[car.Assist]}", left + 251, foot + 6, 10, Snow, true);
            Text("S   BRAKE      SPACE   HANDBRAKE      X   MENU", left + 461, foot + 6, 10, Snow, true);
            hud.AppendTo(scene);
            return;
        }
        hud.Fill(new(15, 14, 128, 46), dark);
        hud.Fill(new(15, 14, 3, 46), Ember);
        Text($"SS 0{car.Stage + 1}   /   {Names[car.Stage]}", 25, 17, 10, gold);
        Text(Time(car.Clock + car.Penalty), 24, 28, 23, Snow);
        hud.Fill(new(15, 60, 128, 2), Snow);
        hud.Fill(new(15, 60, 128 * Max(0, car.S) / Length, 2), Ember);
        if (car.Camera != 5)
        {
            hud.Fill(new(w - 139, h - 64, 124, 48), dark);
            hud.Fill(new(w - 48, h - 64, 33, 48), Ember);
            Text($"{Abs(car.Speed) * 3.6f:000}", w - 135, h - 63, 29, Snow);
            Text("KM/H", w - 78, h - 43, 9, Snow);
            Text(car.Speed < -.1f ? "R" : car.Gear < 1 ? "N" : $"{car.Gear}", w - 32, h - 58, 25, Snow, true);
            for (int i = 0; i < 16; i++) hud.Fill(new(w - 133 + i * 5, h - 24, 4, 3), i < car.Rpm / 500 ? gold : Coal);
        }
        if (countdown != 0 || car.Done)
        {
            float panelY = car.Camera == 5 ? h * .32f : h - 112;
            if (Best > 0) Text($"PERSONAL BEST   {Time(Best)}", m, panelY - 18, 12, Snow, true);
            hud.Fill(new(m - 148, panelY, 296, 43), dark);
            var mode = car.Casual ? "CASUAL" : "SIMULATION";
            int light = 1 + (countdown - 1) / (car.Casual ? QuickStart / 3 : 60);
            Text(car.Done ? $"FINISH   /   {Time(car.Clock + car.Penalty)}" : $"{mode}    /    {light}", m, panelY + 1, 20, Snow, true);
            Text(car.Done ? $"+{car.Penalty / 60}s  PENALTIES      X  /  STAGE SELECT" : "WASD   DRIVE     F   VIEW     R   RECOVER     X   RESTART", m, panelY + 26, 9, gold, true);
            if (car.Done && bestDrift >= 3) Text($"BEST DRIFT    {bestDrift:0} M", m, panelY + 48, 13, gold, true);
        }
        else
        {
            // Short road book in the lower left. Keep the route at the same
            // scale across all stages so the distance between bends is legible.
            float mapY = h - (car.Camera == 5 ? 35 : 50);
            float mapScale = car.Camera == 5 ? .23f : .52f;
            Vector2 Map(float station) => new(55 + (Road(station) - car.X) * mapScale, mapY - (station - car.S) * mapScale);
            Span<Vector2> path = stackalloc Vector2[46];
            int count = 0;
            for (int i = -5; i <= 40 && car.S + i * 4 <= Length; i++) path[count++] = Map(car.S + i * 4);
            hud.Polyline(path[..count], 5, Coal with { W = .73f });
            hud.Polyline(path[..count], 2.2f, Snow);
            hud.Ring(new(55, mapY), 3, 3.9f, Ember);
            int d = 0;
            while (d < 130 && Abs(Bend(car.S + d)) < .23f) d += 5;
            float turn = Bend(car.S + d);
            string note = Length - car.S < d + 12 ? "FINISH" : d == 130 ? "FLAT" : $"{(turn > 0 ? "RIGHT" : "LEFT")}  {Math.Clamp(7 - (int)(Abs(Bend(car.S + d + 10)) * 9), 2, 6)}";
            hud.Fill(new(m - 49, 15, 98, 36), dark);
            Text(note, m, 15, 17, gold, true);
            Text($"{(int)Min(d, Length - car.S)} M", m, 36, 10, Snow, true);
            if (drift >= 3 || showDrift > 0)
            {
                hud.Fill(new(w - 125, 15, 110, 25), dark);
                Text(drift >= 3 ? $"DRIFT   {drift:0} M" : $"CLEAN   {lastDrift:0} M", w - 70, 18, 13, gold, true);
            }
            if (car.Clock < 55 || car.Loose || car.Clock - car.SplitAt < 145 && car.Split > 0)
            {
                hud.Fill(new(m - 74, 59, 148, 21), dark);
                Text(car.Clock < 55 ? "GO" : car.Loose ? "LOOSE SHOULDER" : $"SPLIT  {Time(car.Split)}", m, 61, 12, Snow, true);
            }
        }
        if (car.Penalty > 0) Text($"+{car.Penalty / 60}s  RECOVERY", 22, 65, 11, gold);
        if (car.ContactDelay > 0)
        {
            float alpha = car.ContactDelay / 18f;
            hud.Fill(new(0, 0, w, 4), Ember with { W = alpha });
            hud.Fill(new(0, h - 4, w, 4), Ember with { W = alpha });
        }
        if (Tick - preferenceAt < 108)
        {
            hud.Fill(new(m - 132, h - 38, 264, 20), dark);
            Text($"{QualityNames[(int)_detail]}     /     BLUR  {(blur && _detail != Detail.Low ? "ON" : "OFF")}     /     ASSIST  {AssistNames[car.Assist]}", m, h - 35, 10, Snow, true);
        }
        if (car.Inverted) Text("ROLLOVER     R   RECOVER", m, h - 84, 14, gold, true);
        if (car.Damage > 0) Text($"DAMAGE   {car.Damage}%", 22, 80, 11, Ember);
        if (Tick - cameraChanged < 110)
        {
            hud.Fill(new(16, h - 43, 94, 23), dark);
            Text(Cameras[car.Camera], 24, h - 40, 12, Snow);
        }
        hud.AppendTo(scene);
    }
}
