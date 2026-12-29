using System.Numerics;
using Mantis.Graphics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

internal static partial class Program
{
    // The left column holds four 16px swatches. Two 128px copies alongside them give
    // 8 x 8 reference samples per pixel under exactly the same light and exposure.
    private static readonly Scene World = Build();

    private static Scene Build()
    {
        // White metal has no diffuse fill. Keep even a perfectly aligned peak below clipping.
        var scene = new Scene { SunLight = new(.00032f) };
        // Span exactly 128 byte values across 128 reference pixels. A sampler that rounds
        // back to 8 bits then sees the same slope at both sizes, even near the peak.
        var normal = new TextureMap(new Atlas(2, 2,
            [64, 64, 218, 255, 192, 64, 218, 255, 64, 192, 218, 255, 192, 192, 218, 255]), MinFilter: 9729);
        var maps = new SurfaceMaps(Normal: normal);
        void Patch(int x, int y, int size, float roughness, bool curved, SurfaceMaps? texture = null)
        {
            Vertex Corner(float u, float v)
            {
                Vector3 p = new((x + size * u) / 144 - 1, 1 - (y + size * v) / 64, .4f);
                var n = curved ? Vector3.Normalize(new(.48f * u, -.48f * v, 1)) : Vector3.UnitZ;
                return new(p, n, Vector4.One, new(.5f + u * .5f, .5f + v * .5f));
            }
            var mesh = new Mesh([Corner(-.5f, -.5f), Corner(-.5f, .5f), Corner(.5f, .5f), Corner(.5f, -.5f)],
                [0, 1, 2, 0, 2, 3])
            {
                Material = new PbrMaterial(Vector4.One, 1, roughness, NormalScale: .24f * (2 * 218 - 255) / 128),
                Maps = texture, Uv1 = texture == null ? null : new Vector2[4]
            };
            scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        }
        Patch(16, 16, 16, .1f, true);
        Patch(16, 48, 16, .22f, true);
        Patch(16, 80, 16, .1f, false);
        Patch(16, 112, 16, .1f, false, maps);
        Patch(96, 64, 128, .1f, true);
        Patch(224, 64, 128, .1f, false, maps);
        return scene;
    }

    private static Scene Frame(int index)
    {
        // Move the highlight in quarter-pixel increments along both axes. A distant eye
        // gives every patch the same view direction, independent of position and size.
        int phase = index / 2;
        var half = Vector3.Normalize(new((phase % 4 - 2) * .0075f, (phase / 4 - 2) * .0075f, 1));
        var sun = Vector3.Reflect(-Vector3.UnitZ, half);
        World.Lighting = new Lighting(Matrix4x4.CreateTranslation(4, 0, 0), new(0, 0, 100000, 0),
            new(sun, 1), default, default);
        World.SpecularAntialiasing = index % 2 == 1;
        return World;
    }

    private static (int Draws, long Targets, int Upload) _baseline;

    private static void CheckCost(GpuHost host, int frame)
    {
        // The first frame uploads the meshes and normal map. Compare each later pair.
        if (frame < 2) return;
        var cost = (host.DrawCalls, host.TargetBytes, host.UploadedBytes);
        if (frame % 2 == 0) _baseline = cost;
        else if (cost != _baseline)
            throw new InvalidOperationException($"Specular AA changed draws, target bytes or uploads from {_baseline} to {cost}.");
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int frame)
    {
        Renderer.Render(Frame(frame));
        CheckCost(Renderer.Host, frame);
    }
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(288, 128, true, "Specular AA", "review");
        for (int i = 0; i < int.Parse(args[0]); i++)
        {
            host.Draw(Frame(i), $"{i}.png");
            CheckCost(host, i);
        }
    }
#endif
}
