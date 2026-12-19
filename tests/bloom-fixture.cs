using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

internal sealed record Quad(int[] Bounds, float[] Radiance);
internal sealed record Glow(float Threshold, float Intensity, float Scatter, float Softness);
internal sealed record Shot(float Stops, Glow? Bloom, int PixelSize);
internal sealed record Study(int Width, int Height, Quad[] Quads, Shot[] Shots);

[JsonSerializable(typeof(Study))]
internal partial class ProbeJson : JsonSerializerContext { }

// Emissive quads on a black base. Only emission reaches the world buffer, so every pixel's
// exposed radiance is known exactly and the bloom chain can be recomputed on the CPU.
internal static partial class Program
{
    private static Study _study = null!;
    private static Scene _scene = null!;

#if WEB
    [JSExport]
#endif
    public static void Setup(string json)
    {
        _study = JsonSerializer.Deserialize(json, ProbeJson.Default.Study)!;
        _scene = new Scene
        {
            ClearColor = new(0, 0, 0, 1),
            Lighting = new Lighting(Matrix4x4.Identity, new(0, 0, 2, 0), new(0, 0, -1, 1), default, default)
        };
        foreach (var quad in _study.Quads)
        {
            Vertex Corner(int u, int v) => new(
                new(quad.Bounds[2*u] * 2f / _study.Width - 1, 1 - quad.Bounds[2*v+1] * 2f / _study.Height, .5f),
                Vector3.UnitZ, Vector4.One, new(u, v));
            var mesh = new Mesh([Corner(0, 0), Corner(0, 1), Corner(1, 1), Corner(1, 0)], [0, 1, 2, 0, 2, 3])
            {
                Material = new PbrMaterial(new(0, 0, 0, 1), 0, 1, new Vector3(quad.Radiance))
            };
            _scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]));
        }
    }

    private static Scene Frame(int index)
    {
        var shot = _study.Shots[index];
        _scene.HdrExposure = shot.Stops;
        _scene.Bloom = shot.Bloom is { } b ? new Bloom(b.Threshold, b.Intensity, b.Scatter, b.Softness) : null;
        _scene.Lens = shot.PixelSize > 1 ? new Lens(shot.PixelSize) : null;
        return _scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Draw(int index) => Renderer.Render(Frame(index));
#else
    public static void Main(string[] args)
    {
        Setup(Console.In.ReadToEnd());
        using var host = new NativeHost(_study.Width, _study.Height, true, "Bloom", args[0]);
        for (int i = 0; i < _study.Shots.Length; i++)
        {
            host.Draw(Frame(i), $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                status = host.HdrStatus, levels = host.BloomLevels, samples = host.LitSamples,
                count = host.TargetCount, bytes = host.TargetBytes
            }));
        }
    }
#endif
}
