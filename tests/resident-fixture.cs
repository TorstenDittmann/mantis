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

// A street of small towers. Alternating offscreen and visible cells, a partly visible 131-instance
// cell, a range change and a page replacement stress all three compute dispatches.
public static partial class Program
{
    private static readonly ResidentScene World = new();
    private static readonly Scene Scene = new();
    private static readonly Mesh Cube = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        { Material = new PbrMaterial(Vector4.One, 0, .8f) };
    private static int _sign;

    private static Instance Tower(float x, float z, float height, Vector4 color) =>
        new(Matrix4x4.CreateScale(.16f, height, .18f) * Matrix4x4.CreateTranslation(x, .5f * height, z), color);

    private static Batch Sign(float x) => new(Cube, [Tower(x, 1, 2, new(.9f, .15f, .08f, 1))]) { Id = "sign" };

    private static Scene Frame(int i, string mode)
    {
        if (i == 0)
        {
            for (int k = 0; k < 300; k++)
            {
                float x = k % 2 == 0 ? 90 : ((k / 2) % 15 - 7) * .48f;
                float z = -k / 30 * .45f;
                World.Add(new Batch(Cube, [Tower(x, z, .3f + k % 7 * .14f, new(.2f, .65f, .45f, 1))]));
            }
            World.Add(new Batch(Cube, Enumerable.Range(0, 131).Select(k =>
                Tower(k % 3 == 0 ? -100 : (k - 65) * .22f, .55f, .52f, new(.28f, .36f, .9f, 1))).ToArray()));
            _sign = World.Add(Sign(-.6f));
            World.Add(Sign(.6f) with { Id = "near" }, until: 7, distanceBox: new(Vector3.Zero, Vector3.Zero));
            World.Add(Sign(2) with { Id = "far" }, from: 7, distanceBox: new(Vector3.Zero, Vector3.Zero));
        }
        if (i == 4) World.Replace(_sign, Sign(-1.4f));
        if (i == 6) World.Remove(_sign);
        var eye = new Vector3(i is 2 or 3 ? 3 : 0, 2.4f, i >= 2 ? 8 : 5);
        Scene.ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, .5f, -1), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(.85f, 1.5f, .1f, 28);
        Scene.Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.Normalize(new(-.6f, .8f, .25f)), 1.5f), default, default);
        Scene.SunShadows = new() { Cascades = 2, Distance = 16, Resolution = 512 };
        Scene.AmbientOcclusion = new AmbientOcclusion(.5f, 1);
        Scene.Temporal = i is 1 or 2 ? new TemporalAntialiasing() : null;
        Scene.Batches.Clear();
        if (i != 7) World.AppendTo(Scene);
        if (mode == "ordinary")
        {
            // Use regular batches in the same draw slots for an independent ID and shadow reference.
            // The camera crosses the threshold at frame 2. Keep inactive slots for debug ID encoding.
            for (int k = 0; k < Scene.Batches.Count; k++)
            {
                var cell = Scene.Batches[k];
                bool hidden = cell.Id == (i < 2 ? "far" : "near");
                Scene.Batches[k] = new Batch(cell.Mesh, cell.Instances)
                {
                    Passes = hidden ? RenderPass.None : cell.Passes, Id = cell.Id, Data = cell.Data
                };
            }
        }
        return Scene;
    }

    private static DebugView Debug(int i) => i switch
    {
        3 or 4 => DebugView.ObjectIds,
        5 => DebugView.Shadows,
        _ => DebugView.None
    };
#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(string mode, int frame)
    {
        Renderer.Host.GpuDriven = mode == "gpu";
        Renderer.Debug = Debug(frame);
        Renderer.Render(Frame(frame, mode));
        return Renderer.Host.ProfileJson();
    }
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(384, 256, true, "Resident", "review")
            { GpuDriven = args[0] == "gpu", CaptureResidentCounts = true };
        for (int i = 0; i < 9; i++)
        {
            host.Debug = Debug(i);
            host.Draw(Frame(i, args[0]), $"{args[0]}-{i}.png");
            Console.WriteLine(host.ProfileJson());
        }
    }
#endif
}
