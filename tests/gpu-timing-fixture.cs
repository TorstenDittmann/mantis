using System.Numerics;
using Mantis.Graphics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using System.Diagnostics;
using Mantis.Native;
#endif

namespace Mantis.Probe;

// Three pictures with different passes take turns, so a time that lands on the wrong frame names stages that
// the frame never drew.
internal static partial class Program
{
    private static readonly Mesh Cube = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        { Material = new PbrMaterial(Vector4.One, 0, .8f) };
    private static readonly ResidentScene World = new();
    private static int _frames;

    private static Instance Tower(int i) => new(Matrix4x4.CreateScale(.16f, .3f + i % 7 * .14f, .18f)
        * Matrix4x4.CreateTranslation((i % 20 - 10) * .4f, 0, -i / 20 * .5f), new(.3f, .6f, .5f, 1));

    private static Scene Picture(int tick)
    {
        if (World.Count == 0) World.Add(new Batch(Cube, [.. Enumerable.Range(0, 200).Select(Tower)]));
        var eye = new Vector3(0, 2.4f, 5);
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, .5f, -1), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(.85f, 16 / 9f, .1f, 28)
        };
        switch (tick % 3)
        {
            case 0: // Color only.
                scene.Batches.Add(new(Geometry.Cube, [Tower(5)]) { Passes = RenderPass.Color });
                break;
            case 1: // Compute culling, shadows and color.
                scene.Lighting = new(Lighting.DirectionalShadow(default, new(-.6f, .8f, .25f), 20, 512), new(eye, 0),
                    new(Vector3.Normalize(new(-.6f, .8f, .25f)), 1.5f), default, default);
                World.AppendTo(scene);
                break;
            default: // Shadows, color and a chain of small post-processing passes.
                scene.Lighting = new(Matrix4x4.Identity, new(eye, 0), new(0, 1, 0, 1.5f), default, default);
                scene.Batches.Add(new(Cube, [Tower(5)]) { Passes = RenderPass.Color });
                (scene.HdrExposure, scene.Bloom) = (1, new Bloom());
                break;
        }
        return scene;
    }

    // What this draw was, and what the newest result on the host says about itself.
    private static string Line(GpuHost host, long frame, int tick)
    {
        int plan = 0;
        foreach (var stage in host.LastPlan.Stages) plan |= 1 << (int)stage;
        var stages = string.Join(",", Enum.GetValues<FrameStage>().Select(s => $"\"{(int)s}\":{host.GpuStageMs(s)?.ToString("R") ?? "null"}"));
        return $$"""
            {"frame":{{frame}},"tick":{{tick}},"plan":{{plan}},"compute":{{1 << (int)FrameStage.Compute}},"profile":{{host.ProfileJson()}},"ms":{ {{stages}} } }
            """;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Draw(int tick)
    {
        var host = Renderer.Host;
        long frame = host.Trace.Frame;
        host.Trace.Stepped(tick, 1);
        Renderer.Render(Picture(tick));
        _frames++;
        return Line(host, frame, tick);
    }

    /// <summary>Draw without building a report, to time the draw itself.</summary>
    [JSExport]
    public static void Repeat(int tick) => Renderer.Host.Draw(Picture(tick));
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(320, 180, true, "GPU timing", "review") { ProfileFrames = true };
        var clock = Stopwatch.StartNew();
        // Times count once a half second has calibrated the tick.
        for (int after = 0; after < 30 && clock.Elapsed.TotalSeconds < 20; after += host.GpuTimingStatus == "calibrating" ? 0 : 1)
        {
            long frame = host.Trace.Frame;
            host.Trace.Stepped(1000 + _frames, 1);
            host.Draw(Picture(1000 + _frames));
            Console.WriteLine(Line(host, frame, 1000 + _frames));
            _frames++;
        }
    }
#endif
}
