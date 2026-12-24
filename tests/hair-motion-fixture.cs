using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

internal static partial class Program
{
    // A bust with long hair and a round cape. It turns by half a turn in a quarter of a second at tick 120, teleports and
    // turns at once at tick 240, stands in the wind from tick 300 to 360 and then rests.
    // The browser interprets this code, so it only plays the first ones and the picture for the guide has more of everything.
    public static readonly int[] Ticks = [60, 126, 134, 245];
    private static bool _photo;

    // The head: the distance to a mannequin, in metres. Y is up and it faces +Z.
    private static float Egg(Vector3 p, Vector3 at, Vector3 r)
    {
        p -= at;
        float a = (p / r).Length(), b = (p / (r * r)).Length();
        return b < 1e-6f ? -MathF.Min(r.X, MathF.Min(r.Y, r.Z)) : a * (a - 1) / b;
    }

    private static float Rod(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
    {
        float t = Math.Clamp(Vector3.Dot(p - a, b - a) / (b - a).LengthSquared(), 0, 1);
        return Vector3.Distance(p, a + (b - a) * t) - float.Lerp(ra, rb, t);
    }

    private static float Melt(float a, float b, float k)
    {
        float h = MathF.Max(k - MathF.Abs(a - b), 0) / k;
        return MathF.Min(a, b) - h * h * k * .25f;
    }

    private static float Head(Vector3 p)
    {
        var q = p with { X = MathF.Abs(p.X) };
        float d = Egg(q, new(0, .022f, -.012f), new(.074f, .088f, .094f));
        d = Melt(d, Egg(q, new(0, -.036f, .024f), new(.056f, .080f, .060f)), .05f);
        d = Melt(d, Egg(q, new(0, -.098f, .056f), new(.026f, .018f, .024f)), .04f);
        d = Melt(d, Egg(q, new(.036f, -.022f, .056f), new(.020f, .016f, .018f)), .03f);
        d = Melt(d, Rod(q, new(0, .020f, .080f), new(.034f, .018f, .064f), .008f, .007f), .02f);
        d = -Melt(-d, Egg(q, new(.031f, .003f, .100f), new(.019f, .012f, .022f)), .016f);
        d = Melt(d, Egg(q, new(.031f, .000f, .066f), new(.013f, .012f, .012f)), .008f);
        d = Melt(d, Rod(q, new(0, .012f, .082f), new(0, -.030f, .100f), .006f, .009f), .014f);
        d = Melt(d, Egg(q, new(.009f, -.034f, .092f), new(.008f, .006f, .008f)), .008f);
        d = Melt(d, Egg(q, new(0, -.0585f, .084f), new(.022f, .0050f, .009f)), .006f);
        d = Melt(d, Egg(q, new(0, -.0695f, .082f), new(.018f, .0060f, .009f)), .006f);
        return Melt(d, Rod(q, new(0, -.06f, -.022f), new(0, -.24f, -.034f), .050f, .052f), .03f);
    }

    private static Vector3 Normal(Vector3 p, float off)
    {
        const float E = .0006f;
        return Vector3.Normalize(new(Head(p + new Vector3(E, 0, 0)) - off, Head(p + new Vector3(0, E, 0)) - off, Head(p + new Vector3(0, 0, E)) - off));
    }

    // Walk out from the middle in every direction.
    private static Mesh Bust(int columns, int rows)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        var middle = new Vector3(0, -.02f, .01f);
        for (int r = 0; r <= rows; r++)
            for (int c = 0; c <= columns; c++)
            {
                var (up, round) = MathF.SinCos(MathF.PI * ((float)r / rows - .5f));
                float turn = 2f * c / columns - 1;
                var (sin, cos) = MathF.SinCos(MathF.PI * (.5f * turn + .5f * turn * turn * turn));
                var way = new Vector3(round * sin, up, round * cos);
                float near = .02f, far = .22f;
                for (int k = 0; k < 12; k++)
                {
                    float half = (near + far) / 2;
                    if (Head(middle + way * half) < 0) near = half;
                    else far = half;
                }
                var p = middle + way * near;
                vertices.Add(new(p, Normal(p, Head(p)), new(Vector3.One, Scalp(p)), new((float)c / columns, (float)r / rows)));
                if (r == rows || c == columns) continue;
                uint a = (uint)(r * (columns + 1) + c), b = a + (uint)columns + 1;
                indices.AddRange([a, b + 1, a + 1, a, b, b + 1]);
            }
        return new([.. vertices], [.. indices]);
    }

