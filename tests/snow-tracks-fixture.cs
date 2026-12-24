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

// A walker and a cart cross a snowy yard with a table and a ramp. Frame fields: view, tick, options. A full cover lies
// from tick 1200, the walker sets out at 1300 and the cart at 1500, and new snow falls from tick 2400 to 3600.
internal static partial class Program
{
    private const int NoTracks = 1;
    private static readonly WeatherTimeline Weather = new(3, new WeatherRates { SnowSeconds = 20 },
        new WeatherKey(0) { Temperature = -5, Snow = 1 }, new WeatherKey(1200) { Temperature = -5, Snow = 1 },
        new WeatherKey(1201) { Temperature = -5 }, new WeatherKey(2399) { Temperature = -5 },
        new WeatherKey(2400) { Temperature = -5, Snow = 1 }, new WeatherKey(3600) { Temperature = -5, Snow = 1 },
        new WeatherKey(3601) { Temperature = -5 });
    private static readonly SnowTrack[] Contacts = Record();
    private static readonly SnowTracks Tracks = new(Weather, 512, .04f);
    private static int _pressed;
    private static readonly Mesh Stone = Box(new(new(.13f, .12f, .11f, 1), 0, .85f)), Wood = Box(new(new(.3f, .2f, .12f, 1), 0, .8f));

    private static Mesh Box(PbrMaterial material) => new([.. Geometry.Cube.Vertices], [.. Geometry.Cube.Indices]) { Material = material };

    private static SnowTrack[] Record()
    {
        var contacts = new List<SnowTrack>();
        // Steps of 0.7 units along x, left and right of z = 1. They pass below the table.
        for (int i = 0; i < 18; i++)
        {
            var heel = new Vector3(-6 + .7f * i, 0, 1 + (i % 2 == 0 ? -.13f : .13f));
            contacts.Add(new(1300 + 30 * i, heel, heel + new Vector3(.2f, 0, 0), .13f, .7f));
        }
        // Two wheels roll along z and press down to the ground.
        for (int t = 0; t < 120; t++)
            foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                contacts.Add(new(1500 + t, new(-3 + .6f * side, 0, 5 - .1f * t), new(-3 + .6f * side, 0, 4.9f - .1f * t), .16f));
        return [.. contacts.OrderBy(c => c.Tick)];
    }

    internal static Scene Build(int width, int height, int[] f)
    {
        var (eye, target) = f[0] switch
        {
            1 => (new Vector3(0, 12, .01f), Vector3.Zero),
            2 => (new Vector3(-4.6f, 1.2f, 3.4f), new Vector3(-3, 0, 1)),
            _ => (new Vector3(-6, 2, 6), new Vector3(-1, 0, 0))
        };
        var sun = Vector3.Normalize(new Vector3(.8f, .55f, .5f));
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, target, f[0] == 1 ? -Vector3.UnitZ : Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3, (float)width / height, .1f, 200),
            Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sun, 20), new(eye, f[1] / 60f), new(sun, 1), default, default),
            SunLight = new(1.7f, 1.5f, 1.25f), HdrExposure = 0
        };
        void Add(Mesh mesh, Vector3 size, Vector3 at) => scene.Add(mesh, Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(at), Vector4.One);
        for (int x = -4; x <= 4; x++)
            for (int z = -4; z <= 4; z++) Add(Stone, new(4, 1, 4), new(4 * x, -.5f, 4 * z));
        // The walker passes below the table, whose top has snow without prints.
        Add(Wood, new(2.4f, .1f, 1.6f), new(3, .95f, 1));
        foreach (int x in (ReadOnlySpan<int>)[-1, 1])
            foreach (int z in (ReadOnlySpan<int>)[-1, 1]) Add(Wood, new(.1f, .9f, .1f), new(3 + 1.1f * x, .45f, 1 + .7f * z));
        // The flakes stay out of the picture, so that frames compare.
        scene.Weather = Weather.Render(f[1]) with { Flakes = 0 };
        if ((f[2] & NoTracks) == 0)
        {
            Tracks.Rewind(f[1]);
            for (_pressed = Tracks.Tracks.Count; _pressed < Contacts.Length && Contacts[_pressed].Tick <= f[1]; _pressed++) Tracks.Press(Contacts[_pressed]);
            Tracks.Update(scene, f[1]);
        }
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
        using var host = new NativeHost(width, height, true, "Snow tracks", args[2]) { ProfileFrames = true };
        for (int n = 0; n < args.Length - 3; n++)
        {
            host.Draw(Build(width, height, args[n + 3].Split(',').Select(int.Parse).ToArray()), $"{n}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { ms = host.LastTimings.WaitMs }));
        }
    }
#endif
}
