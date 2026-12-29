// Check automatic exposure, color grading, depth of field, motion blur and ink on the desktop and in the browser.
//
// The fixture draws emissive quads facing the camera at known view depths, so the HDR world, its
// depth and its coverage are known for every pixel. The test recomputes each effect on the CPU:
//
// - an indoor transition with automatic exposure: a bright exterior, then a dim room that the
//   exposure adapts to over four seconds, a compensation, the way back out and a camera cut;
// - two grades with white balance, contrast, saturation, lift, gamma and gain;
// - a focus pull from a near card to a box to the far wall, and a focus band;
// - motion blur of a moving card and of a camera pan, recomputed from the host's motion vectors.
//
// It checks ink edges and target lifetimes, combines the photographic effects with TAA and bloom, and with
// --timings records per-effect frame times at 640 x 360.
// Usage: dotnet run tests/effects-smoke.cs -- [--out NEW_DIRECTORY] [--timings]
// CI post: Compare automatic exposure, grading, a focus pull and motion blur with a reference on Vulkan and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

Quad[] quads =
[
    // The wall reaches past the frame, so a pan never uncovers its edge.
    new((-40, -20, 240, 140), 48, (.30, .28, .25), false),
    new((130, 10, 185, 60), 40, (6, 5.5, 4.5), false),
    new((60, 50, 110, 100), 8, (.8, .2, .1), false),
    new((10, 70, 50, 115), 2.5, (.1, .5, .9), false),
    new((90, 20, 110, 40), 6, (1.5, 1.4, .3), true),
];
var auto = new AutoExposure(-6, 6, 3, 1);
var warm = new Grade(.6, 0, 1.3, 1.4, [0, 0, 0], [1, 1, 1], [1, 1, 1]);
var night = new Grade(.1, 0, 1.1, .9, [.002, .006, .013], [1, 1, 1], [1, 1, 1], .8);
var faded = new Grade(-.4, -.3, .8, .3, [.05, 0, -.02], [1.2, 1, .9], [1.1, .95, 1]);
static Focus FocusAt(double distance, double band = 0, double radius = .08) => new(distance, band, radius);

Shot[] shots =
[
    new("base"),
    new("ink-paper", Ink: false),
    new("zero-ink", Ink: false, InkStrength: 0),
    new("ink-color", Ink: true),
    new("no-ink"),
    new("grade-warm", Grade: warm),
    new("grade-faded", Grade: faded),
    new("grade-night", Stops: -3, Grade: night),
    // Walk from a bright exterior into a dim room, adapt, compensate, step out and cut.
    new("outside", Light: 8, Time: 10, Auto: auto),
    new("inside-0", Light: .25, Time: 10.25, Auto: auto),
    new("inside-1", Light: .25, Time: 10.75, Auto: auto),
    new("inside-2", Light: .25, Time: 11.75, Auto: auto),
    new("inside-3", Light: .25, Time: 13.75, Auto: auto),
    new("compensated", Stops: 1, Light: .25, Time: 14, Auto: auto),
    new("outside-again", Light: 8, Time: 14.25, Auto: auto),
    new("cut", Light: 8, Time: 14.5, Cut: 1, Auto: auto),
    // Pull focus from the near card to the box to the far wall, then widen the sharp band.
    new("focus-near", Focus: FocusAt(2.5)),
    new("focus-box", Focus: FocusAt(8)),
    new("focus-far", Focus: FocusAt(40)),
    new("focus-band", Focus: FocusAt(8, 3)),
    // The card moves right, then the camera pans.
    new("blur-start", Shutter: 1, Motion: true),
    new("blur-move", Mover: 24, Shutter: 1, Motion: true),
    new("blur-slow", Mover: 40, Shutter: .5, Motion: true),
    // Every visible edge moves by whole pixels, so multisampled edges stay on pixel boundaries. A shutter
    // of .7 keeps the gather taps away from rounding ties, where the hosts' last-bit motion differences
    // would move whole texels.
    new("blur-pan", Mover: 40, Camera: 120, Shutter: .7, Motion: true),
    new("combined", Stops: .5, Light: 2, Time: 20, Auto: auto, Grade: warm, Focus: FocusAt(8), Shutter: .5,
        Temporal: true, Bloom: true, Motion: true),
    new("off"),
];

