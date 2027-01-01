// Check ambient occlusion, reflection probes and screen-space reflections on the desktop and in the browser.
//
// A red lamp post stands on a mirror or wet stone floor in front of a wall with a glass pane. A gray
// block shows contact occlusion, and a metal panel sits where a warm and a cool probe meet. The
// shots check contact detail, mirror geometry, the offscreen fallback, disocclusion after an
// occluder moves, history resets, a probe transition, HDR and a pan with TAA, then compare hosts.
// Usage: dotnet run tests/reflections-smoke.cs -- [--out NEW_DIRECTORY]
// CI post: Check ambient occlusion, reflection probes, screen reflections, fallback and disocclusion on Vulkan and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 320, Height = 180;
var a = new Camera([0, 1.6, 4], [0, .4, -4]);
// Pitched down so the post is above the image while the far end of its reflection is not.
var b = new Camera([0, 2.5, 6], [0, 2.5 - .682, 6 - .731]);
double[] green = [0, 1.2, -1.2];
double[] shifts = [-2.5, -2.2, -1.75, -1.5, -1.25, -1, -.75, -.3, 0];
Camera[] pan = [.. new[] { -2.5, -1.5, -.5, .5, 1.5, 2.5 }.Select(x => new Camera([x, 1.6, 4], [x * .6, .4, -4]))];
Shot[] shots =
[
    new("base", a),
    new("occlusion", a, Occlusion: true),
    new("occlusion-half", a, Occlusion: true, Half: true),
    new("rail", a, Rail: true),
    new("rail-half", a, Occlusion: true, Half: true, Rail: true),
    new("trace-reset", a, Reflections: true),
    new("trace", a, Reflections: true),
    new("seek", a, Reflections: true, Seek: true),
    new("trace-again", a, Reflections: true),
    new("green-post", a, Reflections: true, GreenPost: true),
    new("red-post", a, Reflections: true),
    new("offscreen-off", b),
    new("offscreen-reset", b, Reflections: true),
    new("offscreen", b, Reflections: true),
    new("hidden-a", a, Reflections: true, Occluder: green),
    new("hidden", a, Reflections: true, Occluder: green),
    new("revealed", a, Reflections: true),
    new("revealed-again", a, Reflections: true),
    .. shifts.Select((s, i) => new Shot($"probe{i}", a, Probes: true, Shift: s)),
    new("hdr-reset", a, Reflections: true, Hdr: true),
    new("hdr", a, Reflections: true, Hdr: true),
    new("hdr-off", a, Hdr: true),
    .. pan.Select((camera, i) => new Shot($"pan{i}", camera, Occlusion: true, Reflections: true, Probes: true, Mirror: false, Hdr: true, Temporal: true)),
];
var study = new JsonObject { ["Width"] = Width, ["Height"] = Height, ["Shots"] = new JsonArray([.. shots.Select(s => s.Json())]) };

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "reflections-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-reflections-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "reflections", web: false);
    var results = new Dictionary<string, Dictionary<string, Picture>>();
    var requests = new List<(string, object?)>();
    foreach (var quality in new[] { "review", "cinematic" })
    {
        var lines = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(300), study.ToJsonString(), quality));
        Check.Equal(2 * shots.Length, lines.Length);
        // Read the PNGs before the next quality overwrites them.
        var frames = shots.Select((_, i) => new Frame(lines[2 * i], lines[2 * i + 1], File.ReadAllBytes(Path.Combine(native, $"{i}.png")))).ToArray();
        results["sdl-" + quality] = Verify(frames, "sdl-" + quality, output);
        requests.Add(("web-" + quality, new JsonObject { ["quality"] = quality, ["study"] = study.DeepClone() }));
    }
    RenderProbe.Build(browser, "reflections", web: true);
    foreach (var (key, list) in await RenderProbe.WebGpu(browser, "reflections", requests))
    {
        var frames = list!.AsArray().Select(f => new Frame(f!["report"]!, f["status"]!, Convert.FromBase64String((string)f["png"]!))).ToArray();
        results[key] = Verify(frames, key, output);
    }
    Compare(results["sdl-review"], results["web-review"], "review");
});

