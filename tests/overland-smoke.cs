// PHYS-04. Drive Overland's recorded controls on the CPU. Then drive them again the way a host does at several frame
// rates, drawing every frame, and in the web export. Every tick must have the same state, including a checksum over the
// whole physics world. A jump back to a checkpoint must continue the same ride.
// Usage: dotnet run tests/overland-smoke.cs [-- --out DIR]
// CI motion (Overland): Drive Overland at several frame rates and in WebAssembly
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Runtime.Loader;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-overland-");
    var project = Path.Combine(Repo.Root, "samples", "Overland");
    var trace = Path.Combine(scratch.Path, "overland.json");
    var site = Path.Combine(scratch.Path, "site");
    JsonNode Cli(params object[] options)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. options, "--project", project], timeout: TimeSpan.FromSeconds(900));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
        return JsonNode.Parse(result.Output)!;
    }
    Cli("run", "--verify", "--expect-complete", "--save", trace);
    string[] states = [.. JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray().Select(f => f!["state"]!.ToJsonString())];
    int last = states.Length - 1;
    var game = new AssemblyLoadContext("Overland").LoadFromAssemblyPath(Path.Combine(project, "obj/mantis/headless/bin/Release/net11.0/Game.dll"))
        .GetType("MantisProject.ProjectGame", true)!;
    GameSession Start() => new((Game)Activator.CreateInstance(game)!);
    void Match(GameSession session, string how) =>
        Check.That(session.Game.State.ToJsonString() == states[session.Game.Tick], (how, session.Game.Tick, session.Game.State.ToJsonString(), states[session.Game.Tick]));

    // A slow display runs two ticks between frames, a fast one draws several frames between ticks.
    double[] rates = [30, 59.94, 75, 144];
    var drawn = new int[rates.Length];
    Parallel.For(0, rates.Length, i =>
    {
        var session = Start();
        session.ConfigureCheckpoints(maxCount: 0);
        var clock = new FixedClock(60);
        var frame = TimeSpan.FromSeconds(1 / rates[i]);
        while (session.Game.Tick < last)
        {
            for (int steps = clock.Advance(frame); steps > 0 && session.Game.Tick < last; steps--)
            {
                Check.That(session.Step(), (rates[i], session.Game.Tick));
                Match(session, $"{rates[i]} frames per second");
            }
            Check.That(session.Game.Draw(true, 16f / 9, 0, clock.Blend).Batches.Count > 50, "a drawn truck");
            drawn[i]++;
        }
    });
    Console.WriteLine($"Matched all {last} ticks while drawing {string.Join(", ", rates.Select((r, i) => $"{drawn[i]} frames at {r}"))} per second.");

    var seek = Start();
    foreach (int tick in new[] { last, 1090, 470, 1400, 471, last })
    {
        seek.Seek(tick);
        Match(seek, "seek");
    }

    Cli("export", "web", "--out", site);
    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 540 } });
    page.SetDefaultTimeout(600000);
    var errors = Browser.Errors(page);
    // The mounds, where opposite corners of the truck stand high.
    await page.GotoAsync($"{server.Url}?tick=470&capture=1");
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    var picture = await Browser.Frame(page);
    if (args is ["--out", var output]) File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(output).FullName, "mounds.png"), picture.Png());
    var web = JsonNode.Parse(await page.EvaluateAsync<string>("""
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
        """, last))!.AsArray();
    Check.Equal(states.Length, web.Count);
    for (int tick = 0; tick <= last; tick++) Check.That(JsonNode.DeepEquals(web[tick], JsonNode.Parse(states[tick])), (tick, web[tick]!.ToJsonString(), states[tick]));
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Console.WriteLine($"Matched the state of all {last} ticks in Chromium WebAssembly.");
});
