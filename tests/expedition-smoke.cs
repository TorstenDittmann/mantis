// Play The Expedition's recorded route up the ridge, up the cliff, through the sunrise and to the flag.
// Headless, check that planted feet and climbing hands stay where they are, that the clothes hold together, that the face
// changes and that the camera never jumps. Then take over at seven moments of the close-up and check that the player has
// control at once and the camera still never jumps. On the desktop and in Chromium, compare the same ticks.
// The browser plays an interpreted build up to the close-up, which takes several minutes.
// Usage: dotnet run tests/expedition-smoke.cs [-- --headless | --out NEW_DIRECTORY]
// CI headless (Expedition) -- --headless: Climb The Expedition headless, take over its close-up and try four more lines up the cliff
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 640, Height = 360, Bars = 97, End = 6953;
// The ridge at sunrise and her face.
int[] shots = [1400, 5171];

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-expedition-");
    var project = Path.Combine(Repo.Root, "samples", "Expedition");
    var output = RenderProbe.OutDirectory([.. args.Where(a => a != "--headless")], "tests/expedition-smoke.cs");
    var frames = Headless(project, scratch.Path);
    TakeOver(project, scratch.Path, frames);
    OtherLines(project, scratch.Path, frames);
    if (args.Contains("--headless"))
    {
        Console.WriteLine($"Passed The Expedition headless: {End} ticks, seven ways to take over and four other lines up the cliff.");
        return;
    }

    var site = Path.Combine(scratch.Path, "site");
    Cli.Output(TimeSpan.FromSeconds(900), "export", "web", "--project", project, "--out", site, "--no-aot");
    string[] size = ["--width", $"{Width}", "--height", $"{Height}", "--quality", "review"];
    var native = new Rgb[shots.Length];
    // The first run builds the desktop host, the others share it.
    Capture(0);
    Parallel.For(1, shots.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 }, Capture);
    Save(output, "native", native);
    var web = await Browse(site, frames);
    Save(output, "browser", web);
    for (int i = 0; i < shots.Length; i++)
    {
        double mean = native[i].MeanDifference(web[i]);
        Console.WriteLine($"Tick {shots[i]}: desktop and browser differ by {mean:0.00}/255 on average");
        Check.That(mean < 5, mean);
    }
    Console.WriteLine($"Passed The Expedition headless, on the desktop and in the browser: {shots.Length} frames compared.");

    void Capture(int i)
    {
        var path = Path.Combine(scratch.Path, $"native-{i}.png");
        string[] build = i == 0 ? [] : ["--no-build"];
        Cli.Output(TimeSpan.FromSeconds(400), ["capture", "--project", project, .. build, "--tick", $"{shots[i]}", .. size, "--out", path]);
        native[i] = Rgb.Load(path);
    }
});

static JsonObject State(JsonArray run, int tick) => run[tick]!["state"]!.AsObject();
static double Num(JsonObject state, string part, string field) => (double)state[part]![field]!;
static string Mode(JsonArray run, int tick) => (string)State(run, tick)["climber"]!["mode"]!;

static (double Step, double Turn) Camera(JsonArray run, int from, int to)
{
    double step = 0;
    for (int tick = from + 1; tick <= to; tick++)
    {
        JsonObject a = State(run, tick - 1), b = State(run, tick);
        double x = Num(b, "camera", "x") - Num(a, "camera", "x"), y = Num(b, "camera", "y") - Num(a, "camera", "y"), z = Num(b, "camera", "z") - Num(a, "camera", "z");
        step = Math.Max(step, Math.Sqrt(x * x + y * y + z * z));
    }
    return (step, Num(State(run, to), "camera", "turn"));
}

