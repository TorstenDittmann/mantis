// Seat players on a keyboard and several controllers in the real desktop window and in a real browser export, unplug a
// controller, and replay what everyone did.
// Usage: dotnet run tests/party-smoke.cs -- [--out NEW_DIRECTORY]
// CI input: Join a split screen with several controllers, unplug one and replay the live run
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using static Microsoft.Playwright.Assertions;

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "party-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-party-");
    var root = scratch.Path;
    string native = Path.Combine(root, "native"), web = Path.Combine(root, "web");
    Project(native, native: true);
    Project(web, native: false);
    // The export builds elsewhere, so both can run at once.
    var export = Task.Run(() => Cli(root, "export", "web", "--project", web, "--out", Path.Combine(root, "site"), "--no-aot"));
    Desktop(native, output);
    await export;
    await using var site = await StaticSite.Start(root);
    await Web($"{site.Url}site/?capture=1&quality=review", web, root, output);
});

static void Project(string directory, bool native)
{
    Directory.CreateDirectory(Path.Combine(directory, "Assets"));
    File.WriteAllText(Path.Combine(directory, "Assets", "manifest.json"), "{}");
    File.Copy(Path.Combine(Repo.Tests, "party-fixture.cs"), Path.Combine(directory, "Game.cs"));
    var source = File.ReadAllText(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"));
    if (native)
    {
        File.Copy(Path.Combine(Repo.Tests, "party-native.cs"), Path.Combine(directory, "Devices.cs"));
        source = source.Replace("</ItemGroup>", """

                    <ProjectReference Include="$(MantisRoot)/src/Mantis.Native/Mantis.Native.csproj" />
                </ItemGroup>
            """);
    }
    File.WriteAllText(Path.Combine(directory, "Game.csproj"), source);
}

static JsonNode Run(string file, object[] options, string folder, string? probe = null)
{
    var environment = new Dictionary<string, string>
    {
        ["MANTIS_ROOT"] = Repo.Root, ["XDG_RUNTIME_DIR"] = folder, ["XDG_DATA_HOME"] = Path.Combine(folder, "data")
    };
    if (probe != null)
        (environment["MANTIS_VIDEO_DRIVER"], environment["MANTIS_AUDIO_DRIVER"], environment["MANTIS_PROBE"]) = ("x11", "dummy", probe);
    var result = Command.Run(probe != null ? "xvfb-run" : "dotnet", probe != null ? ["-a", "dotnet", file, .. options] : [file, .. options],
        folder, environment, timeout: TimeSpan.FromSeconds(probe != null ? 60 : 400), unset: probe == null ? ["MANTIS_PROBE"] : null);
    Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
    return JsonNode.Parse(result.Output)!;
}

static JsonNode Cli(string folder, params object[] options) => Run(Repo.Cli, options, folder);

static JsonArray Ticks(JsonNode result) => result["state"]!["probe"]!["ticks"]!.AsArray();
static string Seats(JsonNode tick) => string.Join(' ', tick["seats"]!.AsArray().Select(s => (string)s!));
static double Move(JsonNode tick, int player, string axis = "moveX") => (double?)tick["players"]![player]![axis] ?? 0;

// Give the inputs of a live run to the CPU host as a recording. It has to end in the same state.
static void Replays(string project, string folder, JsonNode live)
{
    var ticks = Ticks(live);
    var inputs = new JsonArray([.. ticks.Select((t, i) => (JsonNode)new JsonObject { ["tick"] = i + 1, ["input"] = t!.DeepClone() })]);
    string path = Path.Combine(folder, $"{Path.GetFileName(project)}-inputs.json");
    File.WriteAllText(path, inputs.ToJsonString());
    var replayed = Cli(folder, "run", "--project", project, "--replay", path, "--until", ticks.Count, "--verify", "--trace");
    Check.Equal("mantis.game/3", (string?)replayed["format"]);
    Check.That(JsonNode.DeepEquals(live["state"], replayed["state"]), replayed["state"]);
}

// Each player's box is in the middle of their own view.
static void Views(Rgb picture)
{
    for (int i = 0; i < 4; i++)
    {
        var (r, g, b) = picture.Pixel((i % 2 * 2 + 1) * picture.Width / 4, (int)((i / 2 * 2 + 1.06) * picture.Height / 4));
        Check.That(i switch { 0 => r > g && r > b, 1 => b > r, 2 => g > r && g > b, _ => r > b && g > b }, (i, r, g, b));
    }
}

static void Desktop(string project, string? output)
{
    object[] size = ["--width", 640, "--height", 360, "--quality", "review"];
    var trace = Cli(project, "run", "--project", project, "--trace", "--verify");
    File.WriteAllText(Path.Combine(project, "trace.json"), trace.ToJsonString());
    string png = Path.Combine(project, "four.png");
    // A capture shows a view for each seat of the recording and names what is under a pixel of any of them.
    var shot = Cli(project, ["capture", "--project", project, "--from", "trace.json", "--tick", 15, "--out", png, .. size]);
    Check.That(JsonNode.DeepEquals(shot["state"], trace["frames"]![15]!["state"]));
    if (output != null) File.Copy(png, Path.Combine(output, "desktop.png"));
    var picture = Rgb.Load(png);
    Views(picture);
    (int, int)[] corners = [(0, 0), (320, 0), (0, 180), (320, 180)];
    for (int i = 0; i < 4; i++)
    {
        var pick = Cli(project, "pick", "--project", project, "--from", "trace.json", "--tick", 15, "--width", 640, "--height", 360,
            "--x", corners[i].Item1 + 160, "--y", corners[i].Item2 + 95);
        Check.Equal(($"player{i + 1}", i + 1), ((string?)pick["hit"]!["objectId"], (int?)pick["hit"]!["pane"]));
    }
    var ids = Cli(project, ["capture", "--project", project, "--from", "trace.json", "--tick", 15, "--out", Path.Combine(project, "ids.png"),
        "--pass", "object-ids", "--x", 480, "--y", 275, .. size]);
    Check.That(ids.ToJsonString().Contains("\"player4\"") && ids.ToJsonString().Contains("\"pane\":4"), ids);
    var audit = Cli(project, "audit", "--project", project, "--from", "trace.json", "--tick", 15);
    Check.Equal(4, audit["panes"]!.AsArray().Count);
    Cli(project, "check", "--project", project);
    Console.WriteLine("Passed desktop capture, pick, audit and debug pass of four views");

    var host = Path.Combine(project, "obj", "mantis", "desktop", "bin", "Release", Repo.TargetFramework, "Desktop.dll");
    var live = Run(host, ["play", "--width", 640, "--height", 360, "--quality", "review"], project, "party");
    var ticks = Ticks(live).Select(t => t!).ToArray();
    var seats = ticks.Select(Seats).Aggregate(new List<string>(), (list, s) => { if (list.Count == 0 || list[^1] != s) list.Add(s); return list; });
    Check.Equal("playing|playing playing playing|playing playing playing playing|playing playing away playing|playing playing playing playing",
        string.Join('|', seats));
    // While the third player is away, everyone else keeps moving.
    var away = ticks.Where(t => Seats(t) == "playing playing away playing").ToArray();
    Check.That(away.Length >= 4 && away.All(t => Move(t, 0) == 1 && Move(t, 1) == -1 && Move(t, 2, "moveY") == 0 && Move(t, 3) == 1), string.Join('\n', away.Select(t => t.ToJsonString())));
    Check.That(ticks.Any(t => Move(t, 2, "moveY") == 1));
    // The window lost focus: everyone lets go and nobody leaves.
    Check.That(ticks[^1]["players"]!.AsArray().All(p => p!["held"] == null && p["moveX"] == null), ticks[^1]);
    Replays(project, project, live);
    Console.WriteLine($"Passed desktop seats, an unplugged controller and the replay of {ticks.Length} live ticks");
}

static async Task Web(string url, string project, string root, string? output)
{
    var (playwright, browser) = await Browser.Launch(RenderProbe.SoftwareWebGpu);
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 800, Height = 540 } });
    page.SetDefaultTimeout(90000);
    var errors = Browser.Errors(page);
    var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    await page.Clock.InstallAsync(new() { TimeDate = start });
    await page.AddInitScriptAsync("""
        window.pads = []
        window.pad = (index, ...down) => ({ index, connected: true, mapping: 'standard', axes: [0, 0, 0, 0],
            buttons: Array.from({ length: 16 }, (_, i) => ({ value: down.includes(i) ? 1 : 0 })) })
        Object.defineProperty(navigator, 'getGamepads', { value: () => window.pads })
        // The browser reports a closed dialog with its next picture, which comes late on a slow device.
        window.addEventListener('close', e => {
            if (!e.isTrusted) return
            e.stopImmediatePropagation()
            window.reportClosed = () => e.target.dispatchEvent(new Event('close'))
        }, true)
        """);
    await page.GotoAsync(url);
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    await page.Clock.PauseAtAsync(start.AddHours(1));
    await page.EvaluateAsync("""
        async () => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            window.snapshot = () => Mantis.Web.Program.Snapshot()
        }
        """);
    async Task<JsonNode> After(int ms = 17)
    {
        await page.Clock.FastForwardAsync(ms);
        return JsonNode.Parse(await page.EvaluateAsync<string>("snapshot()"))!;
    }
    static JsonNode Last(JsonNode snapshot) => Ticks(snapshot)[^1]!;

    // Each player has their own bindings in the dialog, before anyone plays.
    await page.Locator("#keys").ClickAsync();
    await Expect(page.Locator("#binding-players button")).ToHaveCountAsync(4);
    await page.Locator("#binding-players button").Nth(1).ClickAsync();
    await page.Locator("#controller-tab").ClickAsync();
    await page.Locator("[data-control=PadSouth]").SelectOptionAsync("PadWest");
    await page.Locator("#swap").ClickAsync();
    await page.Locator("#binding-players button").Nth(0).ClickAsync();
    await Expect(page.Locator("[data-control=PadSouth]")).ToHaveValueAsync("PadSouth");
    Check.Equal(1, await page.EvaluateAsync<int>("Object.keys(localStorage).filter(k => k.startsWith('mantis.bindings.')).length"));
    await page.Locator("#bindings form button").ClickAsync();

    // A key pressed before the dialog reports that it closed already continues the game, and it goes on after the report.
    await page.WaitForFunctionAsync("window.reportClosed", null, new() { PollingInterval = 50 });
    await page.Keyboard.DownAsync("d");
    await page.EvaluateAsync("reportClosed()");
    await Expect(page.Locator("#play")).ToHaveAttributeAsync("aria-label", "Pause");
    await Expect(page.Locator("#mode")).ToHaveTextAsync("Live");
    // The first frame sets the simulation clock.
    await After();
    await page.EvaluateAsync("pads = [pad(0), pad(1)]");
    var state = await After();
    Check.Equal(("playing", 1), (Seats(Last(state)), Move(Last(state), 0)));
    await page.EvaluateAsync("pads = [pad(0, 9), pad(1, 9)]");
    state = await After();
    Check.Equal("playing playing playing", Seats(Last(state)));
    await page.EvaluateAsync("pads = [pad(0, 0), pad(1, 0)]; pads[0].axes[0] = -1; pads[1].axes[1] = -1");
    state = await After();
    Check.Equal((1, -1, 1), (Move(Last(state), 0), Move(Last(state), 1), Move(Last(state), 2, "moveY")));
    // The second player swapped South with West, which is Reload. The third did not.
    Check.Json("""["reload"]""", Last(state)["players"]![1]!["pressed"]);
    Check.Json("""["jump"]""", Last(state)["players"]![2]!["pressed"]);
    await page.EvaluateAsync("pads = [null, pads[1]]");
    state = await After(100);
    Check.Equal(("playing away playing", 1, 0, 1), (Seats(Last(state)), Move(Last(state), 0), Move(Last(state), 1), Move(Last(state), 2, "moveY")));
    await page.EvaluateAsync("pads = [pad(0, 0), pads[1]]");
    state = await After();
    Check.Equal("playing playing playing", Seats(Last(state)));
    await page.EvaluateAsync("window.dispatchEvent(new Event('blur'))");
    await page.Keyboard.UpAsync("d");
    state = await After();
    Check.Equal(("playing playing playing", 0, 0), (Seats(Last(state)), Move(Last(state), 0), Move(Last(state), 2, "moveY")));
    // The recording of four players at the tick that the desktop captured.
    await page.Clock.ResumeAsync();
    await page.GotoAsync(url + "&tick=15");
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    var frame = await Browser.FramePng(page);
    if (output != null) File.WriteAllBytes(Path.Combine(output, "browser.png"), frame);
    Views(Rgb.FromPng(frame));
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Replays(project, root, state);
    Console.WriteLine($"Passed browser seats, bindings per player, an unplugged controller and the replay of {Ticks(state).Count} live ticks");
}
