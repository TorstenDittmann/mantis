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
        OutOfReach(args[0] == "gpu");
        OutOfView(args[0] == "gpu");
    }

    // A page beside the camera's view costs no draw, and turning to it and back uploads nothing again.
    private static void OutOfView(bool gpu)
    {
        using var host = new NativeHost(192, 128, true, "Resident", "review") { GpuDriven = gpu, KeepPixels = true, CaptureResidentCounts = true };
        ResidentScene left = new(), right = new();
        left.Add(new Batch(Cube, [Tower(-20, 0, 6, Vector4.One)]) { Passes = RenderPass.Color });
        right.Add(new Batch(Cube, [Tower(20, 0, 6, Vector4.One)]) { Passes = RenderPass.Color });
        var pictures = new byte[4][];
        long scratch = 0;
        for (int i = 0; i < 6; i++)
        {
            // Left, right, left, right, then both and neither.
            float side = i < 4 ? i % 2 * 2 - 1 : 0;
            var scene = new Scene
            {
                ViewProjection = Matrix4x4.CreateLookAt(new(0, 2, i == 4 ? 40 : 0), new(side, 2, i == 4 ? 39 : side == 0 ? -1 : 0), Vector3.UnitY)
                    * Matrix4x4.CreatePerspectiveFieldOfView(.85f, 1.5f, .1f, 90),
                Lighting = new(Matrix4x4.Identity, new(0, 2, 0, 0), new(Vector3.UnitY, 1.5f), default, default)
            };
            left.AppendTo(scene);
            right.AppendTo(scene);
            host.Draw(scene);
            if (i < 4) pictures[i] = [.. host.Pixels!];
            int pages = i < 4 ? 1 : i == 4 ? 2 : 0;
            if (gpu && host.IndirectDrawCalls != pages) throw new InvalidOperationException($"{host.IndirectDrawCalls} indirect draws for {pages} pages in view in frame {i}.");
            if (gpu && host.ResidentVisible.GetValueOrDefault() != pages) throw new InvalidOperationException($"{host.ResidentVisible} instances for {pages} in view in frame {i}.");
            if (gpu && i == 1) scratch = host.ResidentScratchBytes;
            if (gpu && i > 1 && host.ResidentScratchBytes != scratch) throw new InvalidOperationException($"A page out of view lost its list in frame {i}.");
        }
        if (!pictures[0].AsSpan().SequenceEqual(pictures[2]) || !pictures[1].AsSpan().SequenceEqual(pictures[3]))
            throw new InvalidOperationException("Turning away and back changed the picture.");
        // The tower stands in the middle, in front of the background.
        if (pictures[0].AsSpan(0, 4).SequenceEqual(pictures[0].AsSpan((64 * 192 + 96) * 4, 4))) throw new InvalidOperationException("The page in view did not draw.");
    }

    // Casters outside every cascade that follow the eye: the same picture, no draw, and no pass for moving casters.
    private static void OutOfReach(bool gpu)
    {
        using var host = new NativeHost(192, 128, true, "Resident", "review") { GpuDriven = gpu, GpuDrivenShadows = gpu, KeepPixels = true };
        ResidentScene near = new(), away = new();
        near.Add(new Batch(Cube, [Tower(0, 0, 1, Vector4.One)]));
        near.Add(new Batch(Cube, [new(Matrix4x4.CreateScale(40, .1f, 40), Vector4.One)]) { Passes = RenderPass.Color });
        away.Add(new Batch(Cube, [Tower(900, 0, 1, Vector4.One)]) { Passes = RenderPass.Shadow }, until: 5000);
        byte[]? last = null;
        for (int i = 0; i < 16; i++)
        {
            // Hold still, then walk. Each step draws without the far casters first.
            var eye = new Vector3(Math.Max(0, i / 2 - 3) * .01f, 2, 5);
            var scene = new Scene
            {
                ViewProjection = Matrix4x4.CreateLookAt(eye, eye + new Vector3(0, -.35f, -1), Vector3.UnitY)
                    * Matrix4x4.CreatePerspectiveFieldOfView(.85f, 1.5f, .1f, 28),
                Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.Normalize(new(-.6f, .8f, .25f)), 1.5f), default, default),
                SunShadows = new() { Cascades = 2, Distance = 16, Resolution = 512, CacheStatic = true, ReuseTiles = true }
            };
            near.AppendTo(scene);
            if (i % 2 == 1) away.AppendTo(scene);
            host.Draw(scene);
            if (i % 2 == 1)
            {
                if (!last!.AsSpan().SequenceEqual(host.Pixels)) throw new InvalidOperationException($"A caster out of reach changed frame {i}.");
                if (host.MovingSunDepth) throw new InvalidOperationException($"A caster out of reach counted as a moving one in frame {i}.");
            }
            last = [.. host.Pixels!];
        }
    }
#endif
}
