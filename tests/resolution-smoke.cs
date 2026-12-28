// Check dynamic resolution on the desktop and in the browser: fixed scales keep the output size and a sharp HUD,
// and a camera that crosses an expensive view twice drops the scale, meets the budget and recovers.
// Usage: dotnet run tests/resolution-smoke.cs -- [--out NEW_DIRECTORY]
// CI post: Check fixed render scales, a sharp HUD and two crossings of an expensive view with dynamic resolution on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 320, Height = 180;
const int Expensive = 0, Cheap = 1;
string[] scales = ["1", "0.5", "0.75"];
// The crossing: settle on the cheap wall, turn to the expensive one, back, and again.
(int View, int Frames)[] route = [(Cheap, 30), (Expensive, 120), (Cheap, 120), (Expensive, 120), (Cheap, 120)];
// Software WebGPU takes about a second for the desktop's expensive view, so the browser crosses 16 layers of glass in
// shorter segments. A full measurement still fits in each.
(int View, int Frames)[] pageRoute = [(Cheap, 10), (Expensive, 60), (Cheap, 60), (Expensive, 60), (Cheap, 60)];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "resolution-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-resolution-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "resolution", web: false);
    RenderProbe.Build(browser, "resolution", web: true);

    // Fixed scales on the desktop.
    var fixedNative = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(120), ["fixed", .. scales]));
    var desktop = new Dictionary<(string, int), Rgb>();
    foreach (var result in fixedNative)
    {
        string scale = Scale(result);
        int view = (int)result["view"]!;
        desktop[(scale, view)] = RenderProbe.Frame(result, false, Path.Combine(native, $"fixed-{scale}-{view}.png"), output,
            $"desktop-{scale}-{view}");
    }
    VerifyFixed(fixedNative, desktop, "desktop");

    // Fixed scales in the browser, the same renderer on WebGPU.
    var pages = await RenderProbe.WebGpu(browser, "resolution",
        [("fixed", new { mode = "fixed", width = Width, height = Height, scales = scales.Select(s => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray() })]);
    var fixedWeb = pages["fixed"]!.AsArray().Select(r => r!).ToArray();
    var web = new Dictionary<(string, int), Rgb>();
    foreach (var result in fixedWeb)
        web[(Scale(result), (int)result["view"]!)] = RenderProbe.Frame(result, true, "", output, $"browser-{Scale(result)}-{(int)result["view"]!}");
    VerifyFixed(fixedWeb, web, "browser");
    foreach (var (key, image) in desktop)
    {
        double difference = Mean(image, web[key]);
        Check.That(difference < 6, (key, difference));
    }

    // The controller's own changes keep the history of temporal anti-aliasing, reflections and exposure.
    var history = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(120), ["history"]));
    Check.Equal(50, history.Length);
    var steps = history[..48];
    double Change(int frame) => (double)steps[frame]["change"]!;
    Check.That((double)steps[15]["scale"]! == 1 && (double)steps[16]["scale"]! < 1 && (double)steps[32]["scale"]! > (double)steps[31]["scale"]!,
        string.Join("\n", steps.Select(s => s.ToJsonString())));
    foreach (var step in steps[1..])
        Check.That((int)step["temporalFrame"]! == (int)step["frame"]! && (int)step["temporalResets"]! == 1
            && (string?)step["reflections"] == "active" && (int)step["reflectionResets"]! == 1, step.ToJsonString());
    Check.That(steps[1..].Select(s => (int)s["targets"]!).Max() <= (int)steps[1]["targets"]! + 2, "a scale change left targets behind");
    Console.WriteLine($"history: the frames of the two scale changes differ by {Change(16):0.00} and {Change(32):0.00} from the ones before");
    // The hard tile edges soften or sharpen. Losing the history, and with it the floor's reflections, changes 14 and 19.
    Check.That(Change(16) < 9 && Change(32) < 9, (Change(16), Change(32)));
    foreach (var restart in history[48..])
        Check.That((int)restart["temporalFrame"]! == 0 && (string?)restart["reflections"] == "reset", restart.ToJsonString());

    // Cross the expensive view twice on the desktop. Offscreen frames wait for the device, so the timings are real.
    var crossing = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(300),
        ["cross", .. route.Select(r => $"{r.View}:{r.Frames}")]));
    var calibration = crossing[0];
    var frames = crossing[1..^1];
    var summary = crossing[^1];
    VerifyCrossing("desktop", route, calibration, frames, summary["drops"]!.GetValue<int>(), summary["raises"]!.GetValue<int>());

    // And in the browser. The page waits for each frame's work and reports its cost, as the desktop host measures it.
    var page = (await RenderProbe.WebGpu(browser, "resolution",
        [("cross", new { mode = "cross", width = Width, height = Height, layers = 16,
            route = pageRoute.Select(r => new[] { r.View, r.Frames }).ToArray() })]))["cross"]!;
    var browserFrames = page["frames"]!.AsArray().Select(f => f!).ToArray();
    VerifyCrossing("browser", pageRoute, page, browserFrames, null, null);
});

