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

// A walk through a forest at eye height. "plain" submits every plant in ordinary batches with full detail, "exact"
// draws the same with TerrainFoliage, and "tuned" adds detail levels, thinning and simple shadows. "tuned-direct" lets
// the CPU select the plants. See foliage-smoke.cs.
public static partial class Program
{
    private const int Width = 480, Height = 270;
    private static readonly TerrainNoise Hills = new(282, 0, new TerrainLayer(60, 5, 3)), Groves = new(9, 0, new TerrainLayer(30, 1, 2));
    private static readonly TerrainPath Trail = TerrainPath.Follow(Hills.Height, [new(-70, 5), new(-20, -10), new(25, 8), new(75, -6)], 2, 1.5f);
    private static readonly Terrain Ground = new((x, z) => Trail.Shape(x, z, Hills.Height(x, z)));
    private static readonly TerrainScatter Grass = new(1, 1.1f, (p, slope) => slope < .8f ? 1 - Trail.Coverage(p.X, p.Z) : 0)
        { MinScale = .7f, MaxScale = 1.4f };
    private static readonly TerrainScatter Trees = new(2, 4, (p, slope) => slope < .6f && Trail.Coverage(p.X, p.Z) == 0 ? .35f + Groves.Height(p.X, p.Z) : 0)
        { Jitter = .7f, MinScale = .8f, MaxScale = 1.5f };
    private static readonly PbrMaterial Material = new(Vector4.One, 0, .9f);
    private static readonly Mesh[] Tufts = [Cone(9, .16f, .5f, new(.2f, .5f, .1f, 1)), Cone(3, .16f, .5f, new(.2f, .5f, .1f, 1))];
    private static readonly Mesh[] Pines = [Cone(48, 1.4f, 7, new(.05f, .25f, .1f, 1)), Cone(12, 1.4f, 7, new(.05f, .25f, .1f, 1)), Cone(5, 1.4f, 7, new(.05f, .25f, .1f, 1))];
    private static readonly Scene Scene = new();
    private static TerrainGeometry? _ground;
    private static TerrainFoliage? _foliage;

    private static Mesh Cone(int sides, float radius, float height, Vector4 color)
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
        return new([.. vertices], [.. Enumerable.Range(0, vertices.Count).Select(i => (uint)i)]) { Material = Material };
    }

    private static readonly FoliageLayer[] Exact =
    [
        new(Grass, new FoliageLevel(0, Tufts[0])) { Reach = 500, Dense = 1, Tilt = 1 },
        new(Trees, new FoliageLevel(0, Pines[0])) { Reach = 500, Dense = 1, Shadow = Pines[0], ShadowReach = 500 },
    ];
    private static readonly FoliageLayer[] Tuned =
    [
        new(Grass, new FoliageLevel(0, Tufts[0]), new FoliageLevel(.03f, Tufts[1])) { Reach = 60, Blend = false, Dense = .4f, Tilt = 1 },
        new(Trees, new FoliageLevel(0, Pines[0]), new FoliageLevel(.05f, Pines[1]), new FoliageLevel(.25f, Pines[2]))
            { Reach = 300, Blend = false, Dense = .6f, Shadow = Pines[2], ShadowReach = 60 },
    ];

    private static Batch[] Plain(FoliageLayer[] layers)
    {
        // Read the transforms from the placed plants, but submit them as a game without TerrainFoliage would.
        var scene = new Scene { Lighting = Scene.Lighting };
        using var foliage = new TerrainFoliage(Ground, layers);
        foliage.Append(scene);
        return [.. scene.Batches.GroupBy(b => (b.Mesh, b.Passes)).Select(g => new Batch(g.Key.Mesh, [.. g.SelectMany(b => b.Instances)]) { Passes = g.Key.Passes })];
    }

    /// <summary>0 to 3 walk along the trail, 4 to 6 hold still, 7 has a crater and 8 returns after an eviction.</summary>
    private static Scene Frame(int i, string mode)
    {
        if (i == 7) Ground.Deform(new(-8, 0), 9, -5);
        if (i == 8)
        {
            Ground.Stream(new(4000, 0), 40);
            _foliage?.Append(Scene);
        }
        Ground.Stream(default, 100);
        _ground ??= new(Ground, (_, n) => new(.35f, .3f * n.Y, .2f, 1)) { Material = Material };
        _foliage ??= mode == "plain" ? null : new(Ground, mode == "exact" ? Exact : Tuned);
        float x = -45 + 12 * Math.Min(i, 3);
        var eye = new Vector3(x, Ground.Height(x, 0) + 1.7f, 0);
        Scene.ViewProjection = Matrix4x4.CreateLookAt(eye, eye + new Vector3(1, -.06f, -.08f), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, (float)Width / Height, .1f, 300);
        var sun = Vector3.Normalize(new(-.5f, .8f, .35f));
        Scene.Lighting = new(Lighting.DirectionalShadow(eye, sun, 60), new(eye, 0), new(sun, 1.2f), new(.25f), default);
        Scene.SunShadows = new() { Cascades = 3, Distance = 60, Resolution = 512, ContactLength = 0 };
        // Draw the ground alike in all modes.
        Scene.LodPixelError = 1;
        Scene.Batches.Clear();
        _ground.AppendVisible(Scene, Width, Height);
        if (mode == "plain") Scene.Batches.AddRange(Plain(Exact));
        else _foliage!.Append(Scene);
        return Scene;
    }

    private static string Report(string profile)
    {
        var report = JsonNode.Parse(profile)!;
        report["plants"] = _foliage?.Plants ?? 0;
        report["instanceBytes"] = _foliage?.InstanceBytes ?? 0;
        return report.ToJsonString();
    }
#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(string mode, int frame)
    {
        Renderer.Host.GpuDriven = mode != "tuned-direct";
        Renderer.Render(Frame(frame, mode));
        return Report(Renderer.Host.ProfileJson());
    }
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(Width, Height, true, "Foliage", "review")
            { GpuDriven = args[0] != "tuned-direct", CaptureResidentCounts = true };
        for (int i = 0; i < 9; i++)
        {
            host.Draw(Frame(i, args[0]), $"{args[0]}-{i}.png");
            Console.WriteLine(Report(host.ProfileJson()));
        }
    }
#endif
}
