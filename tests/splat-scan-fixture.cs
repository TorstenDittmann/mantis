using System.Numerics;
using Mantis.Game;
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

// A photo scan as a textured mesh and as splats, from any side. The mesh glows with its own texture and reflects nothing,
// so both show the colors of the photos.
internal static partial class Program
{
    private static readonly Assets Files = Assets.Load(typeof(Program).Assembly);
    private static readonly SplatInstance Splats = new(Files.Splats("scan"));
    private static readonly Batch[] Model = [.. Files.Scene("scan").Primitives.Select(static p =>
        new Batch(new Mesh(p.Mesh.Vertices, p.Mesh.Indices)
        {
            Uv1 = p.Mesh.Uv1, Maps = new SurfaceMaps(Emissive: p.Mesh.Maps!.BaseColor),
            Material = new PbrMaterial(new(0, 0, 0, 1), 1, 1, Vector3.One)
        }, [new(Files.Scene("scan").Nodes[p.NodeIndex].World, Vector4.One)]))];

    // Eye, target, aspect, allowed error in pixels, and 1 for the mesh or 0 for the splats.
    private static Scene Shot(float[] v)
    {
        var eye = new Vector3(v[0], v[1], v[2]);
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, new(v[3], v[4], v[5]), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.6f, v[6], .05f, 100),
            Lighting = new(Matrix4x4.Identity, new(eye, 0), new(0, 1, 0, 1), default, default),
            ClearColor = new(.5f, .6f, .7f, 1), SplatPixelError = v[7]
        };
        if (v[8] == 1) scene.Batches.AddRange(Model);
        else scene.Splats.Add(Splats);
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(double[] shot) => Renderer.Render(Shot([.. shot.Select(v => (float)v)]));

    [JSExport]
    public static int Drawn() => Renderer.Host.SplatsDrawn;
#else
    // WIDTH HEIGHT, then one array of numbers per shot.
    public static void Main(string[] args)
    {
        using var host = new NativeHost(int.Parse(args[0]), int.Parse(args[1]), true, "Splats of a scan", "review") { AntialiasLitScenes = true };
        for (int i = 2; i < args.Length; i++)
        {
            host.Draw(Shot([.. JsonDocument.Parse(args[i]).RootElement.EnumerateArray().Select(v => v.GetSingle())]), $"{i - 2}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { drawn = host.SplatsDrawn, driver = host.Driver }));
        }
    }
#endif
}