static JsonArray Headless(string project, string folder)
{
    var trace = Path.Combine(folder, "route.json");
    var receipt = Cli.Json(["run", "--project", project, "--verify", "--expect-complete", "--save", trace]);
    Check.That((bool)receipt["verified"]! && (bool)receipt["completed"]! && (int)receipt["tick"]! == End, receipt["tick"]);
    var frames = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
    var scan = Command.Run("dotnet", [Repo.Cli, "audit", "--project", project, "--no-build", "--tick", "60"], Repo.Root, timeout: TimeSpan.FromSeconds(120));
    var audit = JsonNode.Parse(scan.Output)!["audit"]!;
    Check.That((int)audit["errors"]! == 0, audit["issues"]!);

    var story = frames.SelectMany(f => f!["events"]!.AsArray()).Select(e => $"{(string)e!["kind"]!} {(string)e["objectId"]!}").Where(e => !e.StartsWith("step") && !e.StartsWith("breath") && !e.StartsWith("hold") && !e.StartsWith("pull"));
    Check.Equal("grabbed wall, reached edge, reached summit, scene sunrise, scene sunrise, grabbed halyard, raised flag, released halyard, complete summit", string.Join(", ", story));

    int planted = 0;
    for (int tick = 1; tick <= End; tick++)
    {
        var state = State(frames, tick);
        Check.That(Num(state, "camera", "clear") > .15, $"tick {tick}: the camera is in the ground: {state["camera"]}");
        // A hand and the other foot may move together. The other two hold her.
        if (Mode(frames, tick) == "climb") Check.That(Num(state, "climber", "holding") >= 2, $"tick {tick}: {state["climber"]}");
        planted = (int)Num(state, "contact", "planted");
    }
    var last = State(frames, End);
    double slip = Num(last, "contact", "slip"), gap = Num(last, "contact", "gap"), hold = Num(last, "contact", "hold"), inside = Num(last, "contact", "inside"), stretch = Num(last, "cloth", "stretch");
    // Where she steps up onto a stone, the foot behind comes off a little before it lets go.
    Check.That(planted > 2000 && slip < .005 && gap < .06 && hold < .01 && inside < .03, last["contact"]);
    Check.That(stretch < .06, last["cloth"]);
    // The skirt stays outside her legs. In the crease of a knee pulled up to the chest there is no room for it.
    double legs = Enumerable.Range(0, End + 1).Where(t => Mode(frames, t) is not ("climb" or "mantle")).Max(t => Num(State(frames, t), "cloth", "inside"));
    double creases = Enumerable.Range(0, End + 1).Max(t => Num(State(frames, t), "cloth", "inside"));
    Check.That(legs < .012 && creases < .06, $"the skirt is {legs} and {creases} m inside her legs");
    var (step, turn) = Camera(frames, 0, End);
    Check.That(step < .14 && turn < .05 && (int)last["camera"]!["cuts"]! == 0, last["camera"]);
    var faces = Enumerable.Range(0, End + 1).Select(t => (string?)State(frames, t)["face"]!["expression"]).Where(e => e != null).Distinct().ToArray();
    Check.That(new[] { "strain", "wonder", "smile" }.All(faces.Contains), string.Join(' ', faces));
    foreach (var (shape, least) in new[] { ("smile", .4), ("wonder", .3), ("blink", .8), ("strain", .3) })
        Check.That(Enumerable.Range(0, End + 1).Max(t => Num(State(frames, t), "face", shape)) > least, shape);
    int sunrise = Enumerable.Range(0, End).First(t => Mode(frames, t) == "scene");
    double Face(int offset, string name) => Num(State(frames, sunrise + offset), "face", name);
    Check.That(Face(136, "blink") > .95 && Face(136, "down") == 0, "glare blink");
    Check.That(Face(246, "blink") < .1 && Face(246, "down") > .1, "lids follow the downward glance");
    Check.That(Face(500, "smile") > Face(500, "smileRight") + .05, "asymmetric smile");
    var jaw = Enumerable.Range(480, 100).Select(t => Face(t, "jaw")).ToArray();
    Check.That(jaw.Max() - jaw.Min() > .02, "breathing continues through the smile");
    Console.WriteLine($"Feet slip {slip * 1000:0} mm and stay within {gap * 100:0.0} cm of the ground in {planted} contacts, hands and boots within {hold * 1000:0} mm of their holds, and the body at most {inside * 100:0.0} cm in the rock");
    Console.WriteLine($"The skirt goes at most {legs * 1000:0} mm into her legs on foot and {creases * 100:0.0} cm on the wall");
    Console.WriteLine($"At most {stretch:P1} of a garment's edges stretch by half, and the camera moves at most {step * 100:0} cm and {turn:0.000} rad in a tick without a cut");
    return frames;
}

