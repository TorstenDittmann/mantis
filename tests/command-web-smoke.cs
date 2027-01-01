// Compare Outpost's headless command trace to a real browser, then take control.
// Usage: dotnet run tests/command-web-smoke.cs -- [FOLDER]
// FOLDER is a web export of samples/Outpost, artifacts/outpost by default.
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

var source = Path.GetFullPath(args.Length > 0 ? args[0] : Path.Combine(Repo.Root, "artifacts", "outpost"));
var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
const string Inspect = """
    async () => {
        const runtime = getDotnetRuntime(0)
        const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
        window.snapshot = () => JSON.parse(Mantis.Web.Program.Snapshot())
    }
    """;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-command-web-");
    var root = scratch.Path;
    CopyTree(source, Path.Combine(root, "play"));
    var output = Path.Combine(root, "run.json");
    var run = Command.Run("dotnet", [Repo.Cli, "run", "--project", Path.Combine(Repo.Root, "samples", "Outpost"), "--verify", "--expect-complete", "--save", output],
        timeout: TimeSpan.FromSeconds(600));
    Check.That(run.Code == 0, run.Error);
    var review = Command.Run("dotnet", [Repo.Cli, "review", output, output, "--tick", 225, "--out", Path.Combine(root, "review")], timeout: TimeSpan.FromSeconds(600));
    Check.That(review.Code == 0, review.Error);
    var data = File.ReadAllBytes(output);
    var name = Convert.ToHexStringLower(SHA256.HashData(data)) + ".json";
    File.Move(output, Path.Combine(root, name));
    var frames = JsonNode.Parse(data)!["frames"]!.AsArray();
    await using var site = await StaticSite.Start(root);
    // Draw offscreen. Software WebGPU in headless Chromium presents a canvas slowly enough to stall input.
    await CheckPages($"{site.Url}play/index.html?tick=68&trace=../{name}&capture=1", frames, $"{site.Url}review/index.html");
    Console.WriteLine("Passed browser command replay, seeking, takeover, key edges, look, gamepad, persistent bindings and restricted embed checks.");
});

static async Task<JsonNode> Json(IFrame frame, string expression) =>
    JsonNode.Parse(await frame.EvaluateAsync<string>($"JSON.stringify({expression})"))!;

static void Same(JsonNode? expected, JsonNode? actual) =>
    Check.That(JsonNode.DeepEquals(expected, actual), $"{actual?.ToJsonString()} != {expected?.ToJsonString()}");

