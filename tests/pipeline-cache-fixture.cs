using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mantis.Graphics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// Surface is a prepared surface file, base64. Effects lists the steps to draw, in order.
internal sealed record Fixture(string Surface, string[] Effects);
internal sealed record Step(string Effect, double Ms, int Compiled, int Hits, double CompileMs, string[] Active, string[] Built);
internal sealed record Opened(double OpenMs, bool Cache, int Loaded, int Pruned, int Warmed, double WarmMs, string? Invalidated, string? Directory);
internal sealed record Totals(int Compiled, int Hits, double CompileMs, int Entries, int ModulesReused, int ModulesCompiled, string? Error);

[JsonSerializable(typeof(Fixture))]
[JsonSerializable(typeof(Step))]
[JsonSerializable(typeof(Opened))]
[JsonSerializable(typeof(Totals))]
internal partial class ProbeJson : JsonSerializerContext { }

// A small courtyard that turns on one rendering feature per step and keeps the ones before it, so each
// step's first frame is the first use of that feature's programs: lit materials, sun cascades, shadowed
// local lights, ambient occlusion, screen reflections, temporal anti-aliasing, bloom, exposure and grading,
// depth of field, motion blur, fog with cloud shadows, rain, and a project surface shader.
internal static partial class Program
{
    public static readonly string[] AllEffects =
    [
        "lit", "cascades", "localLights", "occlusion", "reflections", "temporal", "bloom", "grading",
        "depthOfField", "motionBlur", "atmosphere", "weather", "surface"
    ];

    private static Fixture _fixture = null!;
    private static SurfaceShader? _surface;

    private static Vertex[] Box(Vector4 color)
    {
        var list = new List<Vertex>();
        foreach (var n in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ })
        {
            var u = MathF.Abs(n.Y) > .5f ? Vector3.UnitX : Vector3.UnitY;
            var v = Vector3.Cross(n, u);
            foreach (var (a, b) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                list.Add(new((n + a * u + b * v) * .5f, n, color, new((a + 1) / 2, (b + 1) / 2)));
        }
        return [.. list];
    }

    private static uint[] BoxIndices()
    {
        var indices = new List<uint>();
        for (uint f = 0; f < 6; f++) indices.AddRange([f * 4, f * 4 + 2, f * 4 + 1, f * 4, f * 4 + 3, f * 4 + 2]);
        return [.. indices];
    }

    // Keep the floor fixed and rebuild the other casters. The warm cache must recreate both
    // 2D and array bindings, including those of the fog and prepared material pipelines.
    private static readonly Instance[] Floor = [new(Matrix4x4.Identity, Vector4.One)];
    private static readonly Scene Courtyard = new() { ClearColor = new(.35f, .45f, .6f, 1) };
    private static readonly Mesh Ground = new(
        [
            new(new(-8, 0, 6), Vector3.UnitY, Vector4.One, new(0, 0)), new(new(8, 0, 6), Vector3.UnitY, Vector4.One, new(1, 0)),
            new(new(8, 0, -12), Vector3.UnitY, Vector4.One, new(1, 1)), new(new(-8, 0, -12), Vector3.UnitY, Vector4.One, new(0, 1))
        ], [0, 2, 1, 0, 3, 2]) { Material = new PbrMaterial(new(.5f, .47f, .42f, 1), 0, .6f) };
    private static readonly Mesh Stone = new(Box(Vector4.One), BoxIndices()) { Material = new PbrMaterial(new(.7f, .66f, .6f, 1), 0, .8f) };
    private static readonly Mesh Metal = new(Box(Vector4.One), BoxIndices()) { Material = new PbrMaterial(new(.9f, .7f, .45f, 1), 1, .25f) };

