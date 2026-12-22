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

// A gray yard with a post, a wall and a chrome ball under DaySky. Frame fields: thousandths of an hour, percent of
// clouds and haze, heading in degrees from north, pitch, field of view and options. Heading -1 looks at the sun and
// -2 at the moon. Option 1 adds fog with a cloud layer, 2 reads light baked at noon,
// 4 leaves out the yard and 8 adds temporal anti-aliasing, for frames that follow each other.
internal static partial class Program
{
    private const float Gray = .4f, Post = 2.2f;
    private static readonly Mesh Stone = Block(new(new(Gray, Gray, Gray, 1), 0, 1));
    private static readonly Mesh Chrome = Ball(new(new(.95f, .95f, .95f, 1), 1, .05f));
    private static readonly Batch Floor = new(Stone, [new(Matrix4x4.CreateScale(60, 1, 60) * Matrix4x4.CreateTranslation(0, -.5f, 0), Vector4.One)]);
    private static readonly DaySky Sky = new();
    private static BakedLight? _baked;

    private static Mesh Block(PbrMaterial material) => new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = material };

    private static Mesh Ball(PbrMaterial material)
    {
        const int across = 48, down = 24;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int y = 0; y <= down; y++)
            for (int x = 0; x <= across; x++)
            {
                var (s, c) = MathF.SinCos(MathF.PI * y / down);
                var (u, v) = MathF.SinCos(MathF.Tau * x / across);
                var n = new Vector3(s * v, c, s * u);
                vertices.Add(new(n, n, Vector4.One, default));
                if (x == across || y == down) continue;
                uint a = (uint)(y * (across + 1) + x), b = a + across + 1;
                indices.AddRange([a, a + 1, b, a + 1, b + 1, b]);
            }
        return new([.. vertices], [.. indices]) { Material = material };
    }

    private static (Vector3 Eye, Vector3 Forward, Matrix4x4 Camera) Look(DaySky.Frame sky, int width, int height, int[] f)
    {
        var (sin, cos) = MathF.SinCos(f[3] * MathF.PI / 180);
        var (up, flat) = MathF.SinCos(f[4] * MathF.PI / 180);
        var forward = f[3] == -1 ? sky.SunDirection : f[3] == -2 ? sky.MoonDirection : new Vector3(sin * flat, up, -cos * flat);
        var eye = new Vector3(0, 2.2f, 0) - Vector3.Normalize(new(forward.X, 0, forward.Z)) * 8;
        return (eye, forward, Matrix4x4.CreateLookAt(eye, eye + forward, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(f[5] * MathF.PI / 180, (float)width / height, .1f, 100));
    }

    internal static Scene Build(int width, int height, int[] f)
    {
        var sky = Sky.At(f[0] / 1000.0, new(f[1] / 100f, f[2] / 100f));
        var (eye, _, camera) = Look(sky, width, height, f);
        var scene = new Scene
        {
            ViewProjection = camera,
            Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sky.LightDirection, 40), new(eye, f[0] * 3.6f), new(0, 1, 0, 1), default, default),
            SunShadows = new SunShadows { Distance = 45, Softness = .02f, CasterReach = 60 }
        };
        if ((f[6] & 1) != 0)
            scene.Atmosphere = new Atmosphere
            {
                Density = .004f, Distance = 60, LocalLights = 0,
                Clouds = new CloudLayer { Base = 150, Thickness = 60, FeatureSize = 220, Wind = new(.02f, .01f) }
            };
        var noon = Sky.At(12);
        if ((f[6] & 2) != 0)
        {
            _baked ??= LightBaker.Bake(new LightBake("yard")
            {
                Sun = noon.LightDirection, SunLight = noon.SunLight, Environment = noon.Environment, TexelsPerMeter = .25f, Samples = 256
            }.Add(Floor)).Light;
            scene.BakedLight = _baked;
            scene.BakedLightTint = sky.BakedTint(noon, 0);
        }
        if ((f[6] & 8) != 0) scene.Temporal = new TemporalAntialiasing();
        sky.Apply(scene);
        if ((f[6] & 4) != 0) return scene;
        scene.Batches.AddRange((f[6] & 2) != 0 ? _baked!.Apply([Floor]) : [Floor]);
        scene.Add(Stone, [
            new(Matrix4x4.CreateScale(.3f, Post, .3f) * Matrix4x4.CreateTranslation(0, Post / 2, 0), Vector4.One),
            new(Matrix4x4.CreateScale(3, 1.6f, .3f) * Matrix4x4.CreateTranslation(-4.2f, .8f, -2), new(1, .55f, .3f, 1))]);
        scene.Add(Chrome, Matrix4x4.CreateScale(.8f) * Matrix4x4.CreateTranslation(3.2f, .8f, -1), Vector4.One);
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int width, int height, int[] frame) => Renderer.Render(Build(width, height, frame));
#else
    private static float[] Display(Vector3 linear, float stops)
    {
        // The post shader's tone curve and sRGB encoding.
        linear *= MathF.Pow(2, stops);
        return [.. new[] { linear.X, linear.Y, linear.Z }.Select(x =>
        {
            float m = Math.Clamp(x * (2.51f * x + .03f) / (x * (2.43f * x + .59f) + .14f), 0, 1);
            return 255 * (m <= .0031308f ? 12.92f * m : 1.055f * MathF.Pow(m, 1 / 2.4f) - .055f);
        })];
    }

    // What the CPU expects of a frame: sky colors on a grid of pixels, level ground in light and shadow with the pixels
    // of the post's shadow, and where the sun and moon stand on the screen.
    private static object Expect(int width, int height, int[] f)
    {
        var sky = Sky.At(f[0] / 1000.0, new(f[1] / 100f, f[2] / 100f));
        var (eye, _, camera) = Look(sky, width, height, f);
        Matrix4x4.Invert(camera, out var inverse);
        var grid = new List<object>();
        for (int y = 5; y < height; y += 10)
            for (int x = 5; x < width; x += 10)
            {
                var far = Vector4.Transform(new Vector4((x + .5f) / width * 2 - 1, 1 - (y + .5f) / height * 2, 1, 1), inverse);
                var d = Vector3.Normalize(new Vector3(far.X, far.Y, far.Z) / far.W - eye);
                float sun = Vector3.Distance(d, sky.SunDirection), moon = Vector3.Distance(d, sky.MoonDirection);
                if (d.Y < .015f || MathF.Min(sun, moon) < .06f) continue;
                grid.Add(new { x, y, color = Display(sky.Radiance(d), sky.Exposure) });
            }
        var l = sky.LightDirection;
        var away = -Vector3.Normalize(new Vector3(l.X, 0, l.Z));
        float reach = l.Y > 0 ? MathF.Min(.5f * Post * MathF.Sqrt(1 - l.Y * l.Y) / l.Y, 1.6f) : 0;
        object Ground(float turn, float distance) => Pixel(Vector3.Transform(away * distance, Matrix4x4.CreateRotationY(turn)));
        object Pixel(Vector3 p)
        {
            var c = Vector4.Transform(new Vector4(p, 1), camera);
            return new { x = (c.X / c.W + 1) / 2 * width, y = (1 - c.Y / c.W) / 2 * height, front = c.W > 0 };
        }
        // The gray floor reflects its base color and about four percent of the sky.
        var shade = sky.SkyLight * (Gray * .96f + .03f);
        var direct = sky.SunLight * MathF.Max(l.Y, 0) * (Gray * .96f + .01f);
        return new
        {
            hours = sky.Hours, exposure = sky.Exposure, moonlit = sky.Moonlit, phase = sky.MoonPhase, grid,
            shadow = Ground(0, reach), beside = new[] { Ground(1.2f, 1.6f), Ground(-1.2f, 1.6f) }, reach,
            lit = Display(shade + direct, sky.Exposure), shaded = Display(shade, sky.Exposure),
            sun = Pixel(eye + sky.SunDirection * 50), moon = Pixel(eye + sky.MoonDirection * 50)
        };
    }

    // Usage: width height quality frame... Each frame prints what the CPU expects of it.
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        using var host = new NativeHost(width, height, true, "Day and night", args[2]);
        for (int i = 0; i < args.Length - 3; i++)
        {
            var frame = args[i + 3].Split(',').Select(int.Parse).ToArray();
            host.Draw(Build(width, height, frame), $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(Expect(width, height, frame)));
        }
    }
#endif
}
