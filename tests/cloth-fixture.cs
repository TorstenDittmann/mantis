using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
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

// Flag draws a sheet with windFlag. Ticks are the frames to draw.
internal sealed record Fixture(string Flag, int[] Ticks);

[JsonSerializable(typeof(Fixture))]
internal partial class FixtureJson : JsonSerializerContext { }

internal static partial class Program
{
    // A flag, someone in a coat who walks and teleports, and a net over crates, all simulated. Behind them stands a row
    // of flags without simulation. "gpu" draws that row with windFlag, and "cpu" with WindField.Flag in C#. The near flag
    // stops its simulation from tick 200 to 330 and lies on the same formula. "run" and "seek" have no temporal history.
    private const float Rate = 1.1f;
    private static readonly WeatherTimeline Weather = new(5, new WeatherKey(0) { Wind = new(5, 1), Gusts = 1 },
        new WeatherKey(400) { Wind = new(9, 2.5f), Gusts = 1 });

    private static readonly Vector3 Top = new(-3.2f, 3.4f, .2f);
    private static readonly ClothMesh Banner = ClothMesh.Sheet(1.8f, 1.1f, 24, 14, Look(.45f, .05f, .04f));
    private static readonly ClothMesh Net = ClothMesh.Sheet(3.2f, 2.6f, 28, 22, Look(.16f, .2f, .09f));
    private static readonly Mesh Shell = Coat();
    private static readonly ClothMesh Dress = new(Shell, .012f);
    private static readonly SkinnedModel Body = new(Shell, [new("chest", -1, new(0, 1.3f, 0), Quaternion.Identity, Vector3.One)], [0],
        [Matrix4x4.CreateTranslation(0, -1.3f, 0)], [.. Shell.Vertices.Select(_ => new SkinWeights(0, 0, 0, 0, Vector4.UnitX))], []);
    private static readonly SkinPose Pose = Body.CreatePose(SkinningMode.Gpu);

    private static Mesh Look(float r, float g, float b) => new([], []) { Material = new PbrMaterial(new(r, g, b, 1), 0, .85f) };

    private static readonly Cloth Flag = new(Banner.Design, p => p.X == 0 ? 0 : float.PositiveInfinity, new() { Weight = .15f, Stiffness = .2f });
    private static readonly Cloth Wool = new(Dress.Design, p => p.Y > 1.33f ? 0 : (1.36f - p.Y) * .55f, new() { Weight = .4f, Stiffness = .3f });
    private static readonly Cloth Camouflage = new(Net.Design, _ => float.PositiveInfinity, new() { Weight = .35f, Drag = .3f, Friction = .9f });
    private static readonly Vector3[] _flag = new Vector3[Banner.Design.Points.Length], _coat = new Vector3[Dress.Design.Points.Length],
        _net = new Vector3[Net.Design.Points.Length];
    private static int _tick = -1;

    private static readonly (Vector3 Center, Vector3 Half, float Turn)[] Crates =
        [(new(3.1f, .45f, -.3f), new(.5f, .45f, .45f), .3f), (new(4.2f, .3f, .2f), new(.4f, .3f, .4f), -.5f)];