(string Name, Shot Shot)[] effectSets =
[
    ("base", new("")), ("autoExposure", new("", Auto: auto, Time: 1)), ("grading", new("", Grade: warm)),
    ("depthOfField", new("", Focus: FocusAt(8))), ("motionBlur", new("", Shutter: .5)),
    ("flowXdog", new("", Ink: true)),
    ("all", new("", Auto: auto, Time: 1, Grade: warm, Focus: FocusAt(8), Shutter: .5, Temporal: true, Bloom: true)),
];
Shot[] timingShots = [.. effectSets.Select(e => e.Shot with { Name = $"time-{e.Name}", Repeat = 12, Width = 640, Height = 360 })];

// More than 4,096 blocks, so some lanes meter twice. Bright strips on the partial blocks make
// the exposure of the dark wall sensitive to the weight of the right and bottom edges.
Shot[] meterShots = [new("outside-edges", Auto: auto, Width: 1283, Height: 851)];
Quad[] meterQuads =
[
    new((-20, -20, 1300, 870), 48, (.125, .125, .125), false),
    new((1280, -20, 1300, 870), 40, (128, 128, 128), false),
    new((-20, 848, 1280, 870), 40, (128, 128, 128), false),
];

return await Check.Run(async () =>
{
    var timings = args.Contains("--timings");
    var output = RenderProbe.OutDirectory([.. args.Where(a => a != "--timings")], "effects-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-effects-");
    Environment.SetEnvironmentVariable("XDG_RUNTIME_DIR", scratch.Path);
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "effects", web: false);
    var requests = new List<(string, object?)>();
    foreach (var quality in new[] { "review", "cinematic" })
    {
        var lines = RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(300), Study(shots).ToJsonString(), quality);
        Verify(RenderProbe.Lines(lines), "sdl-" + quality, output, native);
        requests.Add(("web-" + quality, new JsonObject { ["quality"] = quality, ["study"] = Study(shots) }));
    }
    var meter = Study(meterShots, meterQuads);
    var edges = RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(300), meter.ToJsonString(), "review");
    VerifyMeter(RenderProbe.Lines(edges), "sdl", output, native);
    requests.Add(("meter", new JsonObject { ["quality"] = "review", ["study"] = meter }));
    if (timings)
    {
        var lines = RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(600), Study(timingShots).ToJsonString(), "review");
        ReportTimings("sdl", RenderProbe.Lines(lines));
        requests.Add(("timings", new JsonObject { ["quality"] = "review", ["study"] = Study(timingShots) }));
    }
    RenderProbe.Build(browser, "effects", web: true);
    foreach (var (name, result) in await RenderProbe.WebGpu(browser, "effects", requests))
    {
        JsonNode[] frames = [.. result!.AsArray().Select(f => f!)];
        if (name == "timings")
            ReportTimings("web", frames);
        else if (name == "meter")
            VerifyMeter(frames, "web", output, null);
        else
            Verify(frames, name, output, null);
    }
});

JsonObject Study(Shot[] list, Quad[]? geometry = null) => new()
{
    ["FieldOfView"] = 1.0,
    ["Quads"] = new JsonArray([.. (geometry ?? quads).Select(q => q.Json())]),
    ["Shots"] = new JsonArray([.. list.Select(s => s.Json())]),
};

void VerifyMeter(JsonNode[] frames, string name, string? output, string? native)
{
    var shot = meterShots[0];
    var data = frames.Single();
    Check.Equal("autoExposure", (string)data["Effects"]!.AsArray().Single()!);
    var actual = RenderProbe.Frame(data, native is null, native is null ? "" : Path.Combine(native, "0.png"), output, $"{name}-{shot.Name}");
    var (expected, stops) = Reference(shot, new Exposure(), null, meterQuads);
    Check.Equal(expected.Length, actual.Pixels.Length);
    var error = actual.Pixels.Select((pixel, i) => Math.Abs(pixel - expected[i])).Max();
    Check.That(error <= 3, (name, shot.Name, error));
    Console.WriteLine($"{name} {shot.Name}: {stops:0.00} stops, max error {error:0}");
}

