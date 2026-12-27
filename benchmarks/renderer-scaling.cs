// GPU timestamps, CPU upload recording and synchronous offscreen draws, all in milliseconds.
// dotnet run -c Release benchmarks/renderer-scaling.cs [-- <capture-directory>]
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Mantis.Native;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
using var host = new NativeHost(1920, 1080, true, "Scaling", "standard") { ProfileFrames = true };
Console.WriteLine(host.Driver);
Console.WriteLine("Median of 61 draws. Bounds is a separate CPU trial in microseconds.");
Console.WriteLine("case,instances,edits,bounds_us,instance_bytes,upload_ms,draw_ms,p95_ms,gpu_color_ms,gpu_post_ms,triangles");
var mesh = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new(Vector4.One, 0, .8f) };
foreach (int side in new[] { 128, 512 })
{
    // Contiguous 8x8 patches, as in visibility-physics. A moving camera sees a subset of the town.
    var grid = new Instance[side * side];
    for (int i = 0; i < grid.Length; i++)
    {
        int x = i / 64 % (side / 8) * 8 + i % 8, y = i / 64 / (side / 8) * 8 + i / 8 % 8;
        grid[i] = new(Matrix4x4.CreateScale(.8f) * Matrix4x4.CreateTranslation(x - side / 2, y - side / 2, -100), Vector4.One);
    }
    foreach (var (edits, taa) in new[] { (1, true), (16, true), (16, false), (1024, true) })
    {
        var instances = new DynamicInstances(grid);
        var batch = instances.Bind(mesh, RenderPass.Color);
        var scene = World();
        if (taa) scene.Temporal = new TemporalAntialiasing();
        scene.Batches.Add(batch);
        void Move(int frame)
        {
            // Alternate sets so a two-frame buffer must replay *both* edits.
            for (int i = 0; i < edits; i++)
            {
                int at = (grid.Length / 2 + side * 4 + (2 * i + (frame & 1)) * 127) % grid.Length;
                var pose = grid[at].Model;
                pose.M41 += .3f * MathF.Sin(.13f * frame);
                instances[at] = new(pose, Vector4.One);
            }
            scene.ViewProjection = Matrix4x4.CreateTranslation(MathF.Sin(frame * .03f), 0, 0)
                * Matrix4x4.CreatePerspectiveFieldOfView(1, 16f / 9, .1f, 300);
        }

        double[] bounds = new double[101];
        for (int i = 0; i < bounds.Length; i++)
        {
            Move(i);
            long start = Stopwatch.GetTimestamp();
            InstanceBlocks.Of(batch);
            bounds[i] = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        }
        Array.Sort(bounds);
        Measure(taa ? "taa" : "plain", scene, Move, grid.Length, edits, bounds[50]);
    }
}

foreach (var (width, height) in new[] { (1920, 1080), (3840, 2160), (5120, 2880), (1919, 1079) })
{
    host.Resize(width, height);
    var scene = World();
    scene.ViewProjection = Matrix4x4.CreatePerspectiveFieldOfView(1, (float)width / height, .1f, 100);
    scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateTranslation(0, 0, -2), Vector4.One)]) { Passes = RenderPass.Color });
    void Light(int i) => scene.Lighting = new Lighting(Matrix4x4.Identity, new(0, 0, 0, i / 60f),
        new(0, 0, 1, 1 + .5f * MathF.Sin(i * .1f)), default, default);
    Measure($"fixed-{width}", scene, Light);
    scene.AutoExposure = new AutoExposure();
    Measure($"meter-{width}", scene, Light);
}

static Scene World() => new()
{
    ClearColor = new(.24f, .15f, .08f, 1), HdrExposure = 0,
    Lighting = new Lighting(Matrix4x4.Identity, default, new(0, 0, 1, 1), default, default)
};

void Measure(string name, Scene scene, Action<int> change, int count = 0, int edits = 0, double bounds = 0)
{
    // Timestamp queries report a few frames late and need about a second of calibration.
    long start = Stopwatch.GetTimestamp();
    do host.Draw(scene);
    while (host.GpuTimingStatus == "calibrating" && Stopwatch.GetElapsedTime(start).TotalSeconds < 5);
    if (host.GpuTimingStatus != "timestamps") throw new Exception(host.GpuTimingStatus);
    host.ResetHistory();
    const int n = 61;
    double[] wall = new double[n], upload = new double[n], color = new double[n], post = new double[n];
    for (int i = -20; i < n; i++)
    {
        change(i + 20);
        long before = Stopwatch.GetTimestamp();
        host.Draw(scene);
        if (i < 0) continue;
        wall[i] = Stopwatch.GetElapsedTime(before).TotalMilliseconds;
        upload[i] = host.LastTimings.UploadMs;
        color[i] = host.GpuStageMs(FrameStage.Opaque) ?? double.NaN;
        post[i] = host.GpuStageMs(FrameStage.PostProcess) ?? double.NaN;
    }
    if (scene.Temporal.HasValue && host.TemporalFrame == 0 || scene.AutoExposure.HasValue && !host.ActiveEffects.Contains("autoExposure"))
        throw new Exception($"Inactive effect in {name}.");
    foreach (var samples in new[] { wall, upload, color, post }) Array.Sort(samples);
    Console.WriteLine($"{name},{count},{edits},{bounds:F3},{host.InstanceUploadBytes},{upload[30]:F5},{wall[30]:F4},{wall[57]:F4},{color[30]:F5},{post[30]:F5},{host.Triangles}");
    if (args.Length > 0)
    {
        Directory.CreateDirectory(args[0]);
        var path = Path.Combine(args[0], $"{name}-{count}-{edits}");
        change(n + 20);
        host.CaptureMotion = scene.Temporal.HasValue;
        host.Draw(scene, path + ".png");
        if (host.CaptureMotion)
        {
            var motion = host.MotionVectors ?? throw new Exception("Missing motion vectors.");
            File.WriteAllText(path + ".motion.sha256", Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(motion.AsSpan()))));
            host.CaptureMotion = false;
        }
    }
}
