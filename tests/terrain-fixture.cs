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

// Hills from above, so that ground covers the whole frame and a crack shows the red background. The coarse pixel
// error puts different detail levels next to each other. Frames run in order. See terrain-smoke.cs.
internal static partial class Program
{
    private const int Width = 480, Height = 270;
    private static readonly TerrainNoise Hills = new(280, 0, new(90, 14, 4), new(40, 6, 3, Ridged: true));
    private static readonly Terrain Ground = new((x, z) => Hills.Height(x, z) * Math.Clamp((x + 80) / 60, .05f, 1));
    private static readonly TerrainGeometry Geometry = new(Ground, (p, n) => new(.02f, .25f + .5f * (n.Y - .6f), .1f + p.Y * .01f, 1));

    /// <summary>0 to 3 are views, 4 has mismatched edges on purpose, 5 is view 0 after digging, 6 after leaving and returning.</summary>
    private static Scene Frame(int mode)
    {
        if (mode == 5) Ground.Deform(new(0, 0), 14, 9);
        if (mode == 6) Ground.Stream(new(4000, 0), 100);
        Ground.Stream(default, 200);
        int view = mode < 4 ? mode : 0;
        var eye = new Vector3(view * 25 - 30, 70, view * 11 - 10);
        var scene = new Scene
        {
            ClearColor = new(1, 0, 0, 1), LodPixelError = 8,
            ViewProjection = Matrix4x4.CreateLookAt(eye, eye + new Vector3(.1f * view, -1, .6f - .2f * view), Vector3.UnitZ) *
                Matrix4x4.CreatePerspectiveFieldOfView(1, (float)Width / Height, 1, 400),
        };
        var sun = Vector3.Normalize(new(.4f, 1, .3f));
        scene.Lighting = new(Lighting.DirectionalShadow(eye with { Y = 0 }, sun, 120, 1024), new(eye, 0), new(sun, 1), new(.3f), default);
        if (mode == 4)
            foreach (var tile in Ground.Tiles)
                scene.Batches.Add(Geometry.Get(tile, ((tile.X + tile.Z) & 1) == 0 ? default
                    : LodProjection.Create(scene.ViewProjection, Width, Height, 60)));
        else Triangles = Geometry.AppendVisible(scene, Width, Height);
        return scene;
    }

    private static int Triangles;

    // FNV-1a over every resident sample, to compare the runtimes bit for bit.
    private static string Digest()
    {
        ulong hash = 14695981039346656037;
        foreach (var tile in Ground.Tiles.OrderBy(t => (t.Z, t.X)))
            foreach (float height in Ground.Samples(tile))
                hash = (hash ^ BitConverter.SingleToUInt32Bits(height)) * 1099511628211;
        return hash.ToString("x16");
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(int mode) => Renderer.Render(Frame(mode));
    [JSExport]
    public static int Count() => Triangles;
    [JSExport]
    public static string Hash() => Digest();
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(Width, Height, true, "Terrain", "review");
        for (int i = 0; i < args.Length; i++)
        {
            host.Draw(Frame(int.Parse(args[i])), $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { triangles = Triangles, digest = Digest() }));
        }
    }
#endif
}