    private static float Scalp(Vector3 p) => p.Y > -.075f && .55f * p.Y - .8f * p.Z > -.022f - .1f * MathF.Max(0, .03f - MathF.Abs(p.X)) ? 1 : 0;

    // Parted in the middle, back behind the face and down to the shoulder blades, in loose waves.
    private static HairStrand[] Comb(Mesh head, int count, float width)
    {
        var roots = HairStrands.Scatter(head, count, 5, v => v.Color.W);
        var strands = new HairStrand[roots.Length];
        for (int i = 0; i < strands.Length; i++)
        {
            var root = roots[i];
            float a = root.Random, b = a * 97 % 1, c = a * 1013 % 1, side = root.Position.X >= 0 ? 1 : -1;
            float layer = .003f + .015f * b, step = (.40f + .05f * c) / 25;
            var points = new Vector3[26];
            var at = root.Position;
            // Neighbors belong to one lock and wave together.
            float wave = 3 * MathF.Sin(root.Position.X * 60 + 2 * MathF.Sin(root.Position.Z * 45)) + a;
            for (int k = 0; k < points.Length; k++)
            {
                points[k] = at;
                float t = k / 25f, off = Head(at);
                var normal = Normal(at, off);
                float top = Math.Clamp(Vector3.Dot(normal, Vector3.UnitY), 0, 1);
                var way = new Vector3(side * (.25f + 1.1f * top), -1, -1.1f * Math.Clamp((at.Z + .07f) / .08f, 0, 1.6f));
                float close = Math.Clamp(1 - (off - layer) / .02f, 0, 1);
                way -= normal * MathF.Min(0, Vector3.Dot(way, normal)) * close;
                way = Vector3.Normalize(way) + normal * Math.Clamp((layer - off) / step, -.25f, k == 0 ? .9f : .6f) * (at.Y > -.08f ? 1 : .2f);
                float swing = .30f * t * MathF.Sin(wave + t * 15);
                way += new Vector3(swing * (1 - top), 0, .6f * swing * MathF.Cos(wave));
                at += Vector3.Normalize(way) * step;
            }
            float tone = .7f + .6f * c;
            strands[i] = new(points, width) { Root = new Vector3(tone * .55f), Tip = new Vector3(tone * 1.15f, tone * 1.05f, tone) };
        }
        return strands;
    }

    // A round cape: a flat ring with a gap at the throat.
    private static int Around => _photo ? 56 : 32;
    private static int Down => _photo ? 24 : 14;
    private const float Layers = .008f, Neck = .13f, Length = .62f, Open = 3.6f;