// Frames at least ten frames after the last scale change of a segment.
static IEnumerable<JsonNode> Steady(JsonNode[] segment) => segment.Where((f, i) => i >= 10
    && Enumerable.Range(i - 10, 10).All(j => (double)segment[j]["scale"]! == (double)f["scale"]!));

static string Scale(JsonNode result) => ((double)result["scale"]!).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

static double Mean(Rgb a, Rgb b)
{
    long sum = 0;
    for (int i = 0; i < a.Pixels.Length; i++) sum += Math.Abs(a.Pixels[i] - b.Pixels[i]);
    return (double)sum / a.Pixels.Length;
}

void VerifyFixed(JsonNode[] results, Dictionary<(string, int), Rgb> images, string host)
{
    Check.Equal(scales.Length * 2, results.Length);
    foreach (var result in results)
    {
        var scale = (double)result["scale"]!;
        var context = $"{host} {result.ToJsonString()}";
        // The output keeps its size. The world's targets follow the scale.
        Check.That((int)result["width"]! == Width && (int)result["height"]! == Height, context);
        Check.That((int)result["renderWidth"]! == (int)Math.Round(Width * scale) && (int)result["renderHeight"]! == (int)Math.Round(Height * scale), context);
        var image = images[(Scale(result), (int)result["view"]!)];
        Check.That(image.Width == Width && image.Height == Height, context);
        // The HUD draws at the output size: the bar's edges and the one-pixel line are the same pixels at every
        // scale, and the world shows right next to them.
        var full = images[("1", (int)result["view"]!)];
        var bar = full.Pixel(80, 160);
        var line = full.Pixel(241, 40);
        Check.That(bar == (255, 204, 51) && line == (0, 255, 255), (context, bar, line));
        foreach (var (x, y) in new[] { (0, 179), (159, 135), (80, 160), (0, 135), (159, 179) })
            Check.That(image.Pixel(x, y) == bar, (context, x, y, image.Pixel(x, y)));
        foreach (var y in new[] { 0, 40, 89 })
            Check.That(image.Pixel(241, y) == line, (context, y, image.Pixel(241, y)));
        foreach (var (x, y) in new[] { (160, 170), (80, 134), (240, 40), (242, 40), (241, 90) })
            Check.That(image.Pixel(x, y) != bar && image.Pixel(x, y) != line, (context, x, y, image.Pixel(x, y)));
    }
    foreach (var view in new[] { Expensive, Cheap })
    {
        // Scaled worlds are softer copies of the full-scale frame, not different images.
        var full = images[("1", view)];
        foreach (var scale in scales.Skip(1))
        {
            double difference = Mean(full, images[(scale, view)]);
            Check.That(difference > 0 && difference < 12, (host, view, scale, difference));
            Console.WriteLine($"{host} view {view} at {scale}: mean difference {difference:0.00} from full scale");
        }
    }
}

