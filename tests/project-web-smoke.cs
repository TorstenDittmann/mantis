// Take a newly generated project from MCP to a static browser under a subpath.
// Usage: dotnet run tests/project-web-smoke.cs
// CI web: Export a project and take over its recorded run
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using static Microsoft.Playwright.Assertions;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-project-web-");
    var project = Path.Combine(scratch.Path, "SeaTrial");
    var (site, report) = Export(project);
    await using var server = await StaticSite.Start(project);
    await CheckPages(project, site, report, server.Url);
    Console.WriteLine("Passed generated game export, seeded replay, render, offline takeover and desync checks.");
});

static (JsonNode Site, JsonNode Report) Export(string project)
{
    var created = Command.Run("dotnet", [Repo.Cli, "new", project], timeout: TimeSpan.FromSeconds(120));
    Check.That(created.Code == 0, created.Output + created.Error);
    using var server = Mcp.Start(project);
    JsonNode Call(string name, JsonObject arguments)
    {
        var result = server.Call(name, arguments);
        Check.That(result["isError"] is null || !(bool)result["isError"]!, result);
        return result["structuredContent"]!;
    }
    server.Initialize("project-browser-test", "2025-11-25");
    var before = Call("run", new() { ["seed"] = 4, ["verify"] = true, ["expectComplete"] = true });
    var after = Call("run", new() { ["seed"] = 45, ["verify"] = true, ["expectComplete"] = true });
    var site = Call("export_web", []);
    var report = Call("review", new()
    {
        ["before"] = (string)before["runId"]!, ["after"] = (string)after["runId"]!, ["tick"] = 195, ["view"] = "3d",
        ["webId"] = (string)site["webId"]!,
    });
    Check.Equal(0, server.Close());
    return (site, report);
}