    private static Mesh Ring()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int y = 0; y <= Down; y++)
            for (int a = 0; a <= Around; a++)
            {
                float r = Neck + Length * y / Down;
                var (sin, cos) = MathF.SinCos(Open * (.5f - (float)a / Around));
                vertices.Add(new(new(r * sin, 0, -r * cos), Vector3.UnitY, Vector4.One, new((float)a / Around, (float)y / Down)));
                if (y == Down || a == Around) continue;
                uint i = (uint)(y * (Around + 1) + a);
                uint below = i + (uint)Around + 1;
                indices.AddRange([i, i + 1, below, i + 1, below + 1, below]);
            }
        return new([.. vertices], [.. indices]) { Material = new PbrMaterial(new(.085f, .10f, .13f, 1), 0, .88f) };
    }

    private static Mesh _bust = null!, _shirt = null!, _floor = null!;
    private static HairMesh _hairMesh = null!;
    private static Hair _hair = null!;
    private static ClothMesh _capeMesh = null!;
    private static Cloth _cape = null!;
    private static Vector3[] _targets = null!;
    private static int _tick = -1;

    private static float Ease(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);

    // A turn by basic arithmetic, so that it is the same everywhere: from a quarter turn to the left at -1 to one to the right at 1.
    private static Matrix4x4 Turn(float u, Vector3 at)
    {
        float over = 1 / (1 + u * u), cos = (1 - u * u) * over, sin = 2 * u * over;
        return new(cos, 0, -sin, 0, 0, 1, 0, 0, sin, 0, cos, 0, at.X, at.Y, at.Z, 1);
    }

    private static Matrix4x4 Place(int tick) => tick < 240 ? Turn(-.55f + 1.4f * Ease((tick - 120) / 15f), new(-.05f, 1.6f, 0)) : Turn(-.45f, new(.06f, 1.6f, .05f));

    private static ClothCollider[] Body(Matrix4x4 head, float room)
    {
        Vector3 At(float x, float y, float z) => Vector3.Transform(new(x, y, z), head);
        return
        [
            ClothCollider.Capsule(At(0, .03f, -.028f), At(0, .015f, .012f), .080f), ClothCollider.Capsule(At(0, -.04f, .035f), At(0, -.08f, .045f), .046f, .036f),
            ClothCollider.Capsule(At(0, -.08f, -.022f), At(0, -.22f, -.034f), .050f), ClothCollider.Capsule(At(-.02f, -.20f, -.035f), At(-.155f, -.245f, -.035f), .052f + room, .054f + room),
            ClothCollider.Capsule(At(.02f, -.20f, -.035f), At(.155f, -.245f, -.035f), .052f + room, .054f + room), ClothCollider.Capsule(At(0, -.30f, -.02f), At(0, -.62f, -.02f), .125f + room),
            ClothCollider.Capsule(At(-.175f, -.26f, -.035f), At(-.21f, -.56f, -.02f), .048f + room), ClothCollider.Capsule(At(.175f, -.26f, -.035f), At(.21f, -.56f, -.02f), .048f + room),
        ];
    }

    private static void Drape(Matrix4x4 head)
    {
        var points = _capeMesh.Design.Points;
        for (int i = 0; i < points.Length; i++)
        {
            // The collar closes around the neck. Below it only the start of the first tick counts.
            float r = MathF.Sqrt(points[i].X * points[i].X + points[i].Z * points[i].Z), below = r - Neck, u = points[i].X / (r - points[i].Z) * .98f;
            float over = 1 / (1 + u * u), sin = 2 * u * over, cos = (1 - u * u) * over;
            // Doubling the angle takes the ring from 3.6 to about 5.6 radians.
            float more = .30f * u, o2 = 1 / (1 + more * more), s2 = 2 * more * o2, c2 = (1 - more * more) * o2;
            var way = new Vector3(sin * c2 + cos * s2, 0, -(cos * c2 - sin * s2));
            float wide = .082f + .75f * below;
            _targets[i] = Vector3.Transform(new(way.X * wide, -.165f - .55f * below + .015f * way.Z, way.Z * wide - .03f), head);
        }
    }

    private static void Start()
    {
        _bust = _photo ? Bust(160, 120) : Bust(64, 48);
        var strands = _photo ? Comb(_bust, 16000, .00045f) : Comb(_bust, 1500, .0018f);
        _bust = new([.. _bust.Vertices.Select(v => v with { Color = Vector4.One })], _bust.Indices) { Material = new PbrMaterial(new(.62f, .47f, .39f, 1), 0, .48f) { Scatter = new(.45f, .2f, .12f), ScatterDepth = .006f } };
        _hairMesh = new(new HairDesign(HairStrands.Guides(strands, _photo ? 140 : 60, _photo ? 14 : 12)), strands, new PbrMaterial(new(.20f, .085f, .035f, 1), 0, .30f) { Hair = new(Depth: .012f) });
        _hair = new(_hairMesh.Design, new() { Room = .006f });
        _capeMesh = new(Ring(), .005f);
        _cape = new(_capeMesh.Design, p => p.X * p.X + p.Z * p.Z < (Neck + .001f) * (Neck + .001f) ? 0 : float.PositiveInfinity,
            new() { Weight = .45f, Stiffness = .25f, LayerRoom = Layers, Room = .008f, Settling = 1.5f });
        _targets = new Vector3[_capeMesh.Design.Points.Length];
        _shirt = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.13f, .12f, .11f, 1), 0, .9f) };
        var ball = new List<Vertex>();
        foreach (var v in _bust.Vertices)
        {
            var n = Vector3.Normalize(v.Position);
            ball.Add(new(n, n, Vector4.One, v.UV));
        }
        _shirt = new([.. ball], _bust.Indices) { Material = _shirt.Material };
        _floor = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.10f, .105f, .11f, 1), 0, .95f) };
    }

    private static void Play(int tick)
    {
        if (_hair == null) Start();
        for (int t = _tick + 1; t <= tick; t++)
        {
            var head = Place(t);
            var wind = t is >= 300 and < 360 ? WindField.Steady(new(-3, -1.5f), 1, t / 60.0, 3) : null;
            if (t == 240 && Matrix4x4.Invert(Place(239), out var back)) _cape.Carry(back * head);
            Drape(head);
            _cape.Step(_targets, wind, Body(head, 0));
            // The hair lies on the cape.
            _hair!.Step(head, wind, Body(head, .014f));
        }
        _tick = tick;
    }

    // Guides and a cape that only use basic arithmetic must be the same to the last bit on every platform.
    private static string State()
    {
        var guides = new Vector3[40][];
        for (int g = 0; g < guides.Length; g++)
        {
            guides[g] = new Vector3[12];
            float x = (g % 8 - 3.5f) * .02f, z = (g / 8 - 2) * .03f;
            for (int k = 0; k < 12; k++) guides[g][k] = new(x * (1 + .15f * k), .1f - .006f * k * k + .02f * k, z * (1 + .1f * k));
        }
        var hair = new Hair(new HairDesign(guides), new() { Stiffness = .3f });
        var design = ClothDesign.Sheet(1, 1, 16, 16);
        var heap = new Cloth(design, _ => float.PositiveInfinity, new() { LayerRoom = .012f });
        var targets = new Vector3[design.Points.Length];
        design.Place(Matrix4x4.CreateTranslation(0, 1.1f, 0), targets);
        for (int tick = 0; tick < 240; tick++)
        {
            float u = tick % 60 / 30f - 1;
            hair.Step(Turn(u, new(0, 1, u)), WindField.Steady(new(5, 2), 1, tick / 60.0), [ClothCollider.Sphere(new(0, 1, u), .08f)]);
            heap.Step(targets, null, [ClothCollider.Plane(default, Vector3.UnitY)]);
        }
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData([.. hair.Save(), .. heap.Save()]));
    }

    // Milliseconds a tick for the hair and the capes of some characters who keep turning. The hair of all of them, their
    // capes, and the same capes without room between the layers.
    private static double[] Cost(int characters, int ticks)
    {
        if (_hair == null) Start();
        var hair = Enumerable.Range(0, characters).Select(_ => new Hair(_hairMesh.Design)).ToArray();
        var settings = new ClothSettings { Weight = .45f, Stiffness = .25f, Room = .008f };
        Cloth[] Capes(float room) => [.. Enumerable.Range(0, characters).Select(_ => new Cloth(_capeMesh.Design,
            p => p.X * p.X + p.Z * p.Z < (Neck + .001f) * (Neck + .001f) ? 0 : float.PositiveInfinity, settings with { LayerRoom = room }))];
        var (capes, plain) = (Capes(Layers), Capes(0));
        var spent = new double[3];
        for (int tick = -60; tick < ticks; tick++)
        {
            var head = Turn(.7f * (2 * Ease(MathF.Abs(tick % 80 / 40f - 1)) - 1), new(0, 1.6f, 0));
            var wind = WindField.Steady(new(2, 1), 1, Math.Max(0, tick) / 60.0);
            Drape(head);
            var body = Body(head, 0);
            for (int part = 0; part < 3; part++)
            {
                long start = Stopwatch.GetTimestamp();
                for (int c = 0; c < characters; c++)
                {
                    if (part == 0) hair[c].Step(head, wind, body);
                    else (part == 1 ? capes : plain)[c].Step(_targets, wind, body);
                }
                if (tick >= 0) spent[part] += Stopwatch.GetElapsedTime(start).TotalMilliseconds / ticks;
            }
        }
        return spent;
    }

    private static Scene Build(int tick, float aspect, bool temporal)
    {
        Play(tick);
        var head = Place(tick);
        var eye = new Vector3(-.12f, 1.62f, 1.55f);
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, 1.46f, 0), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.50f, aspect, .1f, 30),
            ClearColor = new(.19f, .20f, .22f, 1),
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, tick / 60f), new(Vector3.Normalize(new Vector3(-.65f, .75f, .65f)), 1.0f), default, default),
            SunShadows = new SunShadows { Cascades = 1, Distance = 5, Resolution = 2048 },
            AmbientOcclusion = new AmbientOcclusion(.08f, 1.2f),
            // A light behind the head lets its rim glow.
            LocalLights = [LocalLight.Spot(new(1.1f, 2.4f, -1.5f), new(5, 4.5f, 4), 6, Vector3.Normalize(new(-.8f, -.65f, 1.1f)), .5f, .7f)],
            Temporal = temporal ? new TemporalAntialiasing(.9f) : null,
        };
        Instance[] at = [new(head, Vector4.One)];
        scene.Batches.Add(new(_floor, [new(Matrix4x4.CreateScale(12, 12, .1f) * Matrix4x4.CreateTranslation(0, 1, -2.2f), Vector4.One)]) { Passes = RenderPass.Both });
        scene.Batches.Add(new(_bust, at) { Passes = RenderPass.Both });
        scene.Batches.Add(new(_shirt, [new(Matrix4x4.CreateScale(.135f, .30f, .110f) * Matrix4x4.CreateTranslation(0, -.44f, -.025f) * head, Vector4.One),
            new(Matrix4x4.CreateScale(.19f, .055f, .058f) * Matrix4x4.CreateTranslation(0, -.232f, -.035f) * head, Vector4.One)]) { Passes = RenderPass.Both });
        scene.Batches.Add(_capeMesh.Draw(_cape));
        scene.Batches.Add(_hairMesh.Draw(_hair));
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static int Frames() => Ticks.Length;

    [JSExport]
    public static void Render(int frame, double aspect) => Renderer.Render(Build(Ticks[frame], (float)aspect, false));

    [JSExport]
    public static string Same() => State();

    [JSExport]
    public static double[] Time(int characters, int ticks) => Cost(characters, ticks);
