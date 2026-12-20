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

// Eight columns of unlit quads in front of an unlit wall, seen through an orthographic camera.
// Frame 0 covers blending and depth, frame 1 face culling and fog. unlit-smoke.cs derives every
// checked pixel from the same numbers. Keep them in sync.
internal static partial class Program
{
    private static readonly Vector3 Eye = new(0, 0, 8);
    private static readonly Vector4 Wall = new(.1f, .3f, .6f, 1), Occluder = new(.8f, .2f, .1f, 1),
        Quad = new(.2f, .9f, .4f, .5f), Premultiplied = new(.1f, .45f, .2f, .5f), Behind = new(.9f, .9f, .2f, 1);
    private static readonly Vector4 Haze = new(.7f, .75f, .8f, .1f);
    private static SurfaceShader? _shader;

    // A rectangle at depth z. Counterclockwise faces the camera unless clockwise is set.
    private static Mesh Rect(float x0, float y0, float x1, float y1, float z, ShaderMaterial material, bool clockwise = false)
    {
        Vertex Corner(float x, float y) => new(new(x, y, z), Vector3.UnitZ, Vector4.One, new((x - x0) / (x1 - x0), (y1 - y) / (y1 - y0)));
        uint[] indices = clockwise ? [0, 2, 1, 0, 3, 2] : [0, 1, 2, 0, 2, 3];
        return new Mesh([Corner(x0, y0), Corner(x1, y0), Corner(x1, y1), Corner(x0, y1)], indices) { Shading = material };
    }

    private static float Left(int column) => -3 + .75f * column;

    private static Batch Draw(Mesh mesh, Vector4 color, RenderPass passes, Matrix4x4? model = null) =>
        new(mesh, [new(model ?? Matrix4x4.Identity, color)]) { Passes = passes };

    private static Scene Build(string surface, int frame)
    {
        var shader = _shader ??= SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(surface)));
        var white = new PbrMaterial(Vector4.One, 0, 1);
        ShaderMaterial Material(MaterialState state = default) => shader.CreateMaterial(white, state);
        var scene = new Scene
        {
            ClearColor = new(0, 0, 0, 1),
            ViewProjection = Matrix4x4.CreateLookAt(Eye, Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreateOrthographic(6, 3, .1f, 20),
            // No sun direction: haze keeps its own color, and exposure stays one.
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 8, 1024), new(Eye, 0),
                new(0, 0, 0, 1), default, frame == 1 ? Haze : default)
        };
        scene.Batches.Add(Draw(Rect(-4, -2, 4, 2, -1, Material(new() { Fog = false })), Wall, RenderPass.Color));
        if (frame == 0)
        {
            // The occluder covers the lower half in front of every test quad.
            scene.Batches.Add(Draw(Rect(-4, -2, 4, 0, 0, Material()), Occluder, RenderPass.Color));
            Column(0, new() { Blend = MaterialBlend.Mix }, Quad, RenderPass.Transparent);
            Column(1, new() { Blend = MaterialBlend.Add }, Quad, RenderPass.Transparent);
            Column(2, new() { Blend = MaterialBlend.Premultiplied }, Premultiplied, RenderPass.Transparent);
            Column(3, new() { Blend = MaterialBlend.Mix, DepthTest = false }, Quad, RenderPass.Transparent);
            Column(4, new() { Blend = MaterialBlend.Add, DepthTest = false }, Quad, RenderPass.Transparent);
            // An opaque quad that skips depth, then one that writes it, each followed by a quad behind it.
            Column(5, new() { Blend = MaterialBlend.Opaque, DepthWrite = false }, Quad, RenderPass.Color);
            scene.Batches.Add(Draw(Rect(Left(5), -2, Left(6), 2, -.8f, Material()), Behind, RenderPass.Color));
            Column(6, new() { Blend = MaterialBlend.Opaque }, Quad, RenderPass.Color);
            scene.Batches.Add(Draw(Rect(Left(6), -2, Left(7), 2, -.8f, Material()), Behind, RenderPass.Color));
            // Pass defaults in the color pass: opaque with depth.
            Column(7, default, Quad, RenderPass.Color);
        }
        else
        {
            var opaque = Quad with { W = 1 };
            // Clockwise quads face away. Mirrored counterclockwise quads still face the camera.
            Column(0, default, opaque, RenderPass.Color, clockwise: true);
            Column(1, new() { Cull = MaterialCull.Back }, opaque, RenderPass.Color, clockwise: true);
            Column(2, new() { Cull = MaterialCull.Front }, opaque, RenderPass.Color, clockwise: true);
            Column(3, new() { Cull = MaterialCull.Back }, opaque, RenderPass.Color, mirrored: true);
            Column(4, new() { Cull = MaterialCull.Front }, opaque, RenderPass.Color, mirrored: true);
            Column(5, new() { Blend = MaterialBlend.Mix }, Quad, RenderPass.Transparent);
            Column(6, new() { Blend = MaterialBlend.Mix, Fog = false }, Quad, RenderPass.Transparent);
            Column(7, new() { Blend = MaterialBlend.Add }, Quad, RenderPass.Transparent);
        }
        return scene;

        void Column(int column, MaterialState state, Vector4 color, RenderPass pass, bool clockwise = false, bool mirrored = false)
        {
            float x0 = Left(column), x1 = Left(column + 1), center = (x0 + x1) / 2;
            var model = mirrored
                ? Matrix4x4.CreateTranslation(-center, 0, 0) * Matrix4x4.CreateScale(-1, 1, 1) * Matrix4x4.CreateTranslation(center, 0, 0)
                : Matrix4x4.Identity;
            scene.Batches.Add(Draw(Rect(x0, -2, x1, 2, -.5f, Material(state), clockwise), color, pass, model));
        }
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(string surface, int frame) => Renderer.Render(Build(surface, frame));
#else
    public static void Main(string[] args)
    {
        string surface = Console.In.ReadToEnd().Trim();
        using var host = new NativeHost(192, 96, true, "Unlit", args[0]);
        for (int i = 1; i < args.Length; i++)
        {
            host.Draw(Build(surface, int.Parse(args[i])), $"{args[0]}-{i - 1}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { pipelines = host.SurfacePipelines, samples = host.LitSamples }));
        }
    }
#endif
}
