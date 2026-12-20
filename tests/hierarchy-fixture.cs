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

// A door cut in a wall with 231 coloured columns behind it. Close and destroy it with a
// stationary camera, then turn, teleport through it and come back. Odd sizes exercise tile edges.
public static partial class Program
{
    private static readonly ResidentScene Walls = new() { Occluder = true }, Columns = new();
    private static readonly Mesh Cube = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        { Material = new PbrMaterial(Vector4.One, 0, .8f) };
    private static int _wall;
    private static readonly Scene Scene = new();

    private static Instance Box(float x, float y, float z, float w, float h, Vector4 color) =>
        new(Matrix4x4.CreateScale(w, h, .25f) * Matrix4x4.CreateTranslation(x, y, z), color);
    private static Batch Wall(bool door) => new(Cube, door
        ? [Box(-3.25f, 0, 0, 5.5f, 8, Vector4.One), Box(3.25f, 0, 0, 5.5f, 8, Vector4.One)]
        : [Box(0, 0, 0, 12, 8, Vector4.One)]) { Passes = RenderPass.Color, Id = "wall" };

    private static Scene Frame(int i, bool hierarchy)
    {
        if (i == 0)
        {
            _wall = Walls.Add(Wall(false));
            Columns.Add(new Batch(Cube, Enumerable.Range(0, 231).Select(j =>
                Box((j % 21 - 10) * .5f, (j / 21 - 5) * .5f, -4, .32f, .35f,
                    new(.1f + j % 4 * .23f, .12f, .6f, 1))).ToArray()) { Passes = RenderPass.Color });
        }
        if (i == 1) Walls.Replace(_wall, Wall(true));
        if (i == 2) Walls.Replace(_wall, Wall(false));
        if (i == 3) Walls.Remove(_wall);
        if (i == 4) _wall = Walls.Add(Wall(true));
        var eye = i switch { 5 => new Vector3(0, 0, -2), 6 => new Vector3(0, 0, -8), _ => new Vector3(0, 0, 5) };
        var look = i switch { 6 => Vector3.UnitZ, 7 => Vector3.UnitX, _ => -Vector3.UnitZ };
        Scene.ViewProjection = Matrix4x4.CreateLookAt(eye, eye + look, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .1f, 50);
        Scene.Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.Normalize(new(-.6f, .8f, .25f)), 1.5f), default, default);
        Scene.Batches.Clear();
        Scene.HierarchicalDepth = hierarchy && i != 9;
        Scene.AmbientOcclusion = new AmbientOcclusion(.5f, 1);
        Walls.AppendTo(Scene);
        Columns.AppendTo(Scene);
        return Scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(string mode, int frame)
    {
        Renderer.Render(Frame(frame, mode == "hiz"));
        return Renderer.Host.ProfileJson();
    }
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(385, 257, true, "Hierarchy", args[1]) { CaptureResidentCounts = true };
        for (int i = 0; i < 11; i++)
        {
            if (i == 8) host.Resize(301, 201);
            host.Draw(Frame(i, args[0] == "hiz"), $"{args[0]}-{i}.png");
            Console.WriteLine(host.ProfileJson());
        }
    }
#endif
}