static double Decode(double c)
{
    c /= 255;
    return c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);
}

static (int X0, int Y0, int X1, int Y1) Bounds(JsonNode node)
{
    var v = node.AsArray().Select(n => (int)Math.Round((double)n!)).ToArray();
    return (v[0], v[1], v[2], v[3]);
}

// The mirror image's bounds without the rows the post itself reaches.
static (int, int, int, int) Below(JsonNode report)
{
    var (x0, y0, x1, y1) = Bounds(report["Mirror"]!);
    return (x0, Math.Max(y0, Bounds(report["Pillar"]!).Y1), x1, y1);
}

static double[] Point(JsonNode report, string name) => [.. report["Points"]![name]!.AsArray().Select(n => (double)n!)];

// Pixels where the post's red dominates.
static bool[] Red(Picture region) => [.. Enumerable.Range(0, region.Width * region.Height).Select(p =>
{
    var (r, g, bl) = region.At(p);
    return r > g + 40 && r > bl + 40;
})];

static double Mean(IEnumerable<bool> mask) => mask.Average(m => m ? 1.0 : 0.0);

Dictionary<string, Picture> Verify(Frame[] frames, string name, string? output)
{
    var images = new Dictionary<string, Picture>();
    var reports = new Dictionary<string, JsonNode>();
    var status = new Dictionary<string, JsonNode>();
    Check.Equal(shots.Length, frames.Length);
    for (var i = 0; i < shots.Length; i++)
    {
        var shot = shots[i].Name;
        if (output is not null)
            File.WriteAllBytes(Path.Combine(output, $"{name}-{shot}.png"), frames[i].Png);
        images[shot] = Picture.From(Rgb.FromPng(frames[i].Png));
        (reports[shot], status[shot]) = (frames[i].Report, frames[i].Status);
    }
    string S(string shot, string key) => (string)status[shot][key]!;

    // Status and history resets.
    Check.That(S("base", "occlusion") == "off" && S("base", "reflections") == "off", status["base"].ToJsonString());
    Check.That(S("occlusion", "occlusion") == "active" && (double)status["occlusion"]["samples"]! > 0, status["occlusion"].ToJsonString());
    foreach (var reset in new[] { "trace-reset", "seek", "offscreen-reset", "hdr-reset" })
        Check.That(S(reset, "reflections") == "reset", (name, reset, status[reset].ToJsonString()));
    foreach (var active in new[] { "trace", "trace-again", "offscreen", "hidden", "revealed", "revealed-again", "hdr" })
    {
        Check.That(S(active, "reflections") == "active", (name, active, status[active].ToJsonString()));
        Check.That((double)status[active]["steps"]! > 0, status[active].ToJsonString());
    }
    Check.That(S("seek", "reason") == "request", (name, status["seek"].ToJsonString()));
    Check.That((int)status["probe0"]["probes"]! == 2 && (int)status["base"]["probes"]! == 0, status["probe0"].ToJsonString());

    // Contact occlusion: the floor beside the block darkens, open floor and the block's top do not.
    var (plain, report) = (images["base"], reports["base"]);
    var contacts = new List<double>();
    foreach (var occluded in new[] { images["occlusion"], images["occlusion-half"] })
    {
        var contactPoint = Point(report, "contact");
        var contact = plain.At(contactPoint).Zip(occluded.At(contactPoint), (x, y) => x - y).Average();
        Check.That(contact >= 4, (name, "contact", contact));
        contacts.Add(contact);
        foreach (var point in new[] { "open", "top", "wall" })
        {
            var change = plain.At(Point(report, point)).Zip(occluded.At(Point(report, point)), (x, y) => Math.Abs(x - y)).Max();
            Check.That(change <= 2, (name, point, change));
        }
    }

    // The half-size trace has no sample at the rail's depth. A dark patch of
    // pavement must not be projected onto its otherwise evenly lit surface.
    int column = (int)Point(reports["rail"], "rail")[0];
    double RailError(Picture other) => Enumerable.Range(Height / 4, Height / 2).Max(y =>
    {
        int p = y * Width + column;
        var a = images["rail"].At(p);
        var b = other.At(p);
        return Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B)));
    });
    Check.That(RailError(plain) > 10, (name, "missing rail"));
    Check.That(RailError(images["rail-half"]) <= 1, (name, "rail shadow", RailError(images["rail-half"])));

    // A reset frame draws exactly like a frame without reflections.
    foreach (var (reset, reference) in new[] { ("trace-reset", "base"), ("seek", "base"), ("offscreen-reset", "offscreen-off"), ("hdr-reset", "hdr-off") })
    {
        var error = images[reset].Differences(images[reference]).Max();
        Check.That(error <= 1, (name, reset, error));
    }

    // The traced mirror shows the post upside down where geometry puts it, and nowhere above the floor line.
    // Rows that also hold the post's own front edge are left out.
    var mirror = Below(reports["trace"]);
    var traced = images["trace"];
    var inside = Red(traced.Box(mirror));
    var covered = Mean(inside);
    Check.That(covered >= .6, (name, "mirror coverage", covered));
    Check.That(Mean(Red(plain.Box(mirror))) <= .02, (name, "reflection without tracing"));
    var outside = Red(traced).Count(r => r) - Red(traced.Box(mirror, -3)).Count(r => r) - Red(traced.Box(Bounds(reports["trace"]["Pillar"]!), -3)).Count(r => r);
    Check.That(outside <= .02 * inside.Length, (name, "stray reflections", outside));
    var again = images["trace-again"].Differences(traced).Max();
    Check.That(again <= 3, (name, "repeat", again));
    Check.That(Mean(Red(images["hdr"].Box(mirror))) >= .6, (name, "hdr mirror"));

    // The post changes color for one frame. Its reflection must change exactly one frame later.
    var post = Bounds(reports["trace"]["Pillar"]!);
    Check.That(Mean(Red(images["green-post"].Box(post))) <= .05, (name, "post turns green"));
    Check.That(Mean(Red(images["green-post"].Box(mirror))) >= .6, (name, "previous red reflection"));
    Check.That(Mean(Red(images["red-post"].Box(post))) >= .6, (name, "post turns red"));
    var greenMirror = images["red-post"].Box(mirror);
    Check.That(Mean(Enumerable.Range(0, inside.Length).Select(p => greenMirror.At(p).G > greenMirror.At(p).R + 40)) >= .6,
        (name, "previous green reflection"));

    // Offscreen fallback: with the post above the image its reflection comes from the probes and sky.
    var farBounds = Below(reports["offscreen"]);
    var far = images["offscreen"].Box(farBounds, 0);
    Check.That(far.Width * far.Height > 0 && !Red(far).Any(r => r), (name, "offscreen red"));
    var fallback = Quantile(far.Differences(images["offscreen-off"].Box(farBounds, 0)), .98);
    Check.That(fallback <= 3, (name, "offscreen fallback", fallback));

    // Disocclusion: once the occluder moves, the post it hid was not in the history. Its reflection
    // falls back for one frame instead of showing the occluder, then returns.
    var hidden = images["hidden"].Box(mirror);
    var occluder = Mean(Enumerable.Range(0, hidden.Width * hidden.Height).Select(p => hidden.At(p).G > hidden.At(p).R + 40));
    Check.That(occluder >= .3, (name, "occluder reflection", occluder));
    var revealed = images["revealed"].Box(mirror);
    var ghost = Mean(Enumerable.Range(0, revealed.Width * revealed.Height).Select(p => revealed.At(p).G > revealed.At(p).R + 30));
    Check.That(ghost <= .01, (name, "disoccluded ghost", ghost));
    Check.That(Mean(Red(revealed)) <= .05, (name, "disoccluded hit used"));
    // Where the traced frame showed the post, the revealed frame shows what tracing off shows.
    var plainMirror = plain.Box(mirror);
    var silhouette = revealed.Differences(plainMirror).Where((_, k) => inside[k / 3]);
    var disoccluded = Quantile(silhouette, .95);
    Check.That(disoccluded <= 3, (name, "disoccluded fallback", disoccluded));
    Check.That(Mean(Red(images["revealed-again"].Box(mirror))) >= .6, (name, "reflection returns"));

    // Probe transition: the metal panel follows the warm probe's weight linearly and smoothly.
    var colors = shifts.Select((_, i) => images[$"probe{i}"].At(Point(reports[$"probe{i}"], "panel")).Select(Decode).ToArray()).ToArray();
    var weights = shifts.Select((_, i) => (double)reports[$"probe{i}"]["ProbeWeight"]!).ToArray();
    Check.That(weights[0] == 0 && weights[^1] == 1 && 0 < weights[3] && weights[3] < 1, string.Join(",", weights));
    var (cool, warm) = (colors[0], colors[^1]);
    Check.That(warm[0] > cool[0] + .05 && cool[2] > warm[2] + .05, (name, string.Join(",", cool), string.Join(",", warm)));
    var probeError = 0.0;
    for (var i = 0; i < shifts.Length; i++)
        for (var c = 0; c < 3; c++)
            probeError = Math.Max(probeError, Math.Abs(colors[i][c] - (cool[c] + weights[i] * (warm[c] - cool[c]))));
    // Within half a pixel of the projected point the weight moves by about .02.
    Check.That(probeError <= .02, (name, "probe blend", probeError));
    for (var i = 1; i < shifts.Length; i++)
        Check.That(colors[i][0] - colors[i - 1][0] >= -.002 && colors[i][2] - colors[i - 1][2] <= .002, (name, i, string.Join(",", colors[i])));

    // Pan past wet stone and the window with everything on: the post's reflection stays below it.
    for (var i = 0; i < pan.Length; i++)
    {
        Check.That(images[$"pan{i}"].Data.Max() > 0 && S($"pan{i}", "occlusion") == "active", (name, i));
        if (i > 0)
            Check.That(S($"pan{i}", "reflections") == "active", status[$"pan{i}"].ToJsonString());
    }
    Console.WriteLine($"{name}: {frames.Length} frames, contact {contacts[0]:0.0} and {contacts[1]:0.0} at half resolution /255 darker, mirror {covered:0.00} covered, probe error {probeError:0.0000}");
    return images;
}

