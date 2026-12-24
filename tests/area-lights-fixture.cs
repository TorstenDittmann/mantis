using System.Numerics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// One light at a time over a dark floor at Y = 0, seen straight from above. See area-lights-smoke.cs.
internal static partial class Program
{
    private const int Width = 193, Height = 129;
    private static readonly Vector3 Eye = new(0, 10, 0);

    private static Mesh Box(float metallic, float roughness, float shade) => new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(new(shade, shade, shade, 1), metallic, roughness)
    };
    private static readonly Mesh Stone = Box(0, 1, .25f), Satin = Box(0, .4f, .25f), Mirror = Box(1, .08f, 1);

    private static Batch Block(Mesh mesh, Vector3 center, Vector3 size, RenderPass passes = RenderPass.Color, int layers = 1) =>
        new(mesh, [new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center), Vector4.One)]) { Passes = passes, Layers = layers };

    private static Scene Build(string shot)
    {
        var scene = new Scene
        {
            // Every 16 pixels span one unit.
            ViewProjection = Matrix4x4.CreateLookAt(Eye, Vector3.Zero, -Vector3.UnitZ) * Matrix4x4.CreateOrthographic(Width / 16f, Height / 16f, .1f, 30),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 18, 1024), new(Eye, 0), new(0, 0, 0, 1), default, default)
        };
        var floor = shot is "satin" ? Satin : shot is "mirror" ? Mirror : Stone;
        // The right half also belongs to layer 2.
        scene.Batches.Add(Block(floor, new(-3.5f, -.5f, 0), new(7, 1, 10)));
        scene.Batches.Add(Block(floor, new(3.5f, -.5f, 0), new(7, 1, 10), layers: 3));
        var lamp = LocalLight.Point(new(0, 2, 0), new(6), 12);
        var panel = LocalLight.Area(new(.5f, 1.2f, 0), new(4), 12, -Vector3.UnitY, 3, 1) with { Specular = 0 };
        scene.LocalLights = shot switch
        {
            "none" => [],
            "panel" => [panel],
            "satin" => [panel with { Specular = 1 }],
            // A window that ends at the floor, so half of it lies under the horizon of nothing and much of it grazes.
            "window" => [LocalLight.Area(new(-4, 1, 0), new(8), 14, Vector3.UnitX, 4, 2) with { Specular = 0 }],
            "far" => [LocalLight.Area(new(0, 2, 0), new(6), 12, -Vector3.UnitY, .1f, .1f) with { Specular = 0 }],
            "mirror" => [LocalLight.Area(new(0, 3, 0), new(1), 12, -Vector3.UnitY, 4, 2)],
            "layers" => [lamp with { Layers = 2 }],
            "linear" => [lamp with { Falloff = 1 }],
            "even" => [lamp with { Falloff = 0 }],
            "casters" => [lamp with { Shadows = true, ShadowLayers = LocalLight.AllLayers & ~4 }],
            "shaded" => [panel with { Position = new(0, 2, 0), Size = new(.6f, .6f), Shadows = true }],
            _ => [lamp]
        };
        if (shot is "casters")
        {
            scene.Batches.Add(Block(Stone, new(-1, 1, 0), new(.5f, .3f, .5f), RenderPass.Shadow));
            scene.Batches.Add(Block(Stone, new(1, 1, 0), new(.5f, .3f, .5f), RenderPass.Shadow, layers: 4));
        }
        if (shot is "shaded") scene.Batches.Add(Block(Stone, new(-1, 1, 0), new(.5f, .3f, .5f), RenderPass.Shadow));
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(string shot) => Renderer.Render(Build(shot));
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(Width, Height, true, "Area lights", "review");
        foreach (var shot in args) host.Draw(Build(shot), $"{shot}.png");
    }
#endif
}
