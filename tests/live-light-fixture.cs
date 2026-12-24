using System.Numerics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using System.Diagnostics;
using System.Text.Json;
using Mantis.Native;
#endif

namespace Mantis.Probe;

// A walled yard leads through a door into a white room with one red wall, lit by the sun and the sky, or at night by
// a lamp, a spot and a glowing panel with no sky at all. A sealed cellar has two rooms, a lamp in one of them and a
// panel between them that can break. The same probes come from a bake on the CPU or live from the GPU.
internal static partial class Program
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(-1, .36f, .12f));
    private static readonly EnvironmentLighting Sky = new(MakeSky(), .4f, .8f);
    private static readonly BatchBounds Box = new(new(-7.5f, .3f, -2.25f), new(4.7f, 2.7f, 2.25f));
    private static readonly Mesh White = Paint(new(.82f, .8f, .76f)), Ground = Paint(new(.5f, .47f, .42f)),
        Red = Paint(new(.85f, .06f, .04f)), Panel = Paint(new(.2f), new(1.5f, 4, 2)),
        // Dark enough that sixteen bounces hold nearly all of the light.
        Plaster = Paint(new(.62f, .6f, .56f));
    private static readonly LocalLight[] Lamps =
    [
        LocalLight.Point(new(3.6f, 2.2f, 1.4f), new(6, 5, 3.5f), 7, shadows: true),
        LocalLight.Spot(new(-2, 3, 0), new(20, 24, 30), 9, new(.3f, -1, .1f), .4f, .7f, shadows: true)
    ];
    private static readonly Batch[] Building =
    [
        new(Ground, [Block(new(-8, -.5f, -4), new(5.3f, 0, 4))]),
        new(White,
        [
            Block(new(-.3f, 3, -2.8f), new(5.3f, 3.3f, 2.8f)), Block(new(-.3f, 0, -2.8f), new(5.3f, 3, -2.5f)),
            Block(new(-.3f, 0, 2.5f), new(5.3f, 3, 2.8f)), Block(new(-.3f, 0, -2.5f), new(0, 3, -1.2f)),
            Block(new(-.3f, 0, 1.2f), new(0, 3, 2.5f)), Block(new(-.3f, 2.6f, -1.2f), new(0, 3, 1.2f)),
            Block(new(2, 0, -1.2f), new(3, 1, -.4f))
        ]),
        new(Red, [Block(new(5, 0, -2.5f), new(5.3f, 3, 2.5f))]),
        new(Panel, [Block(new(1, 1, -2.5f), new(2, 1.8f, -2.45f))])
    ];
    private static readonly LocalLight[] CellarLamp = [LocalLight.Point(new(2.4f, 2.2f, .3f), new(9, 7.5f, 5), 9, shadows: true)];
    private static readonly BatchBounds CellarBox = new(new(-3.7f, .3f, -2.2f), new(3.7f, 2.7f, 2.2f));
    private static readonly Batch CellarPanel = new(Plaster, [Block(new(-.15f, 0, -.7f), new(.15f, 2.2f, .7f))]);
    private static readonly Batch[] Cellar =
    [
        new(Plaster,
        [
            Block(new(-4.3f, 3, -2.8f), new(4.3f, 3.3f, 2.8f)), Block(new(-4.3f, 0, -2.8f), new(4.3f, 3, -2.5f)),
            Block(new(-4.3f, 0, 2.5f), new(4.3f, 3, 2.8f)), Block(new(-4.3f, 0, -2.5f), new(-4, 3, 2.5f)),
            Block(new(-.15f, 0, -2.5f), new(.15f, 3, -.7f)), Block(new(-.15f, 0, .7f), new(.15f, 3, 2.5f)),
            Block(new(-.15f, 2.2f, -.7f), new(.15f, 3, .7f))
        ]),
        new(Ground, [Block(new(-4.3f, -.3f, -2.8f), new(4.3f, 0, 2.8f))]), new(Red, [Block(new(4, 0, -2.5f), new(4.3f, 3, 2.5f))])
    ];
    private static readonly DynamicInstances Crate = new([Block(default, Vector3.One)]);
    private static readonly Batch CrateBatch = Crate.Bind(Ground);

    // The numbers of the scenes: day, night, the cellar with its panel and without.
    private const int Day = 0, Night = 1, Standing = 2, Breached = 3;
    private static readonly string[] Names = ["day", "night", "standing", "breached"];
    private static readonly BakedLight?[] Bakes = new BakedLight?[4];
    private static readonly LiveLight Yard = new(Box), Rooms = new(CellarBox);

    private static LocalLight[] LampsOf(int place) => place == Day ? [] : place == Night ? Lamps : CellarLamp;
    private static Batch[] Shapes(int place) => place <= Night ? Building : place == Standing ? [.. Cellar, CellarPanel] : Cellar;

    private static Mesh Paint(Vector3 color, Vector3 glow = default) =>
        new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(color, 1), 0, .9f, glow) };

    private static Instance Block(Vector3 low, Vector3 high) =>
        new(Matrix4x4.CreateScale(high - low) * Matrix4x4.CreateTranslation((low + high) / 2), Vector4.One);

    private static EnvironmentMap MakeSky()
    {
        const int width = 64, height = 32;
        var radiance = new Vector3[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                radiance[y * width + x] = y < height / 2 ? Vector3.Lerp(new(.25f, .45f, .9f), new(1.4f, .85f, .5f), x / (float)width) : new(.3f, .28f, .25f);
        return EnvironmentMap.Bake(width, height, radiance, size: 16, samples: 64);
    }

    // A thirteenth number asks for the probes themselves.
    private static DebugView ViewOf(int numbers) => numbers > 12 ? DebugView.Probes : DebugView.None;

    // Eye, target, place, light, tick, aspect, lamp and crate. Light is 0 for none, 1 for baked and 2 for live. The lamp
    // scales the lights, and by day it turns the sun by its distance from 1, in radians. A crate at zero is absent.
    private static Scene Shot(float[] v)
    {
        Vector3 eye = new(v[0], v[1], v[2]), target = new(v[3], v[4], v[5]);
        int place = (int)v[6];
        var sun = place == Day && v[10] != 1 ? Vector3.Transform(Sun, Matrix4x4.CreateRotationY(v[10] - 1)) : Sun;
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, target, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1.05f, v[9], .1f, 60),
            Lighting = new(Matrix4x4.Identity, new(eye, v[8] / 60), new(sun, 1), default, default), SunLight = place == Day ? Vector3.One : default,
            SunShadows = new SunShadows { Cascades = 2, Distance = 24 }, Environment = place == Day ? Sky : null, HdrExposure = 0,
            LocalLights = [.. LampsOf(place).Select(l => l with { Intensity = l.Intensity * v[10] })],
            BakedLight = v[7] == 1 ? Bakes[place] : null, LiveLight = v[7] == 2 ? place <= Night ? Yard : Rooms : null
        };
        scene.Batches.AddRange(Shapes(place));
        if (v[11] != 0)
        {
            var moved = Block(new(v[11] - .3f, 0, 1.2f), new(v[11] + .3f, .6f, 1.8f));
            if (Crate[0] != moved) Crate[0] = moved;
            scene.Batches.Add(CrateBatch);
        }
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Load(byte[] file, int place) => Bakes[place] = BakedLight.Load(new MemoryStream(file));

    [JSExport]
    public static void Render(double[] shot)
    {
        Renderer.Debug = ViewOf(shot.Length);
        Renderer.Render(Shot([.. shot.Select(v => (float)v)]));
    }

    [JSExport]
    public static void Reset() => Renderer.Host.ResetHistory();

    [JSExport]
    public static int Updates() => Renderer.Host.LiveProbeUpdates;
