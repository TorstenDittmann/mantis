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

// Plant bends with windBend, Still has only the same surface function. Ticks are the frames to draw.
internal sealed record Fixture(string Plant, string Still, int[] Ticks);

[JsonSerializable(typeof(Fixture))]
internal partial class FixtureJson : JsonSerializerContext { }

internal static partial class Program
{
    // A field, a hedge and a tree in the path of the wind. "gpu" bends them with windBend, "cpu" bends every vertex with
    // the same formula in C# from WindField and PlantContacts, and "rest" has no wind. All read the sun's shadows,
    // ambient occlusion and contact shadows, and motion vectors, so the frames agree only if every pass bends alike.
    // "run" and "seek" have no temporal history. "shadows" adds still shadows for the far cascade.
    private static readonly WeatherTimeline Weather = new(5, new WeatherKey(0) { Wind = new(7, 1), Gusts = 1 },
        new WeatherKey(600) { Wind = new(11, 3), Gusts = 1 });

    // Trunk, branch, leaf and contact amounts, then height and rate, as the material parameters.
    private sealed record Plant(Mesh Mesh, Instance[] Instances, Vector4 Bend, Vector2 Stem);

    private static readonly Plant[] Plants =
    [
        new(Tuft(), Field(), new(.7f, 0, .01f, .9f), new(.7f, 3.2f)),
        new(Bush(), [.. Enumerable.Range(0, 7).Select(i => At(1.6f + .1f * (i % 2), -3.6f + i * .8f, 1, i, .9f))], new(.25f, .2f, .015f, .3f), new(1.1f, 2.6f)),
        new(Tree(), [At(5.2f, -1.4f, 1, 2, 1)], new(.9f, .4f, .03f, 0), new(4.4f, 1.6f)),
    ];
    private static SurfaceShader? _plant, _still;
    private static readonly Dictionary<Plant, (Vertex[] Vertices, Mesh Mesh)> _bent = [];
    private static readonly Dictionary<Plant, Mesh> _moving = [], _rest = [];

    private static Instance At(float x, float z, float scale, int turn, float flex) => new(Matrix4x4.CreateScale(scale)
        * Matrix4x4.CreateRotationY(turn * 2.4f) * Matrix4x4.CreateTranslation(x, 0, z), new(.85f + .05f * (turn % 4), 1, .9f, flex));

    private static Instance[] Field()
    {
        var list = new List<Instance>();
        for (int z = 0; z < 16; z++)
            for (int x = 0; x < 24; x++)
            {
                int n = x * 7 + z * 13;
                list.Add(At(-9 + x * .42f + .13f * (n % 3), -5 + z * .42f + .11f * (n % 4), .8f + .08f * (n % 5), n, .8f + .1f * (n % 4)));
            }
        return [.. list];
    }

