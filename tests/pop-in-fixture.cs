using System.Numerics;
using System.Text.Json.Nodes;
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

// A slow walk through a forest, 3 cm per frame. "full" draws every plant and the ground in full detail,
// "switch" changes the levels of plants at once and "blend" dissolves them. The same plants stand in all three, but
// "full" keeps those that the others thin out. The last frames
// use temporal anti-aliasing and contact shadows, which draw depth first, and the very last one shows motion vectors. See pop-in-smoke.cs.
public static partial class Program
{
    private const int Width = 480, Height = 270, Walk = 32, Frames = 43;
    private static readonly TerrainNoise Hills = new(282, 0, new TerrainLayer(60, 5, 3)), Groves = new(9, 0, new TerrainLayer(30, 1, 2));
    private static readonly Terrain Ground = new(Hills.Height);
    private static readonly TerrainScatter Grass = new(1, 1.1f, (_, slope) => slope < .8f ? 1 : 0) { MinScale = .7f, MaxScale = 1.4f };
    private static readonly TerrainScatter Trees = new(2, 4, (p, slope) => slope < .6f && MathF.Abs(p.Z) > 3 ? .35f + Groves.Height(p.X, p.Z) : 0)
        { Jitter = .7f, MinScale = .8f, MaxScale = 1.5f };
    private static readonly PbrMaterial Material = new(Vector4.One, 0, .9f);
    // Trees draw with the program for images and grass with the one without.
    private static readonly SurfaceMaps Bark = new(new TextureMap(new Atlas(1, 1, [255, 255, 255, 255])));
    private static readonly Mesh[] Tufts = [Cone(9, .16f, .5f, new(.2f, .5f, .1f, 1)), Cone(3, .16f, .5f, new(.2f, .5f, .1f, 1))];
    private static readonly Mesh[] Pines = [Cone(48, 1.4f, 7, new(.05f, .25f, .1f, 1), Bark), Cone(12, 1.4f, 7, new(.05f, .25f, .1f, 1), Bark), Cone(4, 1.4f, 7, new(.05f, .25f, .1f, 1), Bark)];
    private static readonly Scene Scene = new();
    private static TerrainGeometry? _ground;
    private static TerrainFoliage? _foliage;

    private static Mesh Cone(int sides, float radius, float height, Vector4 color, SurfaceMaps? maps = null)
    {
        var vertices = new List<Vertex>();
        for (int i = 0; i < sides; i++)
        {
            var (s0, c0) = MathF.SinCos(MathF.Tau * i / sides);
            var (s1, c1) = MathF.SinCos(MathF.Tau * (i + 1) / sides);
            Vector3 a = new(c0 * radius, 0, -s0 * radius), b = new(c1 * radius, 0, -s1 * radius), top = new(0, height, 0);
            var normal = Vector3.Normalize(Vector3.Cross(b - a, top - a));
            foreach (var p in new[] { a, b, top }) vertices.Add(new(p, normal, color, default));
        }
        return new([.. vertices], [.. Enumerable.Range(0, vertices.Count).Select(i => (uint)i)]) { Material = Material, Maps = maps, Uv1 = maps == null ? null : new Vector2[vertices.Count] };
    }

    private static FoliageLayer[] Layers(string mode) => mode == "full"
        ?
        [
            new(Grass, new FoliageLevel(0, Tufts[0])) { Reach = 500, Dense = 1, Tilt = 1 },
            new(Trees, new FoliageLevel(0, Pines[0])) { Reach = 500, Dense = 1, Shadow = Pines[2], ShadowReach = 60 },
        ]
        :
        [
            new(Grass, new FoliageLevel(0, Tufts[0]), new FoliageLevel(.03f, Tufts[1])) { Reach = 45, Blend = mode == "blend", Dense = .4f, Tilt = 1 },
            new(Trees, new FoliageLevel(0, Pines[0]), new FoliageLevel(.05f, Pines[1]), new FoliageLevel(.4f, Pines[2]))
                { Reach = 70, Blend = mode == "blend", Dense = .6f, Shadow = Pines[2], ShadowReach = 60 },
        ];

    private static Scene Frame(int i, string mode)
    {
        Ground.Stream(default, 100);
        _ground ??= new(Ground, (_, n) => new(.35f, .3f * n.Y, .2f, 1)) { Material = Material };
        _foliage ??= new(Ground, Layers(mode));
        // A long last stride makes motion that shows.
        float x = -45 + i * .03f + (i == Frames - 1 ? .3f : 0);
        var eye = new Vector3(x, Ground.Height(x, 0) + 1.7f, 0);
        Scene.ViewProjection = Matrix4x4.CreateLookAt(eye, eye + new Vector3(1, -.06f, -.08f), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, (float)Width / Height, .1f, 300);
        var sun = Vector3.Normalize(new(-.5f, .8f, .35f));
        // The sun's maps cover the whole walk, so they need no second drawing.
        Scene.Lighting = new(Lighting.DirectionalShadow(new(-42, 0, 0), sun, 80), new(eye, i / 60f), new(sun, 1.2f), new(.25f), default);
        Scene.SunShadows = i < Walk ? null : new() { Cascades = 1, Distance = 60, Resolution = 512, ContactLength = .3f };
        Scene.Temporal = i < Walk ? null : new TemporalAntialiasing();
        Scene.LodPixelError = mode == "full" ? 0 : 1;
        Scene.Batches.Clear();
        _ground.AppendVisible(Scene, Width, Height);
        _foliage.Append(Scene);
        return Scene;
    }

    private static DebugView View(int i) => i < Frames - 1 ? DebugView.None : DebugView.Motion;
#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(string mode, int frame)
    {
        Renderer.Debug = View(frame);
        Renderer.Render(Frame(frame, mode));
        return Renderer.Host.ProfileJson();
    }
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(Width, Height, true, "PopIn", "review") { CaptureResidentCounts = true };
        for (int i = 0; i < Frames; i++)
        {
            host.Debug = View(i);
            host.Draw(Frame(i, args[0]), $"{args[0]}-{i}.png");
            Console.WriteLine(JsonNode.Parse(host.ProfileJson())!.ToJsonString());
        }
    }
#endif
}