static void ReportTimings(string name, JsonNode[] frames)
{
    var times = frames.ToDictionary(f => ((string)f["Name"]!)[5..], f => (double)f["Ms"]!);
    var baseline = times["base"];
    var parts = string.Join(", ", times.Where(t => t.Key != "base").Select(t => $"{t.Key} +{t.Value - baseline:0.00}"));
    Console.WriteLine($"{name} timings at 640 x 360: base {baseline:0.00} ms; {parts} ms");
}

static string[] ExpectedEffects(string name)
{
    (string Prefix, string[] Effects)[] table =
    [
        ("grade", ["grading"]), ("outside", ["autoExposure"]), ("compensated", ["autoExposure"]),
        ("focus", ["depthOfField"]), ("blur", ["motionBlur"]),
        ("ink-", ["flowXdog"]),
        ("combined", ["temporal", "depthOfField", "motionBlur", "autoExposure", "bloom", "grading"]),
        ("inside", ["autoExposure"]), ("cut", ["autoExposure"]),
    ];
    foreach (var (prefix, effects) in table)
        if (name.StartsWith(prefix))
            return effects;
    return [];
}

void Verify(JsonNode[] frames, string name, string? output, string? native)
{
    Check.Equal(shots.Length, frames.Length);
    var exposure = new Exposure();
    var images = new Dictionary<string, Rgb>();
    var worst = new List<(string Name, double Max, double Share)>();
    var adapted = new List<(string Name, double Stops)>();
    for (var i = 0; i < shots.Length; i++)
    {
        var (data, s) = (frames[i], shots[i]);
        var label = $"{name}-{s.Name}";
        var effects = data["Effects"]!.AsArray().Select(e => (string)e!).ToArray();
        Check.That(effects.SequenceEqual(ExpectedEffects(s.Name)), (label, string.Join(",", effects)));
        var actual = RenderProbe.Frame(data, native is null, native is null ? "" : Path.Combine(native, $"{i}.png"), output, label);
        images[s.Name] = actual;
        if (s.Ink.HasValue || s.Name == "no-ink")
        {
            // Two scratch textures and a graded picture. Both ways of disabling ink must release them.
            int targets = s.Ink.HasValue && s.InkStrength > 0 ? 3 : 0;
            Check.Equal((int)frames[0]["Count"]! + targets, (int)data["Count"]!);
            Check.Equal((long)frames[0]["Bytes"]! + targets * 8L * s.Width * s.Height, (long)data["Bytes"]!);
            if (targets > 0) continue;
            Check.That(actual.Pixels.SequenceEqual(images["base"].Pixels), label);
        }
        float[]? motion = null;
        if (s.Motion)
        {
            byte[] raw;
            if (native is null)
            {
                raw = Convert.FromBase64String((string)data["motion"]!);
                data.AsObject().Remove("motion");
            }
            else
                raw = File.ReadAllBytes(Path.Combine(native, $"{i}.motion"));
            Check.Equal(s.Width * s.Height * 4 * 4, raw.Length);
            motion = MemoryMarshal.Cast<byte, float>(raw).ToArray();
            if (output is not null)
                File.WriteAllBytes(Path.Combine(output, $"{label}-motion.f32"), raw);
        }
        var (expected, stops) = Reference(s, exposure, motion);
        if (s.Auto is not null)
            adapted.Add((s.Name, Math.Round(stops, 2)));
        if (s.Name == "combined")
            continue;
        var count = s.Width * s.Height;
        var error = new double[count];
        for (var p = 0; p < count; p++)
            for (var c = 0; c < 3; c++)
                error[p] = Math.Max(error[p], Math.Abs(actual.Pixels[p * 3 + c] - expected[p * 3 + c]));
        if (output is not null)
        {
            var reference = new byte[count * 4];
            var map = new byte[count * 4];
            for (var p = 0; p < count; p++)
            {
                for (var c = 0; c < 3; c++)
                {
                    reference[p * 4 + c] = (byte)expected[p * 3 + c];
                    map[p * 4 + c] = (byte)Math.Min(error[p] * 8, 255);
                }
                reference[p * 4 + 3] = map[p * 4 + 3] = 255;
            }
            File.WriteAllBytes(Path.Combine(output, $"{label}-reference.png"), PngWriter.Encode(s.Width, s.Height, reference));
            File.WriteAllBytes(Path.Combine(output, $"{label}-error.png"), PngWriter.Encode(s.Width, s.Height, map));
        }
        // Gathers round each tap to a texel. A tap that lands on the other side of an edge in
        // single precision moves a few pixels, so the blurs allow a small share of larger errors.
        var gathered = s.Focus is not null || s.Shutter is not null;
        var share = error.Count(e => e > 3) / (double)count;
        var max = error.Max();
        if (max > (gathered ? 24 : 3) || share > (gathered ? .01 : 0))
        {
            var at = Array.IndexOf(error, max);
            var (x, y) = (at % s.Width, at / s.Width);
            Check.That(false, (label, (x, y), $"{expected[at * 3]},{expected[at * 3 + 1]},{expected[at * 3 + 2]}",
                actual.Pixel(x, y), $"{share:0.00%} over 3"));
        }
        worst.Add((s.Name, max, share));
    }
    double Mean(string image, int x, int y)
    {
        var (r, g, b) = images[image].Pixel(x, y);
        return (r + g + b) / 3.0;
    }
    // The bright panel starts at (130, 10). Follow both straight edges away from its corners.
    // The surrounding grey wall is above threshold and stays white except at the ink outlines.
    var paper = images["ink-paper"];
    Check.That(paper.Pixels.Chunk(3).All(p => p[0] == p[1] && p[1] == p[2]), name);
    Check.Equal(255d, Mean("ink-paper", 118, 30));
    Check.That(Mean("ink-paper", 128, 30) < 20 && Mean("ink-paper", 156, 8) < 20, name);
    Check.That(Mean("ink-color", 128, 30) < 20 && Mean("ink-color", 156, 8) < 20, name);
    // Ink stores the graded picture in RGBA16F before display. Rounding there can move
    // a flat color by one 8-bit step compared with the direct path.
    void CheckPreservedColor(int left, int top, int right, int bottom)
    {
        var original = images["base"].Crop(left, top, right, bottom);
        var inked = images["ink-color"].Crop(left, top, right, bottom);
        int peak = inked.MaxChannelDifference(original);
        Check.That(peak <= 1, (name, left, top, peak));
    }
    CheckPreservedColor(10, 10, 35, 30); // grey wall
    CheckPreservedColor(75, 65, 95, 85); // red card
    // The room brightens as the exposure rises, and the cut jumps straight to the target.
    double[] room = [.. Enumerable.Range(0, 4).Select(i => Mean($"inside-{i}", 30, 80))];
    Check.That(room.SequenceEqual(room.Order()) && room[^1] - room[0] > 40, (name, string.Join(",", room)));
    Check.That(Mean("inside-3", 30, 30) > Mean("inside-0", 30, 30) + 30, name);
    var stopsOf = adapted.ToDictionary(a => a.Name, a => a.Stops);
    Check.That(stopsOf["cut"] == stopsOf["outside"] && stopsOf["outside"] < stopsOf["outside-again"]
        && stopsOf["outside-again"] < stopsOf["compensated"], (name, string.Join(",", adapted)));
    // A focus pull moves the sharp region: the card's edge is crisp only when it is in focus.
    int Edge(Rgb image) => Enumerable.Range(44, 13).Max(x => Math.Abs(image.Pixel(x + 1, 95).B - image.Pixel(x, 95).B));
    Check.That(Edge(images["focus-near"]) > 2 * Edge(images["focus-far"]), name);
    // The in-focus box interior is untouched, the card in front of it is not.
    bool Same(string a, string b, int left, int top, int right, int bottom) =>
        images[a].Crop(left, top, right, bottom).Pixels.SequenceEqual(images[b].Crop(left, top, right, bottom).Pixels);
    Check.That(Same("focus-box", "base", 80, 70, 105, 90), name);
    // Motion blur smears the card beyond its edges but leaves the still wall alone.
    Check.That(!Same("blur-move", "blur-start", 105, 25, 125, 35), name);
    Check.That(Same("blur-move", "blur-start", 150, 110, 190, 118), name);
    Check.That(images["combined"].Pixels.Average(b => (double)b) > 10, name);
    Check.That(images["off"].Pixels.SequenceEqual(images["base"].Pixels), name);
    var summary = string.Join(", ", worst.Select(w => $"{w.Name} {w.Max:0}" + (w.Share > 0 ? $" ({w.Share:0.00%} >3)" : "")));
    var stopsText = string.Join(", ", adapted.Select(a => $"{a.Name} {(a.Stops >= 0 ? "+" : "")}{a.Stops:0.00}"));
    Console.WriteLine($"{name}: exposure {stopsText}; max error per shot: {summary}");
}

