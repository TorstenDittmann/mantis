// LIT-06. Offscreen diagnostic. Run the same file at both revisions, with the trace instrumentation in both.
// dotnet run tests/fog-lights.cs -c Release -- OUTPUT [width] [frames] [trials]
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Native;
using Mantis.Rendering;

if (args.Length is < 1 or > 4 || Path.Exists(args[0])) throw new ArgumentException("Choose a new output directory.");
int width = int.Parse(args.ElementAtOrDefault(1) ?? "320"), height = width * 9 / 16;
int frames = int.Parse(args.ElementAtOrDefault(2) ?? "120"), trials = int.Parse(args.ElementAtOrDefault(3) ?? "3");
if (frames is < 1 or > 240 || trials < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(args));
string folder = Directory.CreateDirectory(args[0]).FullName;
using var host = new NativeHost(width, height, true, "Fog lights", "standard") { ProfileFrames = true };
host.Trace.Detailed = true;
var scene = new Scene
{
    ViewProjection = Matrix4x4.CreatePerspectiveFieldOfView(1, (float)width / height, .1f, 100),
    Lighting = new Lighting(Matrix4x4.Identity, default, new(0, 0, 0, 1), default, default),
    Atmosphere = new() { Density = .04f, Falloff = .05f, Distance = 50, HalfResolution = true },
    ClearColor = new(.1f, .1f, .1f, 1)
};
// No opaque lamp shading or sun. A ray can see the full depth of the fog. In the overflow
// case only the first and last lamps scatter, so restoring a dropped entry changes the image.
var cases = new Dictionary<string, LocalLight[]>();
foreach (string name in new[] { "sparse", "dense", "truncated" })
{
    cases[name] = name == "truncated"
        ? [.. Enumerable.Range(0, 640).Select(i => LocalLight.Point(new(0, 1, -3), new(3), 2000) with { Scatter = i is 0 or 639 ? 1 : 0 })]
        : [.. Enumerable.Range(0, 72).Select(i => LocalLight.Point(new((i % 9 - 4) * 3, (i / 9 - 3.5f) * 2, -10 - i % 3 * 4),
            new(2, 1, .5f), name == "sparse" ? .5f : 5))];
}
for (int trial = 0; trial < trials; trial++)
foreach (var (name, lights) in cases)
{
    scene.LocalLights = lights;
    // End in the first slice of the saturated grid. Even here a ray visits about 600 lamps.
    scene.Atmosphere = scene.Atmosphere with { Distance = name == "truncated" ? 2 : 50 };
    string path = Path.Combine(folder, $"{name}-{trial}");
    host.Draw(scene, path + ".png");
    if (!host.AtmosphereHalfResolution || (host.LocalLightOverflow > 0) != (name == "truncated") ||
        (name == "dense") != (host.LocalLightOverflow == 0 &&
            host.LocalLightAssignments > LocalLightBuffer.TilesX * LocalLightBuffer.TilesY * lights.Length))
        throw new InvalidOperationException($"{name}: {host.LocalLightAssignments} assignments, {host.LocalLightOverflow} dropped");
    for (int i = 0; i < 5; i++) host.Draw(scene);
    long warm = Stopwatch.GetTimestamp();
    while (host.GpuTimingStatus == "calibrating" && Stopwatch.GetElapsedTime(warm).TotalSeconds < 2)
        host.Draw(scene);
    long start = host.Trace.Frame;
    var wall = new double[frames];
    double wait = 0, build = 0;
    for (int i = 0; i < frames; i++)
    {
        long before = Stopwatch.GetTimestamp();
        host.Draw(scene);
        wall[i] = Stopwatch.GetElapsedTime(before).TotalMilliseconds;
        wait += host.LastTimings.WaitMs;
        build += host.LocalLightBuildMs;
    }
    // Give late queries time to arrive. Never substitute the previous draw's result.
    for (int i = 0; i < 6; i++) host.Draw(scene);
    var trace = JsonNode.Parse(host.TraceJson())!;
    var measured = trace["recentFrames"]!.AsArray().Where(f => (long)f!["frame"]! >= start && (long)f["frame"]! < start + frames).ToArray();
    if (measured.Length != frames) throw new InvalidOperationException("The trace lost a measured frame.");
    double? Mean(Func<JsonNode, JsonNode?> field) => measured.Select(f => (double?)field(f!)).Average();
    Array.Sort(wall);
    var summary = new
    {
        name, trial, host.Driver, width, height, frames, median = (wall[(frames - 1) / 2] + wall[frames / 2]) / 2,
        p95 = wall[(int)Math.Ceiling(frames * .95) - 1], p99 = wall[(int)Math.Ceiling(frames * .99) - 1],
        wait = wait / frames, build = build / frames, lights = JsonNode.Parse(host.ProfileJson())!["localLights"],
        timestamps = measured.Count(f => f!["gpuMs"] != null), gpu = Mean(f => f["gpuMs"]),
        march = Mean(f => f["fogGpuMs"]?["march"]), resolve = Mean(f => f["fogGpuMs"]?["resolve"])
    };
    Console.WriteLine(JsonSerializer.Serialize(summary));
    File.WriteAllText(path + ".json", JsonSerializer.Serialize(new { summary, measured }));
}
