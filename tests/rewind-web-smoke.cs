// PLAY-16. Run a script with rewinds and replays on the CPU, then in WebAssembly, and rewind a live game in the browser's
// own host. Both runtimes must agree on every bit, and going back must return to the state that the browser had before.
// Usage: dotnet run tests/rewind-web-smoke.cs
// CI motion: Repeat rewinds and replays in WebAssembly and rewind a live game in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-rewind-");
    var project = Path.Combine(scratch.Path, "Rewind");
    Directory.CreateDirectory(project);
    File.Copy(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"), Path.Combine(project, "Game.csproj"));
    CopyTree(Path.Combine(Repo.Root, "templates", "game", "Assets"), Path.Combine(project, "Assets"));
    File.Copy(Path.Combine(Repo.Tests, "rewind-fixture.cs"), Path.Combine(project, "Game.cs"));
    JsonNode Cli(params object[] options)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. options, "--project", project],
            environment: new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root }, timeout: TimeSpan.FromSeconds(300));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
        return JsonNode.Parse(result.Output)!;
    }

    var site = Path.Combine(scratch.Path, "site");
    Directory.CreateDirectory(site);
    var recording = Path.Combine(site, "run.json");
    var run = Cli("run", "--verify", "--expect-complete", "--save", recording);
    Check.That((bool)run["verified"]! && (int)run["tick"]! == 240, run);
    foreach (var (round, line) in run["state"]!["script"]!.AsObject())
    {
        Console.WriteLine($"CPU {round}: {line}");
        Check.That(((string)line!).Split(' ')[2] == "True", $"{round} differs from a fresh run with the same input.");
    }
    var data = File.ReadAllBytes(recording);
    var frames = JsonNode.Parse(data)!["frames"]!.AsArray();
    var trace = Path.Combine(site, Convert.ToHexStringLower(SHA256.HashData(data)) + ".json");
    File.Move(recording, trace);
    Cli("export", "web", "--out", Path.Combine(site, "play"));
    await using var server = await StaticSite.Start(site);

    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync();
    page.SetDefaultTimeout(90000);
    var errors = Browser.Errors(page);
    await page.GotoAsync($"{server.Url}play/?tick=0&trace=../{Path.GetFileName(trace)}");
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    Check.That((await page.Locator("#check").InnerTextAsync()).Contains("Matches trace"));
    Console.WriteLine("The browser verified the recording and its script.");

    var result = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async () => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            const buttons = JSON.parse(game.CommandOptions()).buttons
            const step = (held = 0, pressed = 0, x = 0) => game.AdvanceCommands(1, x, 0, 0, 0, 0, 0, 0, held, pressed, 0)
            const world = () => JSON.stringify(JSON.parse(game.Snapshot()).state.world)
            const wave = tick => Math.sin(tick) > 0 ? 1 : -1
            game.ConfigureLive(0, '')
            game.AudioOpen(48000, true)
            game.AudioEnable(true)
            const seen = [world()], fail = text => { throw Error(text) }
            const play = (until, x) => { while (seen.length <= until) { step(0, 0, x(seen.length)); seen.push(world()) } }
            play(120, wave)
            const reference = seen.slice()
            // Going back shows every earlier tick, and nothing but silence plays.
            let tick = 120
            for (let i = 0; i < 40; i++) {
                tick = step(buttons.Use)
                // Draw a few of them, at the pace of the page.
                if (i % 10 === 0) {
                    await new Promise(requestAnimationFrame)
                    game.Draw(true, 1, 0, .5)
                }
                if (tick !== 120 - i || world() !== reference[tick]) fail('Wrong state at tick ' + tick)
            }
            const silent = JSON.parse(game.AudioStatus())
            // The same input leads to the same place, and another one does not.
            seen.length = 81
            play(120, wave)
            if (seen.join() !== reference.join()) fail('The second run differs')
            for (let i = 0; i < 40; i++) step(buttons.Use)
            seen.length = 81
            play(120, tick => -wave(tick))
            if (seen[120] === reference[120]) fail('Other input changed nothing')
            // A slow replay ends where it began.
            let first = step(0, buttons.Vault), ticks = 1
            while (step() <= 120) ticks++
            // The scripted end of this game comes at tick 240. A live player can still go back from there.
            while (game.Advance(1, 0) < 240);
            if (game.Advance(1, 0) !== 240 || game.Completed()) fail('The end was final')
            step(buttons.Use), step(buttons.Use)
            const after = step()
            return JSON.stringify({ first, ticks, after, silent, audio: JSON.parse(game.AudioStatus()).commands })
        }
        """))!;
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Check.Equal(61, (int)result["first"]!);
    Check.Equal(120, (int)result["ticks"]!);
    Check.Equal(239, (int)result["after"]!);
    // Only voices on their way out may be left while time goes back.
    var log = result["silent"]!["commands"]!.AsArray().Select(c => (string)c![0]!).ToArray();
    Check.That(log is ["start", "stop"], string.Join(',', log));
    Console.WriteLine($"Live rewinds and a replay matched in Chromium WebAssembly. Sound: {result["audio"]!.ToJsonString()}");
});

static void CopyTree(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (var directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, directory)));
    foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        File.Copy(file, Path.Combine(target, Path.GetRelativePath(source, file)));
}
