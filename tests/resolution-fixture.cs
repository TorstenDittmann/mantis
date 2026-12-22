using System.Diagnostics;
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

// A camera in a lit room turns between a cheap wall and an expensive one: the same tiles seen through
// many layers of full-screen glass. A HUD bar and a one-pixel HUD line sit over both. resolution-smoke.cs
// checks the HUD pixels from the same numbers. Keep them in sync.
internal static partial class Program
{
    public const int Width = 320, Height = 180;
    // Software WebGPU in the browser is much slower, so the browser crossing uses fewer layers.
    private static int _layers = 100;
    private static readonly Vector3 Eye = new(0, 0, 8);
    private static Scene Room = Build();

    private static PbrMaterial Glow(Vector3 emission, float alpha = 1) => new(new(0, 0, 0, alpha), 0, 1, emission);

    private static Mesh Quad(Vector3 center, Vector3 right, Vector3 up, Vector3 normal, Vector4 color, PbrMaterial? material = null)
    {
        Vertex Corner(float x, float y) => new(center + x * right + y * up, normal, color, default);
        return new Mesh([Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1)], [0, 1, 2, 0, 2, 3]) { Material = material };
    }

    private static Scene Build()
    {
        var scene = new Scene
        {
            ClearColor = new(0, 0, 0, 1),
            HdrExposure = 0,
            Temporal = new TemporalAntialiasing(),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 24, 1024), new(Eye, 0),
                new(Vector3.UnitY, 1), default, default)
        };
        Instance[] once = [new(Matrix4x4.Identity, Vector4.One)];
        // Two walls of colored tiles: one ahead at z = -1, one behind the camera at z = 17.
        foreach (var (z, normal) in new[] { (-1f, Vector3.UnitZ), (17f, -Vector3.UnitZ) })
            for (int x = 0; x < 8; x++)
                for (int y = 0; y < 4; y++)
                {
                    var color = new Vector3((x + 1) / 8f, (y + 1) / 4f, ((x + y) % 3) / 2f) * .8f;
                    var tile = Quad(new(-7 + 2 * x, -3 + 2 * y, z), Vector3.UnitX * .95f, Vector3.UnitY * .95f, normal,
                        Vector4.One, Glow(color));
                    scene.Batches.Add(new(tile, once) { Passes = RenderPass.Color });
                }
        // The expensive view: faint glass sheets that each cover the whole view in front of the first wall.
        for (int i = 0; i < _layers; i++)
        {
            var sheet = Quad(new(0, 0, i * .04f), Vector3.UnitX * 12, Vector3.UnitY * 8, Vector3.UnitZ, Vector4.One,
                Glow(new(.008f, .006f, .004f), .016f));
            scene.Batches.Add(new(sheet, once) { Passes = RenderPass.Transparent });
        }
        // HUD in clip space: a bar over the left half of the lower quarter and a one-pixel line at column 241.
        scene.Batches.Add(new(Quad(new(-.5f, -.75f, .5f), Vector3.UnitX * .5f, Vector3.UnitY * .25f, default,
            new(1, .8f, .2f, 1)), once) { Passes = RenderPass.Overlay });
        float column = (241.5f / Width) * 2 - 1;
        scene.Batches.Add(new(Quad(new(column, .5f, .5f), Vector3.UnitX * (1f / Width), Vector3.UnitY * .5f, default,
            new(0, 1, 1, 1)), once) { Passes = RenderPass.Overlay });
        return scene;
    }

    // View 0 looks at the expensive wall, view 1 turns around to the cheap one.
    private static Scene Look(int view)
    {
        var forward = view == 0 ? -Vector3.UnitZ : Vector3.UnitZ;
        Room.ViewProjection = Matrix4x4.CreateLookAt(Eye, Eye + forward, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1f, (float)Width / Height, .1f, 40);
        return Room;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int view) => Renderer.Render(Look(view));

    [JSExport]
    public static void Configure(int layers)
    {
        _layers = layers;
        Room = Build();
    }

    // The page waits for the device and reports each frame's cost, as a native offscreen host measures it.
    [JSExport]
    public static void Finished(double ms) => Renderer.Host.RecordFrameTime(ms);

    // A budget of zero keeps the scale fixed at the maximum.
    [JSExport]
    public static void SetResolution(double budget, double min, double max) =>
        Renderer.Resolution = new(budget > 0 ? budget : null, (float)min, (float)max);
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(Width, Height, true, "Resolution", "review") { KeepPixels = true };
        if (args[0] == "fixed") Fixed(host, args[1..]);
        else if (args[0] == "history") History(host);
        else Cross(host, args[1..]);
    }

    // Draw each view at each fixed scale until the temporal history settles, and save the last frame.
    private static void Fixed(NativeHost host, string[] scales)
    {
        foreach (var text in scales)
        {
            float scale = float.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
            host.Resolution = new(null, scale, scale);
            for (int view = 0; view < 2; view++)
            {
                for (int i = 0; i < 11; i++) host.Draw(Look(view));
                host.Draw(Look(view), $"fixed-{text}-{view}.png");
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    scale = host.RenderScale, view, width = host.Width, height = host.Height, renderWidth = host.RenderWidth,
                    renderHeight = host.RenderHeight, targets = host.TargetCount, targetBytes = host.TargetBytes,
                    temporalResets = host.TemporalResets, temporal = host.TemporalStatus, stages = host.LastPlan.Stages.ToArray()
                        .Select(s => s.ToString())
                }));
            }
        }
    }

    // A glossy floor under the tiles that shows them by screen-space reflection, metered automatically. The controller
    // lowers the scale and raises it again on made-up frame times, so the changes land on the same frames every run.
    private static void History(NativeHost host)
    {
        var scene = Look(1);
        scene.Reflections = new ScreenReflections();
        scene.AutoExposure = new AutoExposure();
        scene.Batches.Add(new(Quad(new(0, -4, 8), Vector3.UnitX * 12, Vector3.UnitZ * 12, Vector3.UnitY, Vector4.One,
            new PbrMaterial(new(.9f, .9f, .9f, 1), 1, .08f)), [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        host.Resolution = new(1000, .5f, 1);
        byte[]? previous = null;
        for (int frame = 0; frame < 48; frame++)
        {
            if (frame == 16) while (host.ScaleDrops == 0) host.RecordFrameTime(1900);
            if (frame == 32) while (host.ScaleRaises == 0) host.RecordFrameTime(300);
            host.Draw(scene);
            var pixels = host.Pixels!;
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                frame, scale = host.RenderScale, change = previous == null ? 0 : Difference(pixels, previous),
                temporalFrame = host.TemporalFrame, temporalResets = host.TemporalResets,
                reflections = host.ReflectionStatus, reflectionResets = host.ReflectionResets, targets = host.TargetCount
            }));
            previous = pixels;
        }
        // Settings that the game changes still start again, and so does a new output size.
        host.Resolution = new(null, .75f, .75f);
        host.Draw(scene);
        Console.WriteLine(JsonSerializer.Serialize(new { frame = "settings", temporalFrame = host.TemporalFrame, reflections = host.ReflectionStatus }));
        host.Draw(scene);
        host.Resize(Width / 2, Height / 2);
        host.Draw(scene);
        Console.WriteLine(JsonSerializer.Serialize(new { frame = "resize", temporalFrame = host.TemporalFrame, reflections = host.ReflectionStatus }));
    }

    // Measure both views at full scale, then cross the expensive view twice with a budget between them.
    // Offscreen frames wait for the device, so each frame's duration is its cost.
    private static void Cross(NativeHost host, string[] route)
    {
        double Mean(int view, int frames)
        {
            var times = new List<double>();
            for (int i = 0; i < frames; i++)
            {
                long start = Stopwatch.GetTimestamp();
                host.Draw(Look(view));
                times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
            times.Sort();
            return times[times.Count / 2];
        }
        host.Resolution = ResolutionSettings.Off;
        Mean(1, 5);
        double cheap = Mean(1, 15), expensive = Mean(0, 15);
        var references = new[] { Pixels(host, 0), Pixels(host, 1) };
        double budget = (cheap + expensive) / 2;
        Console.WriteLine(JsonSerializer.Serialize(new { cheap, expensive, budget }));
        host.Resolution = new(budget, .5f, 1);
        byte[]? previous = null;
        int frame = 0;
        foreach (var segment in route)
        {
            var parts = segment.Split(':');
            int view = int.Parse(parts[0]), frames = int.Parse(parts[1]);
            for (int i = 0; i < frames; i++, frame++)
            {
                long start = Stopwatch.GetTimestamp();
                host.Draw(Look(view));
                double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                var pixels = host.Pixels!;
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    frame, view, ms, scale = host.RenderScale, width = host.Width, height = host.Height,
                    renderWidth = host.RenderWidth, renderHeight = host.RenderHeight,
                    // Mean absolute RGB difference from the previous frame and from the full-scale view.
                    change = previous == null ? 0 : Difference(pixels, previous),
                    error = Difference(pixels, references[view])
                }));
                previous = pixels;
            }
        }
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            drops = host.ScaleDrops, raises = host.ScaleRaises, missed = host.MissedScaleProbes, lowest = host.LowestRenderScale,
            targets = host.TargetCount
        }));
    }

    // A settled full-scale frame of a view.
    private static byte[] Pixels(NativeHost host, int view)
    {
        for (int i = 0; i < 11; i++) host.Draw(Look(view));
        host.Draw(Look(view));
        return host.Pixels!;
    }

    private static double Difference(byte[] a, byte[] b)
    {
        long sum = 0;
        for (int i = 0; i < a.Length; i += 4)
            sum += Math.Abs(a[i] - b[i]) + Math.Abs(a[i + 1] - b[i + 1]) + Math.Abs(a[i + 2] - b[i + 2]);
        return sum / (a.Length / 4 * 3.0);
    }
#endif
}