(double[] Image, double Stops) Reference(Shot s, Exposure exposure, float[]? motion, Quad[]? geometry = null)
{
    var (radiance, depth) = World(s, geometry ?? quads);
    if (s.Focus is { } f)
        radiance = DepthOfField(radiance, depth, f, s.Width, s.Height);
    if (s.Shutter is { } shutter && motion is not null)
        radiance = MotionBlur(radiance, motion, shutter, s.Width, s.Height);
    var adapted = exposure.Step(s, s.Auto is not null ? Meter(radiance, s.Width, s.Height) : 0);
    var scale = Math.Pow(2, s.Stops + adapted);
    return (GradeImage([.. radiance.Select(v => v * scale)], s.Grade), adapted);
}

// Radiance (three values per pixel) and view depth of every pixel, top row first.
(double[] Radiance, double[] Depth) World(Shot s, Quad[] geometry)
{
    int w = s.Width, h = s.Height;
    var radiance = new double[w * h * 3];
    var depth = new double[w * h];
    Array.Fill(depth, double.PositiveInfinity);
    foreach (var q in geometry.OrderBy(q => -q.Depth))
    {
        var shift = (q.Mover ? s.Mover : 0) - s.Camera / q.Depth;
        for (var y = 0; y < h; y++)
        {
            var py = y + .5;
            if (py < q.Bounds.Top || py >= q.Bounds.Bottom)
                continue;
            for (var x = 0; x < w; x++)
            {
                var px = x + .5;
                if (px < q.Bounds.Left + shift || px >= q.Bounds.Right + shift || q.Depth >= depth[y * w + x])
                    continue;
                var p = y * w + x;
                (radiance[p * 3], radiance[p * 3 + 1], radiance[p * 3 + 2]) =
                    (q.Radiance.R * s.Light, q.Radiance.G * s.Light, q.Radiance.B * s.Light);
                depth[p] = q.Depth;
            }
        }
    }
    return (radiance, depth);
}

