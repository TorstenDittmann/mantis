// SHOW-07. The trip through The Metropolis on the CPU: the film for every density of the town, and a player who walks and
// rides the same way by hand. Then the start of the film again in the web export, where every state must be the same.
// Usage: dotnet run tests/metropolis-smoke.cs [-- --headless | --out DIR]
// CI weather -- --headless: Take the trip through The Metropolis at all three densities and by hand
#:project Support/Mantis.TestSupport.csproj
#:project ../samples/Metropolis/Game.csproj
#:property PublishAot=false
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.TestSupport;
using MantisProject;
using Town = MantisProject.Town;

return await Check.Run(async () =>
{
    const int start = 900;
    var project = Path.Combine(Repo.Root, "samples", "Metropolis");
    using var scratch = new RenderProbe.Scratch("mantis-metropolis-");
    JsonNode Cli(params object[] options)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. options, "--project", project], timeout: TimeSpan.FromSeconds(900));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
        return JsonNode.Parse(result.Output)!;
    }
    // Nobody touches the controls. Returns the states of the first ticks.
    List<string> Film(int seed)
    {
        var trace = Path.Combine(scratch.Path, $"{seed}.json");
        Cli(seed == 1 ? ["run", "--seed", seed, "--verify", "--expect-complete", "--save", trace] : ["run", "--seed", seed, "--expect-complete", "--save", trace]);
        var frames = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
        var events = frames.SelectMany(f => f!["events"]!.AsArray()).Select(e => (string)e!["kind"]!).Where(k => k is not ("step" or "call"));
        Check.Equal("crossed mounted climbed arrived complete", string.Join(' ', events));
        var town = frames[^1]!["state"]!["town"]!;
        int people = (int)town["people"]!, vehicles = (int)town["vehicles"]!;
        Check.That((int)town["arrivals"]! > people / 5 && (double)town["driven"]! > vehicles * 300, town.ToJsonString());
        // The scramble's lights take 56 seconds. A vehicle may miss two greens in the rush hour, but nothing holds it for longer.
        Check.That((int)town["longestStop"]! < 2 * 60 * 60, town.ToJsonString());
        Console.WriteLine($"{town["density"]}: the film with {people} people and {vehicles} vehicles ends at tick {frames.Count - 1}.");
        return [.. frames.Take(start + 1).Where((_, i) => i % 30 == 0).Select(f => f!["state"]!.ToJsonString())];
    }
    // The first run builds the project for the other two. The player by hand has the quiet town, because this script is a debug build.
    var hand = Task.Run(() => ByHand(1));
    var states = Film(0);
    await Task.WhenAll(Task.Run(() => Film(1)), Task.Run(() => Film(2)));
    Console.WriteLine(await hand);
    if (args.Contains("--headless")) return;

    var site = Path.Combine(scratch.Path, "site");
    Cli("export", "web", "--out", site);
    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 540 } });
    page.SetDefaultTimeout(600000);
    var errors = Browser.Errors(page);
    await page.GotoAsync($"{server.Url}?tick={start}&seed=0&capture=1");
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    var picture = await Browser.Frame(page);
    if (args is ["--out", var output]) File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(output).FullName, "metropolis-web.png"), picture.Png());
    var web = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async last => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            game.Seek(0)
            const states = [JSON.parse(game.Snapshot()).state]
            const start = performance.now()
            for (let i = 30; i <= last; i += 30) {
                if (game.Advance(30, -1) !== i) throw Error('Stopped before tick ' + i)
                states.push(JSON.parse(game.Snapshot()).state)
            }
            return JSON.stringify({ states, ms: (performance.now() - start) / last })
        }
        """, start))!;
    var seen = web["states"]!.AsArray();
    Check.Equal(states.Count, seen.Count);
    for (int i = 0; i < states.Count; i++) Check.That(JsonNode.DeepEquals(seen[i], JsonNode.Parse(states[i])), (i * 30, seen[i]!.ToJsonString(), states[i]));
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Console.WriteLine($"Chromium WebAssembly had the same states up to tick {start}, {(double)web["ms"]!:f2} ms per tick.");
});

static ProjectGame Begin(int seed)
{
    var game = new ProjectGame();
    _ = new GameSession(game, seed);
    return game;
}

// Someone who holds W, turns the camera with the mouse, presses E at the scooter and steers it.
static string ByHand(int seed)
{
    Vector2[] walk = [new(0, 40), new(-1, 20), new(-7.4f, 9), new(7.4f, -8.4f), new(8.2f, -22.6f)];
    Vector2[] ride = [new(6.6f, -31), new(3.2f, -46), new(3.2f, -149), new(5.4f, -156), new(12, -158.4f), new(55, -159), new(66.7f, -171), new(66.75f, -310), new(70, -360), new(70, -520), new(66.6f, -575), new(66.6f, -586)];
    var game = Begin(seed);
    int next = 0;
    bool riding = false, played = true;
    float yaw = 0;
    while (!game.IsComplete && game.Tick < 12000)
    {
        var now = game.Rider.Now;
        if (game.Rider.Mounted && !riding) (riding, next) = (true, 0);
        var way = riding ? ride : walk;
        var to = way[next] - new Vector2(now.Position.X, now.Position.Z);
        if (to.Length() < (riding ? 5 : 1) && next < way.Length - 1) next++;
        float wanted = MathF.Atan2(to.X, -to.Y);
        PlayerCommand command;
        if (!riding)
        {
            float turn = Math.Clamp(Stance.Wrap(wanted - yaw), -.05f, .05f);
            yaw += turn;
            bool red = next == 3 && now.Position.Z > 7.9f && Town.Scramble.At(game.Life.Traffic.Tick) != SignalLight.Green;
            command = new(MoveY: red ? 0 : 1, LookX: turn, Pressed: game.Rider.NearScooter ? PlayerButtons.Interact : 0, Held: game.Rider.NearScooter ? PlayerButtons.Interact : 0);
        }
        else
        {
            float off = Stance.Wrap(wanted - now.Heading), goal = MathF.Abs(off) > .35f || next is 2 or 3 && to.Length() < 28 ? 6 : 16;
            if (next >= way.Length - 2) goal = MathF.Min(goal, MathF.Max(1.5f, to.Length() * .45f));
            if (next == way.Length - 1 && to.Length() < 4) goal = 0;
            command = new(MoveX: Math.Clamp(off * 2.5f, -1, 1), MoveY: now.Speed < goal - .3f ? 1 : now.Speed > goal + 1 ? -1 : 0);
        }
        game.StepCommand(command);
        played &= !game.Alone || game.Rider.Done;
    }
    Check.That(game.IsComplete && game.Rider.Done && played, game.State.ToJsonString());
    return $"By hand the trip ends at tick {game.Tick}.";
}
