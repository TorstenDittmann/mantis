// dotnet run -c Release benchmarks/resident-scaling.cs -- [capture-directory]
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Mantis.Native;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
using var host = new NativeHost(640,360,true,"Resident scaling","review") { ProfileFrames = true };
Console.WriteLine(host.Driver);
Console.WriteLine("scene,pages,instances,compute_ms,draw_ms,p95_ms,visible,indirect");
var projection = Matrix4x4.CreatePerspectiveFieldOfView(1,16/9f,.1f,100);
foreach (var (name, pages, size) in new (string, int, int)[] {
    ("tiny",1,17), ("crowd",128,64), ("tail",32,961), ("limit",32,1024),
    ("over",32,1025), ("mixed",32,2048), ("large",4,32768), ("back",16,129) })
{
    var world = new ResidentScene();
    var scene = new Scene();
    for (int p = 0; p < pages; p++)
    {
        var instances = new Instance[name == "mixed" && p % 2 == 0 ? 64 : size];
        for (int i = 0; i < instances.Length; i++)
        {
            float x = ((i * 31 + p * 17) % 311 - 155) * .065f;
            var position = new Vector3(x, ((i + 3*p) % 23 - 11) * .14f, -2 - ((i * 17 + p * 3) % 40) * .25f);
            instances[i] = new(Matrix4x4.CreateScale(.045f) * Matrix4x4.CreateTranslation(position),
                new((p % 7 + 1)/8f,(i % 17 + 1)/18f, .8f, 1));
        }
        world.Add(new Batch(Geometry.Cube, instances) { Passes = RenderPass.Color, Id = $"page{p}" });
    }
    world.AppendTo(scene);
    void Move(int i) => scene.ViewProjection = Matrix4x4.CreateTranslation(.45f*MathF.Sin(.13f*i),0,0) * projection;
    Move(0);
    var watch = Stopwatch.StartNew();
    do host.Draw(scene); while (host.GpuTimingStatus == "calibrating" && watch.Elapsed.TotalSeconds < 8);
    if (host.GpuTimingStatus != "timestamps") throw new Exception(host.GpuTimingStatus);
    double[] gpu = new double[101], wall = new double[101];
    for (int frame = -30; frame < 101; frame++)
    {
        Move(frame);
        long start = Stopwatch.GetTimestamp();
        host.Draw(scene);
        if (frame < 0) continue;
        wall[frame] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        gpu[frame] = host.GpuStageMs(FrameStage.Compute) ?? throw new Exception("No compute timestamp");
    }
    Array.Sort(gpu);
    Array.Sort(wall);
    host.CaptureResidentCounts = true;
    Move(11);
    host.Draw(scene);
    if (host.IndirectDrawCalls != pages || host.ResidentVisible is not > 0 || host.ResidentVisible >= host.ResidentCandidates)
        throw new Exception($"Unexpected culling for {name} with {host.IndirectDrawCalls} draws, {host.ResidentVisible} of {host.ResidentCandidates}");
    Console.WriteLine($"{name},{pages},{host.ResidentCandidates},{gpu[50]:F6},{wall[50]:F6},{wall[95]:F6},{host.ResidentVisible},{host.IndirectDrawCalls}");
    if (args.Length > 0)
    {
        Directory.CreateDirectory(args[0]);
        for (int sample = 0; sample < 3; sample++)
        {
            Move(sample * 14);
            host.Draw(scene, Path.Combine(args[0],$"{name}-{sample}.png"));
        }
    }
    host.CaptureResidentCounts = false;
}
