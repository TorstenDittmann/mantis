// Walk along a lane whose fine meshes and texture levels stay in storage, and back, on both backends.
// Wherever the camera rests, the picture must match one drawn with everything in memory, within the memory budgets.
// Usage: dotnet run tests/detail-streaming-smoke.cs -- [--native] [--out NEW_DIRECTORY]
// Add --measure [WIDTH HEIGHT] instead for the time with standbys, the memory, the uploads and the worst frames of the walk.
// CI environments: Walk along meshes and textures that load on the way and compare it with everything in memory on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Shots = 3;
string[] modes = ["plain", "wait", "stream", "tight", "cut", "failed"];

return await Check.Run(async () =>
{
    if (args is ["--measure", ..])
    {
        using var folder = new RenderProbe.Scratch("mantis-detail-streaming-");
        string probe = Path.Combine(folder.Path, "native");
        RenderProbe.Build(probe, "detail-streaming", web: false);
        foreach (var mode in new[] { "plain", "stream", "tight" })
            Console.Write(RenderProbe.Native(probe, TimeSpan.FromMinutes(3), ["measure", mode, .. args[1..]]));
        return;
    }
    bool nativeOnly = args.Contains("--native");
    var output = RenderProbe.OutDirectory([.. args.Where(a => a != "--native")], "detail-streaming-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-detail-streaming-");
    string native = Path.Combine(scratch.Path, "native"), web = Path.Combine(scratch.Path, "web");
    RenderProbe.Build(native, "detail-streaming", web: false);
    var runs = await Task.WhenAll(modes.Select(mode => Task.Run(() => RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromMinutes(3), mode)))));
    Compare(false, native, output, modes.Zip(runs).ToDictionary(r => r.First, r => r.Second));
    if (nativeOnly) return;
    RenderProbe.Build(web, "detail-streaming", web: true);
    var results = await RenderProbe.WebGpu(web, "detail-streaming", modes.Select(mode => (mode, (object?)new { mode, shots = Shots })));
    Compare(true, web, output, modes.ToDictionary(mode => mode, mode => (JsonNode[])[.. results[mode]!.AsArray().Select(n => n!)]));
});

static void Compare(bool web, string folder, string? output, Dictionary<string, JsonNode[]> runs)
{
    var platform = web ? "web" : "native";
    foreach (var (mode, run) in runs)
        foreach (var report in run)
        {
            var copy = report.DeepClone().AsObject();
            copy.Remove("png");
            Console.WriteLine($"{platform} {mode,-6} {copy.ToJsonString()}");
        }
    long Last(string mode, string key) => (long)runs[mode][^1][key]!;
    Rgb[] Images(string mode) => [.. runs[mode].Select((result, i) =>
        RenderProbe.Frame(result, web, Path.Combine(folder, $"{mode}-{i}.png"), output, $"{platform}-{mode}-{i}"))];
    foreach (var run in runs.Values) Check.Equal(Shots, run.Length);
    var plain = Images("plain");
    foreach (var mode in new[] { "wait", "stream", "tight", "cut" })
    {
        var images = Images(mode);
        for (int i = 0; i < Shots; i++)
        {
            Check.That(images[i].SameAs(plain[i]), (platform, mode, i, images[i].CountPixelsDifferingBy(plain[i], 0), images[i].MaxChannelDifference(plain[i])));
            Check.Equal(0, (int)runs[mode][i]["missing"]!);
        }
        Check.Equal("", (string)runs[mode][^1]["error"]!);
    }
    // One boulder keeps its standby and says why. The game goes on, and the load runs again only after a pause.
    var failed = Images("failed");
    Check.That(failed[0].CountPixelsDifferingBy(plain[0], 0) > 20, (platform, "the failed mesh drew"));
    Check.That(((string)runs["failed"][^1]["error"]!).Contains("boulder 3") && ((string)runs["failed"][^1]["error"]!).Contains("The disk is gone."), (string)runs["failed"][^1]["error"]!);
    Check.That((int)runs["failed"][^1]["failed"]! is > 0 and < 20, (platform, "failed loads", (string)runs["failed"][^1]["failed"]!.ToString()));

    foreach (var mode in new[] { "tight", "cut" })
    {
        Check.That(Last(mode, "peakGpu") <= Last(mode, "gpuBudget"), (platform, mode, "graphics budget", Last(mode, "peakGpu")));
        Check.That(Last(mode, "peakCpu") <= Last(mode, "cpuBudget"), (platform, mode, "processor budget", Last(mode, "peakCpu")));
    }
    Check.That(Last("tight", "evicted") > 20, (platform, "nothing left", Last("tight", "evicted")));
    // With room for the lane the way back reads nothing. The browser takes longer steps and misses some on the way out.
    if (!web) Check.Equal((long)runs["stream"][1]["reads"]!, Last("stream", "reads"));
    Check.That(Last("wait", "ended") == 0, (platform, "a waiting frame drew a standby"));
    // A browser has no second thread, so a load never waits there.
    if (!web) Check.That(Last("stream", "ended") > 0, (platform, "nothing loaded late"));
    if (!web) Check.That(Last("cut", "cancelled") > 0 && Last("cut", "stopped") > 0, (platform, "nothing stopped", Last("cut", "cancelled"), Last("cut", "stopped")));
}