#else
    // WIDTH HEIGHT, then one array of twelve numbers per shot. An empty array resets the history.
    public static void Main(string[] args)
    {
        for (int place = 0; place < Names.Length; place++)
        {
            var bake = new LightBake(Names[place])
            {
                Sun = place == Day ? Sun : default, Environment = place == Day ? Sky : null, LocalLights = LampsOf(place),
                ProbeSpacing = 1, ProbeVolume = place <= Night ? Box : CellarBox, Bounces = 16, Samples = 2048
            };
            var (light, _) = LightBaker.Bake(bake.Add(Shapes(place), lightmap: false));
            string path = Names[place] + ".mlight";
            using (var file = File.Create(path)) light.Save(file);
            using (var file = File.OpenRead(path)) Bakes[place] = BakedLight.Load(file);
        }
        using var host = new NativeHost(int.Parse(args[0]), int.Parse(args[1]), true, "Live", "review");
        for (int i = 2; i < args.Length; i++)
        {
            float[] shot = [.. JsonDocument.Parse(args[i]).RootElement.EnumerateArray().Select(v => v.GetSingle())];
            if (shot.Length == 0) host.ResetHistory();
            else
            {
                var clock = Stopwatch.StartNew();
                host.Debug = ViewOf(shot.Length);
                host.Draw(Shot(shot), $"{i - 2}.png");
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    updates = host.LiveProbeUpdates, unsettled = host.LiveProbesUnsettled, probes = host.LiveProbes,
                    bytes = host.LiveLightBytes, triangles = host.LiveGeometry.Triangles, ms = clock.ElapsedMilliseconds
                }));
            }
        }
    }
#endif
}
