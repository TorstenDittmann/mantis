using System.Numerics;
using Mantis.Graphics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// A wall in front of a field of crates and swaying foliage. Ambient occlusion turns on the camera depth
// prepass, so the opaque pass is occlusion culled. "on" culls, "off" draws every instance. Crates beside the
// wall and above it stay in view, the ones straight behind it are hidden, and a few sit in front of it.
// The foliage sways in the built-in vertex program, so its boxes grow by its reach before the test.
internal static partial class Program
{
    private static Vertex Point(Vector3 position, Vector3 normal) => new(position, normal, Vector4.One, default);

    private static Mesh Box(Vector3 min, Vector3 max, Func<Vertex[], uint[], Mesh> make)
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        foreach (var n in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ })
        {
            var u = MathF.Abs(n.Y) > .5f ? Vector3.UnitX : Vector3.UnitY;
            var v = Vector3.Cross(n, u);
            uint start = (uint)vertices.Count;
            var center = (min + max) / 2;
            var half = (max - min) / 2;
            foreach (var (x, y) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                vertices.Add(Point(center + half * (n + x * u + y * v), n));
            indices.AddRange([start, start + 1, start + 2, start, start + 2, start + 3]);
        }
        return make([.. vertices], [.. indices]);
    }

    private static readonly Mesh Ground = Box(new(-30, -.1f, -30), new(30, 0, 30),
        (v, i) => new Mesh(v, i) { Material = new PbrMaterial(new(.45f, .42f, .38f, 1), 0, .85f) });
    private static readonly Mesh Wall = Box(new(-2.4f, 0, -.2f), new(2.4f, 2.6f, .2f),
        (v, i) => new Mesh(v, i) { Material = new PbrMaterial(new(.7f, .66f, .6f, 1), 0, .7f) });
    private static readonly Mesh Crate = Box(new(-.25f), new(.25f),
        (v, i) => new Mesh(v, i) { Material = new PbrMaterial(new(.75f, .5f, .3f, 1), 0, .6f) });
    private static readonly Mesh Fern = Box(new(-.15f, 0, -.15f), new(.15f, .9f, .15f),
        (v, i) => new Mesh(v, i) { Surface = Surface.Foliage });

    private static readonly Instance[] One = [new(Matrix4x4.Identity, Vector4.One)];
    private static readonly Instance[] Crates = Field(24, 12, (x, z) => Matrix4x4.CreateRotationY(.3f * x + .7f * z)
        * Matrix4x4.CreateTranslation(-6 + .5f * x, .25f + .15f * ((x + z) % 3), -2 - .8f * z));
    private static readonly Instance[] Ferns = Field(16, 8, (x, z) => Matrix4x4.CreateScale(1, 1 + .1f * (x % 4), 1)
        * Matrix4x4.CreateTranslation(-4 + .5f * x + .2f * (z % 2), 0, -1.5f - .9f * z));
    private static readonly Instance[] Front = [.. Enumerable.Range(0, 3).Select(i =>
        new Instance(Matrix4x4.CreateTranslation(-1 + i, .25f, 1.6f), new(.5f, .7f, 1, 1)))];

    private static Instance[] Field(int columns, int rows, Func<int, int, Matrix4x4> place)
    {
        var instances = new Instance[columns * rows];
        for (int z = 0; z < rows; z++)
            for (int x = 0; x < columns; x++)
                instances[z * columns + x] = new(place(x, z), new(.8f + .2f * (x % 2), .8f + .2f * (z % 2), .85f, 1));
        return instances;
    }

    private static Scene Frame(int frame)
    {
        var eye = new Vector3(.3f, 1.5f, 5.5f);
        var view = Matrix4x4.CreateLookAt(eye, new Vector3(0, 1.1f, -2), Vector3.UnitY);
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(.9f, 1.5f, .1f, 60);
        var scene = new Scene
        {
            ViewProjection = view * projection,
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, .5f + frame / 30f),
                new(Vector3.Normalize(new Vector3(-.5f, .7f, .4f)), 1.6f), default, default),
            SunShadows = new SunShadows { Cascades = 2, Distance = 20, Resolution = 1024 },
            AmbientOcclusion = new AmbientOcclusion(.4f, 1.2f)
        };
        scene.Batches.Add(new(Ground, One));
        scene.Batches.Add(new(Wall, One));
        scene.Batches.Add(new(Crate, Crates));
        scene.Batches.Add(new(Crate, Front));
        scene.Batches.Add(new(Fern, Ferns));
        return scene;
    }

    private static string Report(GpuHost host) =>
        System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["occlusionBatches"] = host.OcclusionBatches,
            ["occlusionInstances"] = host.OcclusionInstances,
            ["occlusionKept"] = host.OcclusionKept,
            ["instances"] = 2 + Crates.Length + Front.Length + Ferns.Length,
            ["drawCalls"] = host.DrawCalls,
            ["litSamples"] = host.LitSamples
        });

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(string mode, int frame)
    {
        Renderer.Host.OcclusionCulling = mode == "on";
        Renderer.Render(Frame(frame));
        return Report(Renderer.Host);
    }
#else
    // Arguments: width, height, mode (on or off), quality and frames. Writes mode-frame.png and prints one
    // JSON line per frame.
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]), frames = int.Parse(args[4]);
        string mode = args[2];
        using var host = new NativeHost(width, height, true, "Occlusion", args[3]) { OcclusionCulling = mode == "on" };
        for (int i = 0; i < frames; i++)
        {
            host.Draw(Frame(i), $"{mode}-{args[3]}-{i}.png");
            Console.WriteLine(Report(host));
        }
    }
#endif
}
