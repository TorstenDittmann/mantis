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

// Mist on a flat floor that ends on the right. Frame fields: variant, steps, half resolution.
// ground-mist-smoke.cs computes the same pictures and must agree on every number here.
internal static partial class Program
{
    internal const int Clear = 0, Even = 1, Billows = 2, Later = 3, Wake = 4, Sunk = 5, Lamp = 6, Unlit = 7, Hole = 8;
    private static readonly Mesh Stone = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.3f, .3f, .3f, 1), 0, 1) };
    // The amount falls from one at x = 0 to nothing at x = 4. The surface climbs to the back.
    private static readonly GroundMist Map = new(new(-30, -30), 2, 32, p => (1 - .05f * p.Y, Math.Clamp(1 - p.X / 4, 0, 1)));

    internal static Scene Build(int width, int height, int[] f)
    {
        Vector3 eye = new(0, 2.2f, 6), target = new(0, .6f, -4), toSun = Vector3.Normalize(new(-1, .8f, .25f));
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, target, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3, (float)width / height, .05f, 60),
            Lighting = new Lighting(Lighting.DirectionalShadow(new(0, 0, 0), toSun, 20, 2048), new(eye, 0), new(toSun, 1), default, default),
            ClearColor = new(.2f, .25f, .3f, 1),
        };
        // One lamp low in thick mist, and nothing else that lights it.
        bool lamp = f[0] is Lamp or Unlit or Hole;
        if (lamp) scene.LocalLights = [LocalLight.Point(new(-2.5f, .5f, -2), new(3, 3, 3), 12)];
        if (f[0] is not (Clear or Unlit))
            scene.Atmosphere = new Atmosphere
            {
                Density = 0, Falloff = 0, Albedo = new(.9f, .9f, .9f), Anisotropy = .5f, SunIntensity = lamp ? 0 : 1, Ambient = lamp ? default : new(.05f, .06f, .08f), Distance = 40,
                Steps = f[1], HalfResolution = f[2] != 0, LocalLights = lamp ? 1 : 0,
                Mist = new MistLayer(Map)
                {
                    Density = lamp ? 1.2f : .25f, Softness = .8f, Rise = f[0] == Sunk ? -10 : 0, Billows = f[0] is Billows or Later ? .8f : 0, FeatureSize = 3,
                    Travel = new(f[0] == Later ? 2 : 0, 0), Wakes = f[0] == Wake ? [new(new(-3, 0), new(-3, 3), 1.5f) { Strength = 1 }] : f[0] == Hole ? [new(new(-2.5f, -2), new(-2.5f, -2), 1.5f) { Strength = 1 }] : []
                }
            };
        scene.Batches.Add(new(Stone, [new(Matrix4x4.CreateScale(80, 1, 80) * Matrix4x4.CreateTranslation(0, -.5f, 0), Vector4.One)]) { Passes = RenderPass.Color });
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int width, int height, int[] frame) => Renderer.Render(Build(width, height, frame));
#else
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        using var host = new NativeHost(width, height, true, "Ground mist", "standard");
        for (int i = 2; i < args.Length; i++)
        {
            host.Draw(Build(width, height, [.. args[i].Split(',').Select(int.Parse)]), $"{i - 2}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { steps = host.AtmosphereSteps }));
        }
    }
#endif
}
