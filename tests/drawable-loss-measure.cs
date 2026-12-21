// Measure what a windowed host spends while its window has no image to present (#131). A game-style loop draws a
// grid of cubes for two seconds, then two seconds with the surface stubbed as occluded, then two more seconds visible.
// Each phase prints loop iterations, simulated 60 Hz ticks, frames that submitted world draws, draw calls,
// process CPU time and, for the last phase, how long the first restored frame took.
// Usage: dotnet run tests/drawable-loss-measure.cs -- [seconds per phase]. On Linux run it under xvfb-run with a
// Vulkan driver, as window-smoke.cs does; a software rasterizer establishes counts, not hardware timings.
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Native;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

double seconds = args.Length > 0 ? double.Parse(args[0], System.Globalization.CultureInfo.InvariantCulture) : 2;
using var host = new NativeHost(640, 360, false, "Mantis drawable loss", "standard");
var scene = Grid(host.Width, host.Height);
var clock = new FixedClock(60);
var timer = Stopwatch.StartNew();
var previous = TimeSpan.Zero;
using var process = Process.GetCurrentProcess();
var phases = new JsonArray();

foreach (var (name, stub) in new[] { ("visible", GPUSwapchainStub.None), ("hidden", GPUSwapchainStub.Occluded), ("restored", GPUSwapchainStub.None) })
{
    host.SurfaceStub = stub;
    process.Refresh();
    var cpu = process.TotalProcessorTime;
    var before = host.Presentation;
    long iterations = 0, ticks = 0, drawingFrames = 0, drawCalls = 0;
    double? firstFrameMs = null;
    var phase = Stopwatch.StartNew();
    while (phase.Elapsed.TotalSeconds < seconds)
    {
        foreach (var _ in host.Poll()) { }
        var now = timer.Elapsed;
        ticks += Math.Min(8, clock.Advance(now - previous));
        previous = now;
        host.Draw(scene);
        iterations++;
        if (host.DrawCalls > 0) drawingFrames++;
        drawCalls += host.DrawCalls;
        if (firstFrameMs is null && name == "restored" && host.Presentation.Presented > before.Presented)
            firstFrameMs = phase.Elapsed.TotalMilliseconds;
    }
    process.Refresh();
    var after = host.Presentation;
    phases.Add(new JsonObject
    {
        ["phase"] = name, ["seconds"] = Math.Round(phase.Elapsed.TotalSeconds, 3), ["iterations"] = iterations, ["ticks"] = ticks,
        ["framesWithDraws"] = drawingFrames, ["drawCalls"] = drawCalls,
        ["submissions"] = after.Submissions - before.Submissions, ["presented"] = after.Presented - before.Presented,
        ["skipped"] = after.Skipped - before.Skipped, ["hiddenDrawCalls"] = after.HiddenDrawCalls - before.HiddenDrawCalls,
        ["cpuMs"] = Math.Round((process.TotalProcessorTime - cpu).TotalMilliseconds, 1),
        ["cpuShare"] = Math.Round((process.TotalProcessorTime - cpu).TotalSeconds / phase.Elapsed.TotalSeconds, 3),
        ["firstRestoredFrameMs"] = firstFrameMs is { } ms ? Math.Round(ms, 2) : null,
        ["restoreMs"] = name == "restored" && after.LastRestoreMs is { } r ? Math.Round(r, 2) : null,
    });
}
Console.WriteLine(new JsonObject { ["driver"] = host.Driver, ["width"] = host.Width, ["height"] = host.Height, ["phases"] = phases }
    .ToJsonString(new() { WriteIndented = true }));
return 0;

// Twenty by twenty cubes, one batch each, so every frame submits hundreds of draws.
static Scene Grid(int width, int height)
{
    var eye = new Vector3(0, 14, 24);
    var scene = new Scene
    {
        ClearColor = new(.05f, .06f, .08f, 1),
        ViewProjection = Matrix4x4.CreateLookAt(eye, Vector3.Zero, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3, (float)width / height, .1f, 100),
    };
    for (int x = 0; x < 20; x++)
        for (int z = 0; z < 20; z++)
            scene.Batches.Add(new Batch(Geometry.Cube,
                [new(Matrix4x4.CreateTranslation(x - 9.5f, 0, z - 9.5f) * Matrix4x4.CreateScale(1.2f), new(x / 20f, .5f, z / 20f, 1))]));
    return scene;
}