static async Task CheckProfile(IBrowser browser, string url, JsonArray frames)
{
    // The browser runs the desktop's C# renderer, so its profile has the native fields and budgets.
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 720, Height = 480 } });
    page.SetDefaultTimeout(90000);
    var errors = Browser.Errors(page);
    foreach (var (preset, edge) in new[] { ("review", 1024), ("standard", 2048), ("cinematic", 2048) })
    {
        var queue = preset == "review" ? "&queue-limit=1" : "";
        await page.GotoAsync(url + "&profile=1&quality=" + preset + queue);
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
        // Count the WebGPU calls for the next step independently of the C# upload planner.
        await page.EvaluateAsync("""
            () => {
                const write = GPUQueue.prototype.writeBuffer
                window.writes = {bytes: 0, count: 0}
                GPUQueue.prototype.writeBuffer = function(buffer, offset, data, start = 0, size) {
                    const unit = data.BYTES_PER_ELEMENT ?? 1
                    writes.bytes += size === undefined ? data.byteLength - start * unit : size * unit
                    writes.count++
                    return write.apply(this, arguments)
                }
            }
            """);
        await page.Locator("#step").ClickAsync();
        await page.WaitForFunctionAsync("window.mantisProfile?.tick === 69");
        Check.Equal(preset == "review" ? 1 : 2, await page.EvaluateAsync<int>("window.mantisRenderer.queueLimit"));
        var pair = JsonNode.Parse(await page.EvaluateAsync<string>("""
            async () => {
                const runtime = getDotnetRuntime(0)
                const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
                return JSON.stringify([mantisProfile, JSON.parse(Mantis.Web.Program.Snapshot())])
            }
            """))!;
        JsonNode profile = pair[0]!, state = pair[1]!;
        Same(frames[69], state);
        var samples = (int)profile["quality"]!["samples"]!;
        Check.That(preset != "cinematic" ? samples == 1 : samples is 1 or 2 or 4, profile);
        Same(new JsonObject { ["preset"] = preset, ["shadowSize"] = edge, ["samples"] = samples }, profile["quality"]);
        Check.That(!string.IsNullOrEmpty((string?)profile["driver"]) && (double)profile["simulationMs"]! >= 0 && (double)profile["submissionMs"]! >= 0, profile);
        Same(new JsonArray("shadow", "opaque", "hud"), profile["stages"]);
        int width = (int)profile["width"]!, height = (int)profile["height"]!;
        Check.That(width > 0 && height > 0, profile);
        var textures = profile["textures"]!;
        if (samples == 1)
        {
            Check.That((int)profile["targetCount"]! == 3 && (int)textures["targetCount"]! == 3, profile);
            Check.That((long)textures["targetBytes"]! == 4L * (edge * edge + 2 * width * height), profile);
        }
        Check.That((long)textures["atlasBytes"]! > 0 && (long)profile["geometryBytes"]! > 0 && (long)profile["uploadedBytes"]! >= 0, profile);
        var transfers = profile["transfers"]!;
        var writes = await Json(page.MainFrame, "window.writes");
        Check.Equal((long)writes["bytes"]!, (long)transfers["queueWriteBytes"]!);
        Check.Equal((long)writes["count"]!, (long)transfers["queueWrites"]!);
        Check.Equal((long)transfers["stagingBytes"]! + (long)transfers["uniformBytes"]!, (long)writes["bytes"]!);
        Check.That((long)transfers["uniformBytes"]! > 0, transfers);
        var active = profile["passes"]!.AsObject().Select(p => p.Value).Where(v => v is JsonObject).ToList();
        Check.That(active.Sum(p => (long)p!["triangles"]!) == (long)profile["triangles"]! && (long)profile["triangles"]! > 0, profile);
        Check.That(active.Sum(p => (long)p!["drawCalls"]!) == (long)profile["drawCalls"]! && (long)profile["drawCalls"]! > 0, profile);
        // Browsers may have no timestamps, and the first ones arrive with a later draw. Missing times are null, never zero.
        string? gpuStatus = (string?)profile["gpuStatus"];
        Check.That(gpuStatus is "timestamps" or "pending" or "unsupported" && (gpuStatus == "timestamps") == (profile["gpuReason"] is null), profile);
        foreach (var name in new[] { "shadow", "color", "overlay" })
        {
            var timing = profile["passes"]![name]!;
            Check.That((double)timing["cpuMs"]! >= 0 && (double)timing["cpuMs"]! <= (double)profile["submissionMs"]!
                && (timing["gpuMs"] is null || gpuStatus == "timestamps" && (double)timing["gpuMs"]! >= 0), profile);
        }
        Console.WriteLine($"Verified WebGPU {preset} at tick 69, {samples} sample(s), {width}x{height}.");
    }
    Check.That(errors.Count == 0, string.Join('\n', errors));
    await page.CloseAsync();
}

