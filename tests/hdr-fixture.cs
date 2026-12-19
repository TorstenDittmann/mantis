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

internal sealed record Quad(string Layer, int[] Bounds, float[] Color);
internal sealed record Shot(float? Stops, bool Grade);
internal sealed record Study(int Width, int Height, float Sun, byte[] Ramp, float[] Tint, Quad[] Quads, Shot[] Shots);

[JsonSerializable(typeof(Study))]
internal partial class ProbeJson : JsonSerializerContext { }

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
        var pixels = _study.Ramp.SelectMany(b => new byte[] { b, b, b, 255 }).ToArray();
        var atlas = PbrAtlas.Pack(new PbrMaps(Emissive: new(_study.Ramp.Length, 1, pixels)));
        // Black base, light behind the quads. Only emission contributes radiance.
        _scene = new Scene
        {
            Texture = atlas.Texture,
            ClearColor = new(0, 0, 0, .375f),
            Lighting = new Lighting(Matrix4x4.Identity, new(0, 0, 2, 0), new(0, 0, -1, _study.Sun), default, default)
        };
        foreach (var quad in _study.Quads)
        {
            bool hud = quad.Layer == "hud";
            var color = new Vector4(quad.Color);
            Vertex Corner(int u, int v) => new(
                new(quad.Bounds[2*u] * 2f / _study.Width - 1, 1 - quad.Bounds[2*v+1] * 2f / _study.Height,
                    hud ? .95f : quad.Layer == "glass" ? .25f : .5f),
                hud ? default : Vector3.UnitZ, hud ? color : Vector4.One, hud ? default : new(u, v));
            var mesh = new Mesh([Corner(0, 0), Corner(0, 1), Corner(1, 1), Corner(1, 0)], [0, 1, 2, 0, 2, 3])
            {
                Material = hud ? null : new PbrMaterial(new(0, 0, 0, color.W), 0, 1, new Vector3(quad.Color),
                    Region: quad.Layer == "ramp" ? atlas.Regions[0] : null)
            };
            _scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)])
            {
                Passes = hud ? RenderPass.Overlay : quad.Layer == "glass" ? RenderPass.Transparent : RenderPass.Color
            });
        }
    }

    private static Scene Frame(int index)
    {
        var shot = _study.Shots[index];
        _scene.HdrExposure = shot.Stops;
        _scene.PostTint = shot.Grade ? new Vector3(_study.Tint) : null;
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
        using var host = new NativeHost(_study.Width, _study.Height, true, "Exposure", args[0]);
        for (int i = 0; i < _study.Shots.Length; i++)
        {
            host.Draw(Frame(i), $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                format = host.WorldFormat, status = host.HdrStatus, reason = host.HdrReason, samples = host.LitSamples,
                bytes = host.TargetBytes, count = host.TargetCount, post = host.LastPlan.Has(FrameStage.PostProcess)
            }));
        }
    }
#endif
}