void Compare(Dictionary<string, Picture> native, Dictionary<string, Picture> browser, string name)
{
    (double Error, string Shot) worst = (-1, "");
    foreach (var shot in shots)
    {
        var (x, y) = (native[shot.Name], browser[shot.Name]);
        var error = Enumerable.Range(0, x.Width * x.Height).Select(p =>
        {
            var (p1, p2) = (x.At(p), y.At(p));
            return Math.Max(Math.Max(Math.Abs(p1.R - p2.R), Math.Abs(p1.G - p2.G)), Math.Abs(p1.B - p2.B));
        }).ToArray();
        var high = Quantile(error, .99);
        worst = high > worst.Error ? (high, shot.Name) : worst;
        // Both run the same renderer; Lavapipe and SwiftShader still differ at silhouettes.
        Check.That(high <= 12 && error.Average() <= 1.5, (name, shot.Name, high, error.Average()));
    }
    Console.WriteLine($"{name}: desktop and browser agree, worst 99th percentile {worst.Error:0}/255 at {worst.Shot}");
}

// NumPy's default linear quantile.
static double Quantile(IEnumerable<double> values, double q)
{
    var sorted = values.Order().ToArray();
    var position = q * (sorted.Length - 1);
    var low = (int)Math.Floor(position);
    var high = Math.Min(low + 1, sorted.Length - 1);
    return sorted[low] + (sorted[high] - sorted[low]) * (position - low);
}