async Task CheckRestrictedEmbed(IBrowser browser, string url, string sameOrigin, JsonArray frames)
{
    // Embed the real export with no allow-pointer-lock token and deny controller access.
    // Keep the same origin for loading the runtime, the trace and the game's bindings.
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 800, Height = 540 } });
    page.SetDefaultTimeout(90000);
    var errors = Browser.Errors(page);
    await page.Clock.InstallAsync(new() { TimeDate = start });
    await page.GotoAsync(sameOrigin);
    await page.SetContentAsync($"""
        <iframe width="640" height="400" sandbox="allow-scripts allow-same-origin"
                allow="gamepad 'none'" src="{url}&quality=review"></iframe>
        """);
    var game = page.Frames[^1];
    await game.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await game.Locator("#notice.error").CountAsync() == 0, await game.Locator("#notice").InnerTextAsync());
    await Expect(game.Locator("#check")).ToContainTextAsync("Matches trace");
    await page.Clock.PauseAtAsync(start.AddHours(1));
    await game.EvaluateAsync(Inspect);
    Check.That(await game.EvaluateAsync<bool>("""
        () => {
            try { navigator.getGamepads() }
            catch (error) { return error.name === 'SecurityError' }
            return false
        }
        """));

    async Task<JsonNode> Snapshot()
    {
        await page.Clock.FastForwardAsync(17);
        return await Json(game, "snapshot()");
    }

    Same(frames[68], await Json(game, "snapshot()"));
    var box = (await game.Locator("canvas").BoundingBoxAsync())!;
    int x = (int)(box.X + box.Width / 2), y = (int)(box.Y + box.Height / 2);
    await page.Mouse.MoveAsync(x, y);
    await page.Mouse.DownAsync();
    await Expect(game.Locator("#look-hint")).ToHaveTextAsync("Drag to look");
    await Expect(game.Locator("#mode")).ToHaveTextAsync("Live");
    Check.That(await game.EvaluateAsync<bool>("document.pointerLockElement === null"));
    await page.Clock.FastForwardAsync(17); // First frame establishes the simulation clock.
    var aimed = await Snapshot();
    Check.That((int)aimed["tick"]! == 69, aimed);
    Same(JsonNode.Parse("""{"held": ["fire"], "pressed": ["fire"]}"""), aimed["input"]);
    await page.Mouse.MoveAsync(x + 30, y - 12);
    var turned = await Snapshot();
    Same(JsonNode.Parse("""{"held": ["fire"], "lookX": 0.06, "lookY": 0.024}"""), turned["input"]);
    foreach (var (axis, delta) in new[] { ("yaw", .06), ("pitch", .024) })
    {
        var actual = (double)turned["state"]!["player"]![axis]! - (double)aimed["state"]!["player"]![axis]!;
        Check.That(Math.Abs(actual - delta) < .0002, (axis, actual));
    }
    // Release outside the iframe. Hovering back must neither fire nor turn.
    await page.Mouse.MoveAsync(760, 500);
    await page.Mouse.UpAsync();
    Same(new JsonArray("fire"), (await Snapshot())["input"]!["released"]);
    await page.Mouse.MoveAsync(x, y);
    Same(new JsonObject(), (await Snapshot())["input"]);
    await game.Locator("#switch").PressAsync("Enter");
    Same(frames[0], await Json(game, "snapshot()"));
    await Expect(game.Locator("#check")).ToContainTextAsync("Matches trace");
    Check.That(errors.Count == 0, string.Join('\n', errors));
    await page.CloseAsync();
}

