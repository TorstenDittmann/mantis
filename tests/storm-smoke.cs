// Sail The Storm's recorded trip on the CPU. Thunder and blasts must arrive as late as their distance asks, and the
// boat must float all the way home. Repeat the strike from several moments with the same helm: the boat, the pier, the
// fires and every rigid body must go the same way tick for tick. Seek through the trip, wreck the boat on purpose and
// prepare frames without a GPU. With a browser, compare the trip in WebAssembly and the pictures of both renderers.
// Usage: dotnet run -c Release tests/storm-smoke.cs [-- --headless | --out NEW_DIRECTORY]
// CI weather (Storm) -c Release: Compare The Storm's lightning and burning pier on the desktop and in the browser, and its trip in WebAssembly
// CI headless -c Release -- --headless: Sail The Storm and repeat its lightning strike headless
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

const int Width = 640, Height = 360, Bars = 97;
return await Check.Run(async () =>
{
    var helm = Start().CommandReplay.Inputs.ToArray().Select(i => i.Input).ToArray();
    var trip = Sail(Start(), helm);
    int last = trip.Count - 1, struck = Array.FindIndex([.. trip], t => t.Events.Contains("struck:crane"));
    Check.That(trip[last].Done && struck > 0, (last, struck));
    var before = trip[struck - 1];
    Check.That(before.Standing == Harbour.Pier.Pieces.Count, "the pier stands until the bolt falls");

    // Light arrives at once. Sound takes a second for 343 meters.
    string[] order = [.. trip.SelectMany(t => t.Events).Where(e => e.StartsWith("struck") || e.StartsWith("exploded") || e.StartsWith("home"))];
    Check.Equal("struck:crane exploded:store-0 exploded:store-1 exploded:store-2 home:boat", string.Join(' ', order));
    foreach (var (seen, heard, at) in new[] { ("struck:crane", "thunder:crane", Harbour.CraneTop) }.Concat(
        Harbour.Stores.Select((s, i) => ($"exploded:store-{i}", $"blast:store-{i}", s + new Vector3(0, .8f, 0)))))
    {
        int from = trip.FindIndex(t => t.Events.Contains(seen)), to = trip.FindIndex(t => t.Events.Contains(heard));
        double distance = Vector3.Distance(trip[from - 1].Boat, at);
        Check.That(Math.Abs(to - from - distance / 343 * 60) <= .6, (heard, from, to, distance));
        Console.WriteLine($"tick {from,4}: {seen} {distance:0} m away, heard {to - from} ticks later");
    }
    // Every bay that gives way is behind the flame, and spray, splashes and fires that go under come with the wreck.
    Check.That(trip[last].Standing < Harbour.Pier.Pieces.Count / 3, trip[last].Standing);
    foreach (string kind in new[] { "slammed", "splashed", "gave-way", "cracked", "quenched" })
        Check.That(trip.Any(t => t.Events.Any(e => e.StartsWith(kind))), $"nothing {kind}");

    // The boat is heavy: it follows the swell without leaving the water, and it never rolls far.
    double under = trip.Average(t => t.Submerged), heel = trip.Max(t => Math.Abs(t.Heel)), pitch = trip.Max(t => Math.Abs(t.Pitch));
    Check.That(under is > .4 and < .6 && trip.Skip(60).Min(t => t.Submerged) > .1 && heel is > 2 and < 12 && pitch is > 4 and < 15, (under, heel, pitch));
    Console.WriteLine($"Home after {last} ticks with {under:P0} of the hull under water on average, at most {heel:0} degrees of heel and {pitch:0} of pitch.");

    // Repeat the strike at three moments, one after the other, and once more after the pier is down.
    int[] moments = [struck + 20, struck + 380, struck + 900];
    Parallel.For(0, moments.Length + 1, part =>
    {
        var game = Start();
        Sail(game, helm.AsSpan(0, struck).ToArray());
        foreach (int until in part < moments.Length ? [moments[part]] : moments)
        {
            while (game.Clock < until) Check.That(game.StepCommand(helm[game.Clock]), game.Tick);
            var again = Sail(game, [helm[struck - 1] with { Pressed = PlayerButtons.Reload }, .. part < moments.Length ? helm.AsSpan(struck) : helm.AsSpan(struck, 60)]);
            Check.That(again[1].Events.Contains("repeated:strike") && again[1].Events.Contains("struck:crane"), string.Join(' ', again[1].Events));
            for (int i = 1; i < again.Count; i++) Check.Equal(trip[struck - 1 + i].State, again[i].State);
            if (part < moments.Length) Check.That(again[^1].Done, (part, again.Count));
        }
    });
    Console.WriteLine($"Repeated the strike {2 * moments.Length} times. Every body went the same way, up to {last - struck} ticks after the bolt.");

    // Jump into the trip, before the bolt, between the blasts and back.
    var session = new GameSession(Start());
    foreach (int tick in new[] { struck + 420, struck - 200, struck, last - 100 })
    {
        Check.Equal(tick, session.Seek(tick));
        Check.Equal(trip[tick].State, State((ProjectGame)session.Game));
    }

    // Ram the headland until the hull gives in. The strike comes back by itself.
    var wreck = Start();
    for (int i = 0; i < struck + 30; i++) wreck.StepCommand(helm[i]);
    bool back = false;
    for (int i = 0, astern = 0; i < 6000 && !back; i++, astern--)
    {
        var body = wreck.Body(wreck.Boat);
        Check.That(float.IsFinite(body.Position.X + body.Position.Y + body.Position.Z) && body.Position.Y > Harbour.SeaBed, body);
        var (bow, to) = (ProjectGame.Frame(body.Orientation).Bow, new Vector3(150, 0, -20) - body.Position);
        if (body.Position.X > 125 && astern < -120 && body.Velocity.Length() < 1) astern = 150;
        Check.That(wreck.StepCommand(new(MoveX: Math.Clamp((bow.X * to.Z - bow.Z * to.X) / to.Length() * 3, -1, 1), MoveY: astern > 0 ? -1 : 1)), wreck.Tick);
        back = wreck.Events.ToArray().Any(e => e.Kind == "repeated");
    }
    Check.That(back && wreck.HullLeft > 50 && wreck.Body(wreck.Boat).Position.X is > ProjectGame.StrikeLine - 1 and < ProjectGame.StrikeLine + 2, (back, wreck.HullLeft, wreck.Body(wreck.Boat).Position));
    Console.WriteLine($"Rammed the headland until the hull gave in at tick {wreck.Tick}, and the strike came back.");

    // Four boats start drawing at different places, so that no frame depends on an earlier one.
    int[] drawn = new int[4];
    Parallel.For(0, 4, part =>
    {
        var game = Start();
        int from = last * part / 4, until = last * (part + 1) / 4;
        while (game.Tick < until)
        {
            game.StepCommand(helm[game.Tick]);
            if (game.Tick <= from || game.Tick % 11 != 0) continue;
            var scene = game.Draw(true, 16f / 9, 0, .5f);
            Check.That(RenderGraph.ForScene(scene) != null && scene.Batches.Count > 20, (game.Tick, scene.Batches.Count));
            drawn[part]++;
        }
    });
    Console.WriteLine($"Sought through the trip, lost the boat and prepared {drawn.Sum()} frames.");
    if (args.Contains("--headless")) return;

    // A far bolt on a dark sea, the strike, and the pier in flames.
    int[] shots = [struck + 1, struck + 660];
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
    for (int i = 0; i < shots.Length; i++)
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
        if (i == shots.Length - 1)
        {
            var web = JsonNode.Parse(await page.EvaluateAsync<string>("""
                async last => {
                    const runtime = getDotnetRuntime(0)
                    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
                    const game = Mantis.Web.Program
                    game.Seek(0)
                    const states = []
                    for (let i = 1; i <= last; i++) {
                        if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                        if (i % 10 === 0 || i === last) states.push([i, JSON.parse(game.Snapshot()).state])
                    }
                    return JSON.stringify(states)
                }
                """, last))!.AsArray();
            foreach (var item in web) Check.Equal(trip[(int)item![0]!].State, Text(item[1]!.AsObject()));
            Console.WriteLine($"Matched {web.Count} moments of the trip in Chromium WebAssembly.");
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

// The state without what tells takes apart: how often the scene was set up and whether the panel is open.
static string Text(JsonObject state)
{
    state["storm"]!.AsObject().Remove("take");
    state["buoyancy"]!.AsObject().Remove("shown");
    return state.ToJsonString();
}

static string State(ProjectGame game) => Text(game.State);

static List<Moment> Sail(ProjectGame game, PlayerCommand[] helm)
{
    Moment Look()
    {
        var trim = game.Trim;
        int standing = Enumerable.Range(0, Harbour.Pier.Pieces.Count).Count(p => game.Pier.State(p) == StructurePieceState.Standing);
        return new(State(game), [.. game.Events.ToArray().Select(e => $"{e.Kind}:{e.ObjectId}")], game.Body(game.Boat).Position, standing, game.Submerged, trim.Heel, trim.Pitch, game.IsComplete);
    }
    var list = new List<Moment> { Look() };
    foreach (var input in helm)
    {
        if (!game.StepCommand(input)) break;
        list.Add(Look());
    }
    return list;
}

internal sealed record Moment(string State, string[] Events, Vector3 Boat, int Standing, float Submerged, float Heel, float Pitch, bool Done);
