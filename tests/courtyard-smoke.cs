// Play The Courtyard's recorded route in daylight, at sunset, in rain and with the rain's light on dry stone.
// Headless, check that every condition produces the same events and the same walk, that the climbing hands hold
// the battens and that the rain stops under cover. On the desktop and in Chromium, compare the same ticks: the
// paving differs between rain and dry stone while the floor under cover does not, and both renderers agree.
// Usage: dotnet run tests/courtyard-smoke.cs [-- --headless | --out NEW_DIRECTORY]
// CI scenes (Courtyard): Compare The Courtyard in daylight, at sunset, in rain and dry on the desktop and in the browser
// CI headless (Courtyard) -- --headless: Walk The Courtyard's route in daylight, at sunset and in rain headless
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 640, Height = 360, Bars = 97, End = 2731;
string[] conditions = ["daylight", "sunset", "rain", "dry"];
const int Rain = 2, Dry = 3;
// Ticks under the arch camera and the door camera.
const int Arch = 2003, Door = 2200;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-courtyard-");
    var project = Path.Combine(Repo.Root, "samples", "Courtyard");
    var output = RenderProbe.OutDirectory([.. args.Where(a => a != "--headless")], "tests/courtyard-smoke.cs");
    var runs = Headless(project, scratch.Path);
    if (args.Contains("--headless"))
    {
        Console.WriteLine($"Passed The Courtyard headless: {End} ticks with the same events in {conditions.Length} conditions.");
        return;
    }

    // One frame per condition under the arch, and the door in rain and dry.
    (int Seed, int Tick)[] shots = [(0, Arch), (1, Arch), (Rain, Arch), (Dry, Arch), (Rain, Door), (Dry, Door)];
    var site = Path.Combine(scratch.Path, "site");
    Cli.Output(TimeSpan.FromSeconds(900), "export", "web", "--project", project, "--out", site, "--no-aot");
    var native = new Rgb[shots.Length];
    void Capture(int i)
    {
        var path = Path.Combine(scratch.Path, $"native-{i}.png");
        Cli.Output(TimeSpan.FromSeconds(300), ["capture", "--project", project, .. i > 0 ? ["--no-build"] : Array.Empty<string>(),
            "--seed", $"{shots[i].Seed}", "--tick", $"{shots[i].Tick}", "--width", $"{Width}", "--height", $"{Height}", "--quality", "review", "--out", path]);
        native[i] = Rgb.Load(path);
    }
    // The first capture builds the desktop host, the others share it.
    Capture(0);
    Parallel.For(1, shots.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 }, Capture);
    Save(output, "native", shots, native);
    Weather("desktop", native);
    var web = await Browse(site, shots, runs);
    Save(output, "browser", shots, web);
    Weather("browser", web);
    for (int i = 0; i < shots.Length; i++)
    {
        double mean = native[i].MeanDifference(web[i]);
        Console.WriteLine($"{conditions[shots[i].Seed]} at tick {shots[i].Tick}: desktop and browser differ by {mean:0.00}/255 on average");
        // The page has drawn a few frames by now, so its reflections have the history that a single capture lacks.
        Check.That(mean < 3, mean);
    }
    Console.WriteLine($"Passed The Courtyard headless, on the desktop and in the browser: {shots.Length} frames compared.");
});

