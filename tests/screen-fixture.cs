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

// The camera view fixture with a prepared screen function. A 64x64 monitor shows a camera view
// of a checkered card outside the main camera, and main pixels map 1:1 to view pixels.
internal static partial class Program
{
    private const int Nearest = 9728;
    private const int Plain = 0, ViewScreen = 1, MainScreen = 2, Rows = 3, Textured = 4, InkScreen = 5;
    private static ScreenShader? _shader, _textured;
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

    // Each effect sets every declared parameter, four numbers each.
    private static ScreenEffect Effect(float[] values, int index)
    {
        var effect = _shader!.CreateEffect();
        int count = _shader.Parameters.Count, start = index * count * 4;
        for (int i = 0; i < count; i++)
            effect = effect.With(_shader.Parameters[i], new Vector4(values.AsSpan(start + 4 * i, 4)));
        return effect;
    }

    // Two by two texels. The volume adds two slices: the back one is red 200, and it answers (across, down) in green and blue.
    private static readonly TextureMap Cells = Image(2, (x, y) => [(byte)(50 + 100 * x), (byte)(60 + 100 * y), 128]);
    private static readonly VolumeTexture Grade = Volume();
    private static VolumeTexture Volume()
    {
        var pixels = new byte[2 * 2 * 2 * 4];
        for (int i = 0; i < 8; i++)
            new byte[] { (byte)(i >= 4 ? 200 : 10), (byte)(50 + 100 * (i & 1)), (byte)(60 + 100 * (i >> 1 & 1)), 255 }.CopyTo(pixels, 4 * i);
        return new(2, 2, 2, pixels) { Linear = false, Wrap = 33071 };
    }

    // Grazing sunlight leaves flat cards lit only by emission. The monitor is 64x64 pixels at (32, 16).
    private static Scene Build(int mode, float[] effects, float time)
    {
        Vector3 eye = new(0, 0, 8), sun = Vector3.UnitX;
        var scene = new Scene
        {
            ClearColor = new(0, 0, 1, 1), ViewProjection = Look(eye, 6, 3),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, sun, 8, 1024),
                new(eye, 0), new(sun, 1), default, default)
        };
        scene.Batches.Add(Monitor);
        scene.Batches.Add(Subject);
        var camera = new CameraView(Feed, Look(Source + 8 * Vector3.UnitZ, 2, 2), Source + 8 * Vector3.UnitZ);
        switch (mode)
        {
            case Plain:
                scene.Views.Add(camera);
                break;
            case ViewScreen:
                scene.Views.Add(camera with { Lens = new Lens(8) { Screen = Effect(effects, 0), Time = time } });
                break;
            case InkScreen:
                // Zero sharpness makes white paper everywhere. Both direct and neighbor reads should see it.
                scene.HdrExposure = 0;
                scene.FlowXdog = new FlowXdog(Sharpness: 0);
                goto case MainScreen;
            case MainScreen:
                // 96 output rows in 6 lens rows give 16 pixel blocks.
                scene.Views.Add(camera);
                scene.Lens = new Lens { Rows = 6, Screen = Effect(effects, 1), Time = time };
                break;
            case Textured:
                // Only the effect samples the view.
                scene.Batches.Remove(Monitor);
                scene.Views.Add(camera);
                scene.Lens = new Lens
                {
                    Screen = _textured!.CreateEffect().With("mask", Cells).With("dirt", Cells)
                        .With("feed", new TextureMap(Feed.Image, MinFilter: Nearest, MagFilter: Nearest)).With("lut", Grade)
                };
                break;
            case Rows:
                // 96 / 40 = 2.4 pixels per block. Scanlines mark every other block row.
                scene.Views.Add(camera);
                scene.Lens = new Lens(Scanlines: .5f) { Rows = 40 };
                break;
        }
        return scene;
    }

    private static float[] Numbers(string text) =>
        text.Split(',').Select(n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();

    private static Scene Load(string screen, string textured, float[] effects, float time, int mode)
    {
        _shader ??= ScreenShader.Load(new MemoryStream(Convert.FromBase64String(screen)));
        _textured ??= ScreenShader.Load(new MemoryStream(Convert.FromBase64String(textured)));
        return Build(mode, effects, time);
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(string screen, string textured, string effects, double time, int mode) =>
        Renderer.Render(Load(screen, textured, Numbers(effects), (float)time, mode));
#else
    public static void Main(string[] args)
    {
        // Input: the prepared screen file in base64, then the effect parameters and the time.
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        string screen = input.RootElement.GetProperty("screen").GetString()!;
        string textured = input.RootElement.GetProperty("textured").GetString()!;
        var effects = Numbers(input.RootElement.GetProperty("effects").GetString()!);
        float time = input.RootElement.GetProperty("time").GetSingle();
        var host = new NativeHost(192, 96, true, "Screen functions", "review");
        using (host)
        {
            for (int i = 0; i < args.Length; i++)
                host.Draw(Load(screen, textured, effects, time, int.Parse(args[i])), $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { screenPipelines = host.ScreenPipelines }));
        }
    }
#endif
}
