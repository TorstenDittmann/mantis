// Sail The Storm's crossing on the CPU. The pilot must bring the ship to the harbour, tick for tick the same each time,
// and thunder and the tanker's blast must arrive as late as their distance asks. Sail it once more with a player's keys,
// then lose the ship in every way a careless captain can, and come back at the last checkpoint. Prepare frames without a
// GPU. With a browser, compare the crossing in WebAssembly and the pictures of both renderers.
// Usage: dotnet run -c Release tests/storm-smoke.cs [-- --headless | --out NEW_DIRECTORY]
// CI headless -c Release -- --headless: Sail The Storm to its harbour and lose the ship on purpose headless
// CI weather (Storm) -c Release: Compare The Storm's wave, waterspouts, deck and harbour on the desktop and in the browser, and its crossing in WebAssembly
#:project Support/Mantis.TestSupport.csproj
#:project ../samples/Storm/Game.csproj
#:property PublishAot=false
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Mantis.TestSupport;
using MantisProject;

const int Width = 640, Height = 360, Bars = 97, Every = 20;
return await Check.Run(async () =>
{
    // The pilot sails the bundled replay to its end.
    var states = new List<string>();
    var story = new List<(int Tick, string Event)>();
    var pilot = Start();
    double bowIn = 0, heel = 0;
    void Watch(ProjectGame game)
    {
        if (game.Tick % Every == 0) states.Add(Text(game));
        foreach (var e in game.Events) story.Add((game.Tick, $"{e.Kind}:{e.ObjectId}"));
        ref readonly var ship = ref game.Now.Ship;
        (bowIn, heel) = (Math.Max(bowIn, ship.BowDepth), Math.Max(heel, Math.Abs(ship.Heel)));
        foreach (var e in game.Events)
        {
            // Light arrives at once. Sound takes a second for 343 meters, and in a tick the ship comes a little closer to it.
            if (e.Kind != "thunder") continue;
            int shape = int.Parse(e.ObjectId.Split('-')[1]);
            var stroke = game.Now.Sky[shape % Storm.Kept];
            Check.Equal(shape, stroke.Shape);
            double late = Vector2.Distance(stroke.Place, game.Now.Ship.Place) / 343 * 60;
            Check.That(Math.Abs(game.Now.Clock - stroke.At - late) < 1.1, (game.Tick, stroke, late));
        }
    }
    Watch(pilot);
    while (pilot.StepCommand(Recorded(pilot.Tick))) Watch(pilot);
    int home = Seen("home:petrel"), struck = Seen("struck:mast"), blast = Seen("blast:arcturus");
    Check.That(pilot.IsComplete && pilot.Succeeded && pilot.Tick is > 21000 and < 29000, (pilot.Tick, pilot.State.ToJsonString()));
    string[] beats = ["wall:FirstWall", "stage:Wrecks", "blast:arcturus", "shock:petrel", "stage:Spouts", "struck:mast", "stage:Dark", "left:helm", "door:Deck", "wave-call:wave-1", "power:breaker", "door:Helm", "stage:Mouth", "wall:SecondWall", "stage:Home", "home:petrel"];
    Check.Equal(string.Join(' ', beats), string.Join(' ', story.Select(e => e.Event).Where(beats.Contains)));
    int Seen(string what) => story.First(e => e.Event == what).Tick;
    foreach (string kind in new[] { "radio", "slam", "spray", "slap", "snap", "bang", "splash", "drenched", "thunder", "step" })
        Check.That(story.Any(e => e.Event.StartsWith(kind)), $"nothing {kind}");
    Check.That(!story.Any(e => e.Event.StartsWith("swept") || e.Event.StartsWith("lost")), "the pilot holds on");
    // A recording holds one object for each thing.
    Check.That(pilot.State.All(p => p.Value is JsonObject), pilot.State.ToJsonString());
    // She is heavy: the bow dives into the swell, and with the bow to the waves she never rolls far.
    Check.That(bowIn is > 18 and < 45 && heel < .35 && pilot.Now.Hull > 80 && pilot.Cargo.Aboard is > 300 and < 376, (bowIn, heel, pilot.Now.Hull, pilot.Cargo.Aboard));
    Console.WriteLine($"Home at tick {home} with {pilot.Cargo.Aboard} of {pilot.Cargo.Loaded} containers. The bow went {bowIn:0} m deep and she rolled {heel * 57.3:0} degrees at most.");
    Console.WriteLine($"Heard {story.Count(e => e.Event.StartsWith("thunder"))} thunders on time. The blast needed {Seen("shock:petrel") - blast} ticks.");

    Parallel.Invoke(Repeat, Player, Careless, Overboard, Frames);

    // The same crossing once more, and jumps into it and back.
    void Repeat()
    {
        var session = new GameSession(Start());
        foreach (int tick in new[] { home - home % Every, struck - struck % Every + 5 * Every, blast - blast % Every, pilot.Tick - pilot.Tick % Every })
        {
            Check.Equal(tick, session.Seek(tick));
            Check.Equal(states[tick / Every], Text((ProjectGame)session.Game));
        }
    }

    // A player's keys reach the harbour as well. Afterwards R sails again.
    void Player()
    {
        var (game, hands) = (Start(), new Pilot());
        while (game.Now.Stage is not (Stage.Home or Stage.Lost) && game.Tick < 40000) Check.That(game.StepCommand(hands.Sail(game)) && !game.Piloted, game.Tick);
        Check.That(game.Now.Stage == Stage.Home && game.Cargo.Aboard > 250, (game.Now.Stage, game.Now.Ending, game.Cargo.Aboard));
        for (int i = 0; i < 2400; i++) game.StepCommand(default);
        Check.That(!game.IsComplete, "the score stays until the player leaves");
        game.StepCommand(new(Pressed: PlayerButtons.Reload));
        Check.That(game.Now.Stage == Stage.Open && game.Now.Clock == 0 && game.Cargo.Aboard == game.Cargo.Loaded, game.State.ToJsonString());
    }

    // Straight ahead through all of it she meets the tanker. Side on to the waves her stacks go over the side.
    void Careless()
    {
        var game = Start();
        Hold(game, 0, g => g.Now.Stage == Stage.Lost);
        Check.That(game.Now.Ending == Ending.Aground && MathF.Abs(game.Now.Ship.Place.X - Tanker.Place.X) < 200 && game.Now.Hull < 90, (game.Now.Ending, game.Now.Ship.Place, game.Now.Hull));
        for (int i = 0; i < 95; i++) game.StepCommand(new(Pressed: PlayerButtons.Reload));
        Check.That(game.Now.Stage == Stage.Wrecks && game.Now.Ship.Place.X is > 790 and < 815 && game.Now.Hull >= 45 && game.Now.BlastAt == 0, game.State.ToJsonString());

        var broad = Start();
        Hold(broad, 1.4f, g => g.Now.Stage == Stage.Lost);
        Check.That(broad.Now.Ending is Ending.Astray or Ending.Empty or Ending.Capsized && broad.Cargo.Aboard < 40, (broad.Now.Ending, broad.Cargo.Aboard));
        Console.WriteLine($"Straight ahead: {game.Now.Stage} again after the tanker. Side on to the waves: {broad.Cargo.Aboard} containers left, {broad.Now.Ending}.");
    }

    // On deck, without a hand on the rail, the waves take the captain.
    void Overboard()
    {
        var (game, hands) = (Start(), new Pilot());
        int swept = 0;
        while (game.Now.Stage != Stage.Lost && game.Now.Stage != Stage.Mouth && game.Tick < 40000)
        {
            var command = hands.Sail(game);
            // Stand at the rail and look at the sea.
            if (game.Now.Walker.OnDeck && game.Now.Cut == 0) command = game.Now.Walker.Feet.Z < 13.5f ? command with { Held = 0 } : default;
            game.StepCommand(command);
            if (game.Events.ToArray().Any(e => e.Kind == "swept")) swept++;
            Check.That(MathF.Abs(game.Now.Walker.Feet.Z) < 16 && float.IsFinite(game.Now.Walker.Feet.X), game.Now.Walker.Feet);
        }
        Check.That(game.Now.Ending == Ending.Overboard && swept == 4, (game.Now.Stage, game.Now.Ending, swept));
        for (int i = 0; i < 95; i++) game.StepCommand(new(Pressed: PlayerButtons.Reload));
        Check.That(game.Now.Stage == Stage.Dark && game.Now.Falls == 0 && game.Now.Walker.AtHelm && !game.Now.Power, game.State.ToJsonString());
        Console.WriteLine("Swept away four times without the rail, and back at the strike.");
    }

    // Drawing reads the crossing and changes nothing. Any frame can be the first one.
    void Frames()
    {
        var game = Start();
        int drawn = 0, heard = 0;
        foreach (var look in game.Looks(true, 16f / 9)) Check.That(RenderGraph.ForScene(look) != null, "looks");
        while (game.StepCommand(Recorded(game.Tick)))
        {
            foreach (var e in game.Events)
            {
                game.RumbleFor(e);
                if (game.SpatialSoundFor(e) != null) heard++;
            }
            if (game.Tick % Every == 0) Check.Equal(states[game.Tick / Every], Text(game));
            if (game.Tick % 173 != 0) continue;
            var scene = game.Draw(true, 16f / 9, 0, .5f);
            Check.That(RenderGraph.ForScene(scene) != null && scene.Batches.Count > 20, (game.Tick, scene.Batches.Count));
            drawn++;
        }
        Check.That(heard > 300, heard);
        Console.WriteLine($"Prepared {drawn} frames and played {heard} sounds on the way.");
    }
    if (args.Contains("--headless")) return;

    // The wave ahead of the bow with the burning tanker behind it, waterspouts, the deck by torchlight and the harbour before dawn.
    int[] shots = [3560, 10900, struck + 1400, home + 400];
    using var scratch = new RenderProbe.Scratch("mantis-storm-");
    var output = RenderProbe.OutDirectory([.. args], "tests/storm-smoke.cs");
    var project = Path.Combine(Repo.Root, "samples", "Storm");
    var site = Path.Combine(scratch.Path, "site");
    Cli.Output(TimeSpan.FromSeconds(900), "export", "web", "--project", project, "--out", site, "--no-aot");
    var native = shots.Select((tick, i) =>
    {
        var path = Path.Combine(scratch.Path, $"native-{tick}.png");
        Cli.Output(TimeSpan.FromSeconds(300), ["capture", "--project", project, .. i > 0 ? ["--no-build"] : Array.Empty<string>(), "--tick", $"{tick}",
            "--width", $"{Width}", "--height", $"{Height}", "--quality", "review", "--out", path]);
        return Rgb.Load(path);
    }).ToArray();
    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    // Pages work side by side, because much of each one runs on a single thread.
    await Task.WhenAll(Enumerable.Range(0, shots.Length).Select(Compare));

    async Task Compare(int i)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = Width, Height = Height + Bars }, DeviceScaleFactor = 1 });
        page.SetDefaultTimeout(600000);
        var errors = Browser.Errors(page);
        await Browser.SmallFirstFrame(page);
        await page.GotoAsync($"{server.Url}?quality=review&profile=1&capture=1&tick={shots[i]}");
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
        // The page draws again once its bars have taken their part.
        await page.WaitForFunctionAsync($"!window.mantisRenderer.busy && document.querySelector('canvas').height === {Height}");
        var picture = await Browser.Frame(page);
        if (output != null)
        {
            File.WriteAllBytes(Path.Combine(output, $"storm-{shots[i]}-native.png"), native[i].Png());
            File.WriteAllBytes(Path.Combine(output, $"storm-{shots[i]}-browser.png"), picture.Png());
        }
        double mean = native[i].MeanDifference(picture);
        Console.WriteLine($"tick {shots[i]}: desktop and browser differ by {mean:0.00} of 255 on average");
        Check.That(mean < 3, mean);
        if (i == 0)
        {
            var web = JsonNode.Parse(await page.EvaluateAsync<string>("""
                async ([last, every]) => {
                    const runtime = getDotnetRuntime(0)
                    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
                    const game = Mantis.Web.Program
                    game.Seek(0)
                    const states = [], start = performance.now()
                    for (let i = every; i <= last; i += every) {
                        if (game.Advance(every, -1) !== i) throw Error('Stopped before tick ' + i)
                        states.push(JSON.parse(game.Snapshot()).state)
                    }
                    return JSON.stringify({ states, ms: (performance.now() - start) / last })
                }
                """, new[] { pilot.Tick - pilot.Tick % Every, Every }))!;
            var seen = web["states"]!.AsArray();
            for (int s = 0; s < seen.Count; s++) Check.Equal(states[s + 1], seen[s]!.ToJsonString());
            Console.WriteLine($"Matched {seen.Count} moments of the crossing in Chromium WebAssembly, {(double)web["ms"]!:0.00} ms per tick.");
        }
        Check.That(errors.Count == 0, string.Join('\n', errors));
        await page.CloseAsync();
    }
});

static ProjectGame Start()
{
    var game = new ProjectGame();
    game.Reset();
    return game;
}

/// The bundled replay: one key hands the ship to the pilot.
static PlayerCommand Recorded(int tick) => tick == 0 ? new(Pressed: PlayerButtons.Use, Held: PlayerButtons.Use) : tick == 1 ? new(Released: PlayerButtons.Use) : default;

/// Keep one heading with the wheel until something happens.
static void Hold(ProjectGame game, float course, Predicate<ProjectGame> until)
{
    while (!until(game) && game.Tick < 30000)
        game.StepCommand(game.Tick < 700 ? default : new(MoveX: Math.Clamp((course - game.Now.Ship.Heading) * 3 - game.Now.Ship.Turning * 40, -1, 1)));
    Check.That(until(game), game.State.ToJsonString());
}

static string Text(ProjectGame game) => game.State.ToJsonString();
