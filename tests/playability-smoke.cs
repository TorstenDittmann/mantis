// Drive one menu, line editor and restart through real SDL and browser players.
// Usage: dotnet run tests/playability-smoke.cs
// CI input: Verify menus, text input, controller disconnect and display scaling
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Microsoft.Playwright;

const string Name = "mPw Å🪶";

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-playability-");
    var root = scratch.Path;
    Project(Path.Combine(root, "webgame"));
    Project(Path.Combine(root, "native"), native: true);
    Cli(root, "export", "web", "--project", Path.Combine(root, "webgame"), "--out", Path.Combine(root, "testsite"));
    var trace = Record(root);
    Desktop(root, trace);
    var frame = JsonNode.Parse(File.ReadAllBytes(trace))!["frames"]!.AsArray()[^1]!;
    await using var site = await StaticSite.Start(root);
    await Web($"{site.Url}testsite/?tick={frame["tick"]}&trace=../{Path.GetFileName(trace)}", frame);
});

static void Project(string directory, bool native = false)
{
    Directory.CreateDirectory(Path.Combine(directory, "Assets"));
    File.WriteAllText(Path.Combine(directory, "Assets", "manifest.json"), "{}");
    File.Copy(Path.Combine(Repo.Tests, "playability-fixture.cs"), Path.Combine(directory, "Game.cs"));
    var source = File.ReadAllText(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"));
    if (native)
    {
        // Only the native fixture needs SDL to inject events into its own window.
        File.Copy(Path.Combine(Repo.Tests, "playability-native.cs"), Path.Combine(directory, "Window.cs"));
        source = source.Replace("</ItemGroup>", """

                    <ProjectReference Include="$(MantisRoot)/src/Mantis.Native/Mantis.Native.csproj" />
                </ItemGroup>
            """);
    }
    File.WriteAllText(Path.Combine(directory, "Game.csproj"), source);
}

static JsonNode Cli(string folder, params object[] options)
{
    var result = Command.Run("dotnet", [Repo.Cli, .. options], environment: new Dictionary<string, string>
    {
        ["MANTIS_ROOT"] = Repo.Root, ["XDG_RUNTIME_DIR"] = folder,
    }, timeout: TimeSpan.FromSeconds(360));
    Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
    return JsonNode.Parse(result.Output)!;
}

static string Record(string root)
{
    var entries = new JsonArray(new JsonObject { ["pressed"] = new JsonArray("pause") }, new JsonObject { ["moveY"] = -1 },
        new JsonObject { ["pressed"] = new JsonArray("jump") });
    var text = "mPw Å🍀\b🪶\n";
    for (var i = 0; i < text.Length; i += char.IsSurrogatePair(text, i) ? 2 : 1)
        entries.Add(new JsonObject { ["text"] = char.ConvertFromUtf32(char.ConvertToUtf32(text, i)) });
    var inputs = Path.Combine(root, "keys.json");
    File.WriteAllText(inputs, new JsonArray([.. entries.Select((e, i) => (JsonNode)new JsonObject { ["tick"] = i + 1, ["input"] = e!.DeepClone() })]).ToJsonString());
    var path = Path.Combine(root, "trace.json");
    var run = Cli(root, "run", "--no-build", "--project", Path.Combine(root, "webgame"), "--replay", inputs, "--verify",
        "--until", entries.Count, "--save", path);
    Check.That((bool)run["verified"]! && (string?)run["state"]!["watch"]!["name"] == Name, run);
    var data = File.ReadAllBytes(path);
    var frames = JsonNode.Parse(data)!["frames"]!.AsArray();
    Check.That(JsonNode.DeepEquals(new JsonArray([.. frames.Skip(1).Select(f => f!["input"]!.DeepClone())]), entries), frames);
    var named = Path.Combine(root, Convert.ToHexStringLower(SHA256.HashData(data)) + ".json");
    File.Move(path, named);
    return named;
}

static void Desktop(string root, string trace)
{
    var native = Path.Combine(root, "native");
    var shot = Cli(root, "capture", "--project", native, "--from", trace, "--out", Path.Combine(root, "frame.png"));
    Check.That(JsonNode.DeepEquals(shot["state"], JsonNode.Parse(File.ReadAllBytes(trace))!["state"]));
    var host = Path.Combine(native, "obj", "mantis", "desktop", "bin", "Release", Repo.TargetFramework, "Desktop.dll");
    foreach (var (mode, dpi) in new[] { ("keyboard", 144), ("controller", 96) })
    {
        var environment = new Dictionary<string, string>
        {
            ["XDG_RUNTIME_DIR"] = root, ["XDG_DATA_HOME"] = Path.Combine(root, "data"), ["MANTIS_WINDOW"] = mode,
            ["MANTIS_VIDEO_DRIVER"] = "x11", ["MANTIS_AUDIO_DRIVER"] = "dummy",
        };
        // Keep the server alive between xrdb and the player's X connection.
        var run = Command.Run("xvfb-run", ["-a", "-s", "-screen 0 1280x1024x24 -noreset", "sh", "-ec",
            $"echo \"Xft.dpi: {dpi}\" | xrdb -merge; exec \"$@\"", "run",
            "dotnet", host, "play", "--width", 640, "--height", 360, "--quality", "cinematic"], root, environment, timeout: TimeSpan.FromSeconds(90));
        Check.That(run.Code == 0, (mode, run.Output, run.Error));
        var result = JsonNode.Parse(run.Output)!;
        var state = result["state"]!["watch"]!;
        Check.That(!(bool)state["paused"]! && !(bool)state["editing"]! && (int)state["restarts"]! == 1, result);
        Check.That(!(bool)result["followingReplay"]! && !(bool)result["audio"]!["muted"]!, result);
        // The host asked for HDR, which this screen does not have.
        Check.That((bool)result["smoothEdges"]! && (string?)result["hdrOutput"] == "unavailable", result);
        if (mode == "keyboard")
            Check.That((int)result["width"]! == 360 && (int)result["height"]! == 520 && (string?)state["name"] == Name, result);
        else
            Check.That(!(bool)state["firing"]! && (int)state["releases"]! == 1, state);
        Console.WriteLine($"SDL {mode} passed");
    }
}

static async Task Web(string url, JsonNode frame)
{
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 740, Height = 600 }, DeviceScaleFactor = 2 });
    page.SetDefaultTimeout(90000);
    var errors = Browser.Errors(page);
    var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    await page.Clock.InstallAsync(new() { TimeDate = start });
    // capture=1 keeps frames readable, as headless browsers cannot read a WebGPU canvas.
    await page.GotoAsync(Browser.Capture(url));
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    await page.Clock.PauseAtAsync(start.AddHours(1));
    await page.EvaluateAsync("""
        async () => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            window.snapshot = () => JSON.parse(Mantis.Web.Program.Snapshot())
            window.pads = []
            Object.defineProperty(navigator, 'getGamepads', {value: () => window.pads})
        }
        """);
    async Task<JsonNode> Evaluate(string expression) => JsonNode.Parse(await page.EvaluateAsync<string>($"JSON.stringify({expression})"))!;
    Check.That(JsonNode.DeepEquals(await Evaluate("snapshot()"), frame), frame);
    await page.Locator("#seek").FillAsync("0");
    await page.Locator("#switch").ClickAsync();

    async Task<JsonNode> Advance(int ms = 34)
    {
        await page.Clock.FastForwardAsync(ms);
        return await Evaluate("snapshot().state.watch");
    }
    async Task<JsonNode> Key(string code)
    {
        await page.Keyboard.PressAsync(code);
        return await Advance();
    }
    async Task<JsonNode> Pad(int? button = null, int y = 0)
    {
        await page.EvaluateAsync("""
            ([button,y]) => {
                const buttons = Array.from({length:16}, (_,i) => ({value: Number(i === button)}))
                window.pads = [{connected:true, mapping:'standard', axes:[0,y,0,0], buttons}]
            }
            """, new object?[] { button, y });
        return await Advance();
    }

    await Advance();
    var paused = await Key("Pause");
    Check.That((bool)paused["paused"]!, paused);
    await page.Keyboard.DownAsync("ArrowDown");
    Check.Equal(2, (int)(await Advance(100))["focus"]!);
    await page.Keyboard.UpAsync("ArrowDown");
    Check.That((bool)(await Key("Space"))["editing"]!);
    Check.That(await page.EvaluateAsync<bool>("document.activeElement.id === 'text-entry'"));
    await page.Keyboard.TypeAsync("mPw ");
    await page.Keyboard.InsertTextAsync("Å🍀");
    await page.Keyboard.PressAsync("Backspace");
    await page.Keyboard.InsertTextAsync("🪶");
    await page.Keyboard.PressAsync("Enter");
    var expected = frame["state"]!["watch"]!.DeepClone();
    expected["elapsed"] = paused["elapsed"]!.DeepClone();
    var edited = await Advance(250);
    Check.That(JsonNode.DeepEquals(edited, expected), (edited, expected));
    Check.Equal("false", await page.Locator("#mute").GetAttributeAsync("aria-pressed"));
    await page.Keyboard.DownAsync("ArrowUp");
    Check.Equal(0, (int)(await Advance())["focus"]!);
    await page.Keyboard.UpAsync("ArrowUp");
    Check.That(!(bool)(await Key("Enter"))["paused"]!);
    Check.That((double)(await Advance())["elapsed"]! > (double)paused["elapsed"]!);
    await Key("p");
    var tick = await page.EvaluateAsync<int>("snapshot().tick");
    await Advance(100);
    Check.Equal(tick, await page.EvaluateAsync<int>("snapshot().tick"));
    await Key("p");
    Check.That(string.IsNullOrEmpty((string?)(await Key("Backspace"))["name"]));
    await Advance();

    // The following menu and device removal need no keyboard or pointer.
    Check.That((bool)(await Pad(9))["paused"]!);
    Check.Equal(2, (int)(await Pad(y: 1))["focus"]!);
    await Pad();
    Check.Equal(3, (int)(await Pad(y: 1))["focus"]!);
    // Only a frame for an HDR screen has values beside its pixels.
    async Task<bool> Bright() => await page.EvaluateAsync<bool>("window.mantisRenderer.pixels().then(frame => !!frame.values)");
    Check.That(!await Bright(), "The page showed HDR before the game asked");
    Check.Equal(1, (int)(await Pad(0))["restarts"]!);
    await Advance();
    Check.That(await Bright(), "The page did not follow CommandGame.HdrOutput");
    Check.That((bool)(await Pad(7))["firing"]!);
    await page.EvaluateAsync("window.pads = []");
    var released = await Advance(100);
    Check.That(!(bool)released["firing"]! && (int)released["releases"]! == 1, released);

    foreach (var (width, height) in new[] { (360, 720), (760, 530) })
    {
        await page.SetViewportSizeAsync(width, height);
        var canvas = page.Locator("canvas");
        var resized = false;
        for (var i = 0; i < 10 && !resized; i++)
        {
            await Advance();
            resized = await canvas.EvaluateAsync<bool>("c => c.width === 2*c.clientWidth && c.height === 2*c.clientHeight");
        }
        Check.That(resized, "Canvas resolution did not follow a high-density resize");
        var image = await Browser.Frame(page);
        int w = image.Width, h = image.Height;
        bool Marker((byte R, byte G, byte B) p) => p.R < 100 && p.G > 210 && p.B > 160;
        var across = Enumerable.Range(0, w).Count(x => Marker(image.Pixel(x, h / 2)));
        var down = Enumerable.Range(0, h).Count(y => Marker(image.Pixel(w / 2, y)));
        Check.That(across > 25 && Math.Abs(across - down) <= 2, (w, h, across, down));
    }
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Console.WriteLine("Browser input, menus, controller loss and 2x resize passed");
}
