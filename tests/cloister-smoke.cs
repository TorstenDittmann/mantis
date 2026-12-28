// Walk Cloister from the courtyard into the hall and open the vestry door. Headless, check that the reverb
// blends in across the arch, that the door's occlusion falls as it opens and that the run needs no audio.
// In Chromium, play the same replay through the shared mixer, check that both streamed recordings start, that
// sound reaches the AudioWorklet without a lasting underrun and that a second replay sends the same commands. A forced
// stall of the main thread must register as an underrun and raise the page's mix-ahead.
// Usage: dotnet run tests/cloister-smoke.cs [-- --headless]
// CI web (Cloister): Stream, occlude and reverberate a walk through Cloister without underruns
// CI headless (Cloister) -- --headless: Check Cloister's reverb transition and door occlusion headless
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

// Frame counts at 22.05 kHz identify the two Ogg Vorbis recordings: a 24-second organ bed and a 6-second voice.
const int Organ = 529200, Voice = 132300;
const string Probe = """
    window.peaks = []
    const post = MessagePort.prototype.postMessage
    MessagePort.prototype.postMessage = function (data, ...rest) {
        if (data instanceof Float32Array) peaks.push(data.reduce((p, x) => Math.max(p, Math.abs(x)), 0))
        return post.call(this, data, ...rest)
    }
    // Milliseconds that the page's thread was blocked each time, when longer than the shortest lead.
    window.blocked = []
    let last = performance.now()
    setInterval(() => {
        const now = performance.now()
        if (now - last > 80) blocked.push(Math.round(now - last))
        last = now
    }, 5)
    """;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-cloister-");
    var project = Path.Combine(Repo.Root, "samples", "Cloister");
    int events = Headless(project, Path.Combine(scratch.Path, "cloister.json"));
    if (args.Contains("--headless"))
    {
        Console.WriteLine("Passed Cloister headless: reverb transition, door occlusion and a silent run.");
        return;
    }
    var output = Path.Combine(scratch.Path, "site");
    var export = Command.Run("dotnet", [Repo.Cli, "export", "web", "--project", project, "--out", output], timeout: TimeSpan.FromSeconds(600));
    Check.That(export.Code == 0, export.Error);
    await using var site = await StaticSite.Start(output);
    var (starts, underruns, lead) = await Browse(site.Url, events);
    Console.WriteLine($"Passed Cloister in the browser: {starts} voice starts, both recordings streamed, {underruns} underruns "
        + $"at {lead * 1000:0} ms of lead, identical commands across two replays, and a forced stall detected.");
});

static int Headless(string project, string save)
{
    var run = Command.Run("dotnet", [Repo.Cli, "run", "--project", project, "--verify", "--expect-complete", "--save", save],
        timeout: TimeSpan.FromSeconds(600));
    Check.That(run.Code == 0, run.Error);
    var receipt = JsonNode.Parse(run.Output.Trim().Split('\n')[^1])!;
    Check.That((bool)receipt["verified"]! && (bool)receipt["completed"]! && (int)receipt["tick"]! == 1080, receipt);
    // Headless runs never open a device or mix: the receipt carries no audio section.
    Check.That(receipt["audio"] is null, receipt["audio"]);
    var frames = JsonNode.Parse(File.ReadAllText(save))!["frames"]!.AsArray();
    JsonNode State(int tick) => frames[tick]!["state"]!;
    double Number(int tick, string a, string b) => (double)State(tick)[a]![b]!;

    Check.That((bool)State(0)["streamed"]!["organ"]! && (bool)State(0)["streamed"]!["voice"]!, State(0)["streamed"]);
    // Outdoors the organ comes through the arch from 29 m away, and the shut vestry is fully occluded.
    Check.Equal("outdoors", (string)State(0)["listener"]!["room"]!);
    Check.Equal((1, 1d), ((int)State(0)["organ"]!["portals"]!, Number(0, "voice", "occlusion")));
    // Crossing the arch: the wet level climbs over many ticks without a jump, and the room changes on the way.
    var wet = Enumerable.Range(200, 260).Select(t => Number(t, "reverb", "wet")).ToArray();
    Check.That(wet.Zip(wet.Skip(1)).All(p => p.Second >= p.First - 1e-9), "wet fell while walking in");
    Check.That(wet.Zip(wet.Skip(1)).Max(p => p.Second - p.First) < .03, "wet jumped");
    int rising = wet.Count(w => w > .05 && w < .41);
    Check.That(rising >= 20, $"the blend took only {rising} ticks");
    Check.Equal(("hall", .42), ((string)State(420)["listener"]!["room"]!, Number(420, "reverb", "wet")));
    // Inside, the wind arrives through the arch instead.
    Check.Equal((1, 0d), ((int)State(420)["wind"]!["portals"]!, Number(420, "organ", "occlusion")));
    // The door opens between ticks 600 and 660, and the voice's occlusion falls with it.
    var occlusion = Enumerable.Range(595, 70).Select(t => Number(t, "voice", "occlusion")).ToArray();
    Check.That(occlusion[0] == 1 && occlusion[^1] < .2, string.Join(',', occlusion));
    Check.That(occlusion.Zip(occlusion.Skip(1)).All(p => p.Second <= p.First), "occlusion rose while the door opened");
    // In the vestry the room is smaller and drier, and the organ comes back through the door.
    Check.Equal(("vestry", .18, 1), ((string)State(1080)["listener"]!["room"]!, Number(1080, "reverb", "wet"),
        (int)State(1080)["organ"]!["portals"]!));
    // Footsteps, the latch and the creak. Each plays one voice in the browser.
    return frames.Sum(f => f!["events"]!.AsArray().Count);
}

