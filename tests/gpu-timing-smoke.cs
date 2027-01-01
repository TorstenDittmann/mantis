// Check that every GPU time belongs to the frame it names, on the desktop and in the browser.
//
// Pictures with different passes take turns. A result must carry the tick and plan of the frame that submitted it and
// time only stages which that frame drew. A burst uses up the timing buffers, and a browser without timestamp queries
// must say so instead of reporting zero. Pass --hardware to use the machine's GPU.
// Usage: dotnet run tests/gpu-timing-smoke.cs -- [--hardware]
// CI web: Check that GPU times belong to their frames
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Steady = 30, Burst = 20;

return await Check.Run(async () =>
{
    bool hardware = args is ["--hardware"];
    Check.That(args.Length == 0 || hardware, "usage: gpu-timing-smoke.cs [--hardware]");
    using var scratch = new RenderProbe.Scratch("mantis-gpu-timing-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "gpu-timing", web: false);
    var desktop = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(120)));
    if ((string)desktop[^1]["profile"]!["gpuStatus"]! == "unsupported") Missing(desktop, "desktop");
    else Matched(desktop, "desktop", "calibrating");

    RenderProbe.Build(browser, "gpu-timing", web: true);
    var pages = await RenderProbe.WebGpu(browser, "gpu-timing",
    [
        ("timed", new { timestamps = true, steady = Steady, burst = Burst, timed = 200 }),
        ("hidden", new { timestamps = false, steady = 3, burst = 0, timed = 200 })
    ], hardware ? ["--enable-unsafe-webgpu"] : RenderProbe.SoftwareWebGpu);
    var (timed, hidden) = (pages["timed"]!, pages["hidden"]!);
    foreach (var page in new[] { timed, hidden }) Check.Equal(0, page["errors"]!.AsArray().Count, page["errors"]!.ToJsonString());
    Console.WriteLine($"Browser on {timed["adapter"]}");
    Missing([.. hidden["draws"]!.AsArray().Select(d => d!)], "browser without timestamps");
    if (!(bool)timed["offered"]!) Missing([.. timed["draws"]!.AsArray().Select(d => d!)], "browser");
    else
    {
        var draws = timed["draws"]!.AsArray().Select(d => d!).ToArray();
        var counts = Matched(draws, "browser", "pending");
        Check.Equal(1, (double)draws[^1]["profile"]!["gpuTickNs"]!);
        // The burst has eight timing buffers. Its other frames are not measured at all, and no later frame is lost.
        long read = (long)draws[^1]["profile"]!["gpuTimedFrames"]!;
        Check.That(read >= counts && read < draws.Length, (read, counts, draws.Length));
        Console.WriteLine($"Median draw call {timed["drawMs"]} ms with timestamps, {hidden["drawMs"]} ms without.");
    }
    Check.Equal((int)hidden["live"]!, (int)timed["live"]!);
});

// A host without timestamps reports nothing rather than zero.
static void Missing(JsonNode[] draws, string name)
{
    foreach (var draw in draws)
    {
        var profile = draw["profile"]!;
        Check.Equal("unsupported", (string)profile["gpuStatus"]!);
        Check.That(!string.IsNullOrEmpty((string?)profile["gpuReason"]) && profile["gpuSourceFrame"] is null
            && profile["gpuBetweenMs"] is null && (long)profile["gpuTimedFrames"]! == 0, profile);
        Check.That(draw["ms"]!.AsObject().All(p => p.Value is null) && profile["gpuStages"]!.AsObject().All(p => p.Value is null), draw);
    }
    Console.WriteLine($"{name}: no timestamp queries, and no times reported in {draws.Length} draws.");
}

// Returns the number of different frames that were measured.
static int Matched(JsonNode[] draws, string name, string before)
{
    var drawn = draws.ToDictionary(d => (long)d["frame"]!);
    var seen = new SortedDictionary<long, JsonNode>();
    bool started = false;
    foreach (var draw in draws)
    {
        var profile = draw["profile"]!;
        string status = (string)profile["gpuStatus"]!;
        Check.Equal("copies", string.Join(",", profile["gpuUnmeasured"]!.AsArray()));
        if (!started && status == before)
        {
            Check.That(profile["gpuSourceFrame"] is null && profile["gpuReason"] is not null && draw["ms"]!.AsObject().All(p => p.Value is null), draw);
            continue;
        }
        started = true;
        Check.Equal("timestamps", status);
        Check.That(profile["gpuReason"] is null, profile);
        long source = (long)profile["gpuSourceFrame"]!;
        Check.That(source <= (long)draw["frame"]! && (seen.Count == 0 || source >= seen.Keys.Last()), (name, source, draw));
        var origin = drawn[source];
        int plan = (int)profile["gpuPlanMask"]!, submitted = (int)profile["gpuStageMask"]!;
        int compute = (int)draw["compute"]!;
        Check.Equal((long)origin["tick"]!, (long)profile["gpuSourceTick"]!);
        Check.Equal((int)origin["plan"]!, plan);
        // Every submitted query belongs to a stage of that plan, or to compute.
        Check.That((submitted & ~(plan | compute)) == 0 && submitted != 0, (name, source, plan, submitted));
        Check.Equal((long)origin["tick"]! % 3 == 1, (submitted & compute) != 0, $"{name}: compute in frame {source}");
        foreach (var (stage, ms) in draw["ms"]!.AsObject())
            Check.That(ms is null || (double)ms! >= 0 && (submitted & 1 << int.Parse(stage)) != 0, (name, source, stage, ms));
        seen[source] = draw;
    }
    var kinds = seen.Values.Select(d => (int)d["profile"]!["gpuPlanMask"]!).Distinct().Count();
    Check.That(seen.Count >= 10 && kinds == 3, (name, seen.Count, kinds));
    Check.That(seen.Values.Any(d => d["ms"]!.AsObject().Any(p => p.Value is not null && (double)p.Value! > 0)), $"{name} measured only zeros");
    Console.WriteLine($"{name}: {seen.Count} results from {draws.Length} draws, each matched to its frame, tick and plan.");
    return seen.Count;
}
