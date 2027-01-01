// Slow the Locked Gate down as an agent would, and compare both versions through MCP, native captures, a pinned review and
// the web build under a subpath.
// Usage: dotnet run tests/web-smoke.cs
// CI web: Check MCP, pinned replay links and browser takeover
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using static Microsoft.Playwright.Assertions;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-web-");
    var project = Path.Combine(scratch.Path, "LockedGate");
    CopySample(Path.Combine(Repo.Root, "samples", "LockedGate"), project);
    var artifacts = Path.Combine(project, "artifacts", "agent");
    var (review, pinned, export) = CreateReview(project);
    await using var site = await StaticSite.Start(artifacts);
    await CheckPages(artifacts, site.Url, review, pinned, export);
    Console.WriteLine("Passed replay, inspection, native capture, pinned review, takeover and standalone web checks.");
});

static void CopySample(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (var file in Directory.GetFiles(source))
        File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
    foreach (var folder in Directory.GetDirectories(source).Where(f => Path.GetFileName(f) is not ("bin" or "obj" or "artifacts")))
        CopySample(folder, Path.Combine(target, Path.GetFileName(folder)));
}

// Drive the real stdio endpoint, including its file boundaries and JSON envelopes.
(JsonNode Review, JsonNode Offline, JsonNode Site) CreateReview(string project)
{
    using var server = Mcp.Start(project);
    JsonNode Call(string name, JsonObject arguments)
    {
        var clock = Stopwatch.StartNew();
        var result = server.Call(name, arguments);
        Console.WriteLine($"{name} took {clock.Elapsed.TotalSeconds:F3}s");
        Check.That(!(bool)result["isError"]!, result["content"]![0]!["text"]);
        if (arguments["includeImage"] is not null)
        {
            var png = Convert.FromBase64String((string)result["content"]![1]!["data"]!);
            Check.That(png.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }));
        }
        return result["structuredContent"]!;
    }

    server.Initialize("mantis-test", "2025-11-25");
    var left = (string)Call("run", new() { ["verify"] = true, ["expectComplete"] = true })["runId"]!;
    // The gate takes twice as long after this edit.
    string source = Path.Combine(project, "Game.cs"), code = File.ReadAllText(source);
    Check.That(code.Contains("OpeningTicks = 15;"), source);
    File.WriteAllText(source, code.Replace("OpeningTicks = 15;", "OpeningTicks = 30;"));
    var right = (string)Call("run", new() { ["verify"] = true })["runId"]!;
    JsonObject Pair(JsonObject? extra = null)
    {
        var pair = new JsonObject { ["before"] = left, ["after"] = right };
        foreach (var (key, value) in extra ?? [])
            pair[key] = value?.DeepClone();
        return pair;
    }
    Check.Equal(150, (int)Call("compare", Pair())["difference"]!["tick"]!);
    var gate = Call("inspect", new() { ["runId"] = right, ["objectId"] = "gate", ["tick"] = 165 });
    Check.Equal("opening", (string?)gate["lastRejection"]!["event"]!["reason"]);
    var offline = Call("review", Pair(new() { ["tick"] = 165 }));
    Check.That(!Truthy(offline["web"]), offline);
    // A capture draws the game as it is now, so each run needs its own version.
    JsonNode Shot(string id) => Call("capture", new() { ["runId"] = id, ["tick"] = 165, ["includeImage"] = true });
    var late = Shot(right);
    File.WriteAllText(source, code);
    var early = Shot(left);
    File.WriteAllText(source, code.Replace("OpeningTicks = 15;", "OpeningTicks = 30;"));
    JsonNode[] shots = [early, late];
    Check.That(shots.All(s => ((string)s["driver"]!).Contains("llvmpipe", StringComparison.OrdinalIgnoreCase)), string.Join(',', shots));
    var site = Call("export_web", []);
    var report = Call("review", Pair(new()
    {
        ["tick"] = 165, ["webId"] = (string)site["webId"]!, ["beforeCaptureId"] = (string)shots[0]["captureId"]!,
        ["afterCaptureId"] = (string)shots[1]["captureId"]!,
    }));
    foreach (var directory in new[] { (string)site["directory"]!, Path.Combine((string)report["directory"]!, (string)report["web"]!) })
        foreach (var notice in new[] { "MIT.txt", "brotli.txt", "vgpu.txt", "webgpu-headers.txt", "DOTNET.txt", "THIRD-PARTY-NOTICES.txt" })
            Check.That(File.Exists(Path.Combine(directory, notice)), notice);
    Check.Equal(0, server.Close(TimeSpan.FromSeconds(20)));
    return (report, offline, site);
}

