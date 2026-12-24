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

// A 64x64 monitor shows a camera view of a checkered card outside the main camera.
// Main pixels map 1:1 to view pixels, so every lens step can be checked exactly.
internal static partial class Program
{
    private const int Nearest = 9728;
    private const int Plain = 0, Lensed = 1, Keep = 2, MainLens = 3, Self = 4, Empty = 5, Hdr = 6, Lit = 7, Picture = 8;
    private static readonly RenderTexture Feed = new(64, 64);
    private static readonly byte[][] Quadrants = [[200, 40, 30], [30, 180, 60], [40, 70, 210], [230, 170, 40]];
    private static readonly Vector3 Source = new(20, 0, 0);

    // 16x16 texels. Even cells use the quadrant color and odd cells half of it.
    private static readonly TextureMap Checker = Image(16, (x, y) =>
    {
        var color = Quadrants[(x >= 8 ? 1 : 0) + (y >= 8 ? 2 : 0)];
        int scale = (x + y) % 2 == 0 ? 2 : 1;
        return [(byte)(color[0] * scale / 2), (byte)(color[1] * scale / 2), (byte)(color[2] * scale / 2)];
    });

    private static TextureMap Image(int size, Func<int, int, byte[]> color)
    {
        var pixels = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                color(x, y).CopyTo(pixels, (y * size + x) * 4);
                pixels[(y * size + x) * 4 + 3] = 255;
            }
        return new(new Atlas(size, size, pixels), MinFilter: Nearest, MagFilter: Nearest);
    }

    private static Batch Card(Vector3 center, float size, TextureMap emission, float albedo = 0)
    {
        Vertex Corner(float u, float v) => new(new(u - .5f, .5f - v, 0), Vector3.UnitZ, Vector4.One, new(u, v));
        var mesh = new Mesh([Corner(0, 1), Corner(1, 1), Corner(1, 0), Corner(0, 0)], [0, 1, 2, 0, 2, 3])
        {
            Material = new PbrMaterial(new(albedo, albedo, albedo, 1), 0, 1, Vector3.One),
            Maps = new SurfaceMaps(Emissive: emission),
            Uv1 = [new(0, 0), new(1, 0), new(1, 1), new(0, 1)]
        };
        var model = Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center);
        return new Batch(mesh, [new(model, Vector4.One)]) { Passes = RenderPass.Color };
    }

    private static Matrix4x4 Look(Vector3 eye, float width, float height) =>
        Matrix4x4.CreateLookAt(eye, eye - 8 * Vector3.UnitZ, Vector3.UnitY)
        * Matrix4x4.CreateOrthographic(width, height, .1f, 20);

    private static readonly Batch Monitor = Card(new(-1, 0, 0), 2, new(Feed.Image, MinFilter: Nearest, MagFilter: Nearest));
    private static readonly Batch Subject = Card(Source, 2, Checker);
    private static readonly Batch Diffuse = Card(Source, 2, Checker, .5f);
    private static readonly Scene[] Scenes = Enumerable.Range(0, 9).Select(Build).ToArray();

    // Grazing sunlight leaves flat cards lit only by emission. The monitor is 64x64 pixels at (32, 16).
    private static Scene Build(int mode)
    {
        Vector3 eye = new(0, 0, 8), sun = Vector3.UnitX;
        var scene = new Scene
        {
            ClearColor = new(0, 0, 1, 1), ViewProjection = Look(eye, 6, 3),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, sun, 8, 1024),
                new(eye, 0), new(sun, 1), default, default)
        };
        if (mode == Empty) return scene;
        if (mode != Picture) scene.Batches.Add(Monitor);
        scene.Batches.Add(mode == Lit ? Diffuse : Subject);
        var camera = new CameraView(Feed, Look(Source + 8 * Vector3.UnitZ, 2, 2), Source + 8 * Vector3.UnitZ);
        switch (mode)
        {
            case Hdr:
                // The view and the world both tone map. The monitor shows the graded feed as emission.
                scene.HdrExposure = 0;
                scene.Views.Add(camera);
                break;
            case Lit:
                // Outside the main camera, so only the view's own clusters can list this light.
                scene.LocalLights = [LocalLight.Point(Source + Vector3.UnitZ, new(6, 0, 0), 3)];
                scene.Views.Add(camera);
                break;
            case Picture:
                // No material shows the view, only the interface: whole at (104, 16), then the lower right quarter at half
                // brightness at (8, 60). Tone mapping must leave the picture alone.
                scene.HdrExposure = 0;
                scene.Views.Add(camera);
                var hud = new Hud(192, 96);
                hud.Begin(2);
                hud.Image(new(104, 16, 64, 64), Feed);
                hud.Image(new(8, 60, 32, 32), Feed, new HudRect(32, 32, 32, 32), new(.5f, .5f, .5f, 1));
                hud.AppendTo(scene);
                break;
            case Plain:
                scene.Views.Add(camera);
                break;
            case Lensed:
                scene.Views.Add(camera with { Lens = new Lens(8, .5f, .5f) });
                break;
            case MainLens:
                scene.Views.Add(camera);
                scene.Lens = new Lens(16, .5f);
                break;
            case Self:
                // The view sees only the monitor, which samples the view's own texture.
                var self = new Vector3(-1, 0, 8);
                scene.Views.Add(new CameraView(Feed, Look(self, 2, 2), self) { ClearColor = new(1, 0, 1, 1) });
                break;
        }
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(int mode) => Renderer.Render(Scenes[mode]);
#else
    public static void Main(string[] args)
    {
        var host = new NativeHost(192, 96, true, "Camera views", args[0]) { ProfileFrames = true };
        using (host)
        {
            for (int i = 1; i < args.Length; i++)
            {
                host.Draw(Scenes[int.Parse(args[i])], $"{i - 1}.png");
                var plan = host.LastPlan;
                if (plan.Has(FrameStage.Views) != host.LastTimings.ViewsMs.HasValue)
                    throw new InvalidOperationException("View timing does not match the plan.");
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    textures = host.RenderTextures, stages = plan.Stages.ToArray().Select(s => s.ToString()),
                    views = host.PassStats(FrameStage.Views).DrawCalls, samples = host.LitSamples,
                    targets = host.TargetCount
                }));
            }
        }
        if (host.TargetCount != 0) throw new InvalidOperationException("Render textures survived disposal.");
    }
#endif
}
