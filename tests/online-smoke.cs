// Play one round of boules with two browser pages and a desktop window. All three reach the room's server over
// TLS 1.3 through relays that delay, jitter and lose their traffic. One player loses the connection and comes back,
// strangers stay out, and everybody ends with the server's state. The same export then plays alone without a server.
// Usage: dotnet run tests/online-smoke.cs
// CI web: Play a round of Boules online with two browser pages and a desktop window over TLS, delay and loss
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Mantis.TestSupport;
using Microsoft.Playwright;

if (Environment.GetEnvironmentVariable("DISPLAY") is null or "")
{
    // The desktop player needs a window and a keyboard.
    using var again = Process.Start(new ProcessStartInfo("xvfb-run", ["-a", "-s", "-screen 0 1280x800x24", .. Repo.Self]))!;
    await again.WaitForExitAsync();
    return again.ExitCode;
}

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-online-");
    string At(string name) => Path.Combine(scratch.Path, name);
    string sample = Path.Combine(Repo.Root, "samples", "Boules"), site = At("site");
    string program = Path.Combine(sample, "Server", "bin", "Release", Repo.TargetFramework, "boules-server.dll");
    var clock = Stopwatch.StartNew();
    void Say(string text) => Console.WriteLine($"{clock.Elapsed.TotalSeconds,5:0.0} s  {text}");

    // The sample's rules and hosts with a flat picture. Software rendering of the real one would starve three players.
    var game = new GameProject(At("Boules"));
    Directory.CreateDirectory(game.Folder);
    foreach (string name in new[] { "Game.cs", "Round.cs", "Sounds.cs" }) File.Copy(Path.Combine(sample, name), Path.Combine(game.Folder, name));
    File.WriteAllText(Path.Combine(game.Folder, "Game.csproj"),
        File.ReadAllText(Path.Combine(sample, "Game.csproj")).Replace("$(MSBuildThisFileDirectory)../..", Repo.Root));
    File.WriteAllText(Path.Combine(game.Folder, "View.cs"), """
        using System.Numerics;
        using Mantis.Rendering;
        namespace MantisProject;
        internal sealed class View
        {
            public Scene Draw(ProjectGame game, float aspect, float blend)
            {
                var scene = new Scene { ViewProjection = new CameraPose(new(0, 4, -3), new(0, 0, 5), 1).ViewProjection(aspect), ClearColor = new(.5f, .6f, .7f, 1) };
                scene.Batches.Add(new(Geometry.Cube, [new(Matrix4x4.CreateScale(3, .1f, 10) * Matrix4x4.CreateTranslation(0, -.1f, 4.6f), new(.6f, .5f, .4f, 1)),
                    .. game.Shown.Select((at, i) => new Instance(Matrix4x4.CreateScale(.1f) * Matrix4x4.CreateTranslation(at), new(i % 2, .3f, i / 13f, 1)))]));
                return scene;
            }
        }
        """);
    Directory.CreateDirectory(Path.Combine(game.Folder, "Assets"));
    File.WriteAllText(Path.Combine(game.Folder, "Assets", "manifest.json"), "{}");
    // One after the other, because the builds write the engine's bin folders.
    var alone = game.Json("run", "--verify", "--expect-complete");
    game.Json("export", "web", "--out", site, "--no-aot");
    game.Json("capture", "--out", At("start.png"), "--tick", 1, "--width", 320, "--height", 180);
    var built = Command.Run("dotnet", ["build", Path.Combine(sample, "Server"), "-c", "Release", "-v", "q", "--nologo"]);
    Check.That(built.Code == 0, built.Output);
    Say("built the web export, the server and the desktop host");

    // A certificate for this run only. Chromium trusts its key and the desktop host its file.
    using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256);
    var names = new SubjectAlternativeNameBuilder();
    names.AddDnsName("localhost");
    request.CertificateExtensions.Add(names.Build());
    request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
    using var identity = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddHours(1));
    File.WriteAllText(At("cert.pem"), identity.ExportCertificatePem());
    File.WriteAllText(At("key.pem"), key.ExportPkcs8PrivateKeyPem());
    string pin = Convert.ToBase64String(SHA256.HashData(identity.PublicKey.ExportSubjectPublicKeyInfo()));

    await using var pages = await StaticSite.Start(site);
    await using var elsewhere = await StaticSite.Start(site);
    using var server = Start("dotnet", [program, "--page", pages.Url, "--certificate", At("cert.pem"), "--key", At("key.pem"), "--players", "3", "--seed", "4", "--record", At("record")]);
    var log = new BlockingCollection<string>();
    var serverErrors = server.StandardError.ReadToEndAsync();
    var reading = Task.Run(async () =>
    {
        while (await server.StandardOutput.ReadLineAsync() is { } line) log.Add(line);
        log.CompleteAdding();
    });
    string Line(string pattern, int seconds)
    {
        var limit = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        try
        {
            foreach (string line in log.GetConsumingEnumerable(limit.Token))
                if (Regex.IsMatch(line, pattern)) return line;
        }
        catch (OperationCanceledException) { }
        throw new CheckFailed($"The server printed no line like '{pattern}'. {(server.HasExited ? serverErrors.Result : "")}");
    }
    var invitations = Enumerable.Range(0, 3).Select(_ => Line("^  Desktop", 30).Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]).ToArray();
    var target = new IPEndPoint(IPAddress.Loopback, new Uri(invitations[0]).Port);
    // 90 to 150 ms round trips. Each lost piece stalls its line for another 200 ms.
    await using var near = new SlowLink(target, 45, 10, .02, seed: 1);
    await using var far = new SlowLink(target, 60, 15, .04, seed: 2);
    await using var desk = new SlowLink(target, 50, 10, .03, seed: 3);
    string Via(SlowLink link, string invitation) => new Uri(invitation) is var uri
        ? $"wss://localhost:{link.Port}/{uri.Fragment}" : "";
    // capture=1 draws offscreen. Software WebGPU in headless Chromium presents a canvas slowly enough to stall input.
    string Page(string url, string invitation) => $"{url}index.html?capture=1#join={Uri.EscapeDataString(invitation)}";

    var (playwright, browser) = await Browser.Launch($"--ignore-certificate-errors-spki-list={pin}");
    using var _ = playwright;
    await using var __ = browser;
    async Task<(IPage Page, List<string> Errors, List<string> Sockets)> Open(string address)
    {
        // A context of its own, as another person's browser would be.
        var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 480, Height = 320 } });
        var page = await context.NewPageAsync();
        page.SetDefaultTimeout(40_000);
        var errors = Browser.Errors(page);
        var sockets = new List<string>();
        page.WebSocket += (_, socket) => sockets.Add(socket.Url);
        await page.GotoAsync(address);
        return (page, errors, sockets);
    }
    static async Task<JsonNode> Room(IPage page) => JsonNode.Parse(await page.EvaluateAsync<string>("JSON.stringify(window.mantisRoom?.() ?? {})"))!;
    static async Task<JsonNode> World(IPage page) => JsonNode.Parse(await page.EvaluateAsync<string>("""
        async () => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            return Mantis.Web.Program.Snapshot()
        }
        """))!;
    static async Task Until(IPage page, string condition)
    {
        try { await page.WaitForFunctionAsync($"() => {{ const room = window.mantisRoom?.(); return room && ({condition}); }}", null, new() { PollingInterval = 100 }); }
        catch (TimeoutException) { throw new CheckFailed($"Waited for {condition}. The page has {(await Room(page)).ToJsonString()} and shows {await page.InnerTextAsync("body")}"); }
    }

    var opened = await Task.WhenAll(Open(Page(pages.Url, Via(near, invitations[0]))), Open(Page(pages.Url, Via(far, invitations[1]))));
    var (first, second) = (opened[0].Page, opened[1].Page);
    var video = new Dictionary<string, string> { ["MANTIS_AUDIO_DRIVER"] = "dummy", ["SSL_CERT_FILE"] = At("cert.pem"), ["MANTIS_ROOT"] = Repo.Root };
    using var desktop = Start("dotnet", [Repo.Cli, "play", "--project", game.Folder, "--no-build", "--join", Via(desk, invitations[2])], video);
    var receipt = desktop.StandardOutput.ReadToEndAsync();
    var desktopErrors = desktop.StandardError.ReadToEndAsync();
    try
    {
        await Task.WhenAll(Until(first, "room.status === 'playing'"), Until(second, "room.status === 'playing'"));
        Check.Equal(0, (int)(await Room(first))["slot"]!);
        Check.Equal(1, (int)(await Room(second))["slot"]!);
        var search = Command.Run("xdotool", ["search", "--sync", "--onlyvisible", "--name", "^Boules$"], timeout: TimeSpan.FromSeconds(60));
        Check.That(search.Code == 0, search.Error);
        string window = search.Output.Trim().Split('\n')[0];
        Say("two pages and the desktop window play in one room");

        async Task Throw(IPage page, int hold)
        {
            await page.Keyboard.DownAsync("Space");
            await Task.Delay(hold);
            await page.Keyboard.UpAsync("Space");
        }
        async Task ThrowOnDesktop(int hold)
        {
            Check.Equal(0, Command.Run("xdotool", ["keydown", "--window", window, "space"]).Code);
            await Task.Delay(hold);
            Check.Equal(0, Command.Run("xdotool", ["keyup", "--window", window, "space"]).Code);
        }
        await Task.WhenAll(first.Locator("canvas").FocusAsync(), second.Locator("canvas").FocusAsync());
        await Task.WhenAll(Throw(first, 500), Throw(second, 420), ThrowOnDesktop(460));

        // A stranger with a made-up ticket, a page on another site and a second player on a taken seat.
        string guess = invitations[0].Split('#')[0] + "#" + new string('A', 43);
        var stranger = await Open(Page(pages.Url, guess));
        await Until(stranger.Page, "room.status === 'refused'");
        Check.That(((string?)(await Room(stranger.Page))["problem"])?.Length > 0, "A refusal names its reason");
        await stranger.Page.Context.CloseAsync();
        var foreign = await Open(Page(elsewhere.Url, invitations[0]));
        await Until(foreign.Page, "room.problem");
        Check.Equal(0, (int)(await Room(foreign.Page))["joins"]!);
        await foreign.Page.Context.CloseAsync();
        Say("a made-up ticket and a page on another site stay out");

        far.Cut();
        await Until(second, "room.status === 'playing' && room.joins === 2");
        Check.Equal(1, (int)(await Room(second))["slot"]!);
        Say("the second player lost the connection and returned to the same seat");

        // Boules left in each hand. Both pages see all hands, and the higher number is right while one of them still predicts.
        async Task<int[]> Left()
        {
            var worlds = (await Task.WhenAll(World(first), World(second))).Select(world => world["state"]!).ToArray();
            return [.. Enumerable.Range(1, 3).Select(player => worlds.Max(state => (int)state[$"player-{player}"]!["left"]!))];
        }
        // The room keeps late presses, but a machine that stalls can still swallow one before the game sees it.
        int[] left = await Left();
        int turns = 0;
        for (; left.Any(n => n > 0) && turns < 12; turns++)
        {
            Say($"boules left {string.Join(", ", left)}");
            await Task.WhenAll(left[0] > 0 ? Throw(first, 520) : Task.CompletedTask, left[1] > 0 ? Throw(second, 480) : Task.CompletedTask,
                left[2] > 0 ? ThrowOnDesktop(400) : Task.CompletedTask);
            await Task.Delay(1000);
            left = await Left();
        }
        Check.That(left.All(n => n == 0), $"After {turns} turns the players still hold {string.Join(", ", left)} boules");
        string ended = Line("^Round 1 ended", 60);
        string hash = ended.Split(' ')[^1];
        var network = JsonNode.Parse(Line("^Round 1 network", 10).Split(": ", 2)[1])!;
        Say(ended);
        Say($"network {network.ToJsonString()}");
        await Task.WhenAll(Until(first, "room.status === 'left'"), Until(second, "room.status === 'left'"));
        await Task.Delay(500);
        Check.Equal(0, Command.Run("xdotool", ["keydown", "--window", window, "Escape"]).Code);
        using (var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30))) await desktop.WaitForExitAsync(limit.Token);
        Check.That(desktop.ExitCode == 0, await desktopErrors);
        var third = JsonNode.Parse(await receipt)!["room"]!;
        foreach (var (name, room) in new[] { ("first page", await Room(first)), ("second page", await Room(second)), ("desktop", third) })
        {
            Say($"{name} {room.ToJsonString()}");
            Check.Equal(hash, (string)room["hash"]!, name);
        }
        Check.That((long)network["Unauthorized"]! >= 2, network);
        // Everybody said goodbye instead of timing out.
        Check.That((int)network["Connected"]! == 0 && (long)network["TimedOut"]! == 0, network);
        // Before the time limit a round only ends once every hand is empty. Each boule took a press of its own, so none
        // left a hand because the line stalled.
        var record = JsonNode.Parse(File.ReadAllText(At("record/round-1.json")))!;
        Check.That((int)record["ticks"]! < 60 * 180, record["ticks"]);
        for (int slot = 0; slot < 3; slot++)
        {
            int presses = record["inputs"]!.AsArray().Count(i => ((int?)i!["slot"] ?? 0) == slot && ((int?)i["command"]?["pressed"] ?? 0) != 0);
            Check.That(presses >= 3, $"Player {slot + 1} threw 3 boules with {presses} presses");
        }
        foreach (var page in opened) Check.That(page.Errors.Count == 0, string.Join('\n', page.Errors));
        Check.That(near.Lost > 0 && far.Lost > 0 && desk.Lost > 0, (near.Lost, far.Lost, desk.Lost));
        Say($"all three players hold the server's state after {near.Lost + far.Lost + desk.Lost} lost pieces");

        using (var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20))) await server.WaitForExitAsync(limit.Token);
        Check.Equal(0, server.ExitCode);
        var replay = Command.Run("dotnet", [program, "--replay", At("record/round-1.json")]);
        Check.That(replay.Code == 0 && replay.Output.Contains(hash), replay.Output + replay.Error);
        Say("the recorded inputs replay to the same state");
    }
    finally
    {
        foreach (var process in new[] { desktop, server }) if (!process.HasExited) process.Kill(entireProcessTree: true);
    }

    // No server runs any more. The export still plays the whole recorded round, and to the bit the desktop's.
    int last = (int)alone["tick"]!;
    var solo = await Open($"{pages.Url}index.html?tick={last}&capture=1");
    await solo.Page.WaitForSelectorAsync("body[data-ready]");
    Check.That(await solo.Page.EvaluateAsync<bool>("window.mantisRoom() === null"), "An offline game has no room");
    var local = await World(solo.Page);
    Check.Equal((string)alone["state"]!["round"]!["hash"]!, (string)local["state"]!["round"]!["hash"]!);
    Check.That(solo.Sockets.Count == 0 && solo.Errors.Count == 0, string.Join('\n', [.. solo.Sockets, .. solo.Errors]));
    Say("the same export plays alone without a server");
});

static Process Start(string file, string[] args, Dictionary<string, string>? environment = null)
{
    var start = new ProcessStartInfo(file, args) { WorkingDirectory = Repo.Root, RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" })
        start.Environment.Remove(name);
    foreach (var (name, value) in environment ?? []) start.Environment[name] = value;
    return Process.Start(start)!;
}
