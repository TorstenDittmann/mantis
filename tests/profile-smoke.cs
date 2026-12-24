// Exercise profile persistence through real exported WASM and SDL project hosts.
// Usage: dotnet run tests/profile-smoke.cs -- [--desktop | --web]
// CI input: Verify profile reload, backup recovery and replay isolation
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const string Detached = """{"count": 1, "enabled": false, "recovered": false, "saved": false}""";

return await Check.Run(async () =>
{
    if (args.Length == 2 && args[0] == "--native-player")
    {
        await NativePlayer(args[1]);
        return;
    }
    if (args.Length > 1 || (args.Length == 1 && args[0] is not ("--desktop" or "--web")))
        throw new CheckFailed("Usage: dotnet run tests/profile-smoke.cs -- [--desktop | --web]");
    using var scratch = new RenderProbe.Scratch("mantis-profile-");
    var work = scratch.Path;
    var data = Path.Combine(work, "local");
    Directory.CreateDirectory(data);
    var environment = new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root, ["XDG_DATA_HOME"] = data, ["XDG_RUNTIME_DIR"] = work };
    Directory.CreateDirectory(Path.Combine(work, "Assets"));
    File.WriteAllText(Path.Combine(work, "Assets", "manifest.json"), "{}");
    File.Copy(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"), Path.Combine(work, "Game.csproj"));
    File.Copy(Path.Combine(Repo.Tests, "profile-fixture.cs"), Path.Combine(work, "Game.cs"));

    JsonNode Run(params object[] options)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. options, "--project", work], environment: environment, timeout: TimeSpan.FromSeconds(360));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
        return JsonNode.Parse(result.Output)!;
    }

    if (!args.Contains("--web"))
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("VK_DRIVER_FILES")))
            environment["VK_DRIVER_FILES"] = Directory.EnumerateFiles("/usr/share/vulkan/icd.d", "lvp_icd*.json").First();
        Check.Json(Detached, Run("capture", "--tick", 1, "--out", Path.Combine(work, "shot.png"))["state"]!["profile"]);
        Check.That(!Directory.Exists(Path.Combine(data, "Mantis")));
        var player = Command.Run("xvfb-run", ["-a", .. Repo.Self, "--native-player", work],
            environment: new Dictionary<string, string>(environment) { ["MANTIS_VIDEO_DRIVER"] = "x11", ["MANTIS_AUDIO_DRIVER"] = "dummy" }, timeout: TimeSpan.FromSeconds(150));
        Console.Write(player.Output);
        Check.That(player.Code == 0, player.Output + player.Error);
    }
    Check.Json(Detached, Run("run", "--verify")["state"]!["profile"]);
    if (!args.Contains("--desktop"))
    {
        Run("export", "web", "--out", Path.Combine(work, "site"));
        await BrowserPlayer(Path.Combine(work, "site"));
    }
});