// The rock is the same everywhere, so she has to get up along any line, not only along the recorded one.
static void OtherLines(string project, string folder, JsonArray route)
{
    int begins = Enumerable.Range(0, End).First(t => Mode(route, t) == "climb") + 1;
    (string Name, Func<int, (double X, double Y)> Stick)[] lines =
    [
        ("left", t => (t < 500 ? -1 : 0, 1)), ("right", t => (t < 500 ? 1 : 0, 1)), ("zigzag", t => (t / 260 % 2 == 0 ? .8 : -.8, .8)),
        // Up, down again for a while, and across with pauses.
        ("doubts", t => t % 900 < 500 ? (0, 1) : t % 900 < 640 ? (0, -1) : t % 900 < 700 ? (0, 0) : (-.7, .4)),
    ];
    Parallel.ForEach(lines, new ParallelOptions { MaxDegreeOfParallelism = 3 }, line =>
    {
        int until = begins + 4200;
        var inputs = new JsonArray();
        for (int tick = 1; tick <= until; tick++)
        {
            var input = route[Math.Min(tick, begins)]!["input"]!.DeepClone().AsObject();
            if (tick >= begins)
            {
                (input["lookX"], input["lookY"]) = (0, 0);
                (input["moveX"], input["moveY"]) = line.Stick(tick - begins);
            }
            inputs.Add(new JsonObject { ["tick"] = tick, ["input"] = input });
        }
        string replay = Path.Combine(folder, $"line-{line.Name}.json"), trace = Path.Combine(folder, $"climbed-{line.Name}.json");
        File.WriteAllText(replay, inputs.ToJsonString());
        Cli.Json(["run", "--project", project, "--no-build", "--replay", replay, "--until", $"{until}", "--save", trace]);
        var frames = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
        int top = Enumerable.Range(begins, until - begins).FirstOrDefault(t => (bool)State(frames, t)["climber"]!["topped"]!);
        var state = State(frames, top == 0 ? until : top);
        double hold = Num(state, "contact", "hold"), inside = Num(state, "contact", "inside");
        Console.WriteLine($"Line '{line.Name}': on top after {(top - begins) / 60.0:0} s, holds within {hold * 1000:0} mm, the body at most {inside * 100:0.0} cm in the rock");
        Check.That(top > 0 && hold < .01 && inside < .08, $"{line.Name}: {state["climber"]} {state["contact"]}");
    });
}