#else
    // Arguments: width, height and a mode. "run" plays up to each tick in turn, "seek" straight to the last one, both without temporal history, "motion"
    // also writes motion vectors as raw little-endian floats, "photo" draws more hair, and "cost" only measures.
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0], CultureInfo.InvariantCulture), height = int.Parse(args[1], CultureInfo.InvariantCulture);
        string mode = args[2];
        if (mode == "cost")
        {
            Console.WriteLine($"[{string.Join(", ", Cost(5, 240).Select(c => c.ToString("0.000", CultureInfo.InvariantCulture)))}]");
            return;
        }
        _photo = mode == "photo";
        using var host = new NativeHost(width, height, true, "Hair in motion", mode == "photo" ? "cinematic" : "review") { CaptureMotion = mode == "motion" };
        int[] ticks = args.Length > 3 ? [.. args[3..].Select(a => int.Parse(a, CultureInfo.InvariantCulture))] : Ticks;
        foreach (int tick in mode == "seek" ? ticks[^1..] : ticks)
        {
            host.Draw(Build(tick, width / (float)height, mode is "motion" or "photo"), $"{mode}-{tick}.png");
            if (host.MotionVectors is { } motion)
                File.WriteAllBytes($"{mode}-{tick}.motion", System.Runtime.InteropServices.MemoryMarshal.AsBytes(motion.AsSpan()).ToArray());
        }
        Console.WriteLine($"{{\"state\":\"{State()}\"}}");
    }
#endif
}
