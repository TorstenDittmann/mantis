// Take Ridgeway's courier through a whole year. Headless, check that every season comes on its day, that leaves and snow
// follow it and that the way to the depot stays the same. On the desktop and in Chromium, draw a day of each season: grass
// and leaves are green in summer and golden in autumn, winter is white, and both renderers agree. A seek must repeat a frame.
// Usage: dotnet run tests/ridgeway-smoke.cs [-- --headless | --out NEW_DIRECTORY]
// CI input (Ridgeway): Compare one picture of each season in Ridgeway on the desktop and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 640, Height = 360, Bars = 97, End = 2568;
string[] seasons = ["spring", "summer", "autumn", "winter"];
int[] shots = [70, 800, 1440, 2130];

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-ridgeway-");
    var project = Path.Combine(Repo.Root, "samples", "Ridgeway");
    var output = RenderProbe.OutDirectory([.. args.Where(a => a != "--headless")], "tests/ridgeway-smoke.cs");
    var frames = Headless(project, scratch.Path);
    if (args.Contains("--headless"))
    {
        Console.WriteLine($"Passed Ridgeway headless: a year in {End} ticks.");
        return;
    }

    var site = Path.Combine(scratch.Path, "site");
    Cli.Output(TimeSpan.FromSeconds(900), "export", "web", "--project", project, "--out", site, "--no-aot");
    var native = new Rgb[shots.Length];
    Rgb Capture(int tick, string name)
    {
        var path = Path.Combine(scratch.Path, name + ".png");
        Cli.Output(TimeSpan.FromSeconds(600), ["capture", "--project", project, .. name == "spring" ? (string[])[] : ["--no-build"], "--tick", $"{tick}",
            "--width", $"{Width}", "--height", $"{Height}", "--quality", "review", "--out", path]);
        return Rgb.Load(path);
    }
    // The first run builds the desktop host, the others share it.
    native[0] = Capture(shots[0], seasons[0]);
    Rgb again = native[0];
    Parallel.For(1, shots.Length + 1, new ParallelOptions { MaxDegreeOfParallelism = 2 }, i =>
    {
        if (i < shots.Length) native[i] = Capture(shots[i], seasons[i]);
        else again = Capture(shots[2], "again");
    });
    Save(output, "native", native);
    Check.Equal(0.0, native[2].MeanDifference(again));
    Judge("desktop", native);
    var web = await Browse(site, frames);
    Save(output, "browser", web);
    Judge("browser", web);
    for (int i = 0; i < shots.Length; i++)
    {
        double mean = native[i].MeanDifference(web[i]);
        Console.WriteLine($"{seasons[i]} at tick {shots[i]}: desktop and browser differ by {mean:0.00}/255 on average");
        Check.That(mean < 5, mean);
    }
    Console.WriteLine($"Passed Ridgeway headless, on the desktop and in the browser: {shots.Length} seasons compared.");
});

static JsonNode State(JsonArray frames, int tick) => frames[tick]!["state"]!;

static JsonArray Headless(string project, string scratch)
{
    var trace = Path.Combine(scratch, "ridgeway.json");
    var end = JsonNode.Parse(Cli.Output(TimeSpan.FromSeconds(300), "run", "--project", project, "--verify", "--expect-complete", "--save", trace))!;
    Check.That((bool)end["verified"]! && (bool)end["succeeded"]! && (int)end["tick"]! == End, end["tick"]);
    var frames = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
    Check.Equal("60:dug 120:broken 528:summer 1097:evicted 1108:delivered 1128:autumn 1378:restored 1728:winter 2153:returned 2328:spring", string.Join(" ",
        frames.SelectMany(f => f!["events"]!.AsArray().Select(e => $"{f["tick"]}:{e!["kind"]}"))));
    double Year(int tick, string field) => (double)State(frames, tick)["year"]![field]!;
    // Bare at first, green all summer, bare again before the snow lies, and green again at the end.
    Check.That(Year(1, "leaves") < .3 && Year(End, "leaves") > .9, "spring");
    for (int tick = 600; tick < 1000; tick++) Check.That(Year(tick, "leaves") == 1 && Year(tick, "turned") == 0 && Year(tick, "snow") == 0, tick);
    Check.That(Year(1440, "turned") > .95 && Year(1440, "leaves") > .5, "autumn");
    for (int tick = 1950; tick < 2150; tick++) Check.That(Year(tick, "leaves") == 0 && Year(tick, "snow") > .9, tick);
    Check.That(Year(End, "snow") == 0 && Year(260, "wet") > .5, "weather");
    return frames;
}

static void Judge(string where, Rgb[] shots)
{
    // Mean color of the lower two thirds, which hold ground and trees. The dial is in the left corner.
    var ground = shots.Select(s => s.Crop(170, Height / 3, Width, Height).Mean()).Select(c => (double[])[c.R, c.G, c.B]).ToArray();
    Console.WriteLine($"Ground on the {where}: {string.Join(", ", ground.Select(c => $"{c[0]:0} {c[1]:0} {c[2]:0}"))}");
    var (spring, summer, autumn, winter) = (ground[0], ground[1], ground[2], ground[3]);
    Check.That(spring[1] > spring[0] + 2 && summer[1] > summer[0] + 2 && Math.Min(spring[1] / spring[2], summer[1] / summer[2]) > 1.3, "green");
    Check.That(autumn[0] > autumn[1] + 4 && autumn[1] > autumn[2] * 1.2, "golden");
    Check.That(winter.Min() > 110 && winter.Max() - winter.Min() < 25, "white");
}

async Task<Rgb[]> Browse(string folder, JsonArray frames)
{
    await using var site = await StaticSite.Start(folder);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var images = new Rgb[shots.Length];
    // Two pages side by side keep the cores busy while one of them starts or replays.
    await Parallel.ForAsync(0, shots.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 }, async (i, _) =>
    {
        // The page's bars above and below the canvas take the rest of the window.
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = Width, Height = Height + Bars }, DeviceScaleFactor = 1 });
        page.SetDefaultTimeout(300000);
        var errors = Browser.Errors(page);
        await Browser.SmallFirstFrame(page);
        await page.GotoAsync($"{site.Url}?quality=review&profile=1&capture=1&tick={shots[i]}");
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
        var snapshot = JsonNode.Parse(await page.EvaluateAsync<string>("""
            async () => {
                const runtime = getDotnetRuntime(0)
                const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
                return Mantis.Web.Program.Snapshot()
            }
            """))!;
        Check.That(JsonNode.DeepEquals(snapshot, frames[shots[i]]), $"{seasons[i]}: {snapshot}");
        // The page draws again once its bars have taken their part.
        await page.WaitForFunctionAsync($"!window.mantisRenderer.busy && document.querySelector('canvas').height === {Height}");
        images[i] = await Browser.Frame(page);
        Check.Equal((Width, Height), (images[i].Width, images[i].Height));
        Check.That(errors.Count == 0, string.Join('\n', errors));
        await page.CloseAsync();
    });
    return images;
}

void Save(string? output, string renderer, Rgb[] images)
{
    if (output == null) return;
    for (int i = 0; i < shots.Length; i++) File.WriteAllBytes(Path.Combine(output, $"{seasons[i]}-{renderer}.png"), images[i].Png());
}
