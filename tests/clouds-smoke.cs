// Check clouds with a shape on the desktop and in the browser: noon, sunset and a storm, shadows that lie where the sun
// sees the clouds, a steady picture in motion, mountains and cameras inside the layer, and equal frames after a seek.
// Usage: dotnet run tests/clouds-smoke.cs -- [--out NEW_DIRECTORY]
// CI weather: Draw clouds at noon, at sunset and in a storm, and compare their shadows with the view from the sun on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 320, Height = 180, Pixels = Width * Height;
const int Temporal = 1, NoShadow = 2, NoClouds = 4, Flash = 8, Strokes = 16, FaintShadow = 32;
const int Faded = 19, Rebuilt = 21;
const int Noon = 0, NoonClear = 1, Later = 2, NextTick = 3, Seek = 4, Sunset = 5, SunsetClear = 6, Storm = 7, Lightning = 8,
    FromSun = 9, Ground = 10, GroundLater = 11, Above = 12, Inside = 13, InsideClear = 14, Smooth = 15, SmoothNext = 16, Few = 17, Many = 18, Painted = 22, PaintedNext = 23;
// View, thousandths of an hour, cover, storm, towers, time, heading, pitch, field of view, options, temporal frames.
int[][] frames =
[
    [0, 12000, 45, 0, 60, 0, 20, 18, 60, 0], [0, 12000, 45, 0, 60, 0, 20, 18, 60, NoClouds], [0, 12000, 45, 0, 60, 900, 20, 18, 60, 0],
    [0, 12000, 45, 0, 60, 1, 20, 18, 60, 0], [0, 12000, 45, 0, 60, 0, 20, 18, 60, 0],
    [0, 19500, 45, 0, 60, 0, -1, 8, 60, 0], [0, 19500, 45, 0, 60, 0, -1, 8, 60, NoClouds],
    [0, 12000, 90, 100, 60, 0, 60, 18, 60, 0], [0, 12000, 90, 100, 60, 0, 60, 18, 60, Flash],
    [4, 12000, 45, 0, 60, 0, 0, 0, 12, NoShadow], [5, 12000, 45, 0, 60, 0, 0, 0, 90, 0], [5, 12000, 45, 0, 60, 4500, 0, 0, 90, 0],
    [1, 15000, 45, 0, 60, 0, 200, -10, 60, 0], [2, 12000, 90, 0, 60, 0, 20, 0, 60, 0], [2, 12000, 90, 0, 60, 0, 20, 0, 60, NoClouds],
    [0, 12000, 45, 0, 60, 40, 20, 18, 60, Temporal, 16], [0, 12000, 45, 0, 60, 41, 20, 18, 60, Temporal, 17],
    [0, 12000, 20, 0, 60, 0, 20, 30, 90, 0], [0, 12000, 60, 0, 60, 0, 20, 30, 90, 0],
    [0, 12000, 60, 0, 60, 0, 20, 30, 90, FaintShadow], [0, 12000, 60, 0, 60, 0, 20, 30, 90, NoClouds],
    [0, 12000, 60, 0, 60, 0, 20, 30, 90, FaintShadow],
    [0, 12000, 45, 0, 60, 0, 20, 18, 60, Strokes], [0, 12000, 45, 0, 60, 1, 20, 18, 60, Strokes],
];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "clouds-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-clouds-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "clouds", web: false);
    var lines = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(600), [$"{Width}", $"{Height}", "review", .. frames.Select(f => string.Join(",", f))]));
    // The map of shadows is drawn when the sky moves and kept while it does not.
    Check.That((bool)lines[Noon]["drawn"]! && (bool)lines[Later]["drawn"]!, "shadow map");
    Check.That((bool)lines[Many]["drawn"]! && !(bool)lines[Faded]["drawn"]! && (bool)lines[Rebuilt]["drawn"]!, "shadow reuse");
    var desktop = Verify("desktop", lines, false, native, output, lines);
    RenderProbe.Build(browser, "clouds", web: true);
    var page = new { width = Width, height = Height, frames, quality = "review" };
    var web = Verify("web", [.. (await RenderProbe.WebGpu(browser, "clouds", [("sky", page)]))["sky"]!.AsArray().Select(r => r!)], true, native, output, lines);
    var worst = 0;
    for (var n = 0; n < frames.Length; n++)
    {
        var over = desktop[n].CountPixelsDifferingBy(web[n], 8);
        Check.That(over <= Pixels / 50, ("desktop against web", n, over, desktop[n].MaxChannelDifference(web[n])));
        worst = Math.Max(worst, over);
    }
    Console.WriteLine($"desktop and web agree: at most {worst} pixels per frame differ by more than 8/255");
});

