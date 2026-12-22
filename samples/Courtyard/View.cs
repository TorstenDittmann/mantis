using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Everything the picture depends on. It comes from the tick alone, so a seek draws the same frame.</summary>
internal readonly record struct Shown(int Condition, float Seconds, int Tick, CameraPose Camera, int Shot,
    float Door, float Gate, bool Key, float Lamp, float Shade, float Indoors);

/// <summary>Draws the square in one of its three conditions.</summary>
internal sealed class View
{
    private readonly Scene _scene = new();
    private readonly List<Batch> _fixed;
    private readonly ModelPose _entrance;
    private readonly int _hinge, _fixedCount;
    private readonly Matrix4x4 _closed;
    private readonly Mesh _gate, _bolt, _key, _wick, _drop, _flame;
    private readonly DynamicInstances _gates = new(1), _bolts = new(1), _keys = new(1), _flames = new(3), _wicks = new(Architecture.Lamps.Length + 1),
        _drops = new(8 * 26);
    private readonly Mesh _dome = Dome();
    private readonly (Mesh Dome, EnvironmentMap Square, ReflectionProbe[] Probes)?[] _lights = new (Mesh, EnvironmentMap, ReflectionProbe[])?[Mood.All.Length];
    private Mesh? _glass, _glassSource;
    private int _condition = -1;

    public View(Assets assets)
    {
        _fixed = Architecture.Build(assets.Mesh("lantern"));
        var doorway = assets.Scene("doorway");
        _entrance = doorway.CreatePose();
        _entrance.SetPlacement(CreateTranslation(0, 0, Level.DoorZ));
        _hinge = doorway.FindNode("LeafPivot");
        _closed = _entrance.GetLocal(_hinge);
        _entrance.Label(_hinge, "door");

        var m = new Mason(7);
        var iron = Mason.Tone(0x3c3f42);
        float width = Level.StairOuter - Level.West - .2f;
        // The gate hangs on the stair flank and opens toward the square. Its origin is the hinge.
        for (int i = 0; i <= 8; i++) m.Beam(Stuff.Iron, new(-i * width / 8, .08f, 0), new(-i * width / 8, 1.82f + .12f * Sin(i * PI / 8), 0), .018f, .018f, iron);
        foreach (float y in (ReadOnlySpan<float>)[.14f, 1, 1.72f]) m.Beam(Stuff.Iron, new(0, y, 0), new(-width, y, 0), .03f, .012f, iron, 0, Vector3.UnitZ);
        for (int i = 0; i < 8; i++)
        {
            var c = new Vector3(-(i + .5f) * width / 8, 1.36f, 0);
            for (int k = 0; k < 12; k++)
            {
                Vector3 P(int j) => c + new Vector3(Sin(j * Tau / 12) * .05f, Cos(j * Tau / 12) * .05f, 0);
                m.Beam(Stuff.Iron, P(k), P(k + 1), .012f, .012f, iron);
            }
        }
        _gate = m.Single(Stuff.Iron);
        m.Beam(Stuff.Brass, new(-width + .32f, 1.02f, -.03f), new(-width - .02f, 1.02f, -.03f), .022f, .022f, Mason.Tone(0xc79a4b));
        _bolt = m.Single(Stuff.Brass);
        // Key: a bow, a shank and a bit.
        for (int k = 0; k < 16; k++)
        {
            Vector3 P(int j) => new(0, Cos(j * Tau / 16) * .032f, Sin(j * Tau / 16) * .032f);
            m.Beam(Stuff.Brass, P(k), P(k + 1), .009f, .012f, Mason.Tone(0xd9ac58));
        }
        m.Beam(Stuff.Brass, new(0, -.03f, 0), new(0, -.17f, 0), .012f, .012f, Mason.Tone(0xd9ac58));
        m.Box(Stuff.Brass, new(-.004f, -.165f, 0), new(.004f, -.12f, .035f), Mason.Tone(0xd9ac58));
        _key = m.Single(Stuff.Brass);
        m.Turn(Stuff.Iron, default, 12, Vector3.One, false, (.006f, -.05f), (.022f, -.03f), (.03f, 0), (.02f, .05f), (.004f, .1f));
        var wick = m.Single(Stuff.Iron);
        _wick = new(wick.Vertices, wick.Indices) { Material = new(new(1, .8f, .5f, 1), 0, 1, new(1, .56f, .22f)) };
        _flame = new(wick.Vertices, wick.Indices) { Material = new(new(1, .5f, .2f, 1), 0, 1, new(1, .4f, .1f)) };
        m.Turn(Stuff.Water, default, 6, Vector3.One, false, (.001f, -.5f), (.4f, -.2f), (.5f, .05f), (.3f, .35f), (.001f, .5f));
        _drop = m.Single(Stuff.Water);
        _fixedCount = _fixed.Count;
    }

