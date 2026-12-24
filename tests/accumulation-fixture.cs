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
// sits behind the wall's left edge and one fades softly just in front of it. accumulation-smoke.cs
// writes the matching reference. The first splat is drawn away from its place with half its value:
// a prepared vertex function moves it back, by a distance it reads from the eye, and doubles it.
internal static partial class Program
{
    private const int Plain = 0, Accumulated = 1, Hdr = 2, Fog = 3, Fogged = 4, HalfFogged = 5;
    // Even fog that only the sky lights, so that the reference has a closed form.
    private const float Density = .5f;
    private static readonly Vector3 Lit = new(.6f, .4f, .2f);
    private static ResolveShader? _shader;
    private static SurfaceShader? _mover;
    // Where the first splat's instance sits before its vertex function moves it, and its value scale.
    private static readonly Vector3 Away = new(-1.5f, .25f, 0);
    private const float Halved = .5f;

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
        if (mode >= Fog)
            scene.Atmosphere = new Atmosphere
            {
                Density = Density, Falloff = 0, Albedo = Vector3.One, Ambient = Lit, SunIntensity = 0, HalfResolution = mode == HalfFogged
            };
        if (mode is Plain or Fog) return scene;
        if (mode == Hdr) scene.HdrExposure = 0;
        var effect = _shader!.CreateEffect().With("gain", new Vector4(gain));
        // The third channel stands for the weighted distance here, and the fourth for the weight.
        if (mode >= Fogged) effect = effect.AtDistance(2, 3).With("gain", new Vector4(gain));
        scene.Resolve = effect;
        var moved = new Mesh(Corners, [0, 1, 2, 0, 2, 3])
        {
            Shading = _mover!.CreateMaterial(new PbrMaterial(Vector4.One, 0, 1)).With("shift", new Vector4(-Away, 5 / Halved))
                .With("fifth", new TextureMap(new Atlas(1, 1, [0, 51, 0, 255])))
        };
        for (int i = 0; i < Splats.Length; i++)
        {
            var (center, size, value, soft) = Splats[i];
            if (i == 0) (center, value) = (center + Away, value * Halved);
            var model = Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center);
            scene.Batches.Add(new Batch(i == 0 ? moved : Quad, [new(model, value)])
            {
                Passes = RenderPass.Accumulate, SoftDistance = soft
            });
        }
        return scene;
    }

    // The expected frame as four numbers per pixel: the color the resolve adds in 0 to 255, then the
    // share of the plain frame that stays. Keep is -1 where the 0.01 layer cutoff is too close to call.
    // The test computes want = add + plain * keep for each host. In fog the splats take the fog in front of them.
    private static float[] Reference(float[] gain, float time, int width, int height, bool fogged)
    {
        const double scale = 20, eye = 8;
        var result = new float[width * height * 4];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var o = result.AsSpan((y * width + x) * 4, 4);
                if (fogged && y is < 8 or >= 88)
                {
                    // The bands show no distance.
                    o[3] = -1;
                    continue;
                }
                if (y < 8)
                {
                    // Probe band: sky on the left, the wall on the right, and consistent geometry everywhere.
                    (o[0], o[1], o[2], o[3]) = x >= 80 ? (255f, 255f, 0f, 0f) : (0f, 255f, 255f, 0f);
                    continue;
                }
                if (y >= 88)
                {
                    (o[0], o[1], o[2], o[3]) = (MathF.Round(255 * time), 255, 255, 0);
                    continue;
                }
                double wx = (x + .5) / scale - 4, wy = 2.4 - (y + .5) / scale;
                var total = new double[4];
                foreach (var (center, size, value, soft) in Splats)
                {
                    double ox = 2 * (wx - center.X) / size, oy = -2 * (wy - center.Y) / size;
                    // The wall hides splats behind it on the right half.
                    if (Math.Abs(ox) > 1 || Math.Abs(oy) > 1 || center.Z < 0 && wx > 0) continue;
                    double weight = Math.Pow(Math.Max(0, 1 - ox * ox - oy * oy), 2);
                    if (soft > 0)
                    {
                        double behind = Math.Sqrt(wx * wx + wy * wy + eye * eye)
                            - Math.Sqrt(wx * wx + wy * wy + (eye - center.Z) * (eye - center.Z));
                        weight *= Math.Clamp(behind / soft, 0, 1);
                    }
                    for (int c = 0; c < 4; c++) total[c] += value[c] * weight;
                }
                if (Math.Abs(total[3] - .01) < 2e-3)
                {
                    o[3] = -1;
                    continue;
                }
                if (total[3] < .01)
                {
                    o[3] = 1;
                    continue;
                }
                float alpha = x < 40 ? 1 : gain[3];
                double clear = fogged ? Math.Exp(-Density * total[2] / total[3]) : 1;
                for (int c = 0; c < 3; c++)
                    o[c] = (float)(255 * (clear * total[c] * gain[0] + alpha * (1 - clear) * (1.055 * Math.Pow(Lit[c], 1 / 2.4) - .055)));
                o[3] = 1 - alpha;
            }
        return result;
    }

    private static float[] Numbers(string text) =>
        text.Split(',').Select(n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();

    private static Scene Load(string resolve, string surface, float[] gain, float time, int mode)
    {
        _shader ??= ResolveShader.Load(new MemoryStream(Convert.FromBase64String(resolve)));
        _mover ??= SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(surface)));
        return Build(mode, gain, time);
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(string resolve, string surface, string gain, double time, int mode) =>
        Renderer.Render(Load(resolve, surface, Numbers(gain), (float)time, mode));
#else
    public static void Main(string[] args)
    {
        // Input: the prepared resolve and surface files in base64, the gain parameter and the time.
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        string resolve = input.RootElement.GetProperty("resolve").GetString()!;
        string surface = input.RootElement.GetProperty("surface").GetString()!;
        var gain = Numbers(input.RootElement.GetProperty("gain").GetString()!);
        float time = input.RootElement.GetProperty("time").GetSingle();
        var host = new NativeHost(160, 96, true, "Accumulation", "review");
        int draws = 0;
        using (host)
        {
            for (int i = 0; i < args.Length; i++)
            {
                host.Draw(Load(resolve, surface, gain, time, int.Parse(args[i])), $"{i}.png");
                draws = Math.Max(draws, host.AccumulationDraws);
            }
            File.WriteAllText("reference.json", JsonSerializer.Serialize(Reference(gain, time, 160, 96, fogged: false)));
            File.WriteAllText("fogged.json", JsonSerializer.Serialize(Reference(gain, time, 160, 96, fogged: true)));
            Console.WriteLine(JsonSerializer.Serialize(new { resolvePipelines = host.ResolvePipelines, accumulationDraws = draws }));
        }
    }
#endif
}
