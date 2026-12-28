// Run the recorded race of samples/Kerfuffle on the CPU. Check who joins, who is unplugged and who wins, that an unplugged
// controller holds back only its own kart, that play from the middle ends in the same state, and that everyone who plays
// has a view. With --shaders, check on a GPU or lavapipe that the race needs no shader which loading leaves out. With --web,
// replay the race in WebAssembly too and compare every tick's rigid-body digest.
// Usage: dotnet run tests/kerfuffle-smoke.cs [-- --shaders --web]
// CI showcases: Race four karts, join in the middle, unplug a controller and replay from a checkpoint
#:project Support/Mantis.TestSupport.csproj
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:project ../samples/Kerfuffle/Game.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Native;
using Mantis.TestSupport;
using MantisProject;

return await Check.Run(async () =>
{
    var game = new ProjectGame();
    var session = new GameSession(game);
    var digests = new List<string> { Digest(session.Snapshot()) };
    var events = new List<(int Tick, string Kind, string? Kart)>();
    var speeds = new List<double[]> { Speeds(game) };
    while (session.Step())
    {
        digests.Add(Digest(session.Snapshot()));
        speeds.Add(Speeds(game));
        foreach (var item in game.Events) events.Add((game.Tick, item.Kind, item.ObjectId));
    }
    int last = game.Tick;
    Console.WriteLine($"{last} ticks. {string.Join(", ", events.Where(e => e.Kind is "joined" or "unplugged" or "back" or "finished").Select(e => $"{e.Kind} {e.Kart} at {e.Tick}"))}.");
    Check.That(game.IsComplete, "The recording ends before the race.");
    Check.Equal("1 kart2, 70 kart3, 900 kart4", string.Join(", ", events.Where(e => e.Kind == "joined").Select(e => $"{e.Tick} {e.Kart}")));
    Check.Equal(4, events.Count(e => e.Kind == "finished"));
    // The items and the slides are all in the recording.
    foreach (string kind in (string[])["picked", "fired", "hit", "pushed", "bumped"]) Check.That(events.Any(e => e.Kind == kind), kind);

    // One controller is unplugged. Its kart rolls on without power, and the other three race on.
    int gone = events.Single(e => e.Kind == "unplugged").Tick, back = events.Single(e => e.Kind == "back").Tick;
    Check.That(speeds[back - 1][1] < .75 * speeds[gone][1] && speeds[back + 120][1] > speeds[back - 1][1], (speeds[gone][1], speeds[back - 1][1], speeds[back + 120][1]));
    foreach (int other in (int[])[0, 2, 3])
        Check.That(Enumerable.Range(gone, back - gone).Average(t => speeds[t][other]) > 10, (other, "waited"));

    // From a checkpoint in the middle, the rest of the race comes out the same.
    session.Seek(last / 2);
    Check.Equal(digests[last / 2], Digest(session.Snapshot()));
    while (session.Step()) Check.Equal(digests[game.Tick], Digest(session.Snapshot()));

    // Everyone who plays has a view, and whoever joins takes over a kart where it is.
    foreach (var (tick, views) in ((int, int)[])[(0, 1), (30, 2), (400, 3), (2050, 4)])
    {
        session.Seek(tick);
        var scene = game.Draw(true, 16 / 9f, 0, 1);
        scene.CheckPanes();
        Check.Equal(views, scene.Panes.Count);
    }
    session.Seek(899);
    var before = At(game, 3);
    session.Step();
    Check.That(Math.Abs(At(game, 3).X - before.X) < 1 && Math.Abs(At(game, 3).Z - before.Z) < 1, "The kart jumped when a player joined.");

    // Someone holds the button to leave. The game drives on for them, and they can come back.
    var live = new ProjectGame();
    live.Reset();
    for (int i = 0; i < 600; i++) live.StepParty(new(live.Advice(0), live.Advice(1)) { Seats = i == 0 ? PartySeats.Of(2) : null });
    for (int i = 0; i < ProjectGame.LeaveTicks; i++) live.StepParty(new(live.Advice(0), new(Held: PlayerButtons.Inventory)));
    Check.Equal(SeatState.Empty, live.Seats[1]);
    Check.Equal(1, live.Draw(true, 16 / 9f, 0, 1).Panes.Count);
    for (int i = 0; i < 180; i++) live.StepParty(new(live.Advice(0)));
    Check.That(Speeds(live)[1] > 8, Speeds(live)[1]);
    live.StepParty(new() { Seats = PartySeats.Of(2) });
    Check.Equal(SeatState.Playing, live.Seats[1]);

    if (args.Contains("--shaders")) Shaders(last);
    if (args.Contains("--web")) await Web(digests);
});

static string Digest(JsonObject frame) => (string)frame["state"]!["world"]!["digest"]!;
static double[] Speeds(ProjectGame game) => [.. game.State["karts"]!.AsArray().Select(k => (double)(float)k!["speed"]!)];
static (double X, double Z) At(ProjectGame game, int kart) => ((float)game.State["karts"]![kart]!["x"]!, (float)game.State["karts"]![kart]!["z"]!);

// A shader that is missing while the race runs would hold the picture in the browser until it has compiled.
static void Shaders(int last)
{
    var game = new ProjectGame { Output = new(160, 90) };
    var session = new GameSession(game);
    using var host = new NativeHost(160, 90, true, "Kerfuffle", "auto");
    int known = 0;
    foreach (var scene in game.Looks(true, 16f / 9)) known = host.Prepare(scene);
    Check.Equal(0, game.Tick);
    var missing = new List<string>();
    for (int tick = 0; tick <= last; tick += 60)
    {
        session.Seek(tick);
        int needed = host.Prepare(game.Draw(true, 16f / 9, 0, .5f));
        if (needed != known) missing.Add($"{needed - known} at tick {tick}");
        known = needed;
    }
    Check.That(missing.Count == 0, "Looks leaves out shaders: " + string.Join(", ", missing));
    Console.WriteLine($"Prepared {known} shaders while loading, and the race needed no other.");
}

static async Task Web(List<string> digests)
{
    using var scratch = new RenderProbe.Scratch("mantis-kerfuffle-");
    var result = Command.Run("dotnet", [Repo.Cli, "export", "web", "--out", Path.Combine(scratch.Path, "play"), "--project", Path.Combine(Repo.Root, "samples", "Kerfuffle")],
        environment: new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root }, timeout: TimeSpan.FromSeconds(900));
    Check.That(result.Code == 0, (result.Output, result.Error));
    await using var server = await StaticSite.Start(scratch.Path);
    var (playwright, browser) = await Browser.Launch(RenderProbe.SoftwareWebGpu);
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync();
    page.SetDefaultTimeout(600000);
    var errors = Browser.Errors(page);
    await page.GotoAsync($"{server.Url}play/?tick=0");
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    var found = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async last => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            game.Seek(0)
            const read = () => JSON.parse(game.Snapshot()).state.world.digest
            const digests = [read()]
            for (let i = 1; i <= last; i++) {
                if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                digests.push(read())
            }
            return JSON.stringify(digests)
        }
        """, digests.Count - 1))!.AsArray();
    Check.That(errors.Count == 0, string.Join('\n', errors));
    int differs = Enumerable.Range(0, digests.Count).FirstOrDefault(i => (string?)found[i] != digests[i], -1);
    Check.That(differs < 0, $"The browser differs from tick {differs}.");
    Console.WriteLine($"Matched {digests.Count} tick digests in Chromium WebAssembly.");
}
