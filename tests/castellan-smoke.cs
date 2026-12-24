// WORLD-11. Raise three castles on the CPU and let the knight take the crown of the third, then again in the web export.
// Every tick must have the same state, so a seed gives the same castle and the same way through it in WebAssembly.
// Usage: dotnet run tests/castellan-smoke.cs [-- --headless | --out DIR]
// CI motion (Castellan): Raise three castles from their seeds and take a crown, and match every tick in WebAssembly
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-castellan-");
    var project = Path.Combine(Repo.Root, "samples", "Castellan");
    var trace = Path.Combine(scratch.Path, "castellan.json");
    var site = Path.Combine(scratch.Path, "site");
    JsonNode Cli(params object[] options)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. options, "--project", project], timeout: TimeSpan.FromSeconds(900));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
        return JsonNode.Parse(result.Output)!;
    }
    Cli("run", "--verify", "--expect-complete", "--save", trace);
    var frames = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
    string[] states = [.. frames.Select(f => f!["state"]!.ToJsonString())];
    int last = states.Length - 1;
    string[] events = [.. frames.SelectMany(f => f!["events"]!.AsArray()).Select(e => (string)e!["kind"]!)];
    Check.Equal("raised left raised left raised found opened opened found opened crowned", string.Join(' ', events));
    string[] castles = [.. frames.Select(f => (string)f!["state"]!["castle"]!["name"]!).Distinct()];
    Check.Equal(3, castles.Length);
    Console.WriteLine($"Raised {string.Join(", ", castles)}. The knight has the last crown at tick {last}.");
    if (args.Contains("--headless")) return;

    Cli("export", "web", "--out", site);
    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 540 } });
    page.SetDefaultTimeout(600000);
    var errors = Browser.Errors(page);
    await page.GotoAsync($"{server.Url}?tick=2350&capture=1");
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    var picture = await Browser.Frame(page);
    if (args is ["--out", var output]) File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(output).FullName, "castellan-web.png"), picture.Png());
    var web = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async last => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            game.Seek(0)
            const states = [JSON.parse(game.Snapshot()).state]
            let longest = 0
            const start = performance.now()
            for (let i = 1; i <= last; i++) {
                const before = performance.now()
                if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                longest = Math.max(longest, performance.now() - before)
                states.push(JSON.parse(game.Snapshot()).state)
            }
            return JSON.stringify({ states, longest, ms: (performance.now() - start) / last })
        }
        """, last))!;
    var seen = web["states"]!.AsArray();
    Check.Equal(states.Length, seen.Count);
    for (int tick = 0; tick <= last; tick++) Check.That(JsonNode.DeepEquals(seen[tick], JsonNode.Parse(states[tick])), (tick, seen[tick]!.ToJsonString(), states[tick]));
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Console.WriteLine($"Matched the state of all {last} ticks in Chromium WebAssembly, {(double)web["ms"]!:f2} ms per tick with its snapshot. Building a castle takes {(double)web["longest"]!:f0} ms.");
});
