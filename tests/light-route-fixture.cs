using System.Numerics;
using Mantis.Rendering;
using MantisProject;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using System.Text.Json;
using Mantis.Native;
#endif

namespace Mantis.Probe;

internal static partial class Program
{
    private static readonly Mesh Stone = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(new(.25f, .25f, .25f, 1), 0, 1)
    };
    public const int Flood = -1;
    // Four-meter tiles. A single huge quad clipped at the near plane loses precision in some
    // software rasterizers at grazing angles, which would blur where each pixel lands on the floor.
    private static readonly Instance[] Floor = Enumerable.Range(0, 30 * 50).Select(i => new Instance(
        Matrix4x4.CreateScale(4, 1, 4) * Matrix4x4.CreateTranslation(4 * (i % 30) - 58, -.5f, 4 * (i / 30) - 158),
        Vector4.One)).ToArray();

    // A tick of the Gaslight route over a bare floor, so every visible pixel has an analytic answer.
    // The street's 888 lamps, the four shadowed gate lanterns and the camera all come from Street.cs.
    // Flood places 1,024 wide lamps over the floor, enough light-cluster pairs to overflow the light texture.
    public static Scene Frame(int width, int height, int tick, out Vector3 eye)
    {
        var camera = tick == Flood ? new CameraPose(new(0, 18, 20), new(0, 0, -6), 1) : Street.Camera(tick);
        eye = camera.Eye;
        var scene = new Scene
        {
            ViewProjection = camera.ViewProjection(width / (float)height, .1f, Street.FarPlane),
            Lighting = new Lighting(Lighting.DirectionalShadow(new(0, 0, -60), Street.Moon, 130, 1024),
                new(eye, 0), new(Street.Moon, Street.Exposure), default, default)
        };
        scene.Batches.Add(new(Stone, Floor) { Passes = RenderPass.Color });
        if (tick == Flood)
        {
            var lights = new LocalLight[LocalLight.Limit];
            for (int i = 0; i < lights.Length; i++)
                lights[i] = LocalLight.Point(new(i % 32 - 15.5f, 3, i / 32 - 22f), new(.03f, .024f, .018f), 60);
            scene.LocalLights = lights;
        }
        else scene.LocalLights = Street.Lights(tick);
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static int Render(int width, int height, int tick)
    {
        var trace = Renderer.Host.Trace;
        int frame = (int)trace.Frame;
        trace.Stepped(tick, 0);
        Renderer.Render(Frame(width, height, tick, out _));
        return frame;
    }
#else
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        using var host = new NativeHost(width, height, true, "Route", "review") { ProfileFrames = true };
        // GPU times count once a half second of frames has calibrated the tick. The overflow frame has no shadows, so
        // the route's first frame still draws all of its own.
        for (long start = Environment.TickCount64; Environment.TickCount64 - start < 20_000;)
        {
            host.Draw(Frame(width, height, Flood, out _));
            if (host.GpuTimingStatus != "calibrating") break;
        }
        for (int i = 2; i < args.Length; i++)
        {
            int tick = int.Parse(args[i]);
            var scene = Frame(width, height, tick, out var eye);
            long frame = host.Trace.Frame;
            host.Trace.Stepped(tick, 0);
            host.Draw(scene, $"{i - 2}.png");
            Matrix4x4.Invert(scene.ViewProjection, out var inverse);
            var timings = host.LastTimings;
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                tick, eye = new[] { eye.X, eye.Y, eye.Z }, moon = new[] { Street.Moon.X, Street.Moon.Y, Street.Moon.Z },
                inverse = Floats(inverse),
                frame, gpuSourceFrame = host.GpuSourceFrame, gpuSourceTick = host.GpuSourceTick,
                gpuStageMask = host.GpuStageMask, gpuPlanMask = host.GpuPlanMask,
                gpuStatus = host.GpuTimingStatus, gpuTickNs = host.GpuTickNanoseconds,
                gpuMs = host.TimedStages.ToDictionary(s => JsonNamingPolicy.CamelCase.ConvertName(s.ToString()), host.GpuStageMs),
                lights = scene.LocalLights.Select(l => new[]
                {
                    l.Position.X, l.Position.Y, l.Position.Z, l.Intensity.X, l.Intensity.Y, l.Intensity.Z, l.Range
                }),
                count = host.LocalLightCount, visible = host.VisibleLocalLights, assignments = host.LocalLightAssignments,
                peak = host.PeakClusterLights, overflow = host.LocalLightOverflow, bytes = host.LocalLightBytes,
                buildMs = host.LocalLightBuildMs, faces = host.LocalShadowFaces, redraws = host.LocalShadowRedraws,
                submissionMs = timings.SubmissionMs, waitMs = timings.WaitMs, colorMs = timings.ColorMs,
                shadowMs = timings.ShadowMs, driver = host.Driver
            }));
        }
        // The last frames' times arrive while these draw.
        for (int i = 0; i < 3; i++)
        {
            host.Draw(Frame(width, height, 0, out _));
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                late = true, frame = host.Trace.Frame - 1, gpuSourceFrame = host.GpuSourceFrame, gpuSourceTick = host.GpuSourceTick,
                gpuStageMask = host.GpuStageMask, gpuPlanMask = host.GpuPlanMask, gpuTickNs = host.GpuTickNanoseconds,
                gpuMs = host.TimedStages.ToDictionary(s => JsonNamingPolicy.CamelCase.ConvertName(s.ToString()), host.GpuStageMs)
            }));
        }
    }

    private static float[] Floats(Matrix4x4 m) =>
        [m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24, m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44];
#endif
}
