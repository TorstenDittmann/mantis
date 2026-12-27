using System.Numerics;
using Mantis.Graphics;
using Mantis.Rendering;
using Mantis.TestSupport;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

public static partial class Program
{
    private static readonly ResidentDistrict District = new(128);
    private static readonly (int Tick, int Views)[] Route =
        [(0, 0), (1, 1), (30, 4), (34, 4), (38, 4), (50, 4), (69, 4), (70, 4), (71, 1), (72, 0)];
    private static readonly RenderTexture Large = new(192, 128), Small = new(96, 64);
    private static readonly ResidentScene Markers = new();
    private static readonly Hud Hud = new(384, 256);
    private static readonly Scene Grid = new();
    private static int _caster;

    // Each marker has its own screen position, so its presence and detail can be read
    // independently, including on the browser where the host never maps indirect counts.
    private static void Populate()
    {
        var cube = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new(Vector4.One, 0, 1) };
        Batch Box(Vector3 p, Vector4 tint) => new(cube, [new(Matrix4x4.CreateTranslation(p), tint)]) { Passes = RenderPass.Color };
        for (int i = 0; i < 6; i++)
        {
            Vector3 top = new(1 + 2 * i, 2, 0), bottom = top - new Vector3(0, 4, 0);
            Vector4 fine = new(1, 0, 0, 1), coarse = new(0, 1, 0, 1);
            // Even IDs disappear in the far camera. Odd IDs switch at the same distance.
            Markers.Add(Box(top, fine), until: 9);
            if (i % 2 != 0) Markers.Add(Box(top, coarse), from: 9);
            // The larger target allows 1/16 world unit of error, the smaller 1/8.
            var box = new BatchBounds(bottom - new Vector3(.5f), bottom + new Vector3(.5f));
            Markers.Add(Box(bottom, fine), [ResidentRange.Detail(box, 0, .09f)]);
            Markers.Add(Box(bottom, coarse), [ResidentRange.Detail(box, .09f)]);
        }
        // Only the near monitor sees this caster. It is within shadow range of
        // the main eye but outside the main frustum. Its shadow falls on the wall.
        _caster = Markers.Add(Box(new(1, 0, 0), Vector4.One) with { Passes = RenderPass.Both, Id = "caster" }, until: 9);
        Markers.Add(new Batch(cube, [new(Matrix4x4.CreateScale(11, 7, .1f)
            * Matrix4x4.CreateTranslation(-6, 0, -7), Vector4.One)]) { Passes = RenderPass.Color, Id = "wall" });
    }

    private static Scene Frame(GpuHost host, string mode, int frame)
    {
        host.UploadCacheLimit = 8L << 20;
        host.GpuDriven = mode == "gpu";
        host.GpuDrivenShadows = host.GpuDrivenViews = true;
        host.ViewScratchLimit = frame switch { 12 => 0, 13 => 3000, _ => 64L << 20 };
        if (frame < Route.Length)
        {
            var (tick, count) = Route[frame];
            var scene = District.Frame(tick, count);
            scene.HierarchicalDepth = frame is 3 or 4;
            scene.Temporal = frame is 1 or 2 ? new TemporalAntialiasing() : null;
            return scene;
        }
        if (frame == 10) Populate();
        if (frame == 15) Markers.Remove(_caster);
        Grid.Views.Clear();
        Grid.Batches.Clear();
        var eye = new Vector3(-6, 0, 5);
        var sun = Vector3.Normalize(new(1, 0, 1));
        Grid.ViewProjection = Look(eye);
        Grid.Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sun, 32), new(eye, 0), new(sun, 1), default, default);
        Grid.ClearColor = new(0, 0, 0, 1);
        Markers.AppendTo(Grid);
        Hud.Begin(1.5f);
        for (int i = 0; i < 2; i++)
        {
            var target = i == 0 ? Large : Small;
            var position = new Vector3(6, 0, (i == 0) == (frame == 10) ? 5 : 12);
            // Keep sampling the last images after both cameras leave.
            if (frame != 16) Grid.Views.Add(new(target, Look(position), position));
            Hud.Image(new(192 * i, 128, 192, 128), target);
        }
        if (frame == 14) Grid.Views.Reverse();
        Hud.AppendTo(Grid);
        if (ScenePicker.Pick(Grid, 384, 256, 192, 100).Hit?.Object.ObjectId != "wall")
            throw new InvalidOperationException("A secondary camera changed main picking.");
        return Grid;

        static Matrix4x4 Look(Vector3 eye) => Matrix4x4.CreateLookAt(eye, eye - Vector3.UnitZ, Vector3.UnitY)
            * Matrix4x4.CreateOrthographic(12, 8, .1f, 30);
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(string mode, int frame)
    {
        Renderer.Render(Frame(Renderer.Host, mode, frame));
        return Renderer.Host.ProfileJson();
    }

    [JSExport]
    public static nint MotionTexture() => Mantis.Gpu.Api.GetGPUTextureNative(Renderer.Host.MotionTarget);
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(384, 256, true, "District", "review") { CaptureResidentCounts = true };
        for (int i = 0; i < 17; i++)
        {
            host.CaptureMotion = i == 2;
            host.Draw(Frame(host, args[0], i), $"{args[0]}-{i}.png");
            if (host.CaptureMotion)
                File.WriteAllBytes(args[0] + ".motion", System.Runtime.InteropServices.MemoryMarshal.AsBytes(
                    (host.MotionVectors ?? throw new InvalidOperationException("Missing motion")).AsSpan()));
            Console.WriteLine(host.ProfileJson());
        }
    }
#endif
}
