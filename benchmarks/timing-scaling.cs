// DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/timing-scaling.cs -- [gpu]
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Linq.Expressions;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using Mantis.Gpu;
using Mantis.Native;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine("case,scale,median_us,p95_us,thread_bytes,result");
if (args.Contains("gpu"))
{
    using var host = new NativeHost(320, 180, true, "Timing", "standard") { ProfileFrames = true };
    host.Trace.Detailed = true;
    var scene = new Scene { PostTint = new Vector3(.9f) };
    scene.Batches.Add(new(Geometry.Cube, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
    var timeout = Stopwatch.StartNew();
    do host.Draw(scene);
    while (host.GpuTimingStatus == "calibrating" && timeout.Elapsed.TotalSeconds < 10);
    if (host.GpuTimingStatus != "timestamps") throw new Exception(host.GpuTimingStatus);
    for (int i = 0; i < 280; i++) host.Draw(scene);
    using var trace = JsonDocument.Parse(host.TraceJson());
    if (trace.RootElement.GetProperty("gpuMs").GetDouble() <= 0) throw new Exception("Missing delayed timestamps");
    using var profile = JsonDocument.Parse(host.ProfileJson());
    var root = profile.RootElement;
    if (root.GetProperty("gpuStatus").GetString() != "timestamps") throw new Exception("No GPU timing");
    foreach (var name in new[] { "opaque", "postProcess", "compute" })
        if (root.GetProperty("gpuStages").GetProperty(name).GetDouble() < 0) throw new Exception(name);
    Measure("profile", 1, 32, () => host.ProfileJson().Length);
    Measure("profiled-draw", 1, 4, () => { host.Draw(scene); return host.DrawCalls; });
    // Reread the ranking after compiling another pipeline and after a second frame with no additions.
    int before = host.BuiltPipelines.Count;
    scene.Batches.Add(new(Geometry.Cube, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Transparent });
    for (int i = 0; i < 2; i++)
    {
        host.Draw(scene);
        using var updated = JsonDocument.Parse(host.ProfileJson());
        var slowest = updated.RootElement.GetProperty("pipelines").GetProperty("slowest");
        var actual = slowest.EnumerateArray().Select(p => (p.GetProperty("name").GetString(), p.GetProperty("ms").GetDouble()));
        var expected = host.BuiltPipelines.Where(p => !p.Prepared).OrderByDescending(p => p.Ms).Take(8)
            .Select(p => ((string?)p.Name, Math.Round(p.Ms, 3)));
        if (host.BuiltPipelines.Count <= before || !actual.SequenceEqual(expected)) throw new Exception("Pipeline ranking");
    }
    return;
}

// Bind once so the measured calls use the engine implementation without reflection in the loop.
const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
var timingType = typeof(Api).GetNestedType("Timing", BindingFlags.NonPublic)!;
var calibrate = typeof(Api).GetMethod("Calibrate", Static)!;
var tick = timingType.GetField("TickNanoseconds")!;
foreach (int rate in new[] { 60, 240, 1000 })
{
    object timing = Activator.CreateInstance(timingType)!;
    var sample = calibrate.CreateDelegate<Action<long, ulong>>(timing);
    long cpu = 0, step = Stopwatch.Frequency / rate;
    ulong gpu = 0;
    int Add()
    {
        sample(cpu += step, gpu += 1_000_000);
        return rate;
    }
    for (int i = 0; i < 4 * rate; i++) Add();
    Measure("calibrate", rate, 256, () => Add());
    if (Math.Abs((double)tick.GetValue(timing)! - step * 1e3 / Stopwatch.Frequency) > 1e-9)
        throw new Exception("Calibration drift");
}

// Failed callbacks and empty polls take the same ordering path as ready frames but need no device.
var collect = typeof(Api).GetMethod("Collect", Static)!;
object owner = Activator.CreateInstance(timingType)!;
var frames = (Array)timingType.GetField("Frames")!.GetValue(owner)!;
var frameType = frames.GetType().GetElementType()!;
var state = frameType.GetField("State")!;
int failed = (int)frameType.GetField("Failed")!.GetRawConstantValue()!;
for (int i = 0; i < frames.Length; i++)
{
    object frame = Activator.CreateInstance(frameType)!;
    frameType.GetField("SubmittedAt")!.SetValue(frame, (long)(frames.Length - i));
    frames.SetValue(frame, i);
}
foreach (int count in new[] { 0, 1, frames.Length })
{
    List<Expression> calls = [];
    for (int i = 0; i < count; i++)
        calls.Add(Expression.Assign(Expression.Field(Expression.Constant(frames.GetValue(i)), state), Expression.Constant(failed)));
    calls.Add(Expression.Call(collect, Expression.Default(collect.GetParameters()[0].ParameterType), Expression.Constant(owner)));
    calls.Add(Expression.Constant(count));
    var poll = Expression.Lambda<Func<int>>(Expression.Block(calls)).Compile();
    Measure("poll", count, 1024, () => poll());
    foreach (var frame in frames) if ((int)state.GetValue(frame)! != 0) throw new Exception("Frame not released");
}

var cube = Geometry.Cube;
foreach (int count in new[] { 16, 2048 })
foreach (var kind in new[] { "plain", "shared-pbr", "distinct-pbr", "packed-pbr" })
{
    var scene = new Scene { Lighting = new Lighting(Matrix4x4.Identity, default, new(0, 0, 1, 1), default, default) };
    scene.Texture = new(4, 4, new byte[64]);
    Mesh Pbr() => new(cube.Vertices, cube.Indices)
    {
        Material = new PbrMaterial(Vector4.One, .2f, .6f, Region: kind == "packed-pbr" ? new(0, 0, .5f, 1) : null)
    };
    var shared = kind == "plain" ? cube : Pbr();
    for (int i = 0; i < count; i++)
        scene.Batches.Add(new(kind == "distinct-pbr" ? Pbr() : shared, [new(Matrix4x4.Identity, Vector4.One)]));
    Measure(kind, count, 8192 / count, () => RenderGraph.ForScene(scene).PackedStages);
}

static void Measure(string operation, int scale, int batch, Func<long> run)
{
    double[] samples = new double[51];
    long result = 0;
    for (int i = 0; i < 8 * batch; i++) result = run();
    long allocated = GC.GetAllocatedBytesForCurrentThread();
    for (int sample = 0; sample < samples.Length; sample++)
    {
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < batch; i++) result = run();
        samples[sample] = Stopwatch.GetElapsedTime(start).TotalMicroseconds / batch;
    }
    long bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
    Array.Sort(samples);
    Console.WriteLine($"{operation},{scale},{samples[25]:F5},{samples[48]:F5},{(double)bytes / (batch * samples.Length):F1},{(operation == "profile" ? 0 : result)}");
}