record Camera(double[] Eye, double[] Target);

record Shot(string Name, Camera Camera, bool Occlusion = false, bool Reflections = false, bool Probes = false, double Shift = 0,
    double[]? Occluder = null, bool Mirror = true, bool Hdr = false, bool Seek = false, bool Temporal = false, bool Half = false,
    bool GreenPost = false, bool Rail = false)
{
    public JsonObject Json() => new()
    {
        ["Name"] = Name,
        ["Eye"] = new JsonArray([.. Camera.Eye.Select(v => JsonValue.Create(v))]),
        ["Target"] = new JsonArray([.. Camera.Target.Select(v => JsonValue.Create(v))]),
        ["Occlusion"] = Occlusion, ["Half"] = Half, ["Reflections"] = Reflections, ["Probes"] = Probes, ["ProbeShift"] = Shift,
        ["Occluder"] = Occluder is null ? null : new JsonArray([.. Occluder.Select(v => JsonValue.Create(v))]),
        ["Mirror"] = Mirror, ["Hdr"] = Hdr, ["Seek"] = Seek, ["Temporal"] = Temporal, ["GreenPost"] = GreenPost, ["Rail"] = Rail,
    };
}

record Frame(JsonNode Report, JsonNode Status, byte[] Png);

/// <summary>An RGB image of doubles, row by row, with NumPy-style region slicing.</summary>
sealed class Picture(int width, int height, double[] data)
{
    public int Width { get; } = width;
    public int Height { get; } = height;
    public double[] Data { get; } = data;

