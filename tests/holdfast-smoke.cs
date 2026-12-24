// PHYS-07. Climb Holdfast's collapsing tower on the CPU, then again in the web export.
// Every tick must have the same state, which holds digests of the climber and of every body.
// Usage: dotnet run tests/holdfast-smoke.cs [-- --headless | --out DIR]
// CI post (Holdfast): Climb Holdfast's collapsing tower and match every tick in WebAssembly
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-holdfast-");
    var project = Path.Combine(Repo.Root, "samples", "Holdfast");
    var trace = Path.Combine(scratch.Path, "holdfast.json");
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
    // Every part of the way holds until the climber is past it, and nobody falls.
    string[] events = [.. frames.SelectMany(f => f!["events"]!.AsArray()).Where(e => (string)e!["kind"]! is "reached" or "broke" or "rang").Select(e => $"{e!["kind"]}:{e["objectId"]}")];
    Check.Equal("reached:mound reached:ledge broke:slab reached:landing broke:floor reached:gallery broke:stair reached:belfry rang:bell broke:wall broke:wheel", string.Join(' ', events));
    var end = frames[last]!["state"]!;
    Check.That((int)end["climber"]!["falls"]! == 0 && (string?)end["climber"]!["ground"] == "belfry", end.ToJsonString());
    // The climber stood on bodies that move: a tipping slab, a hanging floor, a swinging stair and a turning wheel.
    string[] ground = [.. frames.Select(f => (string?)f!["state"]!["climber"]!["ground"]).OfType<string>().Distinct()];
    foreach (var part in new[] { "slab", "floor", "stair", "wheel", "wall" }) Check.That(ground.Contains(part), (part, string.Join(' ', ground)));
    Console.WriteLine($"The climber rang the bell and the recording ends at tick {last}.");
    if (args.Contains("--headless")) return;

    Cli("export", "web", "--out", site);
    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 540 } });
    page.SetDefaultTimeout(600000);
    var errors = Browser.Errors(page);
    await page.GotoAsync($"{server.Url}?tick=1380&capture=1");
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    var picture = await Browser.Frame(page);
    if (args is ["--out", var output]) File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(output).FullName, "holdfast-web.png"), picture.Png());
    var web = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async last => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            game.Seek(0)
            const states = [JSON.parse(game.Snapshot()).state]
            const start = performance.now()
            for (let i = 1; i <= last; i++) {
                if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                states.push(JSON.parse(game.Snapshot()).state)
            }
            return JSON.stringify({ states, ms: (performance.now() - start) / last })
        }
        """, last))!;
    var seen = web["states"]!.AsArray();
    Check.Equal(states.Length, seen.Count);
    for (int tick = 0; tick <= last; tick++) Check.That(JsonNode.DeepEquals(seen[tick], JsonNode.Parse(states[tick])), (tick, seen[tick]!.ToJsonString(), states[tick]));
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Console.WriteLine($"Matched the state of all {last} ticks in Chromium WebAssembly, {(double)web["ms"]!:f2} ms per tick with its snapshot.");
});
