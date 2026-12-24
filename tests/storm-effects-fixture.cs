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

// A shed, a wall and a row of posts on a plain at dusk. Frame fields: view, tick, options. The strike hits at tick 600.
internal static partial class Program
{
    private const int NoBolt = 1, NoLight = 2, NoRain = 4, NoSplashes = 8;
    private static readonly Vector4 White = Vector4.One;
    private static readonly RainMap Rain = new(512, .125f);
    private static readonly RainSplashes Splashes = new(12);
    private static readonly LightningBolts Bolts = new();
    private static readonly LightningStrike[] Strikes = [new(600, new(190, 0, -500), 5) { Top = 480 }];
    private static readonly Mesh Stone = Box(new(new(.32f, .31f, .3f, 1), 0, .85f)), Wood = Box(new(new(.3f, .2f, .12f, 1), 0, .8f));

    private static Mesh Box(PbrMaterial material) => new([.. Geometry.Cube.Vertices], [.. Geometry.Cube.Indices]) { Material = material };

    internal static Scene Build(int width, int height, int[] f)
    {
        float seconds = f[1] / 60f;
        bool on(int option) => (f[2] & option) != 0;
        var (eye, target) = f[0] switch
        {
            // Under the edge of the roof, close to the ground, and from above.
            1 => (new Vector3(0, 1.1f, 6.2f), new Vector3(0, 1.4f, 0)),
            2 => (new Vector3(5, .5f, 8), new Vector3(4, 0, 5)),
            3 => (new Vector3(0, 40, .01f), Vector3.Zero),
            4 => (new Vector3(7, 3.5f, 9), new Vector3(5, 0, 5)),
            _ => (new Vector3(-6, 1.7f, 16), new Vector3(3, 3.2f, 0))
        };
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, target, f[0] == 3 ? -Vector3.UnitZ : Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3, (float)width / height, .1f, 3000),
            Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, Vector3.Normalize(new(.3f, 1, .4f)), 40), new(eye, seconds),
                new(Vector3.Normalize(new(.3f, 1, .4f)), 1), default, default),
            SunLight = new(.03f, .035f, .05f), HdrExposure = 0,
            Atmosphere = new Atmosphere { Density = .002f, Ambient = new(.05f, .06f, .08f), Distance = 400, SunIntensity = .1f }
        };
        void Add(Mesh mesh, Vector3 size, Vector3 at) => scene.Add(mesh, Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(at), White);
        // Small tiles, because software renderers place points on huge triangles differently.
        for (int x = -10; x <= 10; x++)
            for (int z = -10; z <= 10; z++) Add(Stone, new(40, 1, 40), new(40 * x, -.5f, 40 * z));
        Add(Wood, new(7, .2f, 5), new(0, 3, 0));
        foreach (int x in (ReadOnlySpan<int>)[-1, 1])
            foreach (int z in (ReadOnlySpan<int>)[-1, 1]) Add(Wood, new(.2f, 2.9f, .2f), new(3.2f * x, 1.45f, 2.2f * z));
        Add(Stone, new(6, 2, .5f), new(9, 1, -2));
        for (int i = 0; i < 6; i++) Add(Wood, new(.15f, 1.2f, .15f), new(-9 + 2.2f * i, .6f, 8));
        float rain = on(NoRain) ? 0 : 1;
        scene.Weather = new Weather { Rain = rain, Wetness = rain, Puddles = .4f * rain, Lightning = on(NoLight) ? 0 : .12f * WeatherTimeline.Glow(f[1] - 600) };
        Rain.Update(scene, wait: true);
        if (!on(NoSplashes)) Splashes.Draw(scene);
        if (!on(NoBolt)) (on(NoLight) ? new LightningBolts { Light = default } : Bolts).Draw(scene, f[1], Strikes);
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int width, int height, int[] frame) => Renderer.Render(Build(width, height, frame));
#else
    // Usage: width height quality frame...
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        using var host = new NativeHost(width, height, true, "Storm effects", args[2]) { ProfileFrames = true };
        for (int n = 0; n < args.Length - 3; n++)
        {
            host.Draw(Build(width, height, args[n + 3].Split(',').Select(int.Parse).ToArray()), $"{n}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { ms = host.LastTimings.WaitMs, splashes = Splashes.Splashes, edges = Splashes.Edges }));
        }
    }
#endif
}
