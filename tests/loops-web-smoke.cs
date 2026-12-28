// Play Outpost's replay in the browser and check its looping beds, fan pitch and pause release
// through the shared C# mixer, and that mixed samples reach the page's AudioWorklet.
// Usage: dotnet run tests/loops-web-smoke.cs
// CI motion: Cross-fade and bend looping sounds in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

// Clip lengths at 24 kHz identify each loop: wind 1.5 s, hangar 1 s, fan 0.5 s.
const int Wind = 36000, Hangar = 24000, Fan = 12000;
// Record the loudest sample of each block the page posts to its AudioWorklet.
const string Probe = """
    window.peaks = []
    const post = MessagePort.prototype.postMessage
    MessagePort.prototype.postMessage = function (data, ...rest) {
        if (data instanceof Float32Array) peaks.push(data.reduce((p, x) => Math.max(p, Math.abs(x)), 0))
        return post.call(this, data, ...rest)
    }
    """;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-loops-");
    var output = Path.Combine(scratch.Path, "outpost");
    var export = Command.Run("dotnet", [Repo.Cli, "export", "web", "--project", Path.Combine(Repo.Root, "samples", "Outpost"), "--out", output],
        timeout: TimeSpan.FromSeconds(600));
    Check.That(export.Code == 0, export.Error);
    await using var site = await StaticSite.Start(output);
    var (loops, bends) = await Run(site.Url);
    Console.WriteLine($"Passed Outpost loops in the browser: {loops} loop starts, {bends} fan pitch changes, "
        + "cross-fade, release on hold and identical commands across two replays.");
});

static async Task<List<JsonArray>> Play(IPage page, string url)
{
    // Draw offscreen. Software WebGPU in headless Chromium presents a canvas too slowly to finish the replay.
    // Trace the commands the C# player sends to the shared mixer.
    await page.GotoAsync(url + "index.html?tick=0&capture=1&audiotrace=1");
    await page.WaitForSelectorAsync("body[data-ready]");
    // Unlock audio before the replay starts, so every tick reaches the mixer.
    await page.Locator("h1").ClickAsync();
    await page.WaitForFunctionAsync("window.mantisAudio?.() != null");
    await page.EvaluateAsync("new Promise(r => setTimeout(r, 200))");
    await page.Locator("#play").ClickAsync();
    await Expect(page.Locator("#mode")).ToHaveTextAsync("Cleared", new() { Timeout = 60000 });
    await page.WaitForFunctionAsync($"mantisAudio().commands.some(c => c[0] === \"stop\" && c[1] === {Fan})");
    var status = JsonNode.Parse(await page.EvaluateAsync<string>("JSON.stringify(mantisAudio())"))!;
    // The mixer runs at the AudioContext's rate, and real samples reach the AudioWorklet.
    Check.That((int)status["sampleRate"]! >= 44100, status.ToJsonString());
    Check.That(await page.EvaluateAsync<bool>("peaks.some(p => p > .001)"), "No sound reached the AudioWorklet");
    return [.. status["commands"]!.AsArray().Select(c => c!.AsArray())];
}

static async Task<(int, int)> Run(string url)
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
    int Index(List<JsonArray> calls, JsonArray call) => calls.FindIndex(c => JsonNode.DeepEquals(c, call));

    var first = await Play(page, url);
    var starts = first.Where(c => Kind(c) == "start" && Loop(c)).ToList();
    Check.That(starts.Count >= 2 && Length(starts[0]) == Wind && Length(starts[1]) == Fan, Text(starts));
    // The fan idles at 0.6 and starts exactly once while the replay plays without interruption.
    var fans = starts.Where(c => Length(c) == Fan).ToList();
    Check.That(fans.Count == 1 && JsonNode.DeepEquals(new JsonArray([.. fans[0].Take(4).Select(n => n?.DeepClone())]),
        new JsonArray("start", Fan, true, .6)), Text(starts));
    // The shutter cross-fades wind into the hangar hum, then wind stops.
    var hangar = starts.Where(c => Length(c) == Hangar).ToList();
    Check.That(hangar.Count == 1, Text(starts));
    var windStop = Index(first, new JsonArray("stop", Wind, true));
    Check.That(windStop >= 0 && Index(first, hangar[0]) < windStop, Text(first));
    // After pickup the fan spins up to full pitch without restarting.
    var fan = first.Where(c => Kind(c) == "pitch" && Length(c) == Fan).Select(c => (double)c[2]!).ToList();
    Check.That(fan.Count > 0 && fan.SequenceEqual(fan.Order()) && fan[^1] == 1 && fan[0] > .6, string.Join(',', fan));
    // Finishing holds the last tick, so loops are released. One-shot effects ring out.
    var lastTick = first.FindLastIndex(c => Kind(c) != "stop");
    var held = first.Skip(lastTick + 1).Where(c => Kind(c) == "stop").ToList();
    Check.That(held.Select(Length).ToHashSet().IsSupersetOf([Hangar, Fan]) && held.All(Loop), Text(first.Skip(lastTick)));

    // The same replay sends the same commands in the same order.
    var second = await Play(page, url);
    Check.That(first.Count == second.Count && first.Zip(second).All(p => JsonNode.DeepEquals(p.First, p.Second)),
        "Loop commands changed between identical replays");
    Check.That(errors.Count == 0, string.Join('\n', errors));
    return (starts.Count, fan.Count);
}
