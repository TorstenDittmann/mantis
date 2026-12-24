// Play a small scene in a real window, stall it on purpose and check that the frame trace blames the right thing.
// Usage: dotnet run tests/frame-trace-smoke.cs. On Linux it runs itself under Xvfb with software Vulkan.
// CI input: Stall a window on purpose and check that the frame trace names the cause
#:project Support/Mantis.TestSupport.csproj
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Native;
using Mantis.Rendering;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    if (args is ["--play", var path])
    {
        Play(path);
        return Task.CompletedTask;
    }
    using var scratch = new RenderProbe.Scratch("mantis-frame-trace-");
    string trace = Path.Combine(scratch.Path, "trace.json");
    var environment = new Dictionary<string, string> { ["MANTIS_AUDIO_DRIVER"] = "dummy", ["MANTIS_MAX_FPS"] = "120" };
    string file = "xvfb-run";
    object[] run = ["-a", "-s", "-screen 0 1280x800x24", .. Repo.Self, "--play", trace];
    if (OperatingSystem.IsLinux())
    {
        environment["MANTIS_VIDEO_DRIVER"] = "x11";
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("VK_DRIVER_FILES")))
            environment["VK_DRIVER_FILES"] = Directory.EnumerateFiles("/usr/share/vulkan/icd.d", "lvp_icd*.json").First();
    }
    else (file, run) = ((string)Repo.Self[0], [.. Repo.Self.Skip(1), "--play", trace]);
    var result = Command.Run(file, run, environment: environment, timeout: TimeSpan.FromMinutes(3));
    Check.That(result.Code == 0, (result.Output, result.Error));

    var report = JsonNode.Parse(File.ReadAllText(trace))!;
    Console.WriteLine(report["frameMs"]!.ToJsonString());
    Check.Equal("mantis-frame-trace/1", (string)report["format"]!);
    Check.Equal(Script.Frames, (int)report["presented"]!);
    Check.Equal("estimated", (string)report["presentTiming"]!);
    Check.That(report["unsupported"]!["actualPresentMs"] is not null, report["unsupported"]);
    // One tick each frame, and the quad stands still from Script.Still on.
    Check.That((int)report["poses"]!["frames"]! == Script.Frames && (int)report["poses"]!["repeated"]! == Script.Frames - Script.Still, report["poses"]);
    Check.Equal(0, (int)report["poses"]!["cameraChanges"]!);
    var moments = report["slowest"]!.AsArray();
    JsonNode Moment(int frame) => moments.FirstOrDefault(m => (int)m!["frame"]! == frame)
        ?? throw new CheckFailed($"Frame {frame} is not among the slowest: {string.Join(", ", moments.Select(m => $"{m!["frame"]} {m["ms"]} ms {m["cause"]}"))}");
    foreach (var (frame, cause, part) in new[] { (Script.Think, "cpu", "simulation"), (Script.Load, "cpu", "scene"), (Script.Hang, "outside", "host") })
    {
        var moment = Moment(frame);
        Check.That((string)moment["cause"]! == cause && (string)moment["part"]! == part, moment);
        var frames = moment["frames"]!.AsArray();
        Check.That(frames.Count == 17 && (int)frames[8]!["frame"]! == frame && (int)frames[8]!["steps"]! == 1, moment);
        // Every moment of a frame belongs to one phase.
        double sum = frames[8]!["phaseMs"]!.AsObject().Sum(p => (double)p.Value!), ms = (double)moment["ms"]!;
        Check.That(Math.Abs(sum - ms) < .02, (sum, ms));
        Console.WriteLine($"Frame {frame}: {ms} ms, {cause}, {part}");
    }
    if ((string)report["gpuTiming"]! == "timestamps")
        Check.That(moments.SelectMany(m => m!["frames"]!.AsArray()).Any(f => f!["gpuMs"] is not null), "no GPU times");
    else Check.Equal("unsupported", (string)report["gpuTiming"]!);
    Check.That((double)report["overhead"]!["meanMs"]! < .5, report["overhead"]);
    Console.WriteLine($"Overhead {report["overhead"]!.ToJsonString()}, GPU {report["gpuTiming"]} {report["gpuMs"]} ms, refresh {report["refreshHz"]} Hz");
    return Task.CompletedTask;
});

static void Play(string path)
{
    using var host = new LoopHost(new LoopOptions
    {
        Title = "Frame trace", Width = 320, Height = 200, Quality = "review", Lockstep = true, Frames = Script.Frames, Trace = path
    });
    Vertex Corner(float x, float y) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, Vector2.Zero);
    var quad = new Mesh([Corner(-.5f, -.5f), Corner(.5f, -.5f), Corner(0, .5f)], [0, 1, 2]);
    var trace = host.Renderer.Trace;
    while (host.Running)
    {
        int frame = host.Frame;
        host.BeginFrame();
        trace.Enter(Mantis.Graphics.FramePhase.Simulation);
        if (frame == Script.Think) Thread.Sleep(250);
        trace.Enter(Mantis.Graphics.FramePhase.Scene);
        if (frame == Script.Load) Thread.Sleep(200);
        var scene = new Scene { ViewProjection = Matrix4x4.Identity };
        scene.Add(quad, [new(Matrix4x4.CreateTranslation(Math.Min(frame, Script.Still - 1) * .001f, 0, .5f), Vector4.One)]);
        host.Present(scene);
        // This time falls into the next frame, before its events.
        if (frame + 1 == Script.Hang) Thread.Sleep(300);
    }
}

internal static class Script
{
    public const int Frames = 240, Think = 60, Load = 100, Hang = 140, Still = 200;
}