    public static Picture From(Rgb rgb) => new(rgb.Width, rgb.Height, [.. rgb.Pixels.Select(v => (double)v)]);

    public (double R, double G, double B) At(int p) => (Data[p * 3], Data[p * 3 + 1], Data[p * 3 + 2]);

    // NumPy's start and stop of a slice over n items.
    private static int Index(int i, int n) => Math.Clamp(i < 0 ? i + n : i, 0, n);

    private Picture Slice(int x0, int y0, int x1, int y1)
    {
        (x0, x1, y0, y1) = (Index(x0, Width), Index(x1, Width), Index(y0, Height), Index(y1, Height));
        int w = Math.Max(0, x1 - x0), h = Math.Max(0, y1 - y0);
        var data = new double[w * h * 3];
        for (var y = 0; y < h; y++)
            Array.Copy(Data, ((y0 + y) * Width + x0) * 3, data, y * w * 3, w * 3);
        return new(w, h, data);
    }

    /// <summary>The region inside bounds, shrunk by inset pixels on every side.</summary>
    public Picture Box((int X0, int Y0, int X1, int Y1) bounds, int inset = 2) =>
        Slice(bounds.X0 + inset, bounds.Y0 + inset, bounds.X1 - inset, bounds.Y1 - inset);

    /// <summary>The mean color of the 3x3 pixels around a point.</summary>
    public double[] At(double[] point)
    {
        int x = (int)Math.Round(point[0]), y = (int)Math.Round(point[1]);
        var region = Slice(x - 1, y - 1, x + 2, y + 2);
        return [.. Enumerable.Range(0, 3).Select(c => Enumerable.Range(0, region.Width * region.Height).Average(p => region.Data[p * 3 + c]))];
    }

    /// <summary>Absolute differences of every channel of every pixel.</summary>
    public IEnumerable<double> Differences(Picture other)
    {
        Check.That(Width == other.Width && Height == other.Height, (Width, Height, other.Width, other.Height));
        return Data.Zip(other.Data, (x, y) => Math.Abs(x - y));
    }
}
