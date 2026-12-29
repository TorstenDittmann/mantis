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

internal sealed record Shot(string Name, float[] Eye, float[] Target, bool Occlusion, bool Reflections, bool Probes,
    float ProbeShift, float[]? Occluder, bool Mirror, bool Hdr, bool Seek, bool Temporal, bool Half, bool GreenPost, bool Rail);
internal sealed record Study(int Width, int Height, Shot[] Shots);
internal sealed record Report(string Name, Dictionary<string, float[]> Points, float[] Mirror, float[] Pillar,
    float ProbeWeight);

[JsonSerializable(typeof(Study))]
[JsonSerializable(typeof(Report))]
internal partial class ProbeJson : JsonSerializerContext { }

// A wet street at night: a red lamp post on a mirror or wet stone floor, a gray block against a
// wall with a glass pane, and a metal panel lit by two uniform reflection probes. The sun is off,
// so indirect light and emission decide every pixel. Shots move the camera, an occluder and a
// probe and switch occlusion, reflections, HDR and TAA. See tests/reflections-smoke.cs.
internal static partial class Program
{
    private static Study _study = null!;
    private static Scene _scene = null!;
    private static EnvironmentMap _sky = null!, _warm = null!, _cool = null!;
    private static Mesh _floorMirror = null!, _floorWet = null!, _pillar = null!, _block = null!, _wall = null!,
        _pane = null!, _panel = null!, _occluder = null!;
    private static readonly Vector3 PillarCenter = new(0, 1.2f, -4), PillarSize = new(1, 2.4f, 1);
    private static readonly Vector3 PanelCenter = new(3.2f, 1.1f, -3);

