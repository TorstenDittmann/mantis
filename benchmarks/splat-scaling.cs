// DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/splat-scaling.cs -- [--edges] [capture-directory]
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Mantis.Native;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
const int width = 1920, height = 1080;
using var host = new NativeHost(width, height, true, "Splat scaling", "standard") { ProfileFrames = true };
Console.WriteLine(host.Driver);
// Bind once so the timed loop calls the same internal selector as the renderer without reflection overhead.
var type = typeof(SplatCloud).Assembly.GetType("Mantis.Rendering.SplatSelection", true)!;
var selector = Activator.CreateInstance(type)!;
var update = type.GetMethod("Update")!.CreateDelegate<Action<Scene, Vector3, int, int, int>>(selector);
var projection = Matrix4x4.CreatePerspectiveFieldOfView(1, (float)width / height, .1f, 80);
var random = new Random(123);
var cloud = Make(65536);
bool edges = args.Length != 0 && args[0] == "--edges";
if (edges) args = args[1..];
Console.WriteLine("case,drawn,error,selection_us,gpu_splats_ms,draw_ms,p95_ms");
var cases = edges ? new[] {
    ("one", Make(1), 1, 65536), ("single", Make(1024), 1, 65536), ("partial", Make(15361), 1, 65536),
    ("limit", Make(16384), 1, 65536), ("over", Make(16385), 1, 65536), ("back", Make(8192), 1, 65536) }
    : new[] {
    ("tail", Make(519), 1, 65536), ("small", cloud, 1, 65536), ("medium", cloud, 4, 262144),
    ("large", cloud, 16, 1048576), ("budget", cloud, 16, 262144), ("tight", cloud, 32, 65536) };
foreach (var (name, source, copies, budget) in cases)
{
    var scene = new Scene { Lighting = new Lighting(Matrix4x4.Identity, default, new(0, 0, 1, 1), default, default), SplatPixelError = 0, SplatBudget = budget, ViewProjection = projection };
    for (int i = 0; i < copies; i++)
        scene.Splats.Add(new(source, Matrix4x4.CreateTranslation(0, 0, -5 - .21f * i)));
    Vector3 Move(int i)
    {
        var eye = new Vector3(.25f * MathF.Sin(.1f * i), 0, 0);
        scene.ViewProjection = Matrix4x4.CreateTranslation(-eye) * projection;
        return eye;
    }
    var watch = Stopwatch.StartNew();
    do host.Draw(scene);
    while (host.GpuTimingStatus == "calibrating" && watch.Elapsed.TotalSeconds < 8);
    if (host.GpuTimingStatus != "timestamps") throw new Exception(host.GpuTimingStatus);
    const int n = 101;
    double[] cpu = new double[n], gpu = new double[n], wall = new double[n];
    for (int i = -30; i < n; i++)
    {
        var eye = Move(i);
        long start = Stopwatch.GetTimestamp();
        for (int j = 0; j < 16; j++) update(scene, eye, width, height, 16384);
        if (i >= 0) cpu[i] = Stopwatch.GetElapsedTime(start).TotalMicroseconds / 16;
    }
    for (int i = -30; i < n; i++)
    {
        Move(i);
        long start = Stopwatch.GetTimestamp();
        host.Draw(scene);
        if (i < 0) continue;
        wall[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        gpu[i] = host.GpuStageMs(FrameStage.Splats) ?? throw new Exception("No timestamp");
    }
    foreach (var set in new[] { cpu, gpu, wall }) Array.Sort(set);
    if (edges && host.SplatsDrawn != source.Count) throw new Exception("Unexpected culling or coarsening");
    Console.WriteLine($"{name},{host.SplatsDrawn},{host.SplatPixelError},{cpu[50]:F3},{gpu[50]:F5},{wall[50]:F5},{wall[95]:F5}");
    if (args.Length == 0) continue;
    Directory.CreateDirectory(args[0]);
    for (int i = 0; i < 3; i++)
    {
        Move(13 * i);
        host.Draw(scene, Path.Combine(args[0], $"{name}-{i}.png"));
    }
}

SplatCloud Make(int count)
{
    Vector3 Next() => new(random.NextSingle(), random.NextSingle(), random.NextSingle());
    return SplatCloud.Build(new([.. Enumerable.Range(0, count).Select(_ => (Next() - new Vector3(.5f)) * new Vector3(7, 4, 1))],
        [.. Enumerable.Repeat(Quaternion.Identity, count)], [.. Enumerable.Repeat(new Vector3(.006f), count)],
        [.. Enumerable.Repeat(.65f, count)], [.. Enumerable.Range(0, count).Select(_ => Next())]));
}