async Task CheckPages(string url, JsonArray frames, string report)
{
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 800, Height = 540 } });
    page.SetDefaultTimeout(90000);
    var errors = Browser.Errors(page);
    await page.GotoAsync(report);
    await Expect(page.Locator("#before dd.input")).ToContainTextAsync("pressed jump");
    await Expect(page.Locator("#after dd.input")).ToContainTextAsync("held jump + sprint");
    Check.Equal(0, await page.Locator("dd.input.changed").CountAsync());
    Check.That(!await page.EvaluateAsync<bool>("document.body.scrollWidth > innerWidth"));
    await page.Locator("#back").ClickAsync();
    await Expect(page.Locator("#before dd.input")).ToHaveTextAsync("moveY 1 · held sprint");
    await page.Clock.InstallAsync(new() { TimeDate = start });
    await page.GotoAsync(url);
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    await Expect(page.Locator("#check")).ToContainTextAsync("Matches trace");
    await Expect(page.Locator("#depth")).ToBeHiddenAsync();
    await page.Clock.PauseAtAsync(start.AddHours(1));
    await page.EvaluateAsync(Inspect);

    async Task<JsonNode> Snapshot(int ms = 0)
    {
        if (ms > 0)
            await page.Clock.FastForwardAsync(ms);
        return await Json(page.MainFrame, "snapshot()");
    }
    async Task Input(int ms, string expected) => Same(JsonNode.Parse(expected), (await Snapshot(ms))["input"]);

    // Inspect C# state and command edges, independently of rendering speed.
    Same(frames[68], await Snapshot());
    Check.That(await page.EvaluateAsync<bool>("window.mantisProfile === undefined"));
    await page.Locator("#step").ClickAsync();
    Same(frames[69], await Snapshot());
    await page.Locator("#seek").FillAsync("60");
    Same(frames[60], await Snapshot());
    await page.Locator("#switch").ClickAsync();
    await page.Clock.FastForwardAsync(17); // First frame establishes the simulation clock.
    foreach (var key in new[] { "w", "d", "Shift", "q" })
        await page.Keyboard.DownAsync(key);
    await page.Keyboard.PressAsync("f");
    var frame = await Snapshot(17);
    Check.That((int)frame["tick"]! == 61 && (bool)frame["state"]!["door"]!["open"]!, frame);
    Same(JsonNode.Parse("""{"moveX": 1, "moveY": 1, "lean": -1, "held": ["sprint"], "pressed": ["sprint", "interact"], "released": ["interact"]}"""), frame["input"]);
    frame = await Snapshot(100);
    Check.That((int)frame["tick"]! == 67, frame);
    Same(JsonNode.Parse("""{"moveX": 1, "moveY": 1, "lean": -1, "held": ["sprint"]}"""), frame["input"]);
    await page.EvaluateAsync("window.dispatchEvent(new Event('blur'))");
    await Input(17, """{"released": ["sprint"]}""");
    foreach (var key in new[] { "w", "d", "Shift", "q" })
        await page.Keyboard.UpAsync(key);
    await page.EvaluateAsync("window.dispatchEvent(new Event('focus'))");
    await Input(17, "{}");

    // A physical button can have several aliases. Its release occurs only once.
    await page.Keyboard.DownAsync("Control");
    await page.Keyboard.DownAsync("c");
    await page.Keyboard.UpAsync("Control");
    await Input(17, """{"held": ["crouch"], "pressed": ["crouch"]}""");
    await page.Keyboard.UpAsync("c");
    await Input(17, """{"released": ["crouch"]}""");

    await page.Mouse.MoveAsync(230, 170);
    await page.Mouse.DownAsync();
    await page.Mouse.DownAsync(new() { Button = MouseButton.Right });
    var aimed = await Snapshot(17);
    Same(new JsonArray("aim", "fire"), aimed["input"]!["held"]);
    await page.EvaluateAsync("window.dispatchEvent(new MouseEvent('mousemove', {movementX: 30, movementY: -12}))");
    var turned = await Snapshot(100);
    Same(JsonNode.Parse("""{"held": ["aim", "fire"]}"""), turned["input"]);
    foreach (var (axis, delta) in new[] { ("yaw", .06), ("pitch", .024) })
    {
        var actual = (double)turned["state"]!["player"]![axis]! - (double)aimed["state"]!["player"]![axis]!;
        Check.That(Math.Abs(actual - delta) < .0002, (axis, actual));
    }
    await page.Mouse.UpAsync(new() { Button = MouseButton.Right });
    await page.Mouse.UpAsync();
    await page.Keyboard.PressAsync("Escape");
    await Input(17, """{"released": ["aim", "fire"]}""");
    Check.That(await page.EvaluateAsync<bool>("document.pointerLockElement === null"));

    // Standard controller polling works in headless Chromium without hardware.
    await page.EvaluateAsync("""
        () => {
            const buttons = Array.from({length: 16}, (_, i) => ({value: [0,5,7].includes(i) ? 1 : 0}))
            window.pads = [{connected: true, mapping: 'standard', axes: [.59, -1, 1, .1], buttons}]
            Object.defineProperty(navigator, 'getGamepads', {value: () => window.pads})
        }
        """);
    var data = (await Snapshot(17))["input"]!.AsObject();
    Check.That(Math.Abs((double)data["moveX"]! - .5) < .00001, data);
    Check.That(Math.Abs((double)data["lookX"]! - .05) < .00001, data);
    data.Remove("moveX");
    data.Remove("lookX");
    Same(JsonNode.Parse("""{"moveY": 1, "lean": 1, "held": ["jump", "fire"], "pressed": ["jump", "fire"]}"""), data);
    await page.EvaluateAsync("window.pads = []");
    await Input(17, """{"released": ["jump", "fire"]}""");
    await page.Locator("#switch").PressAsync("Enter");
    Same(frames[0], await Snapshot());
    // Mirror the native key and controller remaps. Reject a collision until
    // the player explicitly confirms the exchange.
    await page.Locator("#keys").ClickAsync();
    await page.Locator("[data-control=KeyW]").SelectOptionAsync("KeyI");
    await page.Locator("[data-control=KeyR]").SelectOptionAsync("KeyJ");
    await page.Locator("[data-control=Space]").SelectOptionAsync("KeyF");
    await Expect(page.Locator("#binding-message")).ToContainTextAsync("controls Interact");
    await page.Locator("#cancel-swap").ClickAsync();
    await Expect(page.Locator("[data-control=Space]")).ToHaveValueAsync("Space");
    await page.Locator("#controller-tab").ClickAsync();
    await page.Locator("[data-control=PadSouth]").SelectOptionAsync("PadWest");
    await page.Locator("#swap").ClickAsync();
    await Expect(page.Locator("#binding-message")).ToContainTextAsync("Saved");
    await page.Locator("#bindings form button").ClickAsync();

    // Give .NET's startup timers real time again during navigation.
    await page.Clock.ResumeAsync();
    await page.GotoAsync(url);
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    await page.Clock.PauseAtAsync(start.AddHours(2));
    await page.EvaluateAsync(Inspect);
    Same(frames[68], await Snapshot());
    Check.That(await page.EvaluateAsync<bool>("window.mantisProfile === undefined"));
    await page.Locator("#step").ClickAsync();
    Same(frames[69], await Snapshot());
    await page.Locator("#switch").ClickAsync();
    await page.Clock.FastForwardAsync(17);
    await page.Keyboard.DownAsync("w");
    await page.Keyboard.PressAsync("r");
    await Input(17, "{}");
    await page.Keyboard.UpAsync("w");
    await page.Keyboard.DownAsync("i");
    await page.Keyboard.DownAsync("j");
    await Input(17, """{"moveY": 1, "held": ["reload"], "pressed": ["reload"]}""");
    await page.EvaluateAsync("""
        Object.defineProperty(navigator, 'getGamepads', {value: () =>
            [{connected: true, mapping: 'standard', axes: [], buttons: [{value: 1}]}]})
        """);
    await page.Keyboard.UpAsync("i");
    await Snapshot(17);
    await page.Keyboard.UpAsync("j");
    await Input(17, """{"held": ["reload"]}""");
    await page.Locator("#keys").ClickAsync();
    await page.Locator("#reset-bindings").ClickAsync();
    await Expect(page.Locator("[data-control=KeyW]")).ToBeVisibleAsync();
    Check.That(!await page.EvaluateAsync<bool>("Object.keys(localStorage).some(k => k.startsWith('mantis.bindings.'))"));
    Check.That(errors.Count == 0, string.Join('\n', errors));
    await page.CloseAsync();
    await CheckProfile(browser, url, frames);
    await CheckRestrictedEmbed(browser, url, report, frames);
}

static void CopyTree(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (var directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, directory)));
    foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        File.Copy(file, Path.Combine(target, Path.GetRelativePath(source, file)));
}
