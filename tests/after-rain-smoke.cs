// Walk After the Rain's recorded route after the rain, in rain, in mist and on dry stone.
// Headless, check that every condition produces the same events and the same walk. On the desktop and in
// Chromium, check the wet paving against
// dry stone, the reflection of the walking traveller, the light of lanterns above the picture, the mist and
// steady shadows between two lanterns, and that both renderers agree.
// Usage: dotnet run tests/after-rain-smoke.cs [-- --headless | --out NEW_DIRECTORY]
// CI environments (AfterTheRain): Compare After the Rain's reflections, wetness, mist and shadow handover on the desktop and in the browser
// CI headless (AfterTheRain) -- --headless: Walk After the Rain's route in four kinds of weather headless
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 640, Height = 360, Bars = 97, End = 2905;
string[] conditions = ["after", "rain", "mist", "dry"];
const int After = 0, Rain = 1, Mist = 2, Dry = 3;
// The low camera at the bend, the view down at the paving with every lantern above the picture, and a
// tick between two lanterns, whose shadows cross on the traveller.
const int Bend = 1960, Down = 1050, Between = 1241;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-after-rain-");
    var project = Path.Combine(Repo.Root, "samples", "AfterTheRain");
    var output = RenderProbe.OutDirectory([.. args.Where(a => a != "--headless")], "tests/after-rain-smoke.cs");
    var runs = Headless(project, scratch.Path);
    if (args.Contains("--headless"))
    {
        Console.WriteLine($"Passed After the Rain headless: {End} ticks with the same events in {conditions.Length} conditions.");
        return;
    }

    (int Seed, int Tick)[] shots = [(After, Down), (Mist, Down), (After, Bend), (Dry, Bend)];
    var site = Path.Combine(scratch.Path, "site");
    Cli.Output(TimeSpan.FromSeconds(900), "export", "web", "--project", project, "--out", site, "--no-aot");
    string[] size = ["--width", $"{Width}", "--height", $"{Height}", "--quality", "review"];
    Rgb[] Sequence(string name, int seed, int from, int until, int stride, bool build = false)
    {
        var folder = Path.Combine(scratch.Path, name);
        Cli.Output(TimeSpan.FromSeconds(300), ["sequence", "--project", project, .. build ? Array.Empty<string>() : ["--no-build"], "--seed", $"{seed}",
            "--tick", $"{from}", "--until", $"{until}", "--stride", $"{stride}", .. size, "--out", folder]);
        return [.. Directory.GetFiles(folder, "*.png").Order(StringComparer.Ordinal).Select(Rgb.Load)];
    }
    // The first run builds the desktop host, the others share it.
    var between = Sequence("between", Dry, Between - 4, Between + 4, 1, build: true);
    // Neither a single capture nor a pinned page has a previous frame to trace, so both show the fallback alone.
    var native = new Rgb[shots.Length];
    Rgb[] wet = [], dry = [], down = [];
    Parallel.Invoke(new ParallelOptions { MaxDegreeOfParallelism = 2 },
    [
        () => wet = Sequence("wet", After, Bend - 60, Bend, 6), () => dry = Sequence("dry", Dry, Bend - 60, Bend, 6),
        () => down = Sequence("down", After, Down - 5, Down, 1),
        .. Enumerable.Range(0, shots.Length).Select<int, Action>(i => () =>
        {
            var path = Path.Combine(scratch.Path, $"native-{i}.png");
            Cli.Output(TimeSpan.FromSeconds(300), ["capture", "--project", project, "--no-build", "--seed", $"{shots[i].Seed}", "--tick", $"{shots[i].Tick}", .. size, "--out", path]);
            native[i] = Rgb.Load(path);
        })
    ]);
    Save(output, "native", shots, native);
    if (output != null) File.WriteAllBytes(Path.Combine(output, $"after-{Bend}-traced.png"), wet[^1].Png());
    Wetness("desktop", native);

    // The camera stands still while the traveller walks toward it. Wet paving mirrors the walk, dry stone only takes its shadow.
    static Rgb Paving(Rgb image) => image.Crop(120, 230, 400, Height);
    double mirrored = Paving(wet[4]).MeanDifference(Paving(wet[^1])), shaded = Paving(dry[4]).MeanDifference(Paving(dry[^1]));
    Console.WriteLine($"The walk changes wet paving by {mirrored:0.0} and dry paving by {shaded:0.0} of 255");
    Check.That(mirrored > 2 * shaded, (mirrored, shaded));

    // While every lantern is above the picture, their light on the paving must not depend on the trace.
    var (with, without) = (down[^1].Mean(), native[0].Mean());
    Console.WriteLine($"With the lanterns offscreen the picture averages {with.R:0.0} {with.G:0.0} {with.B:0.0} with traced reflections and {without.R:0.0} {without.G:0.0} {without.B:0.0} without");
    Check.That(Math.Abs(with.R - without.R) < .1 * with.R && Math.Abs(with.G - without.G) < .1 * with.G && Math.Abs(with.B - without.B) < .1 * with.B, (with, without));

    // A shadow that pops would make one tick change the picture more than its neighbors do.
    var steps = between.Zip(between.Skip(1), (a, b) => a.MeanDifference(b)).ToArray();
    double typical = steps.Order().ElementAt(steps.Length / 2), largest = steps.Max();
    Console.WriteLine($"Between two lanterns a tick changes the picture by {typical:0.00} of 255, and at most by {largest:0.00}");
    Check.That(steps.Length == 8 && largest < typical * 1.4, string.Join(' ', steps));

    var web = await Browse(site, shots, runs);
    Save(output, "browser", shots, web);
    Wetness("browser", web);
    for (int i = 0; i < shots.Length; i++)
    {
        double mean = native[i].MeanDifference(web[i]);
        Console.WriteLine($"{conditions[shots[i].Seed]} at tick {shots[i].Tick}: desktop and browser differ by {mean:0.00}/255 on average");
        Check.That(mean < 3, mean);
    }
    Console.WriteLine($"Passed After the Rain headless, on the desktop and in the browser: {shots.Length} frames compared.");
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
    var audit = Cli.Json(["audit", "--project", project, "--no-build", "--tick", "60"])["audit"]!;
    Check.That((int)audit["errors"]! == 0 && (int)audit["warnings"]! == 0 && !(bool)audit["incomplete"]!, audit["issues"]!);

    static JsonObject At(JsonArray run, int tick) => run[tick]!["state"]!.AsObject();
    string[] Events(JsonArray run) => [.. run.SelectMany(f => f!["events"]!.AsArray()).Where(e => (string?)e!["kind"] is not ("step" or "camera"))
        .Select(e => (string)e!["kind"]! + ((string?)e["reason"] is { } reason ? $":{reason}" : ""))];
    // Weather changes neither the walk nor what happens on it.
    for (int seed = 0; seed < conditions.Length; seed++)
    {
        Check.That(Events(frames[seed]).SequenceEqual(Events(frames[0])), conditions[seed]);
        for (int tick = 0; tick <= End; tick++)
        {
            var (state, first) = (At(frames[seed], tick).DeepClone().AsObject(), At(frames[0], tick).DeepClone().AsObject());
            Check.Equal(conditions[seed], (string?)state["street"]!["condition"]);
            Check.Equal(seed == Dry, (bool)state["traveller"]!["dry"]!);
            if (seed != Dry) Check.That((double)state["weather"]!["wetness"]! > .85 && (double)state["weather"]!["puddles"]! > .5, state["weather"]);
            foreach (var part in new[] { state, first })
            {
                part.Remove("street");
                part.Remove("weather");
                part["traveller"]!.AsObject().Remove("dry");
            }
            Check.That(JsonNode.DeepEquals(state, first), $"{conditions[seed]} at tick {tick}: {state}");
        }
    }
    Check.Equal("passed:0 passed:1 passed:2 passed:3 lit:4 passed:4 passed:5 passed:6 passed:7 arrived complete", string.Join(' ', Events(frames[0])));
    var cameras = frames[0].SelectMany(f => f!["events"]!.AsArray().Where(e => (string?)e!["kind"] == "camera").Select(e => (string)e!["reason"]!));
    Check.Equal("start follow bend follow", string.Join(' ', cameras));

    // The rain ends during the first shot in one condition and never in another.
    Check.That((double)At(frames[After], 1)["weather"]!["rain"]! > .4 && (double)At(frames[After], 420)["weather"]!["rain"]! == 0, "after");
    Check.That((double)At(frames[Rain], End)["weather"]!["rain"]! > .5 && (double)At(frames[Mist], 1)["weather"]!["rain"]! == 0, "rain and mist");

    return frames;
}

// Compare wet paving and mist with dry stone in clear air, all under the same lanterns.
void Wetness(string where, Rgb[] shots)
{
    double paving = shots[2].Crop(0, 240, Width, Height).MeanDifference(shots[3].Crop(0, 240, Width, Height));
    double walls = shots[2].Crop(130, 0, 400, 180).MeanDifference(shots[3].Crop(130, 0, 400, 180));
    // Mist lifts the dark parts of the picture and leaves less between them and the bright ones.
    static double Shadows(Rgb image) => image.Luma().Pixels.Order().Take(Width * Height / 10).Average(v => (double)v);
    double clear = Shadows(shots[0]), mist = Shadows(shots[1]);
    Console.WriteLine($"Wet against dry stone on the {where}: paving {paving:0.0}, walls {walls:0.0} of 255. The darkest tenth is {clear:0.0} in clear air and {mist:0.0} in mist");
    Check.That(paving > 12 && walls < paving / 2 && mist > clear * 1.3, (paving, walls, clear, mist));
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