void VerifyCrossing(string host, (int View, int Frames)[] route, JsonNode calibration, JsonNode[] frames, int? drops, int? raises)
{
    double cheap = (double)calibration["cheap"]!, expensive = (double)calibration["expensive"]!, budget = (double)calibration["budget"]!;
    Console.WriteLine($"{host}: cheap view {cheap:0.0} ms, expensive view {expensive:0.0} ms at full scale, budget {budget:0.0} ms");
    // The fixture must make the crossing worth a scale change.
    Check.That(expensive > 2.5 * cheap, (host, cheap, expensive));
    Check.Equal(route.Sum(r => r.Frames), frames.Length);
    Check.That(frames.All(f => (int)f["width"]! == Width && (int)f["height"]! == Height), host);
    int start = 0;
    var segments = new List<JsonNode[]>();
    foreach (var (_, count) in route)
    {
        segments.Add(frames[start..(start + count)]);
        start += count;
    }
    static double At(JsonNode f, string key) => (double)f[key]!;
    // The browser warmup lasts just ten frames. Always check the last one before the turn.
    Check.That(segments[0].Skip(Math.Min(10, segments[0].Length - 1)).All(f => At(f, "scale") == 1), host);
    foreach (int expensiveSegment in new[] { 1, 3 })
    {
        var segment = segments[expensiveSegment];
        int response = Array.FindIndex(segment, f => At(f, "scale") < 1);
        var settled = segment[(segment.Length / 2)..];
        var meets = settled.Count(f => At(f, "ms") <= budget * 1.15) / (double)settled.Length;
        // The controller keeps the median frame of the scale it holds within 5 % of the budget, checked here with room
        // for a shared CI machine. Software rendering spreads single frames widely around it, and a probe up that
        // misses costs about 20 frames over it.
        var held = settled.GroupBy(f => At(f, "scale")).MaxBy(g => g.Count())!.ToArray();
        double Median(IEnumerable<JsonNode> f) { var ms = f.Select(x => At(x, "ms")).Order().ToArray(); return ms[ms.Length / 2]; }
        double heldMedian = Median(held), settledMedian = Median(settled);
        var after = segments[expensiveSegment + 1];
        int recovered = Array.FindIndex(after, f => At(f, "scale") == 1);
        // Image stability: how often the scale changes while the camera holds still.
        int changes = segment.Zip(segment.Skip(1)).Count(p => At(p.First, "scale") != At(p.Second, "scale"));
        string stability = segment[0]["change"] is null ? ""
            : $", mean frame-to-frame change {Steady(segment).Average(f => At(f, "change")):0.00} between scale changes, " +
              $"mean error {settled.Average(f => At(f, "error")):0.00} against full scale";
        Console.WriteLine($"{host} crossing {(expensiveSegment + 1) / 2}: dropped after {response} frames to " +
            $"{settled.Min(f => At(f, "scale")):0.00}-{settled.Max(f => At(f, "scale")):0.00}, {meets:P0} of settled frames within 15 % of the budget, a median of " +
            $"{heldMedian / budget:P0} of the budget at the held scale {At(held[0], "scale"):0.00}, {changes} scale changes in {segment.Length} frames, back to full scale " +
            $"{recovered} frames after the turn{stability}");
        Check.That(response is > 0 and <= 45, (host, expensiveSegment, response));
        Check.That(heldMedian <= budget * 1.15 && settledMedian <= budget * 1.25, (host, expensiveSegment, heldMedian, settledMedian, budget));
        Check.That(changes <= 8, (host, expensiveSegment, changes));
        Check.That(recovered is >= 0 and <= 45, (host, expensiveSegment, recovered));
        Check.That(after[recovered..].All(f => At(f, "scale") == 1), host);
        if (segment[0]["change"] is not null)
        {
            // Ten frames after a scale change the temporal history has settled again: the image holds as still
            // as the jitter allows, and it stays close to the full-scale view.
            var steady = Steady(segment).Select(f => At(f, "change")).ToArray();
            Check.That(steady.Length > 20 && steady.Max() < 3, (host, steady.Length, steady.DefaultIfEmpty().Max()));
            Check.That(settled.Average(f => At(f, "error")) < 12, host);
            // Back at full scale the cheap view matches its reference once the history settles.
            Check.That(after[^10..].All(f => At(f, "error") < 2), (host, after[^1].ToJsonString()));
        }
    }
    if (drops is { } d) Console.WriteLine($"{host}: {d} drops and {raises} raises");
}