    private static Scene Build(int step, int frame)
    {
        var on = new HashSet<string>(_fixture.Effects.Take(step + 1));
        var eye = new Vector3(.4f * frame * .01f, 2.2f, 5.5f);
        // Retain the fitted sun projections across camera motion, as a game would.
        var scene = Courtyard;
        scene.Batches.Clear();
        // Prepare looks at every step before the first one draws.
        (scene.SunShadows, scene.AmbientOcclusion, scene.Reflections, scene.Temporal) = (null, null, null, null);
        (scene.HdrExposure, scene.Bloom, scene.AutoExposure, scene.Grading) = (null, null, null, null);
        (scene.DepthOfField, scene.MotionBlur, scene.Atmosphere, scene.Weather) = (null, null, null, null);
        scene.LocalLights = [];
        scene.ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, .8f, -2), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(.9f, 1.5f, .1f, 60);
        scene.Lighting = new Lighting(Matrix4x4.Identity, new(eye, .5f + frame * .02f),
            new(Vector3.Normalize(new Vector3(-.6f, .7f, .35f)), 2.2f), default, default);
        scene.Batches.Add(new(Ground, Floor));
        scene.Batches.Add(new(Stone, [
            new(Matrix4x4.CreateScale(1.2f, 2.4f, 1.2f) * Matrix4x4.CreateTranslation(-2, 1.2f, -2), Vector4.One),
            new(Matrix4x4.CreateScale(4, .3f, 1) * Matrix4x4.CreateTranslation(1.5f, .15f, -4), Vector4.One)
        ]));
        scene.Batches.Add(new(Metal, [new(Matrix4x4.CreateScale(1) * Matrix4x4.CreateRotationY(.6f) * Matrix4x4.CreateTranslation(1.2f, .5f, -1), Vector4.One)]));
        if (on.Contains("cascades"))
            scene.SunShadows = new SunShadows { Cascades = 2, Distance = 20, Resolution = 1024, ContactLength = .2f, ReuseTiles = true };
        if (on.Contains("localLights"))
            scene.LocalLights =
            [
                LocalLight.Point(new(-.5f, 1.6f, .5f), new(6, 3, 1), 5, true),
                LocalLight.Spot(new(2, 3, 0), new(10, 10, 14), 7, Vector3.Normalize(new Vector3(-.3f, -1, -.4f)), .3f, .6f, true)
            ];
        if (on.Contains("occlusion")) scene.AmbientOcclusion = new AmbientOcclusion(.5f, 1);
        if (on.Contains("reflections")) scene.Reflections = new ScreenReflections(1, 20);
        if (on.Contains("temporal")) scene.Temporal = new TemporalAntialiasing(.85f);
        if (on.Contains("bloom"))
        {
            scene.HdrExposure = 0;
            scene.Bloom = new Bloom(1, .8f, .7f, .5f);
        }
        if (on.Contains("grading"))
        {
            scene.AutoExposure = new AutoExposure(-4, 4, 3, 1);
            scene.Grading = new ColorGrading(.1f, 0, 1.1f, 1.05f);
        }
        if (on.Contains("depthOfField")) scene.DepthOfField = new DepthOfField(5, 2, .01f);
        if (on.Contains("motionBlur")) scene.MotionBlur = new MotionBlur(.5f);
        if (on.Contains("atmosphere"))
            scene.Atmosphere = new Atmosphere
            {
                Density = .02f, Falloff = 0, Albedo = new(.9f, .9f, .9f), Anisotropy = .4f, SunIntensity = 1,
                Ambient = new(.02f, .02f, .025f), Distance = 30,
                Clouds = new CloudLayer { Coverage = .5f, Base = 30, Thickness = 15, Density = .05f, FeatureSize = 3, Wind = new(3, 1), Shadow = 1 }
            };
        if (on.Contains("weather")) scene.Weather = new Weather { Rain = .6f, Wetness = .8f, Puddles = .5f, Wind = new(2, 0) };
        if (on.Contains("surface"))
        {
            _surface ??= SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(_fixture.Surface)));
            var copper = _surface.CreateMaterial(new PbrMaterial(new(.8f, .45f, .3f, 1), 1, .35f)).With("patina", new Vector4(.8f, 0, 0, 0));
            scene.Batches.Add(new(new Mesh(Box(Vector4.One), BoxIndices()) { Shading = copper },
                [new(Matrix4x4.CreateScale(1.1f) * Matrix4x4.CreateTranslation(-.3f, .55f, .4f), Vector4.One)]));
        }
        return scene;
    }

    private static void CheckLayers(GpuHost host, int step)
    {
        if (_fixture.Effects[step] == "surface" && !host.MovingSunDepth)
            throw new InvalidOperationException("Expected the prepared surface and fog to sample both sun layers.");
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Setup(string json) => _fixture = JsonSerializer.Deserialize(json, ProbeJson.Default.Fixture)!;

    // Find the pipelines of every step, then build them. Both return how many are left.
    [JSExport]
    public static int Prepare()
    {
        for (int step = 0; step < _fixture.Effects.Length; step++) Renderer.Host.Prepare(Build(step, 0));
        return Renderer.Host.PendingPipelines;
    }

    [JSExport]
    public static int BuildPrepared() => Renderer.Host.BuildPrepared();

    [JSExport]
    public static int Steps() => _fixture.Effects.Length;

    [JSExport]
    public static void Render(int step, int frame)
    {
        Renderer.Render(Build(step, frame));
        CheckLayers(Renderer.Host, step);
    }

    [JSExport]
    public static void Reset() => Renderer.ResetHistory();

    [JSExport]
    public static string Effects() => string.Join(",", Renderer.Host.ActiveEffects);

    // The renderer's counters: in the browser they come from the page's cache in gpu.js.
    [JSExport]
    public static string Stats()
    {
        var p = Renderer.Host.Pipelines;
        return JsonSerializer.Serialize(new Totals(p.Compiled, p.Hits, p.CompileMs, p.Entries, p.ModulesReused, p.ModulesCompiled, p.Error), ProbeJson.Default.Totals);
    }
#else
    // Arguments: width, height, the cache folder or "off", and the sessions an unused entry survives. Prints one
    // line when the host opens, one per step and the totals. Each step draws its first frame timed, then a second
    // frame saved as <step>.png. Further arguments: "prepare" prepares every step first and "compact" packs the vertices.
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        Environment.SetEnvironmentVariable("MANTIS_PIPELINE_CACHE", args[2]);
        Environment.SetEnvironmentVariable("MANTIS_PIPELINE_CACHE_KEEP", args.Length > 3 ? args[3] : null);
        _fixture = JsonSerializer.Deserialize(Console.In.ReadToEnd(), ProbeJson.Default.Fixture)!;
        long open = Stopwatch.GetTimestamp();
        using var host = new NativeHost(width, height, true, "Pipeline cache", "auto");
        var p = host.Pipelines;
        Console.WriteLine(JsonSerializer.Serialize(new Opened(Stopwatch.GetElapsedTime(open).TotalMilliseconds, p.Enabled,
            p.Loaded, p.Pruned, p.Warmed, p.WarmMs, p.Invalidated, p.Directory), ProbeJson.Default.Opened));
        host.CompactGeometry = args.Contains("compact");
        if (args.Contains("prepare"))
        {
            // Only the same build of a game may leave out looks, and only after a run that prepared all of them.
            bool known = host.KnowsLooks("fixture");
            if (known != p.Warmed > 0) throw new InvalidOperationException($"The looks are {(known ? "" : "not ")}known with {p.Warmed} pipelines from the cache.");
            for (int step = 0; step < _fixture.Effects.Length; step++)
            {
                host.Prepare(Build(step, 0));
                // A plain look must take the richer programs of a later one, because the cache never got its own.
                if (known && host.UnknownPipelines > 0) throw new InvalidOperationException($"Known look {step} has {host.UnknownPipelines} new pipelines.");
            }
            if (known && host.PendingPipelines > 0) throw new InvalidOperationException("Known looks need pipelines.");
            if (host.BuildPrepared(wait: true) != 0) throw new InvalidOperationException("Pipelines are left to build.");
            host.RememberLooks("fixture");
            if (host.KnowsLooks("another build")) throw new InvalidOperationException("The looks of another build are known.");
        }
        for (int step = 0; step < _fixture.Effects.Length; step++)
        {
            var before = host.Pipelines;
            int built = host.BuiltPipelines.Count;
            long start = Stopwatch.GetTimestamp();
            host.Draw(Build(step, 0));
            double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            var after = host.Pipelines;
            CheckLayers(host, step);
            host.Draw(Build(step, 1), $"{step}.png");
            Console.WriteLine(JsonSerializer.Serialize(new Step(_fixture.Effects[step], ms, after.Compiled - before.Compiled,
                after.Hits - before.Hits, after.CompileMs - before.CompileMs, [.. host.ActiveEffects],
                [.. host.BuiltPipelines.Skip(built).Select(b => b.Name)]), ProbeJson.Default.Step));
        }
        p = host.Pipelines;
        Console.WriteLine(JsonSerializer.Serialize(new Totals(p.Compiled, p.Hits, p.CompileMs, p.Entries, p.ModulesReused, p.ModulesCompiled, p.Error),
            ProbeJson.Default.Totals));
    }
#endif
}