static bool Truthy(JsonNode? node) => node switch
{
    null => false,
    JsonValue v when v.TryGetValue<bool>(out var b) => b,
    JsonValue v when v.TryGetValue<string>(out var s) => s.Length > 0,
    _ => true,
};

async Task CheckPages(string artifacts, string url, JsonNode report, JsonNode offline, JsonNode site)
{
    string Url(JsonNode directory, string path) =>
        url + Path.GetRelativePath(artifacts, (string)directory!).Replace('\\', '/') + "/" + path;

    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1200, Height = 800 } });
    page.SetDefaultTimeout(45000);
    var errors = Browser.Errors(page);
    await page.GotoAsync(Url(offline["directory"]!, (string)offline["pinned"]!));
    await Expect(page.Locator("#after .play")).ToBeHiddenAsync();
    await Expect(page.Locator("#values")).ToContainTextAsync("opensAt");
    await page.Locator("#first").ClickAsync();
    await Expect(page.Locator("#tick")).ToHaveValueAsync("150");
    await page.GotoAsync(Url(report["directory"]!, (string)report["url"]!));
    await Expect(page.Locator("#tick")).ToHaveValueAsync("165");
    await page.WaitForFunctionAsync("Array.from(document.images).every(i => i.naturalWidth === 1280)");
    await Expect(page.Locator("#values")).ToContainTextAsync("180");
    await page.ScreenshotAsync(new() { Path = Path.Combine(artifacts, "review.png"), FullPage = true });

    await page.Locator("#after .play").ClickAsync();
    await page.WaitForSelectorAsync("body[data-ready]");
    await Expect(page.Locator("#check")).ToContainTextAsync("Matches trace");
    await Expect(page.Locator("#tick")).ToHaveTextAsync("Tick 165");
    Console.WriteLine(await page.EvaluateAsync<string>("""
        () => JSON.stringify({
            readyMs: performance.getEntriesByName('mantis-ready')[0].startTime,
            decodedBytes: performance.getEntriesByType('resource').reduce((n, r) => n + r.decodedBodySize, 0)
        })
        """));
    await page.Keyboard.PressAsync("v");
    await Expect(page.Locator("#flat")).ToHaveAttributeAsync("aria-pressed", "true");
    await Expect(page.Locator("#tick")).ToHaveTextAsync("Tick 165");
    await page.Locator("#switch").ClickAsync();
    await page.WaitForFunctionAsync("Number(document.querySelector('#tick').textContent.split(' ')[1]) >= 180");
    for (var i = 0; i < 3; i++)
        await page.Keyboard.PressAsync("ArrowRight");
    await Expect(page.Locator("#mode")).ToHaveTextAsync("Cleared", new() { Timeout = 30000 });

    await page.GotoAsync(Url(site["directory"]!, "index.html"));
    await page.WaitForSelectorAsync("body[data-ready]");
    await Expect(page.Locator("#mode")).ToHaveTextAsync("Live");
    foreach (var key in new[] { "s", "w", "Space" })
        await page.Keyboard.PressAsync(key);
    // Wait for the queued use action and enough simulation ticks to clear
    // the gate even when the software renderer presents only a few frames.
    var startTick = int.Parse((await page.Locator("#tick").TextContentAsync())!.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]);
    await page.WaitForFunctionAsync("t => Number(document.querySelector('#tick').textContent.split(' ')[1]) >= t", startTick + 40);
    for (var i = 0; i < 3; i++)
        await page.Keyboard.PressAsync("d");
    await Expect(page.Locator("#mode")).ToHaveTextAsync("Cleared", new() { Timeout = 30000 });
    await page.Keyboard.PressAsync("r");
    await Expect(page.Locator("#mode")).ToHaveTextAsync("Live");
    Check.That(errors.Count == 0, string.Join('\n', errors));
}
