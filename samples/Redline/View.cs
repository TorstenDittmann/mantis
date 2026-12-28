using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        if (built != car.Stage) BuildPass();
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
        if (showroom)
        {
            eye = new(-6.05f, 1.27f, 5.41f);
            target = new(-1.08f, .96f, -.36f);
            fov = .559f;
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
                _ => new(-.334f, 1.267f, .274f)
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
        eye += new Vector3(Sin(Tick * 3.6f), Cos(Tick * 2.7f), 0) * car.Impact * .09f;
        Scene scene = new()
        {
            ViewProjection = CreateLookAt(eye, target, up) * CreatePerspectiveFieldOfView(fov, aspect, .035f, 550),
            CameraShot = showroom ? 8 : car.Camera,
            SunShadows = new SunShadows { ReuseTiles = true, Distance = 86, CasterReach = 64, Softness = .087f, Resolution = 2048 },
            Weather = car.Stage switch { 1 => new Weather { Snow = .29f, FlakeVariety = .85f, Wind = new(2.4f, .7f) }, 2 => new Weather { Rain = .29f, Wetness = .62f, Puddles = .205f, PuddleSize = 1.43f, StreakWeight = .31f, Wind = new(-1, 1), Shelters = car.Camera == 5 ? [new(pos + new Vector3(-.82f, 1.52f, -1.4f), pos + new Vector3(.82f, 1.62f, 1.28f))] : [] }, _ => null },
            Temporal = new TemporalAntialiasing(.81f) { ShareDepth = true },
            MotionBlur = Abs(car.Speed) > 14 ? new MotionBlur(.19f) : null,
            Atmosphere = new Atmosphere { Density = car.Stage == 1 ? .007f : .0066f, Falloff = .034f, Distance = 360, Height = Height(s), SunIntensity = 1.14f, Anisotropy = .48f, HalfResolution = true },
            Reflections = new ScreenReflections(.61f, 25, 17, MaxRoughness: .39f) { VarySteps = true },
            Bloom = new Bloom(Threshold: 1.4f, Intensity: .18f),
            AmbientOcclusion = new AmbientOcclusion(.68f, 1.38f),
            Lens = new Lens(Vignette: .23f),
            DepthOfField = showroom ? new DepthOfField(8.1f, 4.3f, .006f) : null,
            Grading = new ColorGrading(Temperature: .055f, Contrast: 1.09f, Saturation: .86f) { Lift = new(.003f, .006f, .012f) }
        };
        var light = sky.At(car.Stage switch { 1 => 15, 2 => 16, _ => 15.42 }, new SkyWeather(car.Stage == 0 ? .13f : .6f, .23f));
        scene.Lighting = new(Lighting.DirectionalShadow(pos, light.LightDirection, 56), new(eye, Tick / 60f), new(Vector3.UnitY, 1), default, default);
        light.Apply(scene, car.Stage == 1 ? .22f : .55f);
        if (showroom) { scene.LiveReflections.Add(garage); scene.LiveReflectionBudget = 1; }
        else if (car.Camera is 0 or 1 or 2 or 3 or 6)
        {
            // Fade to the sky and screen-space reflection at a cell boundary.
            // Capture scenery only. The moving car would occlude its own probe.
            var cell = Math.Clamp((int)Round(s / LightSpacing), 0, routeLight.Count - 1);
            scene.LiveReflections.Add(routeLight[cell]);
            scene.LiveReflectionBudget = 1;
        }
        bool reverseView = car.Tumbling || car.Camera is 5 or 6 || showroom;
        foreach (var strip in roadside)
        {
            float distance = strip.At - s;
            if (distance < (reverseView ? -147 : -71) || distance > 165) continue;
            if (Abs(distance) < strip.Radius) scene.Batches.Add(strip.Near);
            else if (strip.Far is { } far) scene.Batches.Add(far);
        }
        foreach (var (at, batches) in sections)
            if (at >= s - (reverseView ? 155 : 104) && at < s + 162) scene.Batches.AddRange(batches);
        foreach (var (at, batches) in closeScenery)
            if (at >= s - 28 && at < s + 61) scene.Batches.AddRange(batches);
        int vehicleStart = scene.Batches.Count;
        if (car.Camera == 5) Cockpit(scene, frame);
        else
        {
            Shell(scene, frame);
            Fragments(scene, frame);
            scene.Add(plate, CreateTranslation(Crumple(car.Coupe ? new(0, .639f, 2.20f) : new(0, .708f, 2.021f), car.Cage)) * frame, Coal);
            if (!car.Coupe) scene.Add(logo, CreateRotationX(-.69f) * CreateTranslation(0, 1.084f, 1.733f) * frame, Snow);
            foreach (int side in new[] { -1, 1 })
            {
                foreach (int end in new[] { -1, 1 })
                {
                    int corner = Car.Corner(side, end);
                    float hub = Mix(before.Hubs[corner], current.Hubs[corner]);
                    var roll = CreateRotationZ(-side * PI / 2) * CreateRotationX(-Mix(last.Spin, car.Spin))
                        * CreateRotationY(end < 0 ? -car.WheelAngle : 0) * CreateTranslation(.861f * side, hub + .36f, end * 1.26f);
                    var rigidWheel = CreateRotationZ(-side * PI / 2) * CreateRotationX(-Mix(last.Spin, car.Spin)) * CreateRotationY(end < 0 ? -car.WheelAngle : 0) * CreateTranslation(side * .861f, .36f, end * 1.26f) * frame;
                    scene.Batches.AddRange(wheel.Instantiate(car.Tumbling ? rigidWheel : roll * chassis));
                }
                if (car.Brake && car.Coupe) scene.Add(boss, CreateScale(.072f, .014f, .072f) * CreateRotationX(PI / 2) * CreateTranslation(Crumple(new(.666f * side, .687f, 2.235f), car.Cage)) * frame, new(2, .015f, .009f, 1));
                else if (car.Brake) scene.Add(lamp, CreateTranslation(Crumple(new(side * .538f, .807f, 2.021f), car.Cage)) * frame, Vector4.One);
                if (car.Speed > 8 && !car.Done && !car.Tumbling)
                    for (int i = 0; i < 22; i++)
                    {
                        float t = ((Tick + blend + i * 17) % 38) / 38;
                        float strength = Math.Clamp(.23f + car.Skid * 1.2f + (car.Loose || car.Slide ? .42f : 0), .23f, 1);
                        float trail = 1.72f + t * Min(11, car.Speed * .49f);
                        float spread = .85f + t * (1.1f + .66f * Sin(7 * i));
                        Vector3 p = pos - axis * trail + new Vector3(side * spread + .13f * Sin(i * 13), .12f + .94f * t * t + (.11f + .34f * t) * Cos(11 * i) - slope * trail, 0);
                        if (i % 4 == 0 && t < .52f) scene.Add(dust, CreateScale(.012f + .009f * Sin(i)) * CreateTranslation(p), new(.22f, .16f, .092f, 1));
                        if (Vector3.DistanceSquared(eye, p) < 1) continue;
                        float radius = (.37f + 2.72f * t) * (.7f + .55f * strength);
                        float opacity = (1 - t) * (.12f + .35f * strength) * Math.Clamp((car.Speed - 8) * .17f, 0, 1);
                        Vector3 tint = car.Stage switch { 1 => new(.89f, .94f, 1), 2 => new(.27f, .13f, .068f), _ => new(.76f, .563f, .392f) };
                        var transform = CreateScale(radius, radius * .79f, 1) * CreateRotationZ(i * 1.86f + side * t) * CreateBillboard(p, eye, up, axis);
                        scene.Batches.Add(new Batch(mist, [new(transform, new Vector4(tint, opacity))]) { Passes = RenderPass.Transparent, SoftDistance = .28f });
                    }
            }
        }
        for (int i = vehicleStart; i < scene.Batches.Count; i++)
            scene.Batches[i] = scene.Batches[i] with { Layers = 2 };
        DrawTrackside(scene);
        scene.SortTransparent(eye);
        Display(scene, aspect);
        return scene;
    }

    static string Time(int t) => $"{t / 3600:00}:{t / 60 % 60:00}.{t % 60 * 100 / 60:00}";
    void Display(Scene scene, float aspect)
    {
        hud.Begin(aspect);
        float w = hud.Width, h = hud.Height, m = w / 2;
        Vector4 dark = Coal with { W = .91f }, gold = new(1, .72f, .053f, 1);
        void Text(string label, float x, float y, float size, Vector4 color, bool center = false)
        {
            var line = TextLayout.Create(label, new TextStyle(face, size));
            hud.Text(line, x - (center ? line.Width / 2 : 0), y, color);
        }
        if (countdown < 0 && !cameraChosen)
        {
            float left = w * .05f, y = h * .3f;
            hud.Fill(new(left - 10, y - 18, 189, 175), Coal with { W = .86f });
            hud.Fill(new(left - 10, y - 18, 3, 175), Ember);
            Text("REDLINE", left, y - 13, 34, Snow);
            Text($"RALLY    /    STAGE  0{car.Stage + 1}", left + 2, y + 26, 10, gold);
            Text(Names[car.Stage], left, y + 46, 21, Snow);
            Text(Best > 0 ? $"BEST    {Time(Best)}" : car.Stage switch { 1 => "SNOW    /    LOW GRIP", 2 => "CLAY    /    TECHNICAL", _ => "GRAVEL    /    FOREST" }, left + 2, y + 72, 10, Snow);
            hud.Fill(new(left, y + 94, 160, 1), Snow with { W = .36f });
            Text("A / D   STAGE       W   START", left + 2, y + 101, 11, gold);
            Text("F   VIEW     C   COCKPIT     SPACE   SLIDE", left + 2, y + 118, 8, Snow);
            Text(car.Coupe ? "V   /   KESTREL GT" : "V   /   LYNX RS", left + 2, y + 137, 11, gold);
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
            Text(car.Done ? $"FINISH   /   {Time(car.Clock + car.Penalty)}" : countdown < 0 ? $"<   {Names[car.Stage]}   >" : $"REDLINE    /    {1 + (countdown - 1) / 60}", m, panelY + 1, 20, Snow, true);
            Text(car.Done ? $"+{car.Penalty / 60}s  PENALTIES      X  /  STAGE SELECT" : countdown < 0 ? "A / D   SELECT STAGE          W   START" : "WASD   DRIVE     F   VIEW     R   RECOVER     X   RESTART", m, panelY + 26, 9, gold, true);
        }
        else
        {
            // Short road book in the lower left. Keep the route at the same
            // scale across all stages so the distance between bends is legible.
            Vector2 Map(float station) => new(55 + (Road(station) - car.X) * .52f, h - 50 - (station - car.S) * .52f);
            Span<Vector2> path = stackalloc Vector2[46];
            int count = 0;
            for (int i = -5; i <= 40 && car.S + i * 4 <= Length; i++) path[count++] = Map(car.S + i * 4);
            hud.Polyline(path[..count], 5, Coal with { W = .73f });
            hud.Polyline(path[..count], 2.2f, Snow);
            hud.Ring(new(55, h - 50), 3, 3.9f, Ember);
            int d = 0;
            while (d < 130 && Abs(Bend(car.S + d)) < .23f) d += 5;
            float turn = Bend(car.S + d);
            string note = Length - car.S < d + 12 ? "FINISH" : d == 130 ? "FLAT" : $"{(turn > 0 ? "RIGHT" : "LEFT")}  {Math.Clamp(7 - (int)(Abs(Bend(car.S + d + 10)) * 9), 2, 6)}";
            hud.Fill(new(m - 49, 15, 98, 36), dark);
            Text(note, m, 15, 17, gold, true);
            Text($"{(int)Min(d, Length - car.S)} M", m, 36, 10, Snow, true);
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