    private static Mesh Dome()
    {
        const int width = 48, height = 24;
        var vertices = new List<Vertex>();
        var uv = new List<Vector2>();
        var indices = new List<uint>();
        for (int j = 0; j <= height; j++)
        for (int i = 0; i <= width; i++)
        {
            var (u, v) = (i / (float)width, j / (float)height * .56f);
            var n = Mood.Toward(u, v);
            vertices.Add(new(n * 180, -n, Vector4.One, new(u, v)));
            uv.Add(new(u, v));
            if (i == 0 || j == 0) continue;
            uint k = (uint)(j * (width + 1) + i), up = k - width - 1;
            indices.AddRange([up - 1, k - 1, k, up - 1, k, up]);
        }
        // Face the camera from inside.
        var (a, b, c) = (vertices[(int)indices[600]].Position, vertices[(int)indices[601]].Position, vertices[(int)indices[602]].Position);
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), a) > 0)
            for (int i = 0; i < indices.Count; i += 3) (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
        return new([.. vertices], [.. indices]) { Uv1 = [.. uv] };
    }

    private (Mesh, EnvironmentMap, ReflectionProbe[]) Light(int index)
    {
        if (_lights[index] is { } ready) return ready;
        var c = Mood.All[index];
        const int width = 1024, height = 512;
        const float peak = 3;
        var pixels = new byte[width * height * 4];
        Parallel.For(0, height, v =>
        {
            for (int u = 0; u < width; u++)
            {
                var light = c.Sky(Mood.Toward((u + .5f) / width, (v + .5f) / height)) / peak;
                int k = (v * width + u) * 4;
                for (int i = 0; i < 3; i++) pixels[k + i] = (byte)(255 * Srgb(light[i]) + .5f);
                pixels[k + 3] = 255;
            }
        });
        static float Srgb(float x) => x <= .0031308f ? 12.92f * MathF.Max(0, x) : MathF.Min(1, 1.055f * Pow(x, 1 / 2.4f) - .055f);
        var dome = new Mesh(_dome.Vertices, _dome.Indices)
        {
            Uv1 = _dome.Uv1, Material = new(new(0, 0, 0, 1), 0, 1, c.Seen(new(peak))),
            Maps = new(Emissive: new(new Atlas(width, height, pixels), MinFilter: 9729), DoubleSided: true)
        };
        // The passage sees the bright square at one end. The hall sees its two windows.
        var outside = c.Square(new(0, .1f, 1));
        var passage = c.Bake(n =>
        {
            float open = Smooth((n.Z - .82f) / .1f);
            return Vector3.Lerp(new Vector3(.4f, .33f, .25f) * outside * (n.Y < 0 ? .6f : .42f) * (.75f + .4f * n.Z), c.Square(n), open);
        });
        var sky = c.Sky(Vector3.Normalize(new(-.8f, .3f, 0)));
        var hall = c.Bake(n =>
        {
            var room = new Vector3(.3f, .24f, .18f) * (sky.Length() * .13f) + new Vector3(.024f, .012f, .005f);
            float window = Smooth((-n.X - .8f) / .08f) * Smooth((Abs(n.Z) - .16f) / .06f) * Smooth(1 - Abs(n.Y - .12f) * 4);
            return room * (n.Y < 0 ? .7f : 1) + sky * .6f * window;
        });
        static float Smooth(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);
        ReflectionProbe[] probes =
        [
            new(hall, new(0, 2.25f, (Level.HallBack + Level.HallFront) / 2), new(Level.HallHalf + .1f, 2.4f, (Level.HallFront - Level.HallBack) / 2 + .1f), .3f),
            new(passage, new(0, 2, -9.1f), new(Level.ArchHalf + .35f, 2.2f, 2.8f), 1)
        ];
        _lights[index] = (dome, c.Bake(c.Square), probes);
        return _lights[index]!.Value;
    }

    public Scene Draw(in Shown now, float aspect)
    {
        var c = Mood.All[now.Condition];
        var (dome, square, probes) = Light(now.Condition);
        _scene.Batches.Clear();
        _scene.Batches.Add(new(dome, [new(Identity, Vector4.One)]) { Passes = RenderPass.Color });
        _scene.Batches.AddRange(_fixed);
        if (_condition != now.Condition)
        {
            _condition = now.Condition;
            _scene.Environment = new(square);
            _scene.ReflectionProbes.Clear();
            _scene.ReflectionProbes.AddRange(probes);
        }
        var camera = now.Camera;
        _scene.ViewProjection = camera.ViewProjection(aspect, .05f, 400);
        _scene.CameraShot = now.Shot;
        _scene.Lighting = new(Lighting.DirectionalShadow(new(0, 0, 0), c.Sun, 60), new(camera.Eye, now.Seconds), new(c.Sun, 1), default, default);
        // An overcast sky leaves hardly any direct sun, so its shadows need no detail.
        _scene.SunShadows = c.Overcast ? new() { Cascades = 2, Distance = 30, Resolution = 1024, Softness = .3f, CasterReach = 45 }
            : new() { Cascades = 4, Distance = 48, Resolution = 2048, Softness = .05f, ContactLength = .25f, CasterReach = 45 };
        _scene.HdrExposure = c.SunStops + c.PassageStops * now.Shade + c.HallStops * now.Indoors;
        _scene.Grading = c.Grading;
        _scene.AmbientOcclusion = new(.6f, 1.1f, 6);
        _scene.Reflections = c.Overcast && now.Indoors < .98f ? new ScreenReflections(1, 12, 16, MaxRoughness: .45f) : null;
        _scene.Bloom = new(1.6f, .35f, .65f);
        _scene.Temporal = new(.9f);
        _scene.ClearColor = new(c.Seen(c.Horizon), 1);
        // The haze of an overcast day hardly shows across the square, so it does without the ray march.
        _scene.Atmosphere = c.Overcast ? null : new()
        {
            Density = c.FogDensity, Falloff = .06f, Ambient = c.Seen(c.Fog), SunIntensity = c.FogSun, Distance = 60, Anisotropy = .6f, LocalLights = 0, Steps = 8
        };
        // Without an atmosphere the weather wets the surfaces and ripples the puddles. Drizzle draws the rain itself.
        _scene.Weather = c.Weather?.Render(now.Tick + Mood.Soak, Level.Shelters);
        if (_scene.Weather is { } weather)
            Drizzle(c, weather, camera.Eye, now.Seconds);

        // Lamps breathe a little. Six shadow views each would cost more than the whole picture, so they cast none. The hall lamp starts when the traveller lights it.
        var lights = new List<LocalLight>();
        for (int i = 0; i < Architecture.Lamps.Length; i++)
        {
            var at = Vector3.Transform(new Vector3(0, .02f, -.02f), Architecture.Lamps[i]);
            float power = c.Lamps * Flicker(now.Seconds, i);
            _wicks[i] = new(CreateScale(power > 0 ? .8f : .001f) * CreateTranslation(at), Vector4.One);
            if (power <= 0) continue;
            lights.Add(LocalLight.Point(at + new Vector3(0, .02f, 0), c.Seen(new Vector3(1, .56f, .24f) * 2.1f * power), 6.5f));
        }
        float lamp = now.Lamp * Flicker(now.Seconds, 9);
        _wicks[Architecture.Lamps.Length] = new(CreateScale(MathF.Max(.001f, now.Lamp)) * CreateTranslation(Level.HallLamp + new Vector3(0, .06f, 0)), Vector4.One);
        if (lamp > 0) lights.Add(LocalLight.Point(Level.HallLamp + new Vector3(0, .32f, 0), c.Seen(new Vector3(1, .6f, .28f) * 2.4f * lamp), 9, shadows: true));
        float fire = .8f + .2f * Sin(now.Seconds * 9.1f) * Sin(now.Seconds * 5.3f);
        lights.Add(LocalLight.Point(Level.Hearth + new Vector3(0, .12f, .35f), c.Seen(new Vector3(1, .42f, .14f) * .95f * fire), 7));
        for (int i = 0; i < 3; i++)
        {
            float sway = Sin(now.Seconds * (7 + i) + i * 2);
            _flames[i] = new(CreateScale(1.6f, 2.4f + .7f * sway, 1.6f) * CreateTranslation(Level.Hearth + new Vector3((i - 1) * .16f + .012f * sway, -.12f, -.03f * i)), Vector4.One);
        }
        _scene.LocalLights = [.. lights];
        _scene.Batches.Add(_wicks.Bind(_wick, RenderPass.Color));
        _scene.Batches.Add(_flames.Bind(_flame, RenderPass.Color));

        // The leaf swings into the passage about the imported hinge.
        _entrance.SetLocal(_hinge, CreateRotationY(-PI / 2 * now.Door) * _closed);
        int first = _scene.Batches.Count;
        _entrance.AppendTo(_scene);
        for (int i = first; i < _scene.Batches.Count; i++)
            if (_scene.Batches[i].Mesh.Maps is { Alpha: AlphaMode.Blend })
                _scene.Batches[i] = _scene.Batches[i] with { Mesh = Refractive(_scene.Batches[i].Mesh) };
        var gate = CreateRotationY(-1.75f * now.Gate) * CreateTranslation(Level.StairOuter - .05f, 0, Level.GateZ);
        _gates[0] = new(gate, Vector4.One);
        _scene.Batches.Add(_gates.Bind(_gate) with { Id = "gate" });
        _bolts[0] = new(CreateTranslation(.22f * MathF.Min(1, now.Gate * 4), 0, 0) * gate, Vector4.One);
        _scene.Batches.Add(_bolts.Bind(_bolt) with { Id = "gate" });
        _keys[0] = new(CreateRotationY(.25f * Sin(now.Seconds * 1.7f)) * CreateTranslation(Level.KeyHook + new Vector3(.09f, .12f, 0)), Vector4.One);
        if (!now.Key) _scene.Batches.Add(_keys.Bind(_key) with { Id = "key" });
        Spray(now.Seconds);
        return _scene;
    }

    // Thin streaks in a box around the eye. The pattern is fixed in the world and wraps with the camera,
    // so turning or walking does not drag it along. Streaks widen with distance to stay about a pixel.
    private void Drizzle(Mood c, Weather weather, Vector3 eye, float seconds)
    {
        const float span = 14, height = 8, speed = 8.5f;
        var slant = new Vector3(weather.Wind.X, -speed, weather.Wind.Y) / speed;
        var along = Vector3.Normalize(slant);
        for (int i = 0; i < _streaks.Count; i++)
        {
            var seed = new Vector3(Fraction(i * .7548777f), Fraction(i * .5698403f), Fraction(i * .3819660f + i / 97 * .137f));
            float y = eye.Y - height * .5f + Wrap(seed.Y * height - speed * (1 + .15f * seed.X) * seconds - eye.Y + height * .5f, height);
            float drop = -y / speed;
            var p = new Vector3(Snap(seed.X * span + weather.Wind.X * drop, eye.X, span), y, Snap(seed.Z * span + weather.Wind.Y * drop, eye.Z, span));
            var to = eye - p;
            float distance = to.Length();
            if (y < .05f || distance < .7f || weather.Cover(p) > .4f)
            {
                _streaks[i] = new(CreateScale(.001f) * CreateTranslation(eye - new Vector3(0, 50, 0)), Vector4.Zero);
                continue;
            }
            var side = Vector3.Normalize(Vector3.Cross(along, to)) * (.0011f + .0007f * distance);
            var up = along * (.16f + .16f * seed.Z);
            var face = Vector3.Normalize(to);
            _streaks[i] = new(new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, face.X, face.Y, face.Z, 0, p.X, p.Y, p.Z, 1),
                new(1, 1, 1, .5f * Math.Clamp((distance - .7f) * .8f, 0, 1) * Math.Clamp((span * .5f - distance) * .6f, 0, 1)));
        }
        _streak ??= new([new(new(-1, -1, 0), Vector3.UnitZ, new(1, 1, 1, 0), default), new(new(1, -1, 0), Vector3.UnitZ, new(1, 1, 1, 0), default),
            new(new(1, 1, 0), Vector3.UnitZ, Vector4.One, default), new(new(-1, 1, 0), Vector3.UnitZ, Vector4.One, default)], [0, 1, 2, 0, 2, 3])
        {
            Material = new(new(0, 0, 0, .55f), 0, 1, c.Seen(new(.42f, .46f, .52f))), Uv1 = new Vector2[4], Maps = new(Alpha: AlphaMode.Blend, DoubleSided: true)
        };
        _scene.Batches.Add(_streaks.Bind(_streak, RenderPass.Transparent));
        static float Fraction(float x) => x - Floor(x);
        static float Wrap(float x, float size) => x - Floor(x / size) * size;
        static float Snap(float x, float eye, float size) => eye - size * .5f + Wrap(x - eye + size * .5f, size);
    }

    private readonly DynamicInstances _streaks = new(2600);
    private Mesh? _streak;

    private static float Flicker(float t, int i) => .94f + .06f * Sin(t * 7.3f + i * 1.9f) * Sin(t * 3.1f + i);

    // Eight strands fall from the upper bowl. Each drop's place follows from the time alone.
    private void Spray(float seconds)
    {
        const int strands = 8, drops = 26;
        const float height = .96f;
        float fall = Sqrt(2 * height / 9.81f);
        for (int s = 0; s < strands; s++)
        for (int i = 0; i < drops; i++)
        {
            float phase = (seconds / fall + i / (float)drops) % 1, t = phase * fall, a = s * Tau / strands + .2f;
            float wobble = .012f * Sin(i * 12.9f + s * 4.1f) * phase;
            var p = Level.Fountain + new Vector3(Sin(a) * (.735f + .32f * t + wobble), 1.47f - 4.905f * t * t, Cos(a) * (.735f + .32f * t + wobble));
            float speed = 9.81f * t;
            _drops[s * drops + i] = new(CreateScale(.011f, .03f + .022f * speed, .011f) * CreateTranslation(p), Vector4.One);
        }
        _scene.Batches.Add(_drops.Bind(_drop, RenderPass.Color));
    }

    // The fanlight bends what stands behind it, as in Threshold.
    private Mesh Refractive(Mesh source)
    {
        if (ReferenceEquals(source, _glassSource)) return _glass!;
        _glassSource = source;
        return _glass = new(source.Vertices, source.Indices)
        {
            Material = source.Material, Uv1 = source.Uv1,
            Maps = source.Maps! with { Transmission = .85f, Ior = 1.52f, Thickness = .03f }
        };
    }
}