// Give the player's stick a push at another moment of the close-up each time.
static void TakeOver(string project, string folder, JsonArray route)
{
    int begins = Enumerable.Range(0, End).First(t => Mode(route, t) == "scene"), ends = Enumerable.Range(begins, 2000).First(t => Mode(route, t) != "scene");
    int[] moments = [25, 100, 200, 320, 450, 580, ends - begins - 12];
    Parallel.ForEach(moments, new ParallelOptions { MaxDegreeOfParallelism = 3 }, moment =>
    {
        int take = begins + moment, until = take + 150;
        var inputs = new JsonArray();
        for (int tick = 1; tick <= until; tick++)
        {
            var input = route[tick]!["input"]!.DeepClone().AsObject();
            // A stick still held from the walk does not count, so it comes back first.
            if (tick >= begins) (input["moveX"], input["moveY"]) = (0, tick >= take ? 1 : 0);
            inputs.Add(new JsonObject { ["tick"] = tick, ["input"] = input });
        }
        string replay = Path.Combine(folder, $"take-{moment}.json"), trace = Path.Combine(folder, $"taken-{moment}.json");
        File.WriteAllText(replay, inputs.ToJsonString());
        Cli.Json(["run", "--project", project, "--no-build", "--replay", replay, "--until", $"{until}", "--save", trace]);
        var frames = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
        Check.That(Mode(frames, take - 1) == "scene" && Mode(frames, take) == "walk", $"{moment}: {Mode(frames, take)}");
        Check.That((int)State(frames, take)["scene"]!["takeovers"]! == 1, State(frames, take)["scene"]);
        double walked = Num(State(frames, take + 30), "climber", "walked") - Num(State(frames, take - 1), "climber", "walked");
        Check.That(walked > .3, $"{moment}: moved {walked} m in half a second");
        var (step, turn) = Camera(frames, take - 30, until);
        Check.That(step < .17 && turn < .08, $"{moment}: {step} m, {turn} rad");
        Check.That(!(bool)State(frames, until)["scene"]!["returning"]! && (string)State(frames, until)["camera"]!["name"]! == "follow", State(frames, until)["camera"]);
        Console.WriteLine($"Taken over after {moment} ticks: {walked:0.00} m in the next half second, camera at most {step * 100:0} cm and {turn:0.000} rad per tick");
    });
}

async Task<Rgb[]> Browse(string folder, JsonArray frames)
{
    await using var site = await StaticSite.Start(folder);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var images = new Rgb[shots.Length];
    // The page's bars above and below the canvas take the rest of the window.
    await Parallel.ForAsync(0, shots.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 }, async (i, _) =>
    {
        int tick = shots[i];
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = Width, Height = Height + Bars }, DeviceScaleFactor = 1 });
        page.SetDefaultTimeout(1500000);
        var errors = Browser.Errors(page);
        await Browser.SmallFirstFrame(page);
        await page.GotoAsync($"{site.Url}?quality=review&profile=1&capture=1&tick={tick}");
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
        var snapshot = JsonNode.Parse(await page.EvaluateAsync<string>("""
            async () => {
                const runtime = getDotnetRuntime(0)
                const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
                return Mantis.Web.Program.Snapshot()
            }
            """))!;
        Agree(snapshot, frames[tick]!, $"tick {tick}");
        // The page draws again once its bars have taken their part.
        await page.WaitForFunctionAsync($"!window.mantisRenderer.busy && document.querySelector('canvas').height === {Height}");
        images[i] = await Browser.Frame(page);
        Check.Equal((Width, Height), (images[i].Width, images[i].Height));
        Check.That(errors.Count == 0, string.Join('\n', errors));
        await page.CloseAsync();
    });
    return images;
}

// The browser rounds the sines of the animation differently in the last bit, so cloth in the wind drifts by centimeters
// and a rounded number may differ by one step. Everything else is equal.
static void Agree(JsonNode? web, JsonNode? native, string path)
{
    if (web is JsonObject a && native is JsonObject b)
    {
        Check.Equal(string.Join(' ', b.Select(p => p.Key)), string.Join(' ', a.Select(p => p.Key)));
        foreach (var (key, value) in a) Agree(value, b[key], $"{path}/{key}");
    }
    else if (web is JsonValue v && native is JsonValue w && v.TryGetValue(out double x) && w.TryGetValue(out double y))
        Check.That(Math.Abs(x - y) <= (path.Contains("/cloth/") ? .15 : .0021), $"{path}: {x} in the browser and {y} on the desktop");
    else Check.That(JsonNode.DeepEquals(web, native), $"{path}: {web} in the browser and {native} on the desktop");
}

void Save(string? output, string renderer, Rgb[] images)
{
    if (output == null) return;
    for (int i = 0; i < shots.Length; i++) File.WriteAllBytes(Path.Combine(output, $"{shots[i]}-{renderer}.png"), images[i].Png());
}