    // A coat that is open at the front, from the shoulders to the knees.
    private static Mesh Coat()
    {
        const int Around = 26, Down = 16;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int y = 0; y <= Down; y++)
            for (int a = 0; a <= Around; a++)
            {
                float t = y / (float)Down, angle = MathF.PI / 2 + .12f + (MathF.Tau - .24f) * a / Around;
                var (sin, cos) = MathF.SinCos(angle);
                float wide = t < .1f ? .13f + .9f * t : .22f + .1f * t;
                vertices.Add(new(new(cos * wide * 1.15f, 1.48f - .98f * t, sin * wide * .85f), Vector3.Normalize(new(cos, .1f, sin)), Vector4.One, new(a / (float)Around, t)));
                if (y == Down || a == Around) continue;
                uint i = (uint)(y * (Around + 1) + a);
                indices.AddRange([i, i + 1, i + Around + 1, i + 1, i + Around + 2, i + Around + 1]);
            }
        return new([.. vertices], [.. indices]) { Material = new PbrMaterial(new(.08f, .1f, .16f, 1), 0, .9f) };
    }

    // Walks to the right, and from tick 260 on stands 4 units back and faces the other way.
    private static Matrix4x4 Placement(int tick) => tick < 260
        ? Matrix4x4.CreateRotationY(MathF.PI / 2) * Matrix4x4.CreateTranslation(-2.2f + tick * .015f, .04f * MathF.Abs(MathF.Sin(tick * .11f)), 1.4f)
        : Matrix4x4.CreateRotationY(-MathF.PI / 2) * Matrix4x4.CreateTranslation(1.2f - (tick - 260) * .015f, .04f * MathF.Abs(MathF.Sin(tick * .11f)), 1.1f);

    // Torso, hips and legs.
    private static (Vector3 From, Vector3 To, float Radius)[] Limbs(int tick)
    {
        var place = Placement(tick);
        float stride = .28f * MathF.Sin(tick * .11f);
        Vector3 At(float x, float y, float z) => Vector3.Transform(new(x, y, z), place);
        return
        [
            (At(-.08f, 1.3f, 0), At(.08f, 1.3f, 0), .12f), (At(0, 1.15f, 0), At(0, .92f, 0), .15f),
            (At(-.09f, .85f, 0), At(-.09f, .08f, stride), .08f), (At(.09f, .85f, 0), At(.09f, .08f, -stride), .08f),
        ];
    }

    private static void Play(int tick)
    {
        for (int t = _tick + 1; t <= tick; t++)
        {
            var wind = Weather.Wind(t);
            Banner.FlagTargets(Top, wind, Rate, t / 60f, _flag);
            Flag.Simulate = t is < 200 or > 330;
            if (Flag.Active) Flag.Step(_flag, wind);
            else Flag.Step(_flag);

            if (t == 260 && Matrix4x4.Invert(Placement(259), out var back)) Wool.Carry(back * Placement(260));
            Pose.SetLocal([Body.Bones[0] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, .08f + .04f * MathF.Sin(t * .22f)) }]);
            Dress.Targets(Pose.Mesh, Placement(t), _coat);
            Wool.Step(_coat, wind, [.. Limbs(t).Select(l => ClothCollider.Capsule(l.From, l.To, l.Radius))]);

            Net.Design.Place(Matrix4x4.CreateRotationX(-MathF.PI / 2) * Matrix4x4.CreateTranslation(2, 1.4f, -1.4f), _net);
            Camouflage.Step(_net, wind, [ClothCollider.Plane(default, Vector3.UnitY), .. Crates.Select(c =>
                ClothCollider.Box(c.Center, c.Half, Quaternion.CreateFromAxisAngle(Vector3.UnitY, c.Turn)))]);
        }
        _tick = tick;
    }

    // Its targets use only basic arithmetic, so the simulated flag must be the same to the last bit on every platform.
    private static string State() => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Flag.Save()));

    private static Fixture _fixture = null!;
    private static Mesh? _far;
    private static readonly Mesh[] Row = [.. Enumerable.Range(0, 7).Select(_ => new Mesh((Vertex[])Banner.Rest.Vertices.Clone(), Banner.Rest.Indices) { Material = Banner.Rest.Material })];
    private static readonly Vector3[] Roots = [.. Enumerable.Range(0, 7).Select(i => new Vector3(-9 + 3 * i, 3.6f, -5 - .4f * (i % 2)))];
    private static readonly Mesh Ground = Colored(Geometry.Cube, .22f, .24f, .14f), Wood = Colored(Geometry.Cube, .3f, .2f, .12f), Skin = Colored(Ball(), .35f, .24f, .18f), Cloth = Colored(Ball(), .1f, .09f, .08f);
    private static readonly Instance[] _one = [new(Matrix4x4.Identity, Vector4.One)];

    private static Mesh Colored(Mesh mesh, float r, float g, float b) => new(mesh.Vertices, mesh.Indices) { Material = new PbrMaterial(new(r, g, b, 1), 0, .85f) };

    private static Mesh Ball()
    {
        const int Rings = 10, Sides = 16;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int r = 0; r <= Rings; r++)
            for (int s = 0; s <= Sides; s++)
            {
                var (up, wide) = (MathF.Cos(r * MathF.PI / Rings), MathF.Sin(r * MathF.PI / Rings));
                var n = new Vector3(wide * MathF.Cos(s * MathF.Tau / Sides), up, wide * MathF.Sin(s * MathF.Tau / Sides));
                vertices.Add(new(n, n, Vector4.One, default));
                if (r == Rings || s == Sides) continue;
                uint i = (uint)(r * (Sides + 1) + s);
                indices.AddRange([i, i + 1, i + Sides + 1, i + 1, i + Sides + 2, i + Sides + 1]);
            }
        return new([.. vertices], [.. indices]);
    }

    private static Scene Build(string input, string mode, int frame)
    {
        _fixture ??= JsonSerializer.Deserialize(input, FixtureJson.Default.Fixture)!;
        _far ??= new(Banner.Rest.Vertices, Banner.Rest.Indices)
        {
            Shading = SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(_fixture.Flag))).CreateMaterial(Banner.Rest.Material!.Value).With("rate", new Vector4(Rate)),
        };
        int tick = _fixture.Ticks[frame];
        Play(tick);
        var eye = new Vector3(.4f, 2.1f, 8.6f);
        var view = Matrix4x4.CreateLookAt(eye, new(.3f, 1.5f, 0), Vector3.UnitY);
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(.72f, 1.7777778f, .1f, 60);
        var wind = Weather.Wind(tick);
        var scene = new Scene
        {
            ViewProjection = view * projection,
            ClearColor = new(.55f, .68f, .8f, 1),
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, tick / 60f), new(Vector3.Normalize(new Vector3(-.5f, .7f, .6f)), 1.6f), default, default),
            SunShadows = new SunShadows { Cascades = 2, Distance = 24, Resolution = 1024 },
            AmbientOcclusion = new AmbientOcclusion(.4f, 1.2f),
            Temporal = mode is "run" or "seek" ? null : new TemporalAntialiasing(.85f),
            Wind = wind,
        };
        scene.Batches.Add(new(Ground, [new(Matrix4x4.CreateScale(80, 1, 60) * Matrix4x4.CreateTranslation(0, -.5f, -10), Vector4.One)]));
        List<Instance> wood = [.. Roots.Append(Top).Select(p => new Instance(Matrix4x4.CreateScale(.05f, p.Y + .1f, .05f) * Matrix4x4.CreateTranslation(p.X - .03f, p.Y / 2, p.Z), Vector4.One))];
        foreach (var (center, half, turn) in Crates)
            wood.Add(new(Matrix4x4.CreateScale(2 * half) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(center), Vector4.One));
        scene.Batches.Add(new(Wood, [.. wood]));

        Instance Limb(Vector3 from, Vector3 to, float radius)
        {
            var along = to - from;
            float length = along.Length();
            var turn = Matrix4x4.Identity;
            var axis = Vector3.Cross(Vector3.UnitY, along);
            if (axis.Length() > 1e-4f) turn = Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(axis), MathF.Acos(along.Y / length));
            else if (along.Y < 0) turn = Matrix4x4.CreateRotationX(MathF.PI);
            return new(Matrix4x4.CreateScale(radius, length / 2 + radius, radius) * turn * Matrix4x4.CreateTranslation((from + to) / 2), Vector4.One);
        }
        scene.Batches.Add(new(Cloth, [.. Limbs(tick).Select(l => Limb(l.From, l.To, l.Radius * .92f))]));
        var head = Vector3.Transform(new(0, 1.66f, 0), Placement(tick));
        scene.Batches.Add(new(Skin, [new(Matrix4x4.CreateScale(.1f, .13f, .11f) * Matrix4x4.CreateTranslation(head), Vector4.One)]));

        scene.Batches.Add(Banner.Draw(Flag));
        scene.Batches.Add(Dress.Draw(Wool));
        scene.Batches.Add(Net.Draw(Camouflage));
        if (mode != "cpu")
        {
            // The turn and scale of an instance do not matter to windFlag.
            scene.Batches.Add(new(_far, [.. Roots.Select((p, i) => new Instance(Matrix4x4.CreateRotationY(i) * Matrix4x4.CreateTranslation(p), Vector4.One))]));
            return scene;
        }
        for (int f = 0; f < Row.Length; f++)
        {
            var (rest, bent) = (Banner.Rest.Vertices, Row[f].Vertices);
            for (int i = 0; i < rest.Length; i++)
            {
                var (at, normal) = wind.Flag(Roots[f], rest[i].Position.X, rest[i].Position.Y, Rate, tick / 60f);
                bent[i] = rest[i] with { Position = at + normal * rest[i].Position.Z, Normal = rest[i].Normal.Z < 0 ? -normal : normal };
            }
            Row[f].MarkVerticesChanged();
            scene.Batches.Add(new(Row[f], _one));
        }
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(string json, string mode, int frame) => Renderer.Render(Build(json, mode, frame));

    [JSExport]
    public static string Folds() => State();
#else
    // Arguments: width, height, mode and an optional quality preset. Writes one PNG per tick and, with temporal
    // anti-aliasing, the motion vectors as raw little-endian floats.
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        string mode = args[2], quality = args.Length > 3 ? args[3] : "review", input = Console.In.ReadToEnd();
        int frames = JsonSerializer.Deserialize(input, FixtureJson.Default.Fixture)!.Ticks.Length;
        using var host = new NativeHost(width, height, true, "Cloth", quality) { CaptureMotion = mode is "gpu" or "cpu" };
        for (int i = mode == "seek" ? frames - 1 : 0; i < frames; i++)
        {
            host.Draw(Build(input, mode, i), $"{mode}-{i}.png");
            if (host.MotionVectors is { } motion)
                File.WriteAllBytes($"{mode}-{i}.motion", System.Runtime.InteropServices.MemoryMarshal.AsBytes(motion.AsSpan()).ToArray());
        }
        Console.WriteLine($"{{\"temporal\":\"{host.TemporalStatus}\",\"folds\":\"{State()}\"}}");
    }
#endif
}