static async Task CheckPages(string project, JsonNode site, JsonNode report, string baseUrl)
{
    string Url(JsonNode bundle) => baseUrl + Path.GetRelativePath(project, (string)bundle["directory"]!).Replace('\\', '/') + "/";

    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 980, Height = 680 } });
    page.SetDefaultTimeout(45000);
    var errors = Browser.Errors(page);
    page.WebSocket += (_, socket) => errors.Add($"Unexpected game connection {socket.Url}");
    await page.AddInitScriptAsync("""
        window.contexts = 0
        window.attempts = 0
        window.AudioContext = class extends AudioContext {
            constructor(...args) { super(...args); contexts++; window.audio = this }
            get state() { return window.blockSound ? 'suspended' : super.state }
            resume() {
                if (!window.blockSound) return super.resume()
                attempts++
                return new Promise((resolve, reject) => {
                    window.denySound = () => reject(new DOMException('Tap to allow', 'NotAllowedError'))
                })
            }
        }
        // How many screen locks the page holds.
        window.locks = 0
        Object.defineProperty(Navigator.prototype, 'wakeLock', { value: { async request(kind) {
            if (kind !== 'screen') throw new TypeError(kind)
            locks++
            return { released: false, async release() { this.released = true; locks-- } }
        } } })
        // Sounds the shared mixer started, and the loudest sample of each block posted to the AudioWorklet.
        window.started = () => window.mantisAudio?.()?.clipsStarted ?? 0
        window.peaks = []
        const post = MessagePort.prototype.postMessage
        MessagePort.prototype.postMessage = function (data, ...rest) {
            if (data instanceof Float32Array) peaks.push(data.reduce((p, x) => Math.max(p, Math.abs(x)), 0))
            return post.call(this, data, ...rest)
        }
        """);
    async Task True(string expression, string? message = null) => Check.That(await page.EvaluateAsync<bool>(expression), message ?? expression);

    await page.GotoAsync(Url(site) + "index.html?seed=-11");
    await page.WaitForSelectorAsync("body[data-ready]");
    await Expect(page.Locator("body")).ToHaveAttributeAsync("data-seed", "-11");
    await Expect(page.Locator("h1")).ToHaveTextAsync(Path.GetFileName(project));
    await Expect(page.Locator("#action")).ToHaveTextAsync("Rescue");
    await Expect(page.Locator("#mode")).ToHaveTextAsync("Live");
    await page.Keyboard.PressAsync("m");
    await Expect(page.Locator("#mute")).ToHaveAttributeAsync("aria-pressed", "true");
    await page.Keyboard.PressAsync("Space");
    var tick = int.Parse((await page.Locator("#tick").TextContentAsync())!.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]);
    await page.WaitForFunctionAsync("t => Number(document.querySelector('#tick').textContent.split(' ')[1]) > t", tick);
    await True("started() === 0");
    // The screen stays on while the game plays and may dim while it is paused.
    await True("locks === 1");
    await page.Keyboard.PressAsync("p");
    await page.WaitForFunctionAsync("locks === 0");
    await page.Keyboard.PressAsync("p");
    await page.WaitForFunctionAsync("locks === 1");
    await page.Locator("#mute").ClickAsync();
    await Expect(page.Locator("#mute")).ToHaveAttributeAsync("aria-pressed", "false");

    // A pending Web Audio request must not queue old sounds. Keep the real
    // Web Audio graph and control when the simulated permission decision arrives.
    await page.GotoAsync(Url(site) + "index.html?tick=195");
    await page.WaitForSelectorAsync("body[data-ready]");
    await page.EvaluateAsync("window.blockSound = true");
    await page.Locator("#switch").ClickAsync();
    await page.Keyboard.PressAsync("Space");
    await Expect(page.Locator("#mode")).ToHaveTextAsync("Cleared", new() { Timeout = 20000 });
    // The page asks to resume once its worklet module has loaded, which can take longer than the rescue.
    await page.WaitForFunctionAsync("attempts > 0");
    await True("contexts === 1 && attempts === 1 && !started()");
    await page.EvaluateAsync("denySound()");
    var mute = page.Locator("#mute");
    await Expect(mute).ToHaveAttributeAsync("aria-pressed", "true");
    await Expect(mute).ToHaveAttributeAsync("aria-label", "Retry sound");
    await page.EvaluateAsync("window.blockSound = false");
    await mute.ClickAsync();
    await page.WaitForFunctionAsync("audio.state === \"running\"");
    await Expect(mute).ToHaveAttributeAsync("aria-pressed", "false");
    await True("!started()");
    // Reset and miss the first rescue. Only this new effect should start.
    await page.Locator("#restart").ClickAsync();
    await page.Locator("canvas").FocusAsync();
    await page.Keyboard.PressAsync("Space");
    await page.WaitForFunctionAsync("started() > 0");
    await page.WaitForFunctionAsync("peaks.some(p => p > 0)");
    await True("contexts === 1 && started() === 1");

    await page.GotoAsync(Url(site) + "index.html?tick=195&replay=1");
    await Expect(page.Locator("#mode")).ToHaveTextAsync("Cleared", new() { Timeout = 30000 });
    await True("contexts === 0 && started() === 0", "Autoplay must be silent");

    // The page records where its frames' time went, as the desktop does.
    await page.GotoAsync(Url(site) + "index.html?tick=150&replay=1&trace-frames=1");
    await Expect(page.Locator("#mode")).ToHaveTextAsync("Cleared", new() { Timeout = 30000 });
    var trace = JsonNode.Parse(await page.EvaluateAsync<string>("JSON.stringify(mantisFrameTrace())"))!;
    Check.Equal("mantis-frame-trace/1", (string)trace["format"]!);
    Check.That((int)trace["presented"]! > 5 && (int)trace["ticks"]! >= 45 && (int)trace["poses"]!["unique"]! > 5, trace);
    Check.That((double)trace["phaseMs"]!["simulation"]! >= 0 && trace["slowest"]!.AsArray().Count > 0, trace);
    Check.That((string)trace["presentTiming"]! == "estimated" && (string)trace["gpuTiming"]! is "timestamps" or "unsupported", trace);
    Check.Equal((string)trace["gpuTiming"]! == "unsupported", trace["unsupported"]!["gpuMs"] is not null);

    await page.GotoAsync(Url(report) + (string)report["pinned"]!);
    await page.Locator("#after .play").ClickAsync();
    await page.WaitForSelectorAsync("body[data-ready]");
    await Expect(page.Locator("body")).ToHaveAttributeAsync("data-seed", "45");
    await Expect(page.Locator("#check")).ToContainTextAsync("Matches trace");
    await Expect(page.Locator("#tick")).ToHaveTextAsync("Tick 195");
    // Reload the pinned play link with readable frames. Headless browsers cannot read a WebGPU canvas.
    await page.GotoAsync(Browser.Capture(page.Url));
    await page.WaitForSelectorAsync("body[data-ready]");
    await Expect(page.Locator("#check")).ToContainTextAsync("Matches trace");
    await Expect(page.Locator("#tick")).ToHaveTextAsync("Tick 195");
    var scene = await Browser.FramePng(page);
    Check.That(Rgb.FromPng(scene).HasMoreColorsThan(16), "Missing rendered scene");
    await page.Locator("canvas").FocusAsync();
    var flat = await Browser.FrameAfter(page, () => page.Keyboard.PressAsync("v"));
    await Expect(page.Locator("#flat")).ToHaveAttributeAsync("aria-pressed", "true");
    await Expect(page.Locator("#tick")).ToHaveTextAsync("Tick 195");
    Check.That(!flat.SequenceEqual(scene), "The flat view drew the same frame");
    // Take over and finish after the static files have loaded, with no server available.
    await page.Context.SetOfflineAsync(true);
    await True("!navigator.onLine");
    await page.Locator("#switch").ClickAsync();
    // Sounds before the worklet opens are dropped on purpose.
    await page.WaitForFunctionAsync("window.mantisAudio() && audio.state === 'running'");
    await page.Keyboard.PressAsync("Space");
    await Expect(page.Locator("#mode")).ToHaveTextAsync("Cleared", new() { Timeout = 20000 });
    await page.WaitForFunctionAsync("started() > 0 && peaks.some(p => p > 0)");
    await True("contexts === 1", "Missing rescue sound");

    await page.Context.SetOfflineAsync(false);
    // Corrupt an idle frame well before the seek. The player must reject it.
    var directory = (string)report["directory"]!;
    var recorded = JsonNode.Parse(File.ReadAllText(Path.Combine(directory, (string)report["after"]!)))!;
    var player = recorded["frames"]![7]!["state"]!["player"]!;
    player["x"] = (double)player["x"]! + 1;
    var data = Encoding.UTF8.GetBytes(recorded.ToJsonString());
    var name = Convert.ToHexStringLower(SHA256.HashData(data)) + ".json";
    File.WriteAllBytes(Path.Combine(directory, name), data);
    await page.GotoAsync(Url(report) + (string)report["web"]! + "index.html?tick=195&trace=../" + name);
    await Expect(page.Locator("#notice.error")).ToContainTextAsync("tick 7", new() { Timeout = 30000 });
    await Expect(page.Locator("#switch")).ToBeHiddenAsync();
    Check.That(errors.Count == 0, string.Join('\n', errors));
}