static double Luma(double r, double g, double b) => r * .2126 + g * .7152 + b * .0722;

static double Half(double x) => (double)(Half)x;

// Mean log2 luminance as the two metering steps compute it, with half-float block means.
static double Meter(double[] radiance, int w, int h)
{
    double total = 0, weight = 0;
    for (var by = 0; by < h; by += 16)
        for (var bx = 0; bx < w; bx += 16)
        {
            double sum = 0;
            var n = 0;
            for (var y = by; y < Math.Min(by + 16, h); y++)
                for (var x = bx; x < Math.Min(bx + 16, w); x++, n++)
                {
                    var p = (y * w + x) * 3;
                    var lum = Luma(Math.Max(radiance[p], 0), Math.Max(radiance[p + 1], 0), Math.Max(radiance[p + 2], 0));
                    sum += Math.Clamp(Math.Log2(Math.Max(lum, 1e-30)), -10, 14);
                }
            var share = n / 256.0;
            total += Half(sum / n) * share;
            weight += share;
        }
    return total / weight;
}

static double[] Balance(double temperature, double tint)
{
    if (temperature == 0 && tint == 0)
        return [1, 1, 1];
    static double[] Illuminant(double t, double n)
    {
        double t1 = t * 10 / 6, t2 = n * 10 / 6;
        var x = .31271 - t1 * (t1 < 0 ? .1 : .05);
        var y = 2.87 * x - 3 * x * x - .27509507 + t2 * .05;
        double X = x / y, Z = (1 - x - y) / y;
        return [3.2404542 * X - 1.5371385 - .4985314 * Z, -.9692660 * X + 1.8760108 + .0415560 * Z,
            .0556434 * X - .2040259 + 1.0572252 * Z];
    }
    double[] white = Illuminant(0, 0), target = Illuminant(temperature, tint);
    double[] gains = [white[0] / target[0], white[1] / target[1], white[2] / target[2]];
    var dot = Luma(gains[0], gains[1], gains[2]);
    return [.. gains.Select(g => (double)(float)(g / dot))];
}