async Task NativePlayer(string work)
{
    var host = Path.Combine(work, "obj", "mantis", "desktop", "bin", "Release", Repo.TargetFramework, "Desktop.dll");
    var primary = Path.Combine(Environment.GetEnvironmentVariable("XDG_DATA_HOME")!, "Mantis", "Profiles", "mantis-profile-probe.sav");

    void Xdotool(params object[] options)
    {
        var result = Command.Run("xdotool", options, timeout: TimeSpan.FromSeconds(30));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Error));
    }

    async Task<JsonNode> Play(params string[] keys)
    {
        Xdotool("keyup", "Escape");
        var start = new ProcessStartInfo("dotnet", [host, "play", "--width", "320", "--height", "180"]) { RedirectStandardOutput = true };
        foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" })
            start.Environment.Remove(name);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        try
        {
            string Window()
            {
                var search = Command.Run("xdotool", ["search", "--sync", "--onlyvisible", "--all", "--pid", process.Id, "--name", "^Profile Probe$"],
                    timeout: TimeSpan.FromSeconds(30));
                Check.That(search.Code == 0, search.Error);
                return search.Output.Trim();
            }

            // SDL may replace the initial X11 window as the graphics device attaches.
            Window();
            await Task.Delay(1000);
            foreach (var key in keys)
            {
                var initial = File.Exists(primary) ? File.ReadAllBytes(primary) : null;
                Xdotool("key", "--window", Window(), "--delay", 80, key);
                if (key == "space")
                {
                    bool Committed() => File.Exists(primary) && (initial is null || !File.ReadAllBytes(primary).SequenceEqual(initial));
                    var clock = Stopwatch.StartNew();
                    while (!process.HasExited && clock.Elapsed < TimeSpan.FromSeconds(20) && !Committed())
                        await Task.Delay(50);
                    Check.That(Committed(), "No committed SDL profile");
                }
            }
            await Task.Delay(1000);
            Check.That(!process.HasExited, $"Host exited before Escape: {(process.HasExited ? process.ExitCode : 0)} {(process.HasExited ? await output : "")}");
            Xdotool("keydown", "--window", Window(), "Escape");
            using var wait = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            await process.WaitForExitAsync(wait.Token);
            Check.Equal(0, process.ExitCode);
            return JsonNode.Parse(await output)!["state"]!["profile"]!;
        }
        finally
        {
            if (!process.HasExited)
                process.Kill();
        }
    }

    Check.Json("""{"count": 2, "enabled": true, "recovered": false, "saved": true}""", await Play("space", "space"));
    Check.Json("""{"count": 2, "enabled": true, "recovered": false, "saved": false}""", await Play());
    File.WriteAllText(primary, "damaged");
    Check.Json("""{"count": 2, "enabled": true, "recovered": true, "saved": true}""", await Play("space"));
    // Without a readable copy the game starts over, and the damaged files stay beside the new ones.
    string[] pair = [primary, primary + ".bak"];
    foreach (string copy in pair) File.WriteAllText(copy, "damaged");
    Check.Json("""{"count": 1, "enabled": true, "recovered": false, "saved": true}""", await Play("space"));
    Check.That(pair.All(copy => File.ReadAllText(copy + ".damaged") == "damaged"));
    Check.Json("""{"count": 2, "enabled": true, "recovered": false, "saved": true}""", await Play("space"));
    var before = pair.Select(File.ReadAllBytes).ToList();
    Check.Json(Detached, await Play("p"));
    Check.That(pair.Select(File.ReadAllBytes).Zip(before).All(p => p.First.SequenceEqual(p.Second)));
    Console.WriteLine("Passed SDL profile restart, recovery and replay isolation.");
}

async Task BrowserPlayer(string folder)
{
    await using var site = await StaticSite.Start(folder);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 800, Height = 540 } });
    page.SetDefaultTimeout(90000);
    var errors = Browser.Errors(page);
    await page.AddInitScriptAsync("""
        if (location.search.includes('tick=')) {
            for (const op of ['getItem','setItem'])
                Storage.prototype[op] = () => { throw new Error('Replay accessed storage'); };
        }
        """);

    async Task<JsonNode> Start(string? parameters = null)
    {
        if (parameters is null)
            await page.ReloadAsync();
        else
            await page.GotoAsync(site.Url + parameters);
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
        return JsonNode.Parse(await page.EvaluateAsync<string>("""
            async () => {
                const rt = getDotnetRuntime(0);
                const { Mantis } = await rt.getAssemblyExports(rt.getConfig().mainAssemblyName);
                window.profile = () => JSON.parse(Mantis.Web.Program.Snapshot()).state.profile;
                return JSON.stringify(profile());
            }
            """))!;
    }
    async Task<JsonNode> Profile() => JsonNode.Parse(await page.EvaluateAsync<string>("JSON.stringify(profile())"))!;

    async Task Save(int count)
    {
        await page.Keyboard.PressAsync("Space");
        await page.WaitForFunctionAsync("n => document.querySelector('#notice.error') || (profile().saved && profile().count === n)", count);
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    }

    Check.Json("""{"count": 0, "enabled": true, "recovered": false, "saved": false}""", await Start(""));
    await Save(1);
    await Save(2);
    Check.Json("""{"count": 2, "enabled": true, "recovered": false, "saved": false}""", await Start());
    await page.EvaluateAsync("localStorage.setItem('mantis.profile.profile-probe', 'damaged!')");
    Check.Json("""{"count": 1, "enabled": true, "recovered": true, "saved": false}""", await Start());
    await Save(2);
    await page.EvaluateAsync("for (const end of ['', '.bak']) localStorage.setItem('mantis.profile.profile-probe' + end, 'damaged!')");
    Check.Json("""{"count": 0, "enabled": true, "recovered": false, "saved": false}""", await Start());
    await Save(1);
    await Save(2);
    var stored = await page.EvaluateAsync<string>("JSON.stringify(localStorage)");
    await page.Locator("#switch").ClickAsync();
    await page.WaitForFunctionAsync("() => !profile().enabled && profile().count === 1");
    Check.Json(Detached, await Profile());
    Check.Equal(stored, await page.EvaluateAsync<string>("JSON.stringify(localStorage)"));
    Check.Json(Detached, await Start("?tick=1"));
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Console.WriteLine("Passed browser profile reload, recovery and replay isolation.");
}