    // Texture coordinates hold how much a vertex moves with its branch and as a leaf.
    private static Mesh Tuft()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i < 7; i++)
        {
            var (sin, cos) = MathF.SinCos(i * 2.4f);
            float away = .05f + .035f * i, height = .55f + .15f * MathF.Sin(i * 5.1f);
            Vector3 root = new(cos * away, 0, sin * away), side = new(-sin * .025f, 0, cos * .025f), lean = new(cos * height * .3f, 0, sin * height * .3f);
            var normal = Vector3.Normalize(new(cos * .4f, 1, sin * .4f));
            Vector4 low = new(.1f, .17f, .04f, 1), high = new(.42f, .52f, .16f, 1);
            uint first = (uint)vertices.Count;
            vertices.AddRange([new(root - side, normal, low, default), new(root + side, normal, low, default)]);
            var middle = root + lean * .35f + new Vector3(0, height * .55f, 0);
            vertices.AddRange([new(middle - side * .8f, normal, Vector4.Lerp(low, high, .5f), default), new(middle + side * .8f, normal, Vector4.Lerp(low, high, .5f), default)]);
            vertices.Add(new(root + lean + new Vector3(0, height, 0), normal, high, new(0, 1)));
            indices.AddRange([first, first + 2, first + 1, first + 1, first + 2, first + 3, first + 2, first + 4, first + 3]);
        }
        return new([.. vertices], [.. indices]);
    }

    private static void Leaves(List<Vertex> vertices, List<uint> indices, Vector3 center, float size, int count, int seed, Vector4 color, float branch)
    {
        for (int i = 0; i < count; i++)
        {
            float up = 1 - 2 * (i + .5f) / count, around = i * 2.39996f + seed, wide = MathF.Sqrt(1 - up * up);
            var normal = new Vector3(wide * MathF.Cos(around), up, wide * MathF.Sin(around));
            var at = center + normal * size * (.75f + .25f * MathF.Sin(i * 7.3f + seed));
            var side = Vector3.Normalize(Vector3.Cross(normal, new(.3f, 1, .2f))) * size * .3f;
            var tip = Vector3.Cross(side, normal) * 1.2f + normal * size * .1f;
            var tint = (color * (.7f + .3f * (up + 1) / 2 + .12f * MathF.Sin(i * 3.7f))) with { W = 1 };
            uint first = (uint)vertices.Count;
            vertices.AddRange([new(at - side, normal, tint, new(branch, .4f)), new(at + side, normal, tint, new(branch, .4f)),
                new(at + tip, normal, tint, new(branch, 1)), new(at - tip, normal, tint, new(branch, .2f))]);
            indices.AddRange([first, first + 1, first + 2, first, first + 3, first + 1]);
        }
    }

    private static Mesh Bush()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i < 5; i++)
            Leaves(vertices, indices, new(.28f * MathF.Cos(i * 2.4f), .35f + .13f * i, .28f * MathF.Sin(i * 2.4f)), .36f, 90, i, new(.16f, .3f, .1f, 1), .3f + .15f * i);
        return new([.. vertices], [.. indices]);
    }

    private static Mesh Tree()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        void Limb(Vector3 from, Vector3 to, float thick, float thin, float start, float end)
        {
            var along = Vector3.Normalize(to - from);
            var a = Vector3.Normalize(Vector3.Cross(along, new(.2f, .1f, 1)));
            var b = Vector3.Cross(along, a);
            uint first = (uint)vertices.Count;
            const int Rings = 5, Sides = 8;
            for (int r = 0; r <= Rings; r++)
                for (int s = 0; s < Sides; s++)
                {
                    float t = r / (float)Rings;
                    var (sin, cos) = MathF.SinCos(s * MathF.Tau / Sides);
                    var normal = a * cos + b * sin;
                    vertices.Add(new(Vector3.Lerp(from, to, t) + normal * float.Lerp(thick, thin, t), normal, new(.3f, .21f, .14f, 1), new(float.Lerp(start, end, t), 0)));
                }
            for (uint r = 0; r < Rings; r++)
                for (uint s = 0; s < Sides; s++)
                {
                    uint i = first + r * Sides + s, j = first + r * Sides + (s + 1) % Sides;
                    indices.AddRange([i, i + Sides, j, j, i + Sides, j + Sides]);
                }
        }
        Limb(new(0, -.1f, 0), new(.1f, 3.4f, 0), .17f, .06f, 0, 0);
        Leaves(vertices, indices, new(.1f, 3.75f, 0), .75f, 260, 9, new(.2f, .38f, .1f, 1), .35f);
        for (int i = 0; i < 7; i++)
        {
            var (sin, cos) = MathF.SinCos(i * 2.4f);
            float y = 1.6f + i * .25f;
            Vector3 from = new(.03f * y, y, 0), to = from + new Vector3(cos * (1.25f - .09f * i), .55f, sin * (1.25f - .09f * i));
            Limb(from, to, .06f, .025f, 0, .8f);
            Leaves(vertices, indices, to + new Vector3(0, .12f, 0), .56f, 170, i, new(.18f, .35f, .09f, 1), .8f);
        }
        return new([.. vertices], [.. indices]);
    }

    // windBend and windAt of wind.glsl, in C#.
    private static (Vector3 Position, Vector3 Normal) Bend(Vector3 position, Vector3 normal, Vector3 root, Vector4 amount,
        float rate, float time, WindField wind, PlantContact[] contacts)
    {
        static float Smooth(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
        Vector3 stem = position - root, at = position;
        float reach = stem.Length();
        var along = Vector3.Normalize(new(wind.Velocity.X, 0, wind.Velocity.Y));
        var across = new Vector3(-along.Z, 0, along.X);
        float phase = root.X * .379f + root.Z * .617f;
        phase = MathF.Tau * (phase - MathF.Floor(phase));
        float load = WindField.Load(wind.At(root).Length());
        var bend = load * amount.X * (along * (.8f + .2f * MathF.Sin(time * rate + phase)) + across * .15f * MathF.Sin(time * rate * .73f + 2 * phase));
        var push = Vector2.Zero;
        foreach (var contact in contacts)
        {
            var away = new Vector2(at.X - contact.Position.X, at.Z - contact.Position.Z);
            float distance = away.Length();
            if (distance >= contact.Radius) continue;
            float near = (1 - Smooth(.3f, 1, distance / contact.Radius)) * (1 - Smooth(1, 2, MathF.Abs(root.Y - contact.Position.Y) / contact.Radius));
            push += away / MathF.Max(distance, .001f) * near * contact.Strength;
        }
        if (push.Length() > 1.5f) push *= 1.5f / push.Length();
        bend += amount.W * new Vector3(push.X, 0, push.Y);
        if (bend != Vector3.Zero && reach > .0001f)
        {
            Vector3 from = stem / reach, to = Vector3.Normalize(stem + bend), axis = Vector3.Cross(from, to);
            position = root + to * reach;
            normal += Vector3.Cross(axis, normal) + Vector3.Cross(axis, Vector3.Cross(axis, normal)) / (1 + Vector3.Dot(from, to));
        }
        load = WindField.Load(wind.At(at).Length());
        float wave = time * rate * 2.6f + phase + Vector3.Dot(stem, new(.9f, .6f, 1.1f));
        position += load * amount.Y * (along * (.45f + .35f * MathF.Sin(wave)) + new Vector3(0, .4f * MathF.Sin(wave * 1.31f), 0) + across * .3f * MathF.Sin(wave * .83f));
        float flutter = time * rate * 7 + Vector3.Dot(stem, new(13, 9, 11));
        position += MathF.Min(load, 1) * amount.Z * new Vector3(MathF.Sin(flutter), MathF.Sin(flutter * 1.17f + 2), MathF.Cos(flutter * .91f));
        // Culling boxes rely on this bound.
        if (Vector3.Distance(position, at) > WindField.Reach(amount.X, amount.Y, amount.Z, amount.W, wind.Velocity.Length() * (1 + wind.Gusts / 2)) + 1e-4f)
            throw new InvalidOperationException("A vertex left WindField.Reach.");
        return (position, Vector3.Normalize(normal));
    }

    // Someone walks through the field, and something blows up behind them.
    private static PlantContact[] Contacts(int tick, Vector3 eye)
    {
        var contacts = new PlantContacts();
        for (int t = 0; t <= tick; t++)
        {
            contacts.Touch(new(-9 + t * .02f, 0, -1.2f), .9f);
            if (t == 236) contacts.Blast(new(-6.5f, 0, -2.6f), 2.2f);
            contacts.Step();
        }
        return contacts.At(eye);
    }

    private static Fixture _fixture = null!;

    private static Scene Build(string input, string mode, int frame)
    {
        _fixture ??= JsonSerializer.Deserialize(input, FixtureJson.Default.Fixture)!;
        _plant ??= SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(_fixture.Plant)));
        _still ??= SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(_fixture.Still)));
        int tick = _fixture.Ticks[frame];
        float time = tick / 60f;
        var eye = new Vector3(-.6f, 3.1f, 10.6f);
        var view = Matrix4x4.CreateLookAt(eye, new(-.2f, 1.7f, -1), Vector3.UnitY);
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(.72f, 1.7777778f, .1f, 60);
        var wind = Weather.Wind(tick);
        var contacts = Contacts(tick, eye);
        bool temporal = mode is not ("run" or "seek" or "shadows");
        var scene = new Scene
        {
            ViewProjection = view * projection,
            ClearColor = new(.55f, .68f, .8f, 1),
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, time), new(Vector3.Normalize(new Vector3(-.55f, .6f, .5f)), 1.5f), default, default),
            SunShadows = new SunShadows { Cascades = 2, Distance = 24, Resolution = 1024, ContactLength = .1f, ReuseTiles = mode == "shadows" },
            AmbientOcclusion = new AmbientOcclusion(.4f, 1.2f),
            Temporal = temporal ? new TemporalAntialiasing(.85f) : null,
            Wind = mode == "rest" ? null : wind,
            PlantContacts = mode == "rest" ? [] : contacts,
        };
        Vertex[] plate =
        [
            new(new(-40, 0, 20), Vector3.UnitY, Vector4.One, new(0, 0)), new(new(40, 0, 20), Vector3.UnitY, Vector4.One, new(1, 0)),
            new(new(40, 0, -40), Vector3.UnitY, Vector4.One, new(1, 1)), new(new(-40, 0, -40), Vector3.UnitY, Vector4.One, new(0, 1))
        ];
        scene.Batches.Add(new(_ground ??= new Mesh(plate, [0, 2, 1, 0, 3, 2]) { Material = new PbrMaterial(new(.2f, .24f, .1f, 1), 0, .9f) }, _one));
        var factors = new PbrMaterial(Vector4.One, 0, .7f);
        foreach (var plant in Plants)
        {
            if (mode == "cpu")
            {
                // One mesh in world space. Rewriting the same array keeps the previous positions for the motion pass.
                int size = plant.Mesh.Vertices.Length;
                if (!_bent.TryGetValue(plant, out var bent))
                {
                    var indices = plant.Instances.SelectMany((_, i) => plant.Mesh.Indices.Select(index => index + (uint)(i * size))).ToArray();
                    var target = new Vertex[size * plant.Instances.Length];
                    _bent[plant] = bent = (target, new Mesh(target, indices) { Shading = _still.CreateMaterial(factors) });
                }
                for (int i = 0; i < plant.Instances.Length; i++)
                {
                    var (model, color) = (plant.Instances[i].Model, plant.Instances[i].Color);
                    for (int j = 0; j < size; j++)
                    {
                        var v = plant.Mesh.Vertices[j];
                        float h = v.Position.Y / plant.Stem.X;
                        var amount = plant.Bend * color.W * new Vector4(h * h, v.UV.X, v.UV.Y, h);
                        var (position, normal) = Bend(Vector3.Transform(v.Position, model), Vector3.Normalize(Vector3.TransformNormal(v.Normal, model)),
                            model.Translation, amount, plant.Stem.Y, time, wind, contacts);
                        bent.Vertices[i * size + j] = new(position, normal, v.Color * (color with { W = 1 }), v.UV);
                    }
                }
                bent.Mesh.MarkVerticesChanged();
                scene.Batches.Add(new(bent.Mesh, _one));
                continue;
            }
            if (!_moving.TryGetValue(plant, out var mesh))
                _moving[plant] = mesh = new(plant.Mesh.Vertices, plant.Mesh.Indices)
                {
                    Shading = _plant.CreateMaterial(factors).With("bend", plant.Bend).With("stem", new Vector4(plant.Stem, 0, 0)),
                };
            if (mode != "shadows")
            {
                scene.Batches.Add(new(mesh, plant.Instances));
                continue;
            }
            if (!_rest.TryGetValue(plant, out var still)) _rest[plant] = still = new(plant.Mesh.Vertices, plant.Mesh.Indices);
            scene.Batches.Add(new(mesh, plant.Instances) { ShadowCascades = 0b01 });
            scene.Batches.Add(new(still, plant.Instances) { Passes = RenderPass.Shadow, ShadowCascades = 0b10 });
        }
        return scene;
    }

    private static Mesh? _ground;
    private static readonly Instance[] _one = [new(Matrix4x4.Identity, Vector4.One)];

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(string json, string mode, int frame) => Renderer.Render(Build(json, mode, frame));
#else
    // Arguments: width, height, mode and an optional quality preset. Writes one PNG per tick and, with temporal
    // anti-aliasing, the motion vectors as raw little-endian floats.
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        string mode = args[2], quality = args.Length > 3 ? args[3] : "review", input = Console.In.ReadToEnd();
        int frames = JsonSerializer.Deserialize(input, FixtureJson.Default.Fixture)!.Ticks.Length;
        using var host = new NativeHost(width, height, true, "Wind", quality) { CaptureMotion = mode is "gpu" or "cpu" or "rest" };
        long far = 0;
        for (int i = mode == "seek" ? frames - 1 : 0; i < frames; i++)
        {
            host.Draw(Build(input, mode, i), $"{mode}-{i}.png");
            if (host.MotionVectors is { } motion)
                File.WriteAllBytes($"{mode}-{i}.motion", System.Runtime.InteropServices.MemoryMarshal.AsBytes(motion.AsSpan()).ToArray());
            far = host.CachedCascadeStats(1).Triangles;
        }
        Console.WriteLine($"{{\"temporal\":\"{host.TemporalStatus}\",\"farRedrawn\":{(host.StaticCascadeRedraws >> 1) & 1},\"farCached\":{far}}}");
    }
#endif
}