static double Encode(double x)
{
    x = Math.Clamp(x, 0, 1);
    return x <= .0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1 / 2.4) - .055;
}

// Exposed linear light to display values, with the optional grade.
static double[] GradeImage(double[] x, Grade? grade)
{
    var result = new double[x.Length];
    var gains = grade is null ? null : Balance(grade.Temperature, grade.Tint);
    for (var p = 0; p < x.Length; p += 3)
    {
        double r = x[p], g = x[p + 1], b = x[p + 2];
        if (grade is not null)
        {
            (r, g, b) = (r * gains![0], g * gains[1], b * gains[2]);
            double Contrast(double v) => .18 * Math.Pow(Math.Max(v, 1e-10) / .18, grade.Contrast);
            (r, g, b) = (Contrast(r), Contrast(g), Contrast(b));
            var lum = Luma(r, g, b);
            double Saturate(double v) => Math.Max(lum + (v - lum) * grade.Saturation, 0);
            (r, g, b) = (Saturate(r), Saturate(g), Saturate(b));
        }
        double[] rgb = [r, g, b];
        var strongest = Math.Max(rgb.Max(), 1e-6);
        var t = Math.Clamp((strongest - .05) / .45, 0, 1);
        var keep = (grade?.DarkHue ?? 0) * (1 - t * t * (3 - 2 * t));
        for (var c = 0; c < 3; c++)
        {
            var v = rgb[c];
            double Curve(double v) => Math.Clamp(v * (2.51 * v + .03) / (v * (2.43 * v + .59) + .14), 0, 1);
            var mapped = Curve(v) * (1 - keep) + v * Curve(strongest) / strongest * keep;
            if (grade is not null)
            {
                mapped = Math.Clamp(mapped * grade.Gain[c] + grade.Lift[c] * (1 - mapped), 0, 1);
                mapped = Math.Pow(mapped, 1 / grade.Gamma[c]);
            }
            result[p + c] = Math.Round(255 * Encode(mapped));
        }
    }
    return result;
}

// DepthOfField.FillTaps.
static (int X, int Y, double R)[] Taps(double radius) =>
    [.. Enumerable.Range(0, 48).Select(i =>
    {
        var r = radius * Math.Sqrt((i + .5) / 48);
        var angle = i * 2.399963229728653;
        return ((int)Math.Floor(Math.Cos(angle) * r + .5), (int)Math.Floor(Math.Sin(angle) * r + .5), r);
    })];

static double[] DepthOfField(double[] radiance, double[] depth, Focus f, int w, int h)
{
    var radius = Math.Min(f.Radius * h, 32);
    double Confusion(double d) => double.IsInfinity(d) ? radius
        : radius * Math.Min(Math.Max(Math.Abs(d - f.FocusDistance) - f.FocusRange, 0) / Math.Max(d, 1e-4), 1);
    var blur = depth.Select(Confusion).ToArray();
    var color = (double[])radiance.Clone();
    var total = 1.0;
    var soft = Math.Max(.5, radius / 16);
    foreach (var (dx, dy, r) in Taps(radius))
    {
        var next = new double[color.Length];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                int p = y * w + x, q = Math.Clamp(y + dy, 0, h - 1) * w + Math.Clamp(x + dx, 0, w - 1);
                var d = depth[q];
                var b = Confusion(d);
                if (d > depth[p])
                    b = Math.Min(b, 2 * blur[p]);
                var t = Math.Clamp((b - (r - soft)) / (2 * soft), 0, 1);
                var m = t * t * (3 - 2 * t);
                for (var c = 0; c < 3; c++)
                    next[p * 3 + c] = color[p * 3 + c] + color[p * 3 + c] / total * (1 - m) + radiance[q * 3 + c] * m;
            }
        color = next;
        total += 1;
    }
    return [.. color.Select(v => v / total)];
}

