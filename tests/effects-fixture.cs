using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// A quad facing the camera at a view depth, given by its pixel bounds from the top left when the
// camera sits at the origin. Movers follow the shot's mover offset in pixels at their depth.
internal sealed record Quad(float[] Bounds, float Depth, float[] Radiance, bool Mover);
internal sealed record Auto(float MinStops, float MaxStops, float LightAdaptation, float DarkAdaptation);
internal sealed record Grade(float Temperature, float Tint, float Contrast, float Saturation, float[] Lift,
    float[] Gamma, float[] Gain, float DarkHue = 0);
internal sealed record Focus(float FocusDistance, float FocusRange, float Radius);
internal sealed record Shot(string Name, int Width, int Height, float Stops, float Light, float Time, int CameraShot,
    float CameraX, float MoverX, Auto? Auto, Grade? Grade, Focus? Focus, float? Shutter, bool Temporal, bool Bloom,
    bool Motion, int Repeat, bool? Ink, float InkStrength);
internal sealed record Study(float FieldOfView, Quad[] Quads, Shot[] Shots);
internal sealed record Report(string Name, string[] Effects, int Count, long Bytes, double Ms);

[JsonSerializable(typeof(Study))]
[JsonSerializable(typeof(Report))]
internal partial class ProbeJson : JsonSerializerContext { }

// Emissive quads only, so the HDR world of every frame is known without lighting. Batches are
// rebuilt when the light level changes, and movers keep one instance array that moves in place.
internal static partial class Program
{
    private static Study _study = null!;
    private static readonly Scene World = new() { ClearColor = new(0, 0, 0, 1) };
    private static readonly DynamicInstances Movers = new(1);
    private static float _light = float.NaN;

    private static PbrMaterial Glow(Vector3 radiance) => new(new(0, 0, 0, 1), 0, 1, radiance);

#if WEB
    [JSExport]
#endif
    public static void Setup(string json) => _study = JsonSerializer.Deserialize(json, ProbeJson.Default.Study)!;

    // Quads are built for the first shot's aspect. Every shot of a study keeps it.
    private static void Build(float light, int width, int height)
    {
        World.Batches.Clear();
        float tan = MathF.Tan(_study.FieldOfView / 2), aspect = (float)width / height;
        foreach (var quad in _study.Quads)
        {
            float d = quad.Depth;
            float X(float px) => (2 * px / width - 1) * tan * aspect * d;
            float Y(float py) => (1 - 2 * py / height) * tan * d;
            float x0 = X(quad.Bounds[0]), x1 = X(quad.Bounds[2]), y0 = Y(quad.Bounds[3]), y1 = Y(quad.Bounds[1]);
            Vertex Corner(float x, float y) => new(new(x, y, -d), Vector3.UnitZ, Vector4.One, Vector2.Zero);
            var mesh = new Mesh([Corner(x0, y0), Corner(x1, y0), Corner(x1, y1), Corner(x0, y1)], [0, 1, 2, 0, 2, 3])
            {
                Material = Glow(new Vector3(quad.Radiance[0], quad.Radiance[1], quad.Radiance[2]) * light)
            };
            World.Batches.Add(quad.Mover ? Movers.Bind(mesh, RenderPass.Color)
                : new Batch(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        }
    }

    private static Scene Frame(Shot shot)
    {
        if (shot.Light != _light)
        {
            Build(shot.Light, shot.Width, shot.Height);
            _light = shot.Light;
        }
        float tan = MathF.Tan(_study.FieldOfView / 2), aspect = (float)shot.Width / shot.Height;
        // Pixel offsets become world offsets at the mover's depth and at unit depth for the camera.
        var mover = _study.Quads.FirstOrDefault(q => q.Mover);
        if (mover != null)
            Movers[0] = new(Matrix4x4.CreateTranslation(shot.MoverX * 2 / shot.Width * tan * aspect * mover.Depth, 0, 0), Vector4.One);
        var eye = new Vector3(shot.CameraX * 2 / shot.Width * tan * aspect, 0, 0);
        World.ViewProjection = Matrix4x4.CreateLookAt(eye, eye - Vector3.UnitZ, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(_study.FieldOfView, aspect, .1f, 200);
        World.Lighting = new Lighting(Matrix4x4.Identity, new(eye, shot.Time), new(0, 0, -1, 1), default, default);
        World.HdrExposure = shot.Stops;
        World.CameraShot = shot.CameraShot;
        World.AutoExposure = shot.Auto is { } a ? new AutoExposure(a.MinStops, a.MaxStops, a.LightAdaptation, a.DarkAdaptation) : null;
        World.Grading = shot.Grade is { } g ? new ColorGrading(g.Temperature, g.Tint, g.Contrast, g.Saturation)
        {
            Lift = new(g.Lift[0], g.Lift[1], g.Lift[2]), Gamma = new(g.Gamma[0], g.Gamma[1], g.Gamma[2]),
            Gain = new(g.Gain[0], g.Gain[1], g.Gain[2]), DarkHue = g.DarkHue
        } : null;
        World.DepthOfField = shot.Focus is { } f ? new DepthOfField(f.FocusDistance, f.FocusRange, f.Radius) : null;
        World.MotionBlur = shot.Shutter is { } s ? new MotionBlur(s) : null;
        World.Temporal = shot.Temporal ? new TemporalAntialiasing() : null;
        World.Bloom = shot.Bloom ? new Bloom() : null;
        World.FlowXdog = shot.Ink is { } preserve ? new FlowXdog(Strength: shot.InkStrength, PreserveColor: preserve) : null;
        return World;
    }

    private static double Median(List<double> values)
    {
        values.Sort();
        return values.Count == 0 ? 0 : values[values.Count / 2];
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    // The probe times repeats, reads the effects from the profile and the motion vectors.
    [JSExport]
    public static void Draw(int index) => Renderer.Render(Frame(_study.Shots[index]));

    /// <summary>The last frame's motion vectors for the page to read back, as the browser cannot wait for them.</summary>
    [JSExport]
    public static nint MotionTexture() => Renderer.Host.MotionTarget is var target and not 0
        ? Mantis.Gpu.Api.GetGPUTextureNative(target) : 0;
#else
    public static void Main(string[] args)
    {
        Setup(Console.In.ReadToEnd());
        var first = _study.Shots[0];
        using var host = new NativeHost(first.Width, first.Height, true, "Effects", args[0]);
        for (int i = 0; i < _study.Shots.Length; i++)
        {
            var shot = _study.Shots[i];
            host.CaptureMotion = shot.Motion;
            var times = new List<double>();
            for (int r = 1; r < shot.Repeat; r++)
            {
                long start = Stopwatch.GetTimestamp();
                host.Draw(Frame(shot));
                times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
            host.Draw(Frame(shot), $"{i}.png");
            if (shot.Motion)
            {
                var bytes = new byte[host.MotionVectors!.Length * 4];
                Buffer.BlockCopy(host.MotionVectors, 0, bytes, 0, bytes.Length);
                File.WriteAllBytes($"{i}.motion", bytes);
            }
            Console.WriteLine(JsonSerializer.Serialize(new Report(shot.Name, [.. host.ActiveEffects], host.TargetCount,
                host.TargetBytes, Median(times)), ProbeJson.Default.Report));
        }
    }
#endif
}