static async Task<List<JsonArray>> Play(IPage page, string url)
{
    await page.GotoAsync(url + "index.html?tick=0&capture=1&audiotrace=1");
    await page.WaitForSelectorAsync("body[data-ready]");
    // Nothing mixes before the page unlocks sound.
    Check.That(await page.EvaluateAsync<bool>("window.mantisAudio?.() == null"), "audio opened before a gesture");
    await page.Locator("h1").ClickAsync();
    await page.WaitForFunctionAsync("window.mantisAudio?.() != null");
    await page.EvaluateAsync("new Promise(r => setTimeout(r, 300))");
    await page.EvaluateAsync("blocked.length = 0");
    await page.Locator("#play").ClickAsync();
    await Expect(page.Locator("#mode")).ToHaveTextAsync("Cleared", new() { Timeout = 90000 });
    // Let the held loops release and the last blocks reach the worklet's report.
    await page.EvaluateAsync("new Promise(r => setTimeout(r, 400))");
    var status = JsonNode.Parse(await page.EvaluateAsync<string>("JSON.stringify(mantisAudio())"))!;
    Check.That((int)status["sampleRate"]! >= 44100, status.ToJsonString());
    Check.That(await page.EvaluateAsync<bool>("peaks.some(p => p > .001)"), "No sound reached the AudioWorklet");
    Underruns = (int)status["underruns"]!;
    Lead = (double)status["lead"]!;
    int starved = (int)status["starvedFrames"]!, rate = (int)status["sampleRate"]!;
    int[] blocked = await page.EvaluateAsync<int[]>("blocked");
    Console.WriteLine($"Underruns {Underruns}, starved frames {starved}, resyncs {status["resyncs"]}, lead {Lead}, "
        + $"page blocked for {(blocked.Length == 0 ? "no time" : string.Join(", ", blocked) + " ms")}");
    // A shared runner drawing WebGPU in software can stall the page for a moment. Playback must stay continuous:
    // at most two short gaps per walk, recovered without reaching the largest lead, and under 20 ms of silence in all
    // beyond the stalls themselves. The page mixes every 20 ms and 80 ms ahead, so a stall is silent for all but 60 ms.
    int stalled = blocked.Sum(ms => ms - 60);
    Check.That(Underruns <= 2 && starved <= rate / 50 + (long)stalled * rate / 1000 && Lead < .24,
        $"{status.ToJsonString()}, blocked {string.Join(", ", blocked)} ms");
    return [.. status["commands"]!.AsArray().Select(c => c!.AsArray())];
}

static async Task<(int, int, double)> Browse(string url, int events)
{
    var (playwright, browser) = await Browser.Launch("--autoplay-policy=no-user-gesture-required");
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 540 } });
    page.SetDefaultTimeout(60000);
    var errors = Browser.Errors(page);
    await page.AddInitScriptAsync(Probe);

    static string Kind(JsonArray c) => (string)c[0]!;
    static int Length(JsonArray c) => (int)c[1]!;
    static bool Loop(JsonArray c) => c[2] is JsonValue v && v.TryGetValue<bool>(out var b) && b;
    static string Text(IEnumerable<JsonArray> calls) => string.Join(' ', calls.Select(c => c.ToJsonString()));

    var first = await Play(page, url);
    int underruns = Underruns;
    var starts = first.Where(c => Kind(c) == "start").ToList();
    // Each recording starts once and keeps playing through the walk: rooms and doors change its mix, not its voice.
    foreach (int clip in new[] { Organ, Voice })
    {
        var started = starts.Where(c => Length(c) == clip).ToList();
        Check.That(started.Count == 1 && Loop(started[0]) && (int)started[0][4]! == 22050, Text(started));
    }
    // Every event of the walk plays as a one-shot.
    Check.That(events > 10 && starts.Count(c => !Loop(c)) == events, (events, Text(starts)));

    var second = await Play(page, url);
    Check.That(first.Count == second.Count && first.Zip(second).All(p => JsonNode.DeepEquals(p.First, p.Second)),
        "Commands changed between identical replays");
    underruns += Underruns;

    // Block the main thread for longer than the lead. The worklet runs dry, reports it, and the page mixes further ahead.
    await page.EvaluateAsync("() => { const end = performance.now() + 400; while (performance.now() < end) {} }");
    await page.WaitForFunctionAsync($"mantisAudio().underruns > {Underruns}", null, new() { Timeout = 5000 });
    var stalled = JsonNode.Parse(await page.EvaluateAsync<string>("JSON.stringify(mantisAudio())"))!;
    Check.That((int)stalled["starvedFrames"]! > 0 && (double)stalled["lead"]! > Lead, stalled.ToJsonString());
    Check.That(errors.Count == 0, string.Join('\n', errors));
    return (starts.Count, underruns, Lead);
}

static partial class Program
{
    static int Underruns;
    static double Lead;
}
