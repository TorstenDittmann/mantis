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

// A glowing sheet leans back until it touches an emissive wall. soft-smoke.cs derives
// every checked pixel from the same numbers. Keep them in sync.
internal static partial class Program
{
    private static readonly Vector3 Eye = new(0, 0, 8);
    private static readonly Scene Soft = Room(1), Hard = Room(0), Perspective = Room(1, perspective: true);

    private static PbrMaterial Glow(Vector3 emission, float alpha = 1) => new(new(0, 0, 0, alpha), 0, 1, emission);

    // The sheet runs from z = .2 at the left edge to the wall at z = -1 on the right.
    private static Mesh Sheet(float y0, float y1)
    {
        var n = Vector3.Normalize(new(.2f, 0, 1));
        Vertex Corner(float x, float y) => new(new(x, y, .2f - (x + 3) * .2f), n, Vector4.One, default);
        return new Mesh([Corner(-3, y0), Corner(3, y0), Corner(3, y1), Corner(-3, y1)], [0, 1, 2, 0, 2, 3])
        {
            Material = Glow(new(1, .9f, .7f), .5f)
        };
    }

    // The sun grazes the wall and the sheet, so only emission remains.
    private static Scene Room(float soft, bool perspective = false)
    {
        var projection = perspective
            ? Matrix4x4.CreatePerspectiveFieldOfView(2 * MathF.Atan(1.5f / 8), 2, .1f, 20)
            : Matrix4x4.CreateOrthographic(6, 3, .1f, 20);
        var scene = new Scene
        {
            ClearColor = new(0, 0, 0, 1),
            ViewProjection = Matrix4x4.CreateLookAt(Eye, Vector3.Zero, Vector3.UnitY) * projection,
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 8, 1024), new(Eye, 0),
                new(Vector3.UnitY, 1), default, default)
        };
        Vertex Corner(float x, float y) => new(new(x, y, -1), Vector3.UnitZ, Vector4.One, default);
        var wall = new Mesh([Corner(-4, -2), Corner(4, -2), Corner(4, 2), Corner(-4, 2)], [0, 1, 2, 0, 2, 3])
        {
            Material = Glow(new(.1f, .3f, .6f))
        };
        Instance[] once = [new(Matrix4x4.Identity, Vector4.One)];
        scene.Batches.Add(new(wall, once) { Passes = RenderPass.Color });
        // The upper half fades over one unit. The lower half keeps a hard edge as a control.
        scene.Batches.Add(new(Sheet(0, 1.5f), once) { Passes = RenderPass.Transparent, SoftDistance = soft });
        scene.Batches.Add(new(Sheet(-1.5f, 0), once) { Passes = RenderPass.Transparent });
        return scene;
    }

    private static Scene Frame(int mode) => mode switch { 0 => Soft, 1 => Hard, _ => Perspective };

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(int mode) => Renderer.Render(Frame(mode));
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(192, 96, true, "Soft", args[0]);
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
