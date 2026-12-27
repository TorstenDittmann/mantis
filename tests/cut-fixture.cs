using System.Numerics;
using Mantis.Core;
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

// A red sheet with a wide slot in front of a blue wall and pillars. The slot is either cut out by the surface function
// or missing from the mesh. cut-smoke.cs compares the two.
internal static partial class Program
{
    private static readonly Mesh Wall = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        { Material = new PbrMaterial(new(.05f, .1f, .7f, 1), 0, .8f) };
    private static readonly PbrMaterial Red = new(new(.8f, .05f, .03f, 1), 0, .6f);
    private static readonly Mesh Mist = new(
        [new(new(-9, -9, 0), Vector3.UnitZ, Vector4.One, default), new(new(9, -9, 0), Vector3.UnitZ, Vector4.One, default),
         new(new(9, 9, 0), Vector3.UnitZ, Vector4.One, default), new(new(-9, 9, 0), Vector3.UnitZ, Vector4.One, default)],
        [0, 1, 2, 0, 2, 3]) { Material = new PbrMaterial(new(.6f, .7f, .6f, .35f), 0, 1) };
    private static readonly SurfaceMaps White = new(new TextureMap(new Atlas(1, 1, [255, 255, 255, 255])), DoubleSided: true);
    private static readonly Dictionary<string, Mesh> Sheets = [];
    private static Instance[] _sheet = [], _pillars = [];

    // Three strips, or the two that the slot leaves.
    private static Mesh Sheet(string surface, bool whole, bool maps)
    {
        string key = $"{surface} {whole} {maps}";
        if (Sheets.TryGetValue(key, out var mesh)) return mesh;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        foreach (var (from, to) in whole ? [(0f, .25f), (.25f, .75f), (.75f, 1f)] : new[] { (0f, .25f), (.75f, 1f) })
        {
            uint at = (uint)vertices.Count;
            foreach (var (u, v) in new[] { (from, 0f), (to, 0f), (to, 1f), (from, 1f) })
                vertices.Add(new(new(u - .5f, v - .5f, 0), Vector3.UnitZ, Vector4.One, new(u, v)));
            indices.AddRange([at, at + 1, at + 2, at, at + 2, at + 3]);
        }
        using var stream = typeof(Program).Assembly.GetManifestResourceStream($"Assets/{surface}.surface")!;
        return Sheets[key] = new([.. vertices], [.. indices])
        {
            Material = Red, Shading = SurfaceShader.Load(stream).CreateMaterial(Red),
            Maps = maps ? White : null, Uv1 = maps ? new Vector2[vertices.Count] : null
        };
    }

    // Words of a shot: "cut" lets the function cut the slot, "early" draws the camera depth first, "full" adds every pass
    // that reads depth, "fused" shares that depth with the motion pass, "maps" gives the sheet surface maps, "moved" a vertex
    // function, "unlit" an unlit one, and "own" a first-person depth.
    private static Scene Frame(string shot, int frame)
    {
        bool Has(string word) => shot.Split('-').Contains(word);
        var scene = new Scene
        {
            ClearColor = new(0, 1, 0, 1),
            ViewProjection = Matrix4x4.CreateLookAt(new(.02f * frame, 0, 0), new(.02f * frame, 0, -1), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(1.2f, 1.5f, .05f, 200),
            Lighting = new Lighting(Matrix4x4.Identity, new(.02f * frame, 0, 0, frame / 30f),
                new(Vector3.Normalize(new Vector3(-.5f, .7f, .8f)), 1.4f), default, new(.5f, .6f, .7f, 0))
        };
        if (Has("early") || Has("full"))
        {
            scene.HierarchicalDepth = true;
            // The sheet casts no shadow, and a contact shadow this short is none.
            scene.SunShadows = new SunShadows { Cascades = 2, Distance = 20, Resolution = 512, ContactLength = .00001f };
        }
        if (Has("full"))
        {
            scene.HdrExposure = 1;
            scene.AmbientOcclusion = new AmbientOcclusion(.4f, 1.2f);
            scene.Atmosphere = new Atmosphere { Density = .06f, Falloff = 0, Distance = 30, Steps = 24 };
            scene.DepthOfField = new DepthOfField(5, 2, .01f);
            scene.Temporal = new TemporalAntialiasing(.85f) { ShareDepth = Has("fused") };
        }
        float swing = .05f * frame;
        // New arrays each frame, so that motion vectors see what moved.
        _pillars = [new(Matrix4x4.CreateScale(16, 10, .5f) * Matrix4x4.CreateTranslation(0, 0, -7), Vector4.One),
            new(Matrix4x4.CreateScale(.3f, 6, .3f) * Matrix4x4.CreateTranslation(.4f - swing, 0, -4), Vector4.One),
            new(Matrix4x4.CreateScale(.3f, .3f, .3f) * Matrix4x4.CreateTranslation(-.6f, .2f, -1.5f), Vector4.One)];
        _sheet = [new(Matrix4x4.CreateScale(2) * Matrix4x4.CreateRotationY(.3f) * Matrix4x4.CreateTranslation(swing, 0, -2), Vector4.One)];
        var sheet = Sheet((Has("unlit") ? "glow" : Has("moved") ? "wave" : "slot") + (Has("cut") ? "" : "-whole"), Has("cut"), Has("maps"));
        var batches = new Batch[] { new(sheet, _sheet) { Passes = RenderPass.Color, FirstPerson = Has("own") }, new(Wall, _pillars) { Passes = RenderPass.Color } };
        // A hand often draws last, and the world that starts the next draws must not take its range of depth.
        if (Has("own")) Array.Reverse(batches);
        scene.Batches.AddRange(batches);
        if (Has("full"))
            scene.Batches.Add(new Batch(Mist, [new(Matrix4x4.CreateTranslation(0, 0, -6), Vector4.One)])
                { Passes = RenderPass.Transparent, SoftDistance = 1.5f });
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(string shot, int frame)
    {
        if (frame == 0) Renderer.Host.ResetHistory();
        Renderer.Render(Frame(shot, frame));
    }
#else
    // Arguments: the quality, then the shots. Writes the last of three frames of each, and its motion vectors.
    public static void Main(string[] args)
    {
        using var host = new NativeHost(192, 128, true, "Cut surfaces", args[0]) { CaptureMotion = true };
        foreach (string shot in args[1..])
        {
            host.ResetHistory();
            for (int i = 0; i < 3; i++) host.Draw(Frame(shot, i), i == 2 ? $"{args[0]}-{shot}.png" : null);
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                samples = host.LitSamples, fused = host.MotionInDepthPass,
                motion = shot.Contains("full") ? host.MotionVectors : null
            }));
        }
    }
#endif
}
