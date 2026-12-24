// Open the gate of samples/MarbleRun at forty different ticks and check that every marble reaches the tray each time.
// Then replay the recorded race in WebAssembly and compare every tick, rigid bodies included. The web run needs the
// wasm-tools workload and a browser.
// Usage: dotnet run tests/marble-run-smoke.cs [-- --headless | --out DIR]
// CI post (MarbleRun): Race the marbles from forty starts and match every tick in WebAssembly
#:project Support/Mantis.TestSupport.csproj
#:project ../samples/MarbleRun/Game.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.TestSupport;
using MantisProject;

return await Check.Run(async () =>
{
    var last = new int[40];
    Parallel.For(0, last.Length, k =>
    {
        var game = new ProjectGame();
        game.Reset();
        int open = 1 + k * 3;
        while (game.Finished.Count < ProjectGame.Marbles && game.Tick < 3000) game.Step(game.Tick + 1 == open ? GameInput.Use : GameInput.None);
        last[k] = game.Finished.Count == ProjectGame.Marbles ? game.Tick - open : throw new InvalidOperationException($"Opened at {open}: {game.State.ToJsonString()}");
    });
    Console.WriteLine($"All {ProjectGame.Marbles} marbles arrived in {last.Length} races. The last one took {last.Min()} to {last.Max()} ticks.");

    using var scratch = new RenderProbe.Scratch("mantis-marbles-");
    var project = Path.Combine(Repo.Root, "samples", "MarbleRun");
    string trace = Path.Combine(scratch.Path, "race.json"), site = Path.Combine(scratch.Path, "site");
    void Cli(params object[] options)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. options, "--project", project], timeout: TimeSpan.FromSeconds(900));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
    }
    Cli("run", "--verify", "--expect-complete", "--save", trace);
    var states = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray().Select(f => f!["state"]!).ToArray();
    Check.Equal(ProjectGame.Marbles, (int)states[^1]["race"]!["finished"]!);
    if (args.Contains("--headless")) return;

    Cli("export", "web", "--out", site);
    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 540 } });
    page.SetDefaultTimeout(600000);
    var errors = Browser.Errors(page);
    await page.GotoAsync($"{server.Url}?tick=1130&capture=1");
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    var picture = await Browser.Frame(page);
    if (args is ["--out", var output]) File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(output).FullName, "marble-run-web.png"), picture.Png());
    var seen = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async last => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            game.Seek(0)
            const states = [JSON.parse(game.Snapshot()).state]
            for (let i = 1; i <= last; i++) {
                if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                states.push(JSON.parse(game.Snapshot()).state)
            }
            return JSON.stringify(states)
        }
        """, states.Length - 1))!.AsArray();
    Check.Equal(states.Length, seen.Count);
    for (int tick = 0; tick < states.Length; tick++) Check.That(JsonNode.DeepEquals(seen[tick], states[tick]), (tick, seen[tick]!.ToJsonString(), states[tick].ToJsonString()));
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Console.WriteLine($"Chromium WebAssembly matched the race at all {states.Length - 1} ticks.");
});