static double Light(Rgb image, int p) => (image.Pixels[3 * p] + image.Pixels[3 * p + 1] + image.Pixels[3 * p + 2]) / 3.0;
static double Apart(Rgb a, Rgb b, int p) => Enumerable.Range(0, 3).Max(c => Math.Abs(a.Pixels[3 * p + c] - (double)b.Pixels[3 * p + c]));
static double Red(Rgb image, int p) => image.Pixels[3 * p];

// How well two pictures of the same ground agree, from -1 to 1.
static double Correlation(List<(double A, double B)> pairs)
{
    double a = pairs.Average(p => p.A), b = pairs.Average(p => p.B);
    return pairs.Sum(p => (p.A - a) * (p.B - b)) / Math.Sqrt(pairs.Sum(p => (p.A - a) * (p.A - a)) * pairs.Sum(p => (p.B - b) * (p.B - b)));
}

// The pixels that show points of the ground from below the clouds, and the cloud between each point and the sun from above.
static List<(int Far, int Near)> SamePoints(JsonNode sun)
{
    double[] l = [(double)sun[0]!, (double)sun[1]!, (double)sun[2]!];
    double flat = Math.Sqrt(l[0] * l[0] + l[2] * l[2]);
    // The camera's axes for a view along -l.
    double[] x = [l[2] / flat, 0, -l[0] / flat];
    double[] y = [l[1] * x[2] - l[2] * x[1], l[2] * x[0] - l[0] * x[2], l[0] * x[1] - l[1] * x[0]];
    int At(double[] p, double distance, double field)
    {
        double[] d = [p[0] - l[0] * distance, p[1] - l[1] * distance, p[2] - l[2] * distance];
        double Dot(double[] a) => a[0] * d[0] + a[1] * d[1] + a[2] * d[2];
        var scale = 1 / Math.Tan(field * Math.PI / 360) / -Dot(l);
        double u = (Dot(x) * scale * Height / Width + 1) / 2 * Width, v = (1 - Dot(y) * scale) / 2 * Height;
        return u >= 0 && v >= 0 && u < Width && v < Height ? (int)v * Width + (int)u : -1;
    }
    var points = new List<(int, int)>();
    for (var i = -900; i <= 900; i += 20)
        for (var k = -900; k <= 900; k += 20)
        {
            // The clouds are around 750 m high.
            var up = 750 / l[1];
            var (far, near) = (At([i + l[0] * up, 750, k + l[2] * up], 5000, 12), At([i, 0, k], 590 / l[1], 90));
            if (far >= 0 && near >= 0) points.Add((far, near));
        }
    return points;
}

