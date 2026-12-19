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

// An orthographic camera looks down -Z at 20 pixels per world unit. A gray wall covers the right
// half at z = 0. Round splats add into the accumulation layer: two overlap in front of the sky, one
// sits behind the wall's left edge and one fades softly just in front of it. accumulation-smoke.py
// holds the matching reference.
internal static partial class Program
{
    private const int Plain = 0, Accumulated = 1, Hdr = 2;
    private static ResolveShader? _shader;

    private static Vertex Corner(float u, float v) => new(new(u - .5f, .5f - v, 0), Vector3.UnitZ, Vector4.One, new(u, v));
    private static readonly Vertex[] Corners = [Corner(0, 1), Corner(1, 1), Corner(1, 0), Corner(0, 0)];
    private static readonly Mesh Quad = new(Corners, [0, 1, 2, 0, 2, 3]);
    private static readonly Mesh Wall = new(Corners, [0, 1, 2, 0, 2, 3])
    {
        Material = new PbrMaterial(new(.5f, .5f, .5f, 1), 0, 1)
    };

    // Center, edge length, value and soft distance of each splat, matching SPLATS in the test.
    private static readonly (Vector3 Center, float Size, Vector4 Value, float Soft)[] Splats =
    [
        (new(-2.5f, .5f, 1), 1.6f, new(.4f, .1f, .2f, 1), 0),
        (new(-1.9f, .2f, 1), 1.6f, new(.1f, .3f, .2f, 1), 0),
        (new(0, -.6f, -1), 2, new(.2f, .2f, .5f, 1), 0),
        (new(2.5f, .6f, .25f), 1.6f, new(.5f, .5f, .1f, 1), .5f),
    ];

    private static Scene Build(int mode, float[] gain, float time)
    {
        Vector3 eye = new(0, 0, 8), sun = Vector3.Normalize(new(.3f, .4f, 1));
        var scene = new Scene
        {
            ClearColor = new(0, 0, .25f, 1),
            ViewProjection = Matrix4x4.CreateLookAt(eye, Vector3.Zero, Vector3.UnitY)
                * Matrix4x4.CreateOrthographic(8, 4.8f, .1f, 20),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, sun, 12, 1024), new(eye, time), new(sun, 1),
                default, default)
        };
        var wall = Matrix4x4.CreateScale(4, 4.8f, 1) * Matrix4x4.CreateTranslation(2, 0, 0);
        scene.Batches.Add(new Batch(Wall, [new(wall, Vector4.One)]) { Passes = RenderPass.Both });
        if (mode == Plain) return scene;
        if (mode == Hdr) scene.HdrExposure = 0;
        var effect = _shader!.CreateEffect().With("gain", new Vector4(gain));
        scene.Resolve = effect;
        foreach (var (center, size, value, soft) in Splats)
        {
            var model = Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center);
            scene.Batches.Add(new Batch(Quad, [new(model, value)]) { Passes = RenderPass.Accumulate, SoftDistance = soft });
        }
        return scene;
    }

    private static float[] Numbers(string text) =>
        text.Split(',').Select(n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();

    private static Scene Load(string resolve, float[] gain, float time, int mode)
    {
        _shader ??= ResolveShader.Load(new MemoryStream(Convert.FromBase64String(resolve)));
        return Build(mode, gain, time);
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(string resolve, string gain, double time, int mode) =>
        Renderer.Render(Load(resolve, Numbers(gain), (float)time, mode));
#else
    public static void Main(string[] args)
    {
        // Input: the prepared resolve file in base64, the gain parameter and the time.
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        string resolve = input.RootElement.GetProperty("resolve").GetString()!;
        var gain = Numbers(input.RootElement.GetProperty("gain").GetString()!);
        float time = input.RootElement.GetProperty("time").GetSingle();
        var host = new NativeHost(160, 96, true, "Accumulation", "review");
        int draws = 0;
        using (host)
        {
            for (int i = 0; i < args.Length; i++)
            {
                host.Draw(Load(resolve, gain, time, int.Parse(args[i])), $"{i}.png");
                draws = Math.Max(draws, host.AccumulationDraws);
            }
            Console.WriteLine(JsonSerializer.Serialize(new { resolvePipelines = host.ResolvePipelines, accumulationDraws = draws }));
        }
    }
#endif
}