JsonArray[] Headless(string project, string folder)
{
    // The first run builds the game, the others replay the same build side by side.
    var frames = new JsonArray[conditions.Length];
    void Replay(int seed)
    {
        var trace = Path.Combine(folder, $"{conditions[seed]}.json");
        var receipt = Cli.Json(["run", "--project", project, .. seed > 0 ? ["--no-build"] : Array.Empty<string>(), "--seed", $"{seed}",
            "--verify", "--expect-complete", "--save", trace]);
        Check.That((bool)receipt["verified"]! && (bool)receipt["completed"]! && (int)receipt["tick"]! == End, receipt);
        frames[seed] = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
    }
    Replay(0);
    Parallel.For(1, conditions.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 }, Replay);

    static JsonNode At(JsonArray run, int tick) => run[tick]!["state"]!;
    // Light and weather change neither the walk nor what happens on it.
    for (int seed = 0; seed < conditions.Length; seed++)
    {
        Check.That(Cinematic.Events(frames[seed]).SequenceEqual(Cinematic.Events(frames[0])), conditions[seed]);
        for (int tick = 0; tick <= End; tick++)
        {
            var state = At(frames[seed], tick).DeepClone();
            Check.Equal(conditions[seed], (string?)state["square"]!["condition"]);
            // Only rain leaves a traveller dry under cover: from the arch inward and nowhere else on this route.
            Check.Equal(seed == Rain && tick >= 2003, (bool)state["traveller"]!["dry"]!);
            state["square"]!["condition"] = conditions[0];
            state["traveller"]!["dry"] = false;
            Check.That(JsonNode.DeepEquals(state, At(frames[0], tick)), $"{conditions[seed]} at tick {tick}: {state}");
        }
    }

    var route = frames[0].SelectMany(f => f!["events"]!.AsArray().Where(e => (string?)e!["kind"] is not ("step" or "rung" or "camera"))
        .Select(e => (string)e!["kind"]!)).ToArray();
    Check.Equal("grab climbed key gate door entered lantern complete", string.Join(' ', route));
    var cameras = frames[0].SelectMany(f => f!["events"]!.AsArray().Where(e => (string?)e!["kind"] == "camera").Select(e => (string)e!["reason"]!));
    Check.Equal("square follow square arch door hall", string.Join(' ', cameras));

    // While climbing, the hand that bears the weight rests on a batten. Battens are 26 cm apart from 17 cm up.
    int held = 0, climbing = 0;
    for (int tick = 426; tick < 484; tick++)
    {
        var state = At(frames[0], tick);
        Check.That((string?)state["traveller"]!["mode"] is "Climbing" or "Hanging", state["traveller"]);
        climbing++;
        bool Holds(string side)
        {
            var hand = state["hands"]![side]!;
            double y = ((double)hand[1]! - .17) / .26;
            return Math.Abs(y - Math.Round(y)) * .26 < .045 && (double)hand[0]! < -7.92;
        }
        if (Holds("left") || Holds("right")) held++;
    }
    Console.WriteLine($"A hand rests on a batten in {held} of {climbing} climbing ticks.");
    Check.That(held == climbing, (held, climbing));

    // The room changes with the camera, and the way opens before the traveller reaches it.
    Check.Equal("outdoors passage hall", string.Join(' ', frames[0].Select(f => (string)f!["state"]!["square"]!["room"]!)
        .Aggregate(new List<string>(), (rooms, room) => { if (rooms.Count == 0 || rooms[^1] != room) rooms.Add(room); return rooms; })));
    Check.Equal(1d, (double)At(frames[0], End)["door"]!["open"]!);
    return frames;
}

// Compare rain with the same light on dry stone. The boxes are pixels of the 640 x 360 frame.
void Weather(string where, Rgb[] shots)
{
    static double Change(Rgb a, Rgb b, int x0, int y0, int x1, int y1) => a.Crop(x0, y0, x1, y1).MeanDifference(b.Crop(x0, y0, x1, y1));
    double open = Change(shots[2], shots[3], 0, 330, 190, 360), covered = Change(shots[2], shots[3], 270, 245, 380, 270);
    double inside = shots[4].MeanDifference(shots[5]);
    Console.WriteLine($"Rain against dry stone on the {where}: open paving {open:0.0}, flagstones under the arch {covered:0.0}, at the door {inside:0.00} of 255");
    // Falling drops and reflections change a little everywhere. Water on the stone changes far more.
    Check.That(open > 12 && covered < open / 4 && inside < open / 4, (open, covered, inside));
    for (int i = 0; i < 4; i++)
    for (int j = 0; j < i; j++) Check.That(shots[i].MeanDifference(shots[j]) > 3, (conditions[i], conditions[j]));
}

async Task<Rgb[]> Browse(string folder, (int Seed, int Tick)[] shots, JsonArray[] runs)
{
    await using var site = await StaticSite.Start(folder);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var images = new Rgb[shots.Length];
    // The page's bars above and below the canvas take the rest of the window.
    // Two pages side by side keep the cores busy while one of them starts or replays.
    await Parallel.ForAsync(0, shots.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 }, async (i, _) =>
    {
        var (seed, tick) = shots[i];
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = Width, Height = Height + Bars }, DeviceScaleFactor = 1 });
        page.SetDefaultTimeout(180000);
        var errors = Browser.Errors(page);
        await Browser.SmallFirstFrame(page);
        await page.GotoAsync($"{site.Url}?quality=review&profile=1&capture=1&seed={seed}&tick={tick}");
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
        var snapshot = JsonNode.Parse(await page.EvaluateAsync<string>("""
            async () => {
                const runtime = getDotnetRuntime(0)
                const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
                return Mantis.Web.Program.Snapshot()
            }
            """))!;
        Check.That(JsonNode.DeepEquals(snapshot, runs[seed][tick]), $"{conditions[seed]} at tick {tick}: {snapshot}");
        // The page draws again once its bars have taken their part.
        await page.WaitForFunctionAsync($"!window.mantisRenderer.busy && document.querySelector('canvas').height === {Height}");
        images[i] = await Browser.Frame(page);
        Check.Equal((Width, Height), (images[i].Width, images[i].Height));
        Check.That(errors.Count == 0, string.Join('\n', errors));
        await page.CloseAsync();
    });
    return images;
}

void Save(string? output, string renderer, (int Seed, int Tick)[] shots, Rgb[] images)
{
    if (output == null) return;
    for (int i = 0; i < shots.Length; i++)
        File.WriteAllBytes(Path.Combine(output, $"{conditions[shots[i].Seed]}-{shots[i].Tick}-{renderer}.png"), images[i].Png());
}