List<Rgb> Verify(string name, JsonNode[] results, bool web, string folder, string? output, JsonNode[] lines)
{
    Check.Equal(frames.Length, results.Length);
    var images = results.Select((r, n) => RenderProbe.Frame(r, web, Path.Combine(folder, $"{n}.png"), output, $"{name}-{n:00}")).ToArray();
    foreach (var image in images) Check.That(image.Width == Width && image.Height == Height, (name, image.Width, image.Height));
    // The sky fills the upper part of these views.
    var sky = Enumerable.Range(0, Width * (Height / 2)).ToArray();
    double Mean(int n) => sky.Average(p => Light(images[n], p));

    // White clouds leave part of the blue sky, and a seek repeats every pixel.
    var share = sky.Count(p => Red(images[Noon], p) - Red(images[NoonClear], p) > 45) / (double)sky.Length;
    Check.That(share is > .1 and < .9, (name, "noon cover", share));
    Check.That(images[Noon].Pixels.AsSpan().SequenceEqual(images[Seek].Pixels), (name, "seek"));
    double Cover(int n) => sky.Count(p => Red(images[n], p) - Red(images[NoonClear], p) > 45) / (double)sky.Length;
    Check.That(Cover(Many) > Cover(Few) + .2, (name, "cover", Cover(Few), Cover(Many)));
    int faded = images[Many].CountPixelsDifferingBy(images[Faded], 2);
    Check.That(faded > 100 && images[Faded].Pixels.AsSpan().SequenceEqual(images[Rebuilt].Pixels), (name, "shadow fade", faded));
    Console.WriteLine($"{name}: fading the shadow changed {faded} pixels, cached and rebuilt agree");
    // Clouds have a bright and a shaded side.
    var tones = sky.Where(p => Red(images[Noon], p) - Red(images[NoonClear], p) > 90).Select(p => Light(images[Noon], p)).Order().ToArray();
    var relief = tones[tones.Length * 95 / 100] - tones[tones.Length * 5 / 100];
    Check.That(relief > 20, (name, "relief", relief));

    // At sunset their light is warm, and thin edges around the sun shine brighter than the middle of a cloud.
    var evening = sky.Where(p => Apart(images[Sunset], images[SunsetClear], p) > 25).ToArray();
    var warmth = evening.Average(p => images[Sunset].Pixels[3 * p] - (double)images[Sunset].Pixels[3 * p + 2]);
    var noonWarmth = sky.Average(p => images[Noon].Pixels[3 * p] - (double)images[Noon].Pixels[3 * p + 2]);
    Check.That(evening.Length > sky.Length / 20 && warmth > 25 && warmth > noonWarmth + 25, (name, "sunset", evening.Length, warmth, noonWarmth));

    // A storm is dark until lightning fills it.
    Check.That(Mean(Storm) < .8 * Mean(Many), (name, "storm", Mean(Storm), Mean(Many)));
    Check.That(Mean(Lightning) > Mean(Storm) + 20, (name, "lightning", Mean(Lightning), Mean(Storm)));

    // Seen from the sun, clouds cover their own shadows. Later the shadows have moved on.
    var points = SamePoints(lines[Ground]["sun"]!);
    double Match(int shadow) => Correlation([.. points.Select(p => ((double)images[FromSun].Pixels[3 * p.Far + 2], -Light(images[shadow], p.Near)))]);
    var (match, moved) = (Match(Ground), Match(GroundLater));
    Check.That(points.Count > 1000 && match > .85 && moved < match - .3, (name, "shadows match", points.Count, match, moved));

    // One thirtieth of a second changes little, and half a minute a lot. Temporal anti-aliasing keeps clouds calm.
    double Changed(int a, int b) => sky.Average(p => Apart(images[a], images[b], p));
    Check.That(Changed(Noon, NextTick) < .6 && Changed(Noon, Later) > 10, (name, "motion", Changed(Noon, NextTick), Changed(Noon, Later)));
    Check.That(Changed(Smooth, SmoothNext) < 1, (name, "temporal", Changed(Smooth, SmoothNext)));

    // Clouds lie below a camera that flies above them, and hide the hills from one inside.
    var below = Enumerable.Range(Width * (Height * 2 / 3), Width * (Height / 3)).Select(p => Light(images[Above], p)).Order().ToArray();
    Check.That(below[below.Length * 9 / 10] - below[below.Length / 10] > 60, (name, "above", below[below.Length / 10], below[below.Length * 9 / 10]));
    var hidden = Enumerable.Range(0, Pixels).Count(p => Apart(images[Inside], images[InsideClear], p) > 30);
    Check.That(hidden > Pixels / 3, (name, "inside", hidden));

    // Inside a cloud the color steps from one brush stroke to the next, yet the same clouds stand there and stay calm.
    double Steps(int n)
    {
        var inside = sky.Where(p => p % Width > 0 && Red(images[n], p) - Red(images[NoonClear], p) > 90 && Red(images[n], p - 1) - Red(images[NoonClear], p - 1) > 90).ToArray();
        return inside.Count(p => Math.Abs(Light(images[n], p) - Light(images[n], p - 1)) > 4) / (double)inside.Length;
    }
    double Same(int n) => sky.Count(p => Red(images[n], p) - Red(images[NoonClear], p) > 45 == Red(images[Noon], p) - Red(images[NoonClear], p) > 45) / (double)sky.Length;
    Check.That(Steps(Painted) > Steps(Noon) + .1 && Same(Painted) > .85, (name, "strokes", Steps(Noon), Steps(Painted), Same(Painted)));
    Check.That(Changed(Painted, PaintedNext) < 1, (name, "strokes in motion", Changed(Painted, PaintedNext)));

    Console.WriteLine($"{name}: {Steps(Painted):0.00} of the pixels at a step with strokes and {Steps(Noon):0.00} without, {Same(Painted):0.00} the same clouds, one tick {Changed(Painted, PaintedNext):0.00}");
    Console.WriteLine($"{name}: noon cover {share:0.00}, relief {relief:0}, sunset warmth {warmth:0}, storm {Mean(Storm):0} against {Mean(Many):0} and "
        + $"{Mean(Lightning):0} with lightning; shadows match {match:0.00}, later {moved:0.00}; one tick {Changed(Noon, NextTick):0.00}, "
        + $"temporal {Changed(Smooth, SmoothNext):0.00}, half a minute {Changed(Noon, Later):0.0}");
    return [.. images];
}
