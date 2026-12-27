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

// Hills under a layer of clouds. Frame fields: view, thousandths of an hour, percent of cover, storm and towers, time in
// thirtieths of a second, heading in degrees from north, pitch, field of view, options and temporal frames.
internal static partial class Program
{
    private const float Far = 5000;
    private const int Temporal = 1, NoShadow = 2, NoClouds = 4, Flash = 8, Strokes = 16, FaintShadow = 32;
    private static readonly DaySky Sky = new();
    private static readonly Mesh Ground = Hills();

    private static Mesh Hills()
    {
        const int side = 160;
        const float size = 24000;
        static float Height(float x, float z)
        {
            float far = MathF.Min(MathF.Sqrt(x * x + z * z) / 9000, 1);
            return far * far * (500 + 420 * MathF.Sin(x / 1300 + 1) * MathF.Cos(z / 1700) + 160 * MathF.Sin(x / 510 + z / 730));
        }
        var vertices = new Vertex[(side + 1) * (side + 1)];
        var indices = new List<uint>();
        for (int j = 0; j <= side; j++)
            for (int i = 0; i <= side; i++)
            {
                float x = ((float)i / side - .5f) * size, z = ((float)j / side - .5f) * size;
                var n = Vector3.Normalize(new(Height(x - 20, z) - Height(x + 20, z), 40, Height(x, z - 20) - Height(x, z + 20)));
                vertices[j * (side + 1) + i] = new(new(x, Height(x, z), z), n, Vector4.One, default);
                if (i == side || j == side) continue;
                uint a = (uint)(j * (side + 1) + i), b = a + side + 1;
                indices.AddRange([a, b, a + 1, a + 1, b, b + 1]);
            }
        return new(vertices, [.. indices]) { Material = new PbrMaterial(new(.22f, .27f, .13f, 1), 0, 1) };
    }

    internal static Scene Build(int width, int height, int[] f)
    {
        float seconds = f[5] / 30f;
        var sky = Sky.At(f[1] / 1000.0, new SkyWeather(f[2] / 100f) { Storm = f[3] / 100f });
        var (sin, cos) = MathF.SinCos(f[6] * MathF.PI / 180);
        var (up, flat) = MathF.SinCos(f[7] * MathF.PI / 180);
        var forward = f[6] == -1 ? sky.SunDirection : new Vector3(sin * flat, up, -cos * flat);
        // Two eyes on the line from the middle of the ground to the sun: far above the clouds and just below them.
        if (f[0] >= 4) forward = -sky.SunDirection;
        var eye = f[0] switch { 4 => sky.SunDirection * Far, 5 => sky.SunDirection * (590 / sky.SunDirection.Y), 1 => new Vector3(0, 1500, 0), 2 => new(0, 900, 0), 3 => new(0, 300, 0), _ => new Vector3(0, 40, 0) };
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, eye + forward, MathF.Abs(forward.Y) > .99f ? Vector3.UnitX : Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(f[8] * MathF.PI / 180, (float)width / height, 1, 30000),
            Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sky.LightDirection, 40), new(eye, seconds), new(0, 1, 0, 1), default, default),
            Atmosphere = new Atmosphere
            {
                Density = f[0] >= 4 ? 0 : .00002f, Falloff = .002f, Distance = 16000,
                Clouds = new CloudLayer { Towers = f[4] / 100f, Shadow = (f[9] & NoShadow) != 0 ? 0 : (f[9] & FaintShadow) != 0 ? .2f : 1, Strokes = (f[9] & Strokes) != 0 ? .02f : 0 }
            }
        };
        if ((f[9] & Flash) != 0) scene.Weather = new Weather { Lightning = 1 };
        if ((f[9] & Temporal) != 0) scene.Temporal = new TemporalAntialiasing();
        sky.Apply(scene);
        if ((f[9] & NoClouds) != 0) scene.Atmosphere = scene.Atmosphere with { Clouds = null };
        scene.Batches.Add(new(Ground, [new Instance(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        return scene;
    }

    private static int Warm(int[] f) => f.Length > 10 ? f[10] : 1;
    private static int[] Before(int[] f, int frames)
    {
        var copy = f.ToArray();
        copy[5] -= frames;
        return copy;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int width, int height, int[] frame)
    {
        for (int i = Warm(frame) - 1; i >= 0; i--) Renderer.Render(Build(width, height, Before(frame, i)));
    }
#else
    // Usage: width height quality frame...
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        using var host = new NativeHost(width, height, true, "Clouds", args[2]) { ProfileFrames = true };
        for (int n = 0; n < args.Length - 3; n++)
        {
            var frame = args[n + 3].Split(',').Select(int.Parse).ToArray();
            for (int i = Warm(frame) - 1; i > 0; i--) host.Draw(Build(width, height, Before(frame, i)));
            host.Draw(Build(width, height, frame), $"{n}.png");
            var sun = Sky.At(frame[1] / 1000.0).SunDirection;
            Console.WriteLine(JsonSerializer.Serialize(new { drawn = host.CloudShadowsDrawn, ms = host.LastTimings.WaitMs, sun = new[] { sun.X, sun.Y, sun.Z } }));
        }
    }
#endif
}