    private static EnvironmentMap Bake(Func<float, Vector3> color)
    {
        const int width = 32, height = 16;
        var radiance = new Vector3[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                radiance[y * width + x] = color(.5f - (y + .5f) / height);
        return EnvironmentMap.Bake(width, height, radiance, size: 8, samples: 32);
    }

    private static Mesh Box(PbrMaterial material) => new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = material };

#if WEB
    [JSExport]
#endif
    public static void Setup(string json)
    {
        _study = JsonSerializer.Deserialize(json, ProbeJson.Default.Study)!;
        // A night sky: dim blue above, dark brown below.
        _sky = Bake(up => up > 0 ? new Vector3(.05f, .08f, .16f) : new Vector3(.04f, .03f, .025f));
        _warm = Bake(_ => new Vector3(.8f, .4f, .12f));
        _cool = Bake(_ => new Vector3(.12f, .4f, .9f));
        _floorMirror = Box(new PbrMaterial(new(.95f, .95f, .95f, 1), 1, .05f));
        _floorWet = Box(new PbrMaterial(new(.07f, .07f, .075f, 1), 0, .12f));
        _pillar = Box(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new Vector3(3, .15f, .08f)));
        _occluder = Box(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new Vector3(.1f, 2.5f, .15f)));
        _block = Box(new PbrMaterial(new(.6f, .6f, .6f, 1), 0, .85f));
        _wall = Box(new PbrMaterial(new(.45f, .42f, .4f, 1), 0, .9f));
        _pane = Box(new PbrMaterial(new(.1f, .12f, .14f, .35f), 0, .04f));
        _panel = Box(new PbrMaterial(new(1, 1, 1, 1), 1, .3f));
    }

    private static Matrix4x4 Place(Vector3 center, Vector3 size) =>
        Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center);

    private static Vector3 V(float[] v) => new(v[0], v[1], v[2]);

    private static Matrix4x4 Camera(Shot shot) =>
        Matrix4x4.CreateLookAt(V(shot.Eye), V(shot.Target), Vector3.UnitY)
        * Matrix4x4.CreatePerspectiveFieldOfView(50 * MathF.PI / 180, (float)_study.Width / _study.Height, .1f, 80);

    private static Scene Frame(int index)
    {
        var shot = _study.Shots[index];
        var eye = V(shot.Eye);
        var scene = _scene ??= new Scene();
        scene.Batches.Clear();
        scene.ReflectionProbes.Clear();
        scene.ClearColor = new(.02f, .03f, .06f, 1);
        scene.ViewProjection = Camera(shot);
        // No sun: indirect light, probes and emission only.
        scene.Lighting = new Lighting(Matrix4x4.Identity, new(eye, 0), new(0, 0, 0, 1), default, default);
        scene.Environment = new EnvironmentLighting(_sky);
        scene.HdrExposure = shot.Hdr ? 0 : null;
        scene.AmbientOcclusion = shot.Occlusion ? new AmbientOcclusion(.6f, 1.5f) { HalfResolution = shot.Half } : null;
        scene.Reflections = shot.Reflections ? new ScreenReflections() : null;
        scene.Temporal = shot.Temporal ? new TemporalAntialiasing() : null;
        if (shot.Probes)
        {
            // The warm probe takes precedence where the boxes overlap. The cool one covers the street.
            scene.ReflectionProbes.Add(new(_warm, PanelCenter + new Vector3(shot.ProbeShift, 0, 0), new(2, 3, 2), 1.5f));
            scene.ReflectionProbes.Add(new(_cool, new(0, 2, -3), new(14, 6, 14), 1));
        }
        scene.Add(shot.Mirror ? _floorMirror : _floorWet, Place(new(0, -.1f, -4), new(40, .2f, 40)), Vector4.One);
        scene.Add(shot.GreenPost ? _occluder : _pillar, Place(PillarCenter, PillarSize), Vector4.One);
        scene.Add(_block, Place(new(-3, .5f, -5), Vector3.One), Vector4.One);
        scene.Add(_wall, Place(new(0, 4, -9.2f), new(30, 8, .4f)), Vector4.One);
        scene.Add(_panel, Place(PanelCenter, new(1.4f, 1.4f, .1f)), Vector4.One);
        if (shot.Rail)
        {
            // A one-pixel foreground rail in an odd column. Half-resolution AO sees only
            // the street behind it, including the dark contact at the foot of the block.
            var forward = Vector3.Normalize(V(shot.Target) - eye);
            var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
            float pixel = 2 * MathF.Tan(25 * MathF.PI / 180) / _study.Height;
            var center = eye + forward + right * ((RailColumn(scene.ViewProjection) + .5f - _study.Width / 2f) * pixel);
            scene.Add(_block, Matrix4x4.CreateScale(pixel, 1, .0001f) *
                Matrix4x4.CreateWorld(center, forward, Vector3.UnitY), Vector4.One);
        }
        if (shot.Occluder is { } o) scene.Add(_occluder, Place(V(o), new(1.6f, 2.8f, .3f)), Vector4.One);
        scene.Batches.Add(new(_pane, [new(Place(new(-5.5f, 2, -8.9f), new(2.5f, 2, .05f)), Vector4.One)])
        {
            Passes = RenderPass.Transparent
        });
        return scene;
    }

    // Pixel position of a world point, top left origin, or (-1, -1) behind the camera.
    private static float[] Project(Matrix4x4 camera, Vector3 p)
    {
        var clip = Vector4.Transform(p, camera);
        if (clip.W <= 0) return [-1, -1];
        return [(clip.X / clip.W * .5f + .5f) * _study.Width, (.5f - clip.Y / clip.W * .5f) * _study.Height];
    }

    private static int RailColumn(Matrix4x4 camera) => (int)Project(camera, new(-2.45f, 0, -5))[0] | 1;

    // Screen bounds of a box, clipped to the image: x0, y0, x1, y1.
    private static float[] Bounds(Matrix4x4 camera, Vector3 center, Vector3 size)
    {
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            var corner = center + size * .5f * new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
            var p = Project(camera, corner);
            x0 = MathF.Min(x0, p[0]); y0 = MathF.Min(y0, p[1]);
            x1 = MathF.Max(x1, p[0]); y1 = MathF.Max(y1, p[1]);
        }
        return [Math.Clamp(x0, 0, _study.Width), Math.Clamp(y0, 0, _study.Height),
            Math.Clamp(x1, 0, _study.Width), Math.Clamp(y1, 0, _study.Height)];
    }

    private static string Describe(int index)
    {
        var shot = _study.Shots[index];
        var camera = Camera(shot);
        var points = new Dictionary<string, float[]>
        {
            // On the floor right beside the block, on open floor, on top of the block and the panel center.
            ["contact"] = Project(camera, new(-2.45f, 0, -5)),
            ["rail"] = [RailColumn(camera), _study.Height / 2],
            ["open"] = Project(camera, new(-1.2f, 0, -1.5f)),
            ["top"] = Project(camera, new(-3, 1, -5)),
            ["panel"] = Project(camera, PanelCenter + new Vector3(0, 0, .05f)),
            ["wall"] = Project(camera, new(-1.5f, 5, -9))
        };
        var probes = new List<ReflectionProbe>
        {
            new(_warm, PanelCenter + new Vector3(shot.ProbeShift, 0, 0), new(2, 3, 2), 1.5f),
            new(_cool, new(0, 2, -3), new(14, 6, 14), 1)
        };
        Span<float> weights = stackalloc float[2];
        ReflectionProbe.Weights(probes, PanelCenter + new Vector3(0, 0, .05f), weights);
        var mirrored = PillarCenter with { Y = -PillarCenter.Y };
        return JsonSerializer.Serialize(new Report(shot.Name, points, Bounds(camera, mirrored, PillarSize),
            Bounds(camera, PillarCenter, PillarSize), weights[0]), ProbeJson.Default.Report);
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Draw(int index)
    {
        if (_study.Shots[index].Seek) Renderer.ResetHistory();
        Renderer.Render(Frame(index));
        // Reasons are plain words, so no escaping is needed.
        var reason = Renderer.ReflectionResetReason is { } word ? $"\"{word}\"" : "null";
        return Describe(index) + $"\n{{\"resets\":{Renderer.ReflectionResets},\"reason\":{reason}}}";
    }
#else
    public static void Main(string[] args)
    {
        Setup(Console.In.ReadToEnd());
        using var host = new NativeHost(_study.Width, _study.Height, true, "Reflections", args[0]);
        for (int i = 0; i < _study.Shots.Length; i++)
        {
            if (_study.Shots[i].Seek) host.ResetHistory();
            host.Draw(Frame(i), $"{i}.png");
            Console.WriteLine(Describe(i));
            Console.WriteLine(JsonSerializer.Serialize(new Dictionary<string, object?>
            {
                ["occlusion"] = host.OcclusionStatus, ["reflections"] = host.ReflectionStatus,
                ["probes"] = host.ReflectionProbes, ["steps"] = host.ReflectionSteps,
                ["samples"] = host.OcclusionSamples, ["resets"] = host.ReflectionResets,
                ["reason"] = host.ReflectionResetReason, ["bytes"] = host.TargetBytes, ["count"] = host.TargetCount
            }));
        }
    }
#endif
}
