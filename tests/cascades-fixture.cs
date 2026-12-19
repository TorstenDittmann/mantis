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

// Cascaded sun shadows over a flat yard. Frame fields: scene, sun, cascades, stable texels,
// contact shadows, then a scene parameter (camera step or local shadow budget).
internal static partial class Program
{
    internal const int Yard = 0, Pan = 1, Contact = 2, Budget = 3;
    private static readonly Mesh Stone = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(new(.25f, .25f, .25f, 1), 0, 1)
    };

    internal static Vector3 Sun(int sun) => Vector3.Normalize(sun == 0 ? new(.25f, 1, .15f) : new(-.8f, .2f, .3f));

    // Thin casters. Poles are 0.06 wide and the plate is 0.03 thick.
    internal static readonly (Vector3 Center, Vector3 Size)[] Casters =
    [
        (new(-1.2f, 1.5f, 7), new(.06f, 3, .06f)),
        (new(1, 1.5f, 3), new(.06f, 3, .06f)),
        (new(-2, 1.5f, -8), new(.06f, 3, .06f)),
        (new(2, 1.5f, -16), new(.06f, 3, .06f)),
        (new(-.5f, 1.2f, 5.5f), new(1.6f, .8f, .03f)),
        (new(-4, 2, -28), new(.4f, 4, .4f)),
    ];

    internal static (Vector3 Eye, Vector3 Target, float Fov) Camera(int scene, int step, int width, int height)
    {
        if (scene == Pan)
        {
            // Looking straight down, each step moves the camera by exactly one floor pixel.
            float pixel = 2 * 8 * MathF.Tan(MathF.PI / 6) / height;
            var eye = new Vector3(step * pixel, 8, 0);
            return (eye, eye - Vector3.UnitY, MathF.PI / 3);
        }
        return (new(0, 3, 10), new(0, 0, 5), MathF.PI / 3);
    }

    internal static Scene Build(int width, int height, int[] f)
    {
        int scene = f[0], sun = f[1], cascades = f[2], stable = f[3], contact = f[4], parameter = f[5];
        var (eye, target, fov) = Camera(scene, parameter, width, height);
        var up = scene == Pan ? -Vector3.UnitZ : Vector3.UnitY;
        var toSun = Sun(sun);
        var result = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, target, up)
                * Matrix4x4.CreatePerspectiveFieldOfView(fov, (float)width / height, 1, 80),
            // The single map is unused with cascades. Keep a valid matrix for culling helpers.
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, toSun, 40, 1024),
                new(eye, 0), new(toSun, .65f), default, default),
            SunShadows = new SunShadows
            {
                Cascades = cascades, Distance = 40, StableTexels = stable != 0,
                ContactLength = contact != 0 ? .35f : 0, Resolution = 1024, CasterReach = 20
            }
        };
        var floor = Matrix4x4.CreateScale(60, 1, 90) * Matrix4x4.CreateTranslation(0, -.5f, -20);
        result.Batches.Add(new(Stone, [new(floor, Vector4.One)]) { Passes = RenderPass.Color });
        if (scene == Contact)
        {
            // Visible casters resting on the floor feed the camera depth prepass.
            result.Add(Stone, Matrix4x4.CreateScale(.5f) * Matrix4x4.CreateTranslation(-.6f, .25f, 6), Vector4.One);
            result.Add(Stone, Matrix4x4.CreateScale(.08f, 1, .08f) * Matrix4x4.CreateTranslation(.8f, .5f, 7), Vector4.One);
            return result;
        }
        var instances = Casters.Select(c => new Instance(
            Matrix4x4.CreateScale(c.Size) * Matrix4x4.CreateTranslation(c.Center), Vector4.One)).ToArray();
        // Shadow-only casters leave the camera image as floor and shadow, so probes need no masks.
        result.Batches.Add(new(Stone, instances) { Passes = RenderPass.Shadow });
        if (scene == Budget)
        {
            result.LocalShadowBudget = parameter;
            result.LocalLights =
            [
                LocalLight.Point(new(-1, 2, 2), new(20, 12, 6), 6, true),
                LocalLight.Point(new(3, 2, -10), new(6, 12, 20), 6, true),
                LocalLight.Spot(new(0, 4, 0), new(30, 30, 30), 8, -Vector3.UnitY, .3f, .6f, true)
            ];
        }
        return result;
    }

    private static object Splits(Scene scene)
    {
        Span<ShadowCascade> fitted = stackalloc ShadowCascade[SunShadows.MaxCascades];
        var sun = scene.Lighting!.Value;
        int count = SunCascades.Fit(scene.ViewProjection, new(sun.EyeTime.X, sun.EyeTime.Y, sun.EyeTime.Z),
            new(sun.SunExposure.X, sun.SunExposure.Y, sun.SunExposure.Z), scene.SunShadows!, fitted);
        return fitted[..count].ToArray().Select(c => new { far = c.Far, texel = c.Texel }).ToArray();
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int width, int height, int[] frame) => Renderer.Render(Build(width, height, frame));

    [JSExport]
    public static string Describe(int width, int height, int[] frame)
    {
        // Reflection-based serialization is disabled in the trimmed browser build.
        var scene = Build(width, height, frame);
        Span<ShadowCascade> fitted = stackalloc ShadowCascade[SunShadows.MaxCascades];
        var sun = scene.Lighting!.Value;
        int count = SunCascades.Fit(scene.ViewProjection, new(sun.EyeTime.X, sun.EyeTime.Y, sun.EyeTime.Z),
            new(sun.SunExposure.X, sun.SunExposure.Y, sun.SunExposure.Z), scene.SunShadows!, fitted);
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        return "[" + string.Join(",", fitted[..count].ToArray().Select(c =>
            string.Format(culture, "{{\"far\":{0:R},\"texel\":{1:R}}}", c.Far, c.Texel))) + "]";
    }
#else
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        using var host = new NativeHost(width, height, true, "Cascades", "review") { ProfileFrames = true };
        for (int i = 0; i < args.Length - 2; i++)
        {
            var frame = args[i + 2].Split(',').Select(int.Parse).ToArray();
            var scene = Build(width, height, frame);
            host.Draw(scene, $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                cascades = Enumerable.Range(0, host.ShadowCascades).Select(c => host.CascadeStats(c))
                    .Select(c => new { drawCalls = c.DrawCalls, triangles = c.Triangles }).ToArray(),
                faces = host.LocalShadowFaces, dropped = host.LocalShadowsDropped,
                targets = host.TargetCount, bytes = host.TargetBytes, releases = host.TargetReleases,
                depth = host.LastTimings.DepthMs.HasValue, splits = Splits(scene)
            }));
        }
    }
#endif
}