// Half streaks in single precision, as the shader rounds them, so taps land on the same texels.
static float[] Streaks(float[] motion, double shutter, int w, int h)
{
    var v = new float[w * h * 2];
    float sx = .5f * w, sy = -.5f * h, k = (float)(.5 * shutter);
    for (var p = 0; p < w * h; p++)
    {
        if (motion[p * 4 + 3] < .75)
            continue;
        float x = motion[p * 4] * sx * k, y = motion[p * 4 + 1] * sy * k;
        var length = MathF.Sqrt(x * x + y * y);
        if (length > 32)
        {
            var scale = 32f / MathF.Max(length, 1e-30f);
            (x, y) = (x * scale, y * scale);
        }
        (v[p * 2], v[p * 2 + 1]) = (x, y);
    }
    return v;
}

static double[] MotionBlur(double[] radiance, float[] motion, double shutter, int w, int h)
{
    var v = Streaks(motion, shutter, w, h);
    float Length2(float[] a, int i) => a[i * 2] * a[i * 2] + a[i * 2 + 1] * a[i * 2 + 1];
    float Length(float[] a, int i) => MathF.Sqrt(Length2(a, i));
    int tilesY = (h + 31) / 32, tilesX = (w + 31) / 32;
    var tiles = new float[tilesY * tilesX * 2];
    for (var ty = 0; ty < tilesY; ty++)
        for (var tx = 0; tx < tilesX; tx++)
        {
            int best = -1;
            var longest = 0f;
            for (var y = ty * 32; y < Math.Min(ty * 32 + 32, h); y++)
                for (var x = tx * 32; x < Math.Min(tx * 32 + 32, w); x++)
                    if (Length2(v, y * w + x) > longest)
                        (longest, best) = (Length2(v, y * w + x), y * w + x);
            if (best >= 0)
                (tiles[(ty * tilesX + tx) * 2], tiles[(ty * tilesX + tx) * 2 + 1]) = (v[best * 2], v[best * 2 + 1]);
        }
    var dominant = new float[w * h * 2];
    for (var y = 0; y < h; y++)
        for (var x = 0; x < w; x++)
            for (var oy = -1; oy <= 1; oy++)
                for (var ox = -1; ox <= 1; ox++)
                {
                    int ty = y / 32 + oy, tx = x / 32 + ox;
                    if (ty < 0 || ty >= tilesY || tx < 0 || tx >= tilesX)
                        continue;
                    var t = ty * tilesX + tx;
                    if (Length2(tiles, t) > Length2(dominant, y * w + x))
                        (dominant[(y * w + x) * 2], dominant[(y * w + x) * 2 + 1]) = (tiles[t * 2], tiles[t * 2 + 1]);
                }
    // Motion vectors store reversed depth: 1 at the near plane and 0 far away. Negated, nearer is smaller.
    double DepthAt(int p) => motion[p * 4 + 3] > 0 ? -motion[p * 4 + 2] : 0;
    static float Cone(float gap, float s) => Math.Clamp(1 - gap / s, 0f, 1f);
    static float Cylinder(float gap, float s)
    {
        var t = Math.Clamp((gap - .95f * s) / (.1f * s), 0f, 1f);
        return 1 - t * t * (3 - 2 * t);
    }
    var result = new double[radiance.Length];
    for (var y = 0; y < h; y++)
        for (var x = 0; x < w; x++)
        {
            var p = y * w + x;
            var reach = Length(dominant, p);
            if (reach < .5f)
            {
                Array.Copy(radiance, p * 3, result, p * 3, 3);
                continue;
            }
            var speed = MathF.Max(Length(v, p), .5f);
            var depth = DepthAt(p);
            var total = 1 / speed;
            double r = radiance[p * 3] * total, g = radiance[p * 3 + 1] * total, b = radiance[p * 3 + 2] * total;
            for (var i = 0; i < 16; i++)
            {
                var t = -1 + (2 * i + 1) / 16.0;
                var tf = (float)t;
                int qx = Math.Clamp(x + (int)MathF.Floor(dominant[p * 2] * tf + .5f), 0, w - 1);
                int qy = Math.Clamp(y + (int)MathF.Floor(dominant[p * 2 + 1] * tf + .5f), 0, h - 1);
                var q = qy * w + qx;
                var s = MathF.Max(Length(v, q), .5f);
                var d = DepthAt(q);
                var gap = Math.Abs(tf) * reach;
                var weight = (d < depth ? Cone(gap, s) : 0) + (d > depth ? Cone(gap, speed) : 0)
                    + Cylinder(gap, s) * Cylinder(gap, speed) * 2;
                r += radiance[q * 3] * weight;
                g += radiance[q * 3 + 1] * weight;
                b += radiance[q * 3 + 2] * weight;
                total += weight;
            }
            (result[p * 3], result[p * 3 + 1], result[p * 3 + 2]) = (r / total, g / total, b / total);
        }
    return result;
}

