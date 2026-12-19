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

// A wall with cards, a tilted panel, a blended pane, a moving tile and a shadow-only caster, seen by an
// orthographic camera at 16 pixels per unit. debug-smoke.py derives each checked pixel from the same
// numbers. Keep them in sync.
internal static partial class Program
{
    public const int Width = 128, Height = 64;
    private static readonly Vector3 Eye = new(0, 0, 10), Sun = Vector3.Normalize(new(0, .6f, .8f));
    private static EnvironmentMap? _sky;

    private static Mesh Quad(float x0, float x1, float y0, float y1, PbrMaterial? material, SurfaceMaps? maps = null,
        Vector4? color = null)
    {
        var tint = color ?? Vector4.One;
        Vertex Corner(float x, float y, float u, float v) => new(new(x, y, 0), Vector3.UnitZ, tint, new(u, v));
        return new Mesh([Corner(x0, y0, 0, 1), Corner(x1, y0, 1, 1), Corner(x1, y1, 1, 0), Corner(x0, y1, 0, 0)],
            [0, 1, 2, 0, 2, 3])
        {
            Material = material, Maps = maps,
            Uv1 = maps == null ? null : [new(0, 1), new(1, 1), new(1, 0), new(0, 0)]
        };
    }

    private static PbrMaterial Paint(float r, float g, float b, float metallic, float roughness, float alpha = 1) =>
        new(new(r, g, b, alpha), metallic, roughness, Vector3.Zero);

    // Draw indexes follow this order. The hidden card fails the depth test behind the back card.
    private static readonly Mesh Wall = Quad(-4, 4, -2, 2, Paint(.8f, .3f, .1f, 0, .7f));
    private static readonly Mesh Panel = Quad(-1, 1, -1, 1, Paint(.1f, .6f, .3f, .5f, .25f), new SurfaceMaps());
    private static readonly Mesh BackCard = Quad(1, 3, -1, 1, Paint(.2f, .2f, .9f, 0, .5f));
    private static readonly Mesh FrontCard = Quad(1.5f, 2.5f, -.5f, .5f, Paint(.9f, .9f, .2f, 0, .3f));
    private static readonly Mesh HiddenCard = Quad(1, 3, -1, 1, Paint(1, 1, 1, 0, 1));
    private static readonly Mesh Pane = Quad(-.5f, .5f, -1.8f, -1.2f, Paint(.3f, .5f, .9f, 0, .4f, .5f),
        new SurfaceMaps(Alpha: AlphaMode.Blend));
    private static readonly Mesh Tile = Quad(0, .5f, 1, 1.5f, Paint(.9f, .9f, .9f, 0, .6f));
    private static readonly Mesh Caster = Quad(-1, 0, 1, 1.8f, Paint(0, 0, 0, 0, 1));
    private static readonly Mesh Legacy = Quad(3, 4, 1, 2, null, color: new(.25f, .75f, .5f, 1));

    private static Batch Place(Mesh mesh, Matrix4x4 model, RenderPass passes = RenderPass.Color) =>
        new(mesh, [new(model, Vector4.One)]) { Passes = passes };

    // The tile moves eight pixels to the right between the two frames of a motion capture.
    public static Scene Build(bool second, bool environment)
    {
        var camera = Matrix4x4.CreateLookAt(Eye, Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreateOrthographic(8, 4, .1f, 30);
        var scene = new Scene
        {
            ViewProjection = camera, ClearColor = new(.2f, .3f, .4f, 1),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Sun, 10, 1024), new(Eye, 0), new(Sun, 1),
                default, default),
            // A debug capture turns these off. The test checks they do not leak into the channels.
            HdrExposure = 0, Bloom = new Bloom(), Lens = new Lens(Scanlines: .5f)
        };
        if (environment) scene.Environment = new EnvironmentLighting(_sky ??= Sky());
        static Matrix4x4 t(float x, float y, float z) => Matrix4x4.CreateTranslation(x, y, z);
        scene.Batches.Add(Place(Wall, t(0, 0, -2), RenderPass.Both));
        scene.Batches.Add(Place(Panel, Matrix4x4.CreateRotationY(MathF.PI / 6) * t(-2.5f, 0, 0)));
        scene.Batches.Add(Place(BackCard, t(0, 0, -1)));
        scene.Batches.Add(Place(FrontCard, t(0, 0, .5f)));
        scene.Batches.Add(Place(HiddenCard, t(0, 0, -1.5f)));
        scene.Batches.Add(Place(Pane, Matrix4x4.Identity, RenderPass.Transparent));
        scene.Batches.Add(Place(Tile, t(second ? .25f : -.25f, 0, 0)));
        scene.Batches.Add(Place(Caster, Matrix4x4.Identity, RenderPass.Shadow));
        scene.Batches.Add(Place(Legacy, Matrix4x4.Identity));
        return scene;
    }

    // A uniform grey sky, so reflections and diffuse light do not depend on direction.
    private static EnvironmentMap Sky()
    {
        var radiance = new Vector3[32 * 16];
        Array.Fill(radiance, new Vector3(.5f));
        return EnvironmentMap.Bake(32, 16, radiance, size: 8, samples: 16);
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int view, bool second, bool environment)
    {
        Renderer.Debug = (DebugView)view;
        var scene = Build(second, environment);
        if (view == 0) (scene.HdrExposure, scene.Bloom) = (null, null);
        Renderer.Render(scene);
    }

    /// <summary>The last frame's motion vectors, which the page encodes as the desktop's motion capture does.</summary>
    [JSExport]
    public static nint MotionTexture() => Renderer.Host.MotionTarget is var target and not 0
        ? Mantis.Gpu.Api.GetGPUTextureNative(target) : 0;
#else
    // Arguments are pass names, optionally with +env for the environment-lit scene.
    public static void Main(string[] args)
    {
        using var host = new NativeHost(Width, Height, true, "Debug", "review");
        foreach (var request in args)
        {
            bool environment = request.EndsWith("+env", StringComparison.Ordinal);
            string name = environment ? request[..^4] : request;
            host.Debug = name == "frame" ? DebugView.None : RenderDebug.Parse(name);
            if (host.Debug == DebugView.Motion) host.Draw(Build(false, environment));
            var scene = Build(true, environment);
            // The legacy tile draws in display colors, which an HDR frame does not accept.
            if (host.Debug == DebugView.None) (scene.HdrExposure, scene.Bloom) = (null, null);
            host.Draw(scene, $"{request}.png");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                request, stages = host.LastPlan.Stages.ToArray().Select(s => s.ToString()), samples = host.LitSamples,
                worldFormat = host.WorldFormat
            }));
        }
    }
#endif
}
