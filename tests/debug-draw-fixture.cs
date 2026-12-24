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

// A card in front of three lines, seen by an orthographic camera at 16 pixels per unit, and every kind of shape around
// a lit box in perspective. debug-draw-smoke.cs checks pixels of the first from the same numbers. Keep them in sync.
internal static partial class Program
{
    public const int Width = 256, Height = 128;
    private static readonly Vector3 Sun = Vector3.Normalize(new(.3f, .8f, .5f));
    private static readonly DebugDraw Shapes = new();

    private static Mesh Quad(float x0, float x1, float y0, float y1, Vector4 color)
    {
        Vertex Corner(float x, float y) => new(new(x, y, 0), Vector3.UnitZ, color, default);
        return new Mesh([Corner(x0, y0), Corner(x1, y0), Corner(x1, y1), Corner(x0, y1)], [0, 1, 2, 0, 2, 3]);
    }

    private static readonly Mesh Card = Quad(-2, 2, -3.5f, 3.5f, new(.3f, .6f, .4f, 1));
    private static readonly Mesh Box = Boxed();

    private static Mesh Boxed()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        foreach (var normal in (ReadOnlySpan<Vector3>)[Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ])
        {
            var u = MathF.Abs(normal.Y) > .5f ? Vector3.UnitZ : Vector3.UnitY;
            var v = Vector3.Cross(normal, u);
            uint first = (uint)vertices.Count;
            foreach (var (a, b) in (ReadOnlySpan<(int, int)>)[(-1, -1), (1, -1), (1, 1), (-1, 1)])
                vertices.Add(new((normal + u * a + v * b) * .5f, normal, Vector4.One, default));
            indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
        }
        return new Mesh([.. vertices], [.. indices]) { Material = new(new(.7f, .5f, .4f, 1), 0, .8f, Vector3.Zero) };
    }

    private static Scene Flat(bool shapes)
    {
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(new(0, 0, 10), Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreateOrthographic(16, 8, .1f, 30),
            ClearColor = new(.2f, .3f, .4f, 1)
        };
        scene.Batches.Add(new(Card, [new(Matrix4x4.Identity, Vector4.One)]));
        if (!shapes) return scene;
        Shapes.BeginFrame();
        var red = new Vector4(1, 0, 0, 1);
        Shapes.Line(new(-6, 3, -1), new(6, 3, -1), red, depth: DebugDepth.Test);
        Shapes.Line(new(-6, 2, -1), new(6, 2, -1), red);
        Shapes.Line(new(-6, 1, -1), new(6, 1, -1), red, depth: DebugDepth.None);
        // On the card's own surface, like a collider on the wall it stands for.
        Shapes.Line(new(-6, 0, 0), new(6, 0, 0), red, depth: DebugDepth.Test);
        Shapes.Text(new(0, -3, 0), "Hi", new(1, 1, 0, 1), scale: 3);
        Shapes.EndFrame();
        scene.DebugDraw = Shapes;
        return scene;
    }

    private static Scene Room(bool shapes)
    {
        var eye = new Vector3(4, 3.5f, 8);
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, .5f, 0), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(1, (float)Width / Height, .1f, 100),
            ClearColor = new(.02f, .03f, .05f, 1), HdrExposure = 0,
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Sun, 14, 1024), new(eye, 0), new(Sun, 1), default, default)
        };
        scene.Batches.Add(new(Box, [new(Matrix4x4.CreateScale(12, .2f, 12) * Matrix4x4.CreateTranslation(0, -.1f, 0), Vector4.One),
            new(Matrix4x4.CreateScale(1.5f) * Matrix4x4.CreateTranslation(0, .75f, 0), Vector4.One)]) { Passes = RenderPass.Both });
        if (!shapes) return scene;
        Shapes.BeginFrame();
        Shapes.Box(new(-.75f, 0, -.75f), new(.75f, 1.5f, .75f), new(.45f, .7f, 1, 1));
        Shapes.Sphere(new(-2, .6f, 0), .6f, new(.3f, 1, .4f, 1));
        Shapes.Capsule(new(2, .4f, -1), new(2, 1.6f, -1), .4f, new(1, .8f, .2f, 1));
        Shapes.Cone(new(-3, 1, 2), Vector3.UnitX, .5f, 3, new(1, .4f, .8f, .7f));
        Shapes.Path([new(-4, .05f, -3), new(-1, .05f, -2), new(3, .05f, -3)], new(.2f, 1, 1, 1));
        Shapes.Axes(Matrix4x4.CreateTranslation(0, 1.5f, 0));
        // Ends behind the eye, so half of it has no place in the picture.
        Shapes.Line(new(-3, 0, -3), new(12, 6, 16), new(1, 1, 1, 1));
        Shapes.Point(new(0, 1.5f, 0), new(1, .2f, .2f, 1), 12);
        Shapes.Text(new(-2, 1.4f, 0), "Ball\n0.6 m");
        // Behind the eye.
        Shapes.Text(new(8, 6, 12), "Never");
        Shapes.EndFrame();
        scene.DebugDraw = Shapes;
        return scene;
    }

    private static Scene Build(string request) =>
        request.StartsWith("flat", StringComparison.Ordinal) ? Flat(request.EndsWith("+draw", StringComparison.Ordinal))
            : Room(request.EndsWith("+draw", StringComparison.Ordinal));

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(string request) => Renderer.Render(Build(request));
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(Width, Height, true, "Debug drawing", "cinematic");
        for (int i = 0; i < args.Length; i++)
        {
            host.Draw(Build(args[i]), $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { request = args[i], samples = host.LitSamples, drawCalls = host.DrawCalls }));
        }
    }
#endif
}
