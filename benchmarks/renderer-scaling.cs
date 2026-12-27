// GPU timestamps, CPU upload recording and synchronous offscreen draws, all in milliseconds.
// dotnet run -c Release benchmarks/renderer-scaling.cs [-- [--edits] <capture-directory>]
// --edits isolates the edit boundaries at 320x180. --cpu runs just their bounds and range trials.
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
bool cpu = args.Contains("--cpu"), editsOnly = cpu || args.Contains("--edits");
string? captures = args.FirstOrDefault(a => !a.StartsWith("--"));
using var host = cpu ? null : new NativeHost(editsOnly ? 320 : 1920, editsOnly ? 180 : 1080, true, "Scaling", "standard") { ProfileFrames = true };
Console.WriteLine(host?.Driver ?? "CPU only");
Console.WriteLine("20 warmups, 101 bounds samples, 61 synchronous draws. Selection uses one revision interval, staging uses the destination buffer.");
Console.WriteLine("case,instances,edits,bounds_us,blocks,ranges,selected_bytes" +
    (cpu ? "" : ",copies,instance_bytes,upload_ms,draw_ms,p95_ms,p99_ms,gpu_color_ms,gpu_post_ms,triangles"));
var mesh = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new(Vector4.One, 0, .8f) };
foreach (int side in editsOnly ? new[] { 512 } : new[] { 128, 512 })
{
    // Contiguous 8x8 patches, as in visibility-physics. A moving camera sees a subset of the town.
    var grid = new Instance[side * side];
    for (int i = 0; i < grid.Length; i++)
    {
        int x = i / 64 % (side / 8) * 8 + i % 8, y = i / 64 / (side / 8) * 8 + i / 8 % 8;
        grid[i] = new(Matrix4x4.CreateScale(.8f) * Matrix4x4.CreateTranslation(x - side / 2, y - side / 2, -100), Vector4.One);
    }
    if (side == 512)
    {
        foreach (var (edits, stride) in new[] { (128, 254), (129, 254), (512, 1), (513, 1), (grid.Length, 1) })
        {
            var instances = new DynamicInstances(grid);
            var batch = instances.Bind(mesh, RenderPass.Color);
            void Edit(int frame)
            {
                for (int i = 0; i < edits; i++)
                {
                    int at = i * stride;
                    var value = instances[at];
                    var pose = value.Model;
                    pose.M41 += .1f;
                    instances[at] = value with { Model = pose };
                }
            }

            string metrics = Bounds(instances, batch, Edit);
            string name = $"stride-{stride}";
            if (cpu)
            {
                Console.WriteLine($"{name},{grid.Length},{edits},{metrics}");
                continue;
            }
            // Start the draw trial from the original poses and look at the edited corner.
            instances = new DynamicInstances(grid);
            var scene = World();
            scene.Temporal = new TemporalAntialiasing();
            scene.ViewProjection = Matrix4x4.CreateTranslation(244, 250, 84)
                * Matrix4x4.CreatePerspectiveFieldOfView(1, 16f / 9, .1f, 300);
            scene.Batches.Add(instances.Bind(mesh, RenderPass.Color));
            Measure(name, scene, Edit, grid.Length, edits, metrics);
        }
    }
    if (editsOnly) continue;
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

        Measure(taa ? "taa" : "plain", scene, Move, grid.Length, edits, Bounds(instances, batch, Move));
    }
}

if (editsOnly) return;
foreach (var (width, height) in new[] { (1920, 1080), (3840, 2160), (5120, 2880), (1919, 1079) })
{
    host!.Resize(width, height);
    var scene = World();
    scene.ViewProjection = Matrix4x4.CreatePerspectiveFieldOfView(1, (float)width / height, .1f, 100);
    scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateTranslation(0, 0, -2), Vector4.One)]) { Passes = RenderPass.Color });
    void Light(int i) => scene.Lighting = new Lighting(Matrix4x4.Identity, new(0, 0, 0, i / 60f),
        new(0, 0, 1, 1 + .5f * MathF.Sin(i * .1f)), default, default);
    Measure($"fixed-{width}", scene, Light);
    scene.AutoExposure = new AutoExposure();
    Measure($"meter-{width}", scene, Light);
}

static string Bounds(DynamicInstances instances, Batch batch, Action<int> change)
{
    Span<InstanceRange> ranges = stackalloc InstanceRange[128];
    double[] bounds = new double[101];
    int blocks = 0, runs = 0, selected = 0;
    for (int i = -20; i < bounds.Length; i++)
    {
        ulong revision = instances.Revision;
        change(i + 20);
        long start = Stopwatch.GetTimestamp();
        var measured = InstanceBlocks.Of(batch);
        if (i >= 0) bounds[i] = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        blocks = measured.MeasuredBlocks;
        runs = instances.ChangesSince(revision, ranges);
        selected = 0;
        foreach (var range in ranges[..runs]) selected += range.Count;
    }
    Array.Sort(bounds);
    return $"{bounds[50]:F3},{blocks},{runs},{selected * Marshal.SizeOf<Instance>()}";
}

static Scene World() => new()
{
    ClearColor = new(.24f, .15f, .08f, 1), HdrExposure = 0,
    Lighting = new Lighting(Matrix4x4.Identity, default, new(0, 0, 1, 1), default, default)
};

void Measure(string name, Scene scene, Action<int> change, int count = 0, int edits = 0, string metrics = ",,,")
{
    if (host == null) throw new InvalidOperationException();
    // Timestamp queries report a few frames late and need about a second of calibration.
    long start = Stopwatch.GetTimestamp();
    do host.Draw(scene);
    while (host.GpuTimingStatus == "calibrating" && Stopwatch.GetElapsedTime(start).TotalSeconds < 5);
    if (!editsOnly && host.GpuTimingStatus != "timestamps") throw new Exception(host.GpuTimingStatus);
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
    Console.WriteLine($"{name},{count},{edits},{metrics},{host.InstanceUploadCopies},{host.InstanceUploadBytes},{upload[30]:F5},{wall[30]:F4},{wall[57]:F4},{wall[60]:F4},{color[30]:F5},{post[30]:F5},{host.Triangles}");
    if (captures != null)
    {
        Directory.CreateDirectory(captures);
        var path = Path.Combine(captures, $"{name}-{count}-{edits}");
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