record Quad((double Left, double Top, double Right, double Bottom) Bounds, double Depth, (double R, double G, double B) Radiance, bool Mover)
{
    public JsonObject Json() => new()
    {
        ["Bounds"] = new JsonArray(Bounds.Left, Bounds.Top, Bounds.Right, Bounds.Bottom), ["Depth"] = Depth,
        ["Radiance"] = new JsonArray(Radiance.R, Radiance.G, Radiance.B), ["Mover"] = Mover,
    };
}

record AutoExposure(double MinStops, double MaxStops, double LightAdaptation, double DarkAdaptation);

record Grade(double Temperature, double Tint, double Contrast, double Saturation, double[] Lift, double[] Gamma, double[] Gain, double DarkHue = 0);

record Focus(double FocusDistance, double FocusRange, double Radius);

record Shot(string Name, double Stops = 0, double Light = 1, double Time = 0, int Cut = 0, double Camera = 0, double Mover = 0,
    AutoExposure? Auto = null, Grade? Grade = null, Focus? Focus = null, double? Shutter = null, bool Temporal = false,
    bool Bloom = false, bool Motion = false, int Repeat = 1, int Width = 200, int Height = 120, bool? Ink = null, float InkStrength = 1)
{
    static JsonArray Array(double[] values) => new([.. values.Select(v => (JsonNode)v)]);

    public JsonObject Json() => new()
    {
        ["Name"] = Name, ["Width"] = Width, ["Height"] = Height, ["Stops"] = Stops, ["Light"] = Light, ["Time"] = Time,
        ["CameraShot"] = Cut, ["CameraX"] = Camera, ["MoverX"] = Mover,
        ["Auto"] = Auto is null ? null : new JsonObject
        {
            ["MinStops"] = Auto.MinStops, ["MaxStops"] = Auto.MaxStops, ["LightAdaptation"] = Auto.LightAdaptation,
            ["DarkAdaptation"] = Auto.DarkAdaptation,
        },
        ["Grade"] = Grade is null ? null : new JsonObject
        {
            ["Temperature"] = Grade.Temperature, ["Tint"] = Grade.Tint, ["Contrast"] = Grade.Contrast,
            ["Saturation"] = Grade.Saturation, ["Lift"] = Array(Grade.Lift), ["Gamma"] = Array(Grade.Gamma), ["Gain"] = Array(Grade.Gain), ["DarkHue"] = Grade.DarkHue,
        },
        ["Focus"] = Focus is null ? null : new JsonObject
        {
            ["FocusDistance"] = Focus.FocusDistance, ["FocusRange"] = Focus.FocusRange, ["Radius"] = Focus.Radius,
        },
        ["Ink"] = Ink, ["InkStrength"] = InkStrength,
        ["Shutter"] = Shutter, ["Temporal"] = Temporal, ["Bloom"] = Bloom, ["Motion"] = Motion, ["Repeat"] = Repeat,
    };
}

// The adapted exposure across shots, as the hosts carry it.
sealed class Exposure
{
    double _value, _time;
    int _shot;
    bool _valid;

    public double Step(Shot s, double metered)
    {
        if (s.Auto is not { } auto)
        {
            _valid = false;
            return 0;
        }
        var reset = !_valid || s.Cut != _shot;
        var dt = reset ? 0 : Math.Min(Math.Max(s.Time - _time, 0), 1);
        var target = Math.Min(Math.Max(Math.Log2(.18) - metered, auto.MinStops), auto.MaxStops);
        double adapted;
        if (reset)
            adapted = target;
        else
        {
            var rate = target > _value ? auto.DarkAdaptation : auto.LightAdaptation;
            adapted = _value + (target - _value) * (1 - Math.Exp(-dt * rate));
        }
        _value = (double)(Half)adapted;
        (_time, _shot, _valid) = (s.Time, s.Cut, true);
        return _value;
    }
}
