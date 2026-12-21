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
    private static readonly LodHierarchy District = new();
    private static readonly ResidentScene Full = new();
    private static int _end, _fullEnd;

    private static Instance Box(float x, float y, float z, float w, float h, Vector4 color) =>
        new(Matrix4x4.CreateScale(w, h, .25f) * Matrix4x4.CreateTranslation(x, y, z), color);
    private static Batch Wall(bool door) => new(Cube, door
        ? [Box(-3.25f, 0, 0, 5.5f, 8, Vector4.One), Box(3.25f, 0, 0, 5.5f, 8, Vector4.One)]
        : [Box(0, 0, 0, 12, 8, Vector4.One)]) { Passes = RenderPass.Color, Id = "wall" };

    private static Scene Frame(int i, bool hierarchy)
    {
        if (i is >= 11 and < 19) return Buildings(i, hierarchy);
        // Return to the door with camera motion and temporal history. Exercise both
        // Hi-Z draws, switch to separate motion for a frame, then share again.
        if (i >= 19) Scene.Temporal = new TemporalAntialiasing(.9f);
        if (i == 0)
        {
            _wall = Walls.Add(Wall(false));
            Columns.Add(new Batch(Cube, Enumerable.Range(0, 231).Select(j =>
                Box((j % 21 - 10) * .5f, (j / 21 - 5) * .5f, -4, .32f, .35f,
                    new(.1f + j % 4 * .23f, .12f, .6f, 1))).ToArray()) { Passes = RenderPass.Both });
        }
        if (i == 1) Walls.Replace(_wall, Wall(true));
        if (i == 2) Walls.Replace(_wall, Wall(false));
        if (i == 3) Walls.Remove(_wall);
        if (i == 4) _wall = Walls.Add(Wall(true));
        var eye = i switch { 5 => new Vector3(0, 0, -2), 6 => new Vector3(0, 0, -8), _ => new Vector3(0, 0, 5) };
        if (i >= 19) eye.X = (i - 19) * .075f;
        var look = i switch { 6 => Vector3.UnitZ, 7 => Vector3.UnitX, _ => -Vector3.UnitZ };
        Scene.ViewProjection = Matrix4x4.CreateLookAt(eye, eye + look, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .1f, 50);
        var sun = Vector3.Normalize(new Vector3(-.6f, .8f, .25f));
        Scene.Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sun, 28), new(eye, 0), new(sun, 1.5f), default, default);
        Scene.Batches.Clear();
        Scene.HierarchicalDepth = hierarchy && i != 9;
        Scene.AmbientOcclusion = new AmbientOcclusion(.5f, 1);
        Walls.AppendTo(Scene);
        Columns.AppendTo(Scene);
        return Scene;
    }

    // A continuous terrace. Two four-house groups become two proxies, then one. Compare with
    // the original eight houses at the exact switch distances and across edits to the end house.
    private static Scene Buildings(int i, bool hierarchy)
    {
        static Batch House(float x, float width) => new(Cube, [Box(x, 2, 0, width, 2, Vector4.One)]);
        var center = new Vector3(4, 2, 0);
        var bounds = new BatchBounds(center, center);
        if (i == 11)
        {
            var houses = new int[8];
            for (int j = 0; j < houses.Length; j++)
            {
                var house = House(j + .5f, 1);
                _end = houses[j] = District.Add(house);
                _fullEnd = Full.Add(house);
            }
            int Block(int[] children) => District.Group(children, 8, items => LodProxy.Clustered(items, 4), bounds);
            District.Group([Block(houses[..4]), Block(houses[4..])], 14, items => LodProxy.Clustered(items, 8), bounds);
        }
        if (i == 15)
        {
            var rebuilt = House(7.25f, .5f);
            District.Replace(_end, rebuilt);
            Full.Replace(_fullEnd, rebuilt);
        }
        if (i == 16)
        {
            District.Remove(_end);
            Full.Remove(_fullEnd);
        }
        float distance = i switch { 11 or 18 => 6, 12 => 8, 13 or 17 => 13.99f, _ => 14 };
        var eye = center + Vector3.UnitZ * distance;
        Scene.ViewProjection = Matrix4x4.CreateLookAt(eye, center, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .1f, 50);
        Scene.Lighting = new(Lighting.DirectionalShadow(center, Vector3.UnitZ, 16),
            new(eye, 0), new(Vector3.UnitZ, 1.5f), default, default);
        Scene.Batches.Clear();
        Scene.AmbientOcclusion = null;
        Scene.HierarchicalDepth = hierarchy;
        if (hierarchy) District.AppendTo(Scene);
        else Full.AppendTo(Scene);
        return Scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(string mode, int frame)
    {
        Renderer.Host.GpuDriven = mode != "direct";
        Renderer.Host.ReuseDepthVertices = mode == "hiz";
        Renderer.Host.FuseMotion = mode == "hiz" && frame != 22;
        Renderer.Render(Frame(frame, mode != "frustum"));
        return Renderer.Host.ProfileJson();
    }
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(385, 257, true, "Hierarchy", args[1])
            { CaptureResidentCounts = true, GpuDriven = args[0] != "direct" };
        host.ReuseDepthVertices = args[0] == "hiz";
        for (int i = 0; i < 24; i++)
        {
            host.FuseMotion = args[0] == "hiz" && i != 22;
            if (i == 8) host.Resize(301, 201);
            host.Draw(Frame(i, args[0] != "frustum"), $"{args[0]}-{i}.png");
            Console.WriteLine(host.ProfileJson());
        }
    }
#endif
}
