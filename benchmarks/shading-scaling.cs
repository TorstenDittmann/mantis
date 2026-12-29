// Time indirect shading and temporal AA separately along the same camera path.
// Copy this file into both checkouts. An older engine skips the reactive row.
// dotnet run -c Release benchmarks/shading-scaling.cs -- [width height frames]
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Mantis.Native;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var (width, height, frames) = args switch
{
    [] => (1920, 1080, 150),
    [var w, var h, var n] => (int.Parse(w), int.Parse(h), int.Parse(n)),
    _ => throw new ArgumentException("Expected width height frames")
};
if (width < 1 || height < 1 || frames < 1) throw new ArgumentOutOfRangeException(nameof(args));
using var host = new NativeHost(width, height, true, "Shading", "review") { ProfileFrames = true };
var sky = new EnvironmentLighting(EnvironmentMap.Bake(2, 1, [new(.7f, .5f, .3f), new(.2f, .4f, .8f)], 8, 32));
var scene = new Scene { Environment = sky, HdrExposure = 0 };
var stone = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
{
    Material = new PbrMaterial(new(.75f, .72f, .67f, 1), .2f, .18f)
};
var blocks = new List<Instance>();
void Block(Vector3 center, Vector3 size) =>
    blocks.Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center), Vector4.One));
Block(new(0, -.1f, 0), new(14, .2f, 14));
Block(new(0, 2, -6), new(14, 4, .2f));
for (int x = -3; x <= 3; x++)
    for (int z = -2; z <= 2; z++)
        Block(new(2 * x, .8f, 2 * z), new(.82f, 1.6f, .82f));
scene.Batches.Add(new(stone, [.. blocks]));
// Both grids span the camera route. The first has only open probes, the second also
// exercises the visibility test for probes inside walls. No surface has a lightmap.
BakedLight Bake(float offset)
{
    var (light, report) = LightBaker.Bake(new LightBake("hall")
    {
        Environment = sky, ProbeVolume = new(new(-6 + offset, .3f, -6 + offset), new(6 + offset, 3.3f, 6 + offset)),
        ProbeSpacing = 1, Bounces = 1, Samples = 16
    }.Add(scene.Batches, lightmap: false));
    if ((offset == 0) != (report.InvalidProbes > 0)) throw new InvalidOperationException("Unexpected probe coverage");
    return light;
}
var open = Bake(.5f);
var blocked = Bake(0);
// Keep the benchmark source compatible with the parent revision.
var reactive = typeof(TemporalAntialiasing).GetProperty("Reactive");
object settings = new TemporalAntialiasing();
reactive?.SetValue(settings, true);
var projection = Matrix4x4.CreatePerspectiveFieldOfView(1, (float)width / height, .1f, 60);
Console.WriteLine($"{host.Driver}, {width}x{height}, {frames} frames, {NativeHost.RendererModules()["graphics"]}");
Console.WriteLine("mode,stage,stage_ms,submission_ms,frame_ms,p95_ms,target_bytes,gpu_samples");
foreach (var mode in new[] { "base", "open", "blocked", "reflections", "half-ao", "temporal", "reactive" })
{
    if (mode == "reactive" && reactive == null) continue;
    scene.CameraShot++;
    scene.BakedLight = mode switch { "open" => open, "blocked" => blocked, _ => null };
    scene.Reflections = mode == "reflections" ? new ScreenReflections(Steps: 32) : null;
    scene.AmbientOcclusion = mode == "half-ao" ? new AmbientOcclusion(Samples: 12) { HalfResolution = true } : null;
    scene.Temporal = mode switch { "temporal" => new TemporalAntialiasing(), "reactive" => (TemporalAntialiasing)settings, _ => null };
    var stage = scene.Temporal != null ? FrameStage.PostProcess : mode == "half-ao" ? FrameStage.Occlusion : FrameStage.Opaque;
    var timings = new List<double>(frames);
    long? last = null;
    double[] submission = new double[frames], wall = new double[frames];
    for (int i = -20; i < frames; i++)
    {
        var eye = new Vector3(.9f + .15f * MathF.Sin(i * .05f), 1.8f, 5.8f);
        scene.ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, .6f, -2), Vector3.UnitY) * projection;
        scene.Lighting = new Lighting(Matrix4x4.Identity, new(eye, 0), new(0, 0, 0, 1), default, default);
        long start = Stopwatch.GetTimestamp();
        host.Draw(scene);
        if (i == -20)
        {
            var watch = Stopwatch.StartNew();
            while (host.GpuTimingStatus == "calibrating" && watch.Elapsed.TotalSeconds < 8) host.Draw(scene);
        }
        if (i < 0)
        {
            last = host.GpuSourceFrame;
            continue;
        }
        wall[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        submission[i] = host.LastTimings.SubmissionMs;
        if (host.GpuSourceFrame != last && host.GpuStageMs(stage) is { } ms) timings.Add(ms);
        last = host.GpuSourceFrame;
    }
    Array.Sort(wall);
    Array.Sort(submission);
    timings.Sort();
    string gpu = timings.Count == 0 ? "unavailable" : timings[timings.Count / 2].ToString("F4");
    Console.WriteLine($"{mode},{stage},{gpu},{submission[frames / 2]:F4},{wall[frames / 2]:F4},{wall[(int)Math.Ceiling(.95 * frames) - 1]:F4},{host.TargetBytes},{timings.Count}");
}
