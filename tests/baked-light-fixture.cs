using System.Diagnostics;
using System.Numerics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using System.Text.Json;
using Mantis.Native;
#endif

namespace Mantis.Probe;

// A walled yard in full sun leads through a door into a white room with one colored wall.
// A plain gray figure walks from the yard to that wall.
internal static partial class Program
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(-1, .36f, .12f));
    private static readonly EnvironmentLighting Sky = new(MakeSky(), 0, .8f);
    private static readonly Mesh White = Paint(new(.82f, .8f, .76f)), Ground = Paint(new(.5f, .47f, .42f)),
        Red = Paint(new(.85f, .06f, .04f)), Blue = Paint(new(.05f, .12f, .85f)), Gray = Paint(new(.6f));
    private static readonly Dictionary<bool, BakedLight> Bakes = [];
    private static readonly Dictionary<(bool Blue, string Path), object> Kept = [];
    private static readonly Mesh Ball = MakeBall();

    private static Mesh Paint(Vector3 color) =>
        new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(color, 1), 0, .85f) };

    private static Instance Box(Vector3 low, Vector3 high) =>
        new(Matrix4x4.CreateScale(high - low) * Matrix4x4.CreateTranslation((low + high) / 2), Vector4.One);

    private static List<Batch> Building(bool blue)
    {
        const float w = .3f;
        return
        [
            // The floor is split under the room, where a seam would show most.
            new(Ground, [Box(new(-8, -.5f, -4), new(2, 0, 4)), Box(new(2, -.5f, -4), new(5 + w, 0, 4))]),
            new(White,
            [
                Box(new(-w, 3, -2.5f - w), new(5 + w, 3 + w, 2.5f + w)),
                Box(new(-w, 0, -2.5f - w), new(5 + w, 3, -2.5f)), Box(new(-w, 0, 2.5f), new(5 + w, 3, 2.5f + w)),
                Box(new(-w, 0, -2.5f), new(0, 3, -1.2f)), Box(new(-w, 0, 1.2f), new(0, 3, 2.5f)), Box(new(-w, 2.6f, -1.2f), new(0, 3, 1.2f))
            ]),
            new(blue ? Blue : Red, [Box(new(5, 0, -2.5f), new(5 + w, 3, 2.5f))])
        ];
    }

    private static LightBake Describe(bool blue) => new LightBake("walk")
    {
        Sun = Sun, Environment = Sky, Samples = 1024, ProbeSpacing = 1,
        ProbeVolume = new(new(-7.5f, .3f, -2.25f), new(4.7f, 2.7f, 2.25f))
    }.Add(Building(blue));

    private static EnvironmentMap MakeSky()
    {
        const int width = 64, height = 32;
        var radiance = new Vector3[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                radiance[y * width + x] = y < height / 2 ? Vector3.Lerp(new(.25f, .45f, .9f), new(.75f, .85f, 1), 2f * y / height) : new(.3f, .28f, .25f);
        return EnvironmentMap.Bake(width, height, radiance, size: 16, samples: 64);
    }

    private static Mesh MakeBall()
    {
        const int sides = 32, rows = 16;
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (int j = 0; j <= rows; j++)
            for (int i = 0; i <= sides; i++)
            {
                var (y, r) = MathF.SinCos((j / (float)rows - .5f) * MathF.PI);
                var (s, c) = MathF.SinCos(MathF.Tau * i / sides);
                Vector3 p = new(r * s, y, r * c);
                vertices.Add(new(p * .5f, p, Vector4.One, default));
                if (j == rows || i == sides) continue;
                uint a = (uint)(j * (sides + 1) + i), b = a + sides + 1;
                indices.AddRange([a, a + 1, b, b, a + 1, b + 1]);
            }
        return new([.. vertices], [.. indices]) { Material = Gray.Material };
    }

    // Path selects how the static batches reach the renderer. Every one must draw the same light.
    private static Scene Shot(float x, Vector3 eye, Vector3 target, bool baked, bool blue, string path, float aspect)
    {
        var lookup = Matrix4x4.CreateLookAt(eye, target, Vector3.UnitY);
        var scene = new Scene
        {
            ViewProjection = lookup * Matrix4x4.CreatePerspectiveFieldOfView(1.05f, aspect, .1f, 60),
            Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Sun, 1), default, default),
            SunShadows = new SunShadows { Cascades = 2, Distance = 24 }, Environment = Sky, HdrExposure = 0,
            BakedLight = baked ? Bakes[blue] : null, ClearColor = new(.5f, .65f, .9f, 1)
        };
        if (!Kept.TryGetValue((blue, path), out var kept))
        {
            var batches = Bakes[blue].Apply(Building(blue), out int missing);
            if (missing != 0) throw new InvalidOperationException($"{missing} surfaces lost their lightmap.");
            kept = path switch { "static" => new StaticGeometry(batches, 1), "resident" => Resident(batches), _ => batches };
            Kept.Add((blue, path), kept);
        }
        if (kept is StaticGeometry clusters) clusters.AppendVisible(scene);
        else if (kept is ResidentScene resident) resident.AppendTo(scene);
        else scene.Batches.AddRange((Batch[])kept);
        // Head, body and feet of the walker.
        scene.Add(Ball, Matrix4x4.CreateScale(.42f) * Matrix4x4.CreateTranslation(x, 1.62f, 0), Vector4.One);
        scene.Add(Ball, Matrix4x4.CreateScale(.6f, 1.05f, .6f) * Matrix4x4.CreateTranslation(x, .92f, 0), Vector4.One);
        scene.Add(Gray, [Box(new(x - .2f, 0, -.22f), new(x + .16f, .45f, -.04f)), Box(new(x - .2f, 0, .04f), new(x + .16f, .45f, .22f))]);
        return scene;

        static ResidentScene Resident(Batch[] batches)
        {
            var scene = new ResidentScene();
            foreach (var batch in batches) scene.Add(batch);
            return scene;
        }
    }

    private static Scene Shot(float[] v, string path) =>
        Shot(v[0], new(v[1], v[2], v[3]), new(v[4], v[5], v[6]), v[7] > 0, v[8] > 0, path, v[9]);

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Load(byte[] file, bool blue) => Bakes[blue] = BakedLight.Load(new MemoryStream(file));

    [JSExport]
    public static void Render(double[] shot, string path) => Renderer.Render(Shot([.. shot.Select(v => (float)v)], path));
