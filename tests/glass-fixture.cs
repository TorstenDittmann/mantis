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

// A window in front of striped wall paint, seen from both sides. glass-smoke.cs
// derives every checked pixel from the same numbers. Keep them in sync.
internal static partial class Program
{
    private const int Nearest = 9728;
    private static readonly Vector3 Front = new(0, 0, 8), Back = new(0, 0, -8);
    // Stripes 16 pixels wide: u runs from 0 to 6 across the 6-unit wall and repeats a 2x1 image.
    private static readonly TextureMap Stripes = new(new Atlas(2, 1, [200, 60, 40, 255, 40, 90, 210, 255]),
        MinFilter: Nearest, MagFilter: Nearest);
    private static readonly TextureMap Leaf = new(new Atlas(2, 2, [255, 255, 255, 255, 255, 255, 255, 40,
        255, 255, 255, 40, 255, 255, 255, 255]), MinFilter: Nearest, MagFilter: Nearest);

    // Thin, clear-tinted glass at the left, a thick tilted slab in the middle, blended
    // tinted glass at the right. Transmissive panes draw without depth writes or shadows.
    private static readonly SurfaceMaps Thin = new(Alpha: AlphaMode.Opaque) { Transmission = 1 };
    private static readonly SurfaceMaps Slab = new(Alpha: AlphaMode.Opaque) { Transmission = 1, Ior = 1.5f, Thickness = 1.5f };
    private static readonly SurfaceMaps Tinted = new(Alpha: AlphaMode.Blend, DoubleSided: true) { Transmission = 1 };
    private static readonly SurfaceMaps Layer = new(Alpha: AlphaMode.Blend, DoubleSided: true);

    private static readonly Scene Window = Room(false, null), MoveA = Room(false, -2), MoveB = Room(false, -1.5f);
    private static readonly Scene Cross = Room(true, null), Shadows = ShadowRoom(), Plain = PlainRoom();

    private static Mesh Quad(float x0, float x1, float y0, float y1, SurfaceMaps maps, PbrMaterial material,
        float uScale = 1)
    {
        Vertex Corner(float x, float y, float u, float v) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, new(u, v));
        return new Mesh([Corner(x0, y0, 0, uScale), Corner(x1, y0, uScale, uScale), Corner(x1, y1, uScale, 0),
            Corner(x0, y1, 0, 0)], [0, 1, 2, 0, 2, 3])
        {
            Material = material, Maps = maps,
            Uv1 = [new(0, 1), new(1, 1), new(1, 0), new(0, 0)]
        };
    }

    private static Batch Place(Mesh mesh, Matrix4x4 model, RenderPass pass) => new(mesh, [new(model, Vector4.One)]) { Passes = pass };
    private static Batch Place(Mesh mesh, float z, RenderPass pass) => Place(mesh, Matrix4x4.CreateTranslation(0, 0, z), pass);
    private static PbrMaterial Glow(Vector3 emission, float alpha = 1) => new(new(0, 0, 0, alpha), 0, 1, emission);
    private static PbrMaterial Glass(Vector3 tint, float alpha = 1) => new(new(tint, alpha), 0, .2f);

    private static Scene Studio(Vector3 eye, Vector3 sun)
    {
        var camera = Matrix4x4.CreateLookAt(eye, Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreateOrthographic(6, 3, .1f, 20);
        return new Scene
        {
            ClearColor = new(0, 0, 0, 1), ViewProjection = camera,
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, sun, 8, 1024), new(eye, 0), new(sun, 1), default, default)
        };
    }

    // The sun grazes every pane, so only emission and transmitted light remain.
    private static Scene Room(bool behind, float? mover)
    {
        var eye = behind ? Back : Front;
        var scene = Studio(eye, Vector3.UnitY);
        var list = scene.Batches;
        var wall = Quad(-3, 3, -1.5f, 1.5f, new SurfaceMaps(Emissive: Stripes, DoubleSided: true), Glow(Vector3.One), 6);
        list.Add(Place(wall, behind ? 4 : -3, RenderPass.Color));
        if (mover is { } x)
            list.Add(Place(Quad(x, x + .5f, -1.25f, -.75f, new SurfaceMaps(), Glow(new(.95f, .85f, .1f))), -.5f, RenderPass.Color));
        // An opaque card in front of the thin pane hides it.
        list.Add(Place(Quad(-2.5f, -2, -1, -.5f, new SurfaceMaps(), Glow(new(.9f, .9f, .9f))), 2, RenderPass.Color));
        // Submit the layers nearest first. Sorting must restore back-to-front order.
        list.Add(Place(Quad(1.5f, 3, -1.5f, .5f, Layer, Glow(new(0, 0, .8f), .5f)), 1, RenderPass.Transparent));
        list.Add(Place(Quad(1, 2.5f, -1.5f, .5f, Layer, Glow(new(.8f, 0, 0), .5f)), 0, RenderPass.Transparent));
        list.Add(Place(Quad(1, 3, -1.5f, .5f, Tinted, Glass(new(1, 1, 1), .4f)), -1, RenderPass.Transparent));
        list.Add(Place(Quad(-1, 1, -1, 1, Slab, Glass(new(.9f, .9f, .9f))),
            Matrix4x4.CreateRotationY(MathF.PI / 6) * Matrix4x4.CreateTranslation(0, -.5f, 0), RenderPass.Transparent));
        list.Add(Place(Quad(-3, -1, -1.5f, .5f, Thin, Glass(new(1, .8f, .6f))), 0, RenderPass.Transparent));
        scene.SortTransparent(eye);
        return scene;
    }

    // Light from +X+Z moves each shadow one unit toward -X on the receiver one unit behind.
    private static Scene ShadowRoom()
    {
        var scene = Studio(Front, Vector3.Normalize(new(1, 0, 1)));
        var list = scene.Batches;
        list.Add(Place(Quad(-3, 3, -1.5f, 1.5f, new SurfaceMaps(), new PbrMaterial(new(.4f, .4f, .4f, 1), 0, 1)), -1, RenderPass.Color));
        list.Add(Place(Quad(2.5f, 3, -1.5f, 1.5f, new SurfaceMaps(), Glow(Vector3.Zero)), 0, RenderPass.Shadow));
        list.Add(Place(Quad(-1.5f, -.5f, -1, 0, new SurfaceMaps(BaseColor: Leaf, Alpha: AlphaMode.Mask), Glow(Vector3.Zero)),
            0, RenderPass.Shadow));
        list.Add(Place(Quad(.5f, 1.5f, -1.5f, 1.5f, Thin, Glass(new(1, .8f, .6f))), 0, RenderPass.Transparent));
        return scene;
    }

    private static Scene PlainRoom()
    {
        var scene = Studio(Front, Vector3.UnitY);
        scene.Batches.Add(Window.Batches[0]);
        return scene;
    }

    private static Scene Frame(int mode) => mode switch
    {
        0 => Window, 1 => MoveA, 2 => MoveB, 3 => Cross, 4 => Shadows, _ => Plain
    };

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(int mode) => Renderer.Render(Frame(mode));
#else
    public static void Main(string[] args)
    {
        // The first argument selects the quality. Cinematic multisamples the world.
        using var host = new NativeHost(192, 96, true, "Glass", args[0]);
        for (int i = 1; i < args.Length; i++)
        {
            host.Draw(Frame(int.Parse(args[i])), $"{args[0]}-{i - 1}.png");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                targets = host.TargetCount, stages = host.LastPlan.Stages.ToArray().Select(s => s.ToString()),
                samples = host.LitSamples
            }));
        }
    }
#endif
}
