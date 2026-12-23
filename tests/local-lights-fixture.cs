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

internal static partial class Program
{
    private const int Red = 1, Green = 2, Blue = 4, Wide = 8;
    private static readonly Mesh Stone = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(new(.25f, .25f, .25f, 1), 0, 1)
    };

    // Looking straight down, every 16 pixels span one world unit. The courtyard
    // floor is at Y=0. Its receivers are isolated from self-shadowing artifacts.
    private static Scene Courtyard(int width, int height, int enabled, int shadows, int caster, int highlight)
    {
        Vector3 eye = new(0, 10, 0);
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, Vector3.Zero, -Vector3.UnitZ)
                * Matrix4x4.CreateOrthographic(width / 16f, height / 16f, .1f, 30),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 18, 1024),
                new(eye, 0), new(Vector3.UnitY, .65f), default, default)
        };
        var floor = Matrix4x4.CreateScale(14, 1, 10) * Matrix4x4.CreateTranslation(0, -.5f, 0);
        // The wide lamp's floor casts too, so that a shadow bias that is too small shows as stripes.
        scene.Batches.Add(new(Stone, [new(floor, Vector4.One)]) { Passes = (enabled & Wide) != 0 ? RenderPass.Both : RenderPass.Color });

        // Passing a shadow flag without enabling the bulb keeps a dark slot in
        // the list. This exercises sparse slots and zero-intensity retirement.
        List<LocalLight> lights = [];
        if (((enabled | shadows) & Red) != 0)
            lights.Add(LocalLight.Point(new(-3, 2, -1), (enabled & Red) != 0 ? new(46, 0, 0) : default,
                5, (shadows & Red) != 0));
        if (((enabled | shadows) & Green) != 0)
            lights.Add(LocalLight.Point(new(3, 2, -1), (enabled & Green) != 0 ? new(0, 40, 0) : default,
                5, (shadows & Green) != 0));
        if (((enabled | shadows) & Blue) != 0)
            lights.Add(LocalLight.Spot(new(0, 3, 3), (enabled & Blue) != 0 ? new(0, 0, 165) : default,
                7, Vector3.Normalize(new(0, -1, -1)), 10 * MathF.PI / 180, 26 * MathF.PI / 180, (shadows & Blue) != 0));
        if ((enabled & Wide) != 0)
            lights.Add(LocalLight.Spot(new(0, 1.5f, 0), new(6), 9, Vector3.Normalize(new(.3f, -1, .2f)), 1.2f, 1.36f, (shadows & Wide) != 0));
        scene.LocalLights = lights.Select(l => l with { Specular = highlight / 100f }).ToArray();

        // Center the block halfway along a different source-to-floor ray in
        // each pose. None of the probes is directly under the block.
        if (caster != 0)
        {
            Vector3 center = caster switch
            {
                Red => new(-3, 1, -.25f),
                Green => new(3, 1, .375f),
                Blue => new(0, 1.5f, 1.5f),
                _ => throw new ArgumentOutOfRangeException(nameof(caster))
            };
            // An odd-sized footprint puts the edges between pixel centers. That keeps
            // opposite framebuffer Y conventions from resolving edge ties differently.
            var block = Matrix4x4.CreateScale(11f / 16, .32f, 9f / 16) * Matrix4x4.CreateTranslation(center);
            scene.Add(Stone, block, Vector4.One);
        }
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int width, int height, int enabled, int shadows, int caster, int highlight) =>
        Renderer.Render(Courtyard(width, height, enabled, shadows, caster, highlight));
#else
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        using var host = new NativeHost(width, height, true, "Courtyard", "review") { ProfileFrames = true };
        for (int i = 0; i < args.Length - 2; i++)
        {
            var frame = args[i + 2].Split(',').Select(int.Parse).ToArray();
            host.Draw(Courtyard(width, height, frame[0], frame[1], frame[2], frame[3]), $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                faces = host.LocalShadowFaces, targets = host.TargetCount,
                bytes = host.TargetBytes, releases = host.TargetReleases
            }));
        }
    }
#endif
}