#else
    // WIDTH HEIGHT, then one JSON array per shot: ten numbers and a path.
    public static void Main(string[] args)
    {
        var cache = new LightBakeCache();
        foreach (bool blue in new[] { false, true })
        {
            var clock = Stopwatch.StartNew();
            var (light, report) = LightBaker.Bake(Describe(blue), cache);
            using (var file = File.Create(blue ? "blue.mlight" : "red.mlight")) light.Save(file);
            // Draw what a game would load, not what the baker holds.
            using (var file = File.OpenRead(blue ? "blue.mlight" : "red.mlight")) Bakes[blue] = BakedLight.Load(file);
            Console.WriteLine(JsonSerializer.Serialize(new { bake = report, ms = clock.ElapsedMilliseconds, bytes = light.Bytes }));
        }
        using var host = new NativeHost(int.Parse(args[0]), int.Parse(args[1]), true, "Walk", "review");
        for (int i = 2; i < args.Length; i++)
        {
            var shot = JsonDocument.Parse(args[i]).RootElement;
            host.Draw(Shot([.. shot[0].EnumerateArray().Select(v => v.GetSingle())], shot[1].GetString()!), $"{i - 2}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { bytes = host.EnvironmentBytes, indirect = host.IndirectDrawCalls, draws = host.DrawCalls }));
        }
    }
#endif
}
