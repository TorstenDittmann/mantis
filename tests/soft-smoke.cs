// Check soft transparent edges against the camera depth on the desktop and the browser.
// Usage: dotnet run tests/soft-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Compare soft transparent edges against the camera depth with a reference on Vulkan and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Soft = 0, Hard = 1, Perspective = 2;
const int Width = 192, Height = 96;
int[] frames = [Soft, Hard, Perspective, Soft];
double[] sheet = [1, .9, .7], wall = [.1, .3, .6];
// Soft edges read the opaque pass's own depth, so no draw schedules a prepass.
string[] stages = ["Shadow", "Opaque", "Transparent"];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "soft-smoke.cs");
    // Guard the reference: the soft half must actually change across the sheet.
    var faded = Enumerable.Range(0, Width).Count(px => !Same(Expected(Soft, px, 20), Expected(Hard, px, 20)));
    Check.That(faded > 150, faded);
    using var scratch = new RenderProbe.Scratch("mantis-soft-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "soft", web: false);
    RenderProbe.Build(browser, "soft", web: true);
    var samples = new Dictionary<string, int>();
    foreach (var quality in new[] { "review", "cinematic" })
    {
        var results = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(90), [quality, .. frames.Select(f => f.ToString())]));
        samples[quality] = (int)results[0]["samples"]!;
        var first = Verify(native, results, output, false, quality);
        var pages = await RenderProbe.WebGpu(browser, "soft", [(quality, new { frames, quality })]);
        var second = Verify(browser, [.. pages[quality]!.AsArray().Select(r => r!)], output, true, quality);
        foreach (var (mode, image) in first)
        {
            // Sheet edges may antialias differently. Every analytic pixel already matched on both hosts.
            var edges = image.CountChanged(second[mode], 4);
            Check.That(edges <= 2 * Width, (quality, mode, edges));
        }
    }
    Check.That(samples["review"] == 1 && samples["cinematic"] > 1, (samples["review"], samples["cinematic"]));
    Console.WriteLine($"The desktop and the browser passed {frames.Length} soft-edge frames with 1 and {samples["cinematic"]} samples");
});

static double Srgb(double x)
{
    x = Math.Clamp(x, 0, 1);
    return 255 * (x <= .0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1 / 2.4) - .055);
}

static double Smoothstep(double edge0, double edge1, double x)
{
    var t = Math.Clamp((x - edge0) / (edge1 - edge0), 0, 1);
    return t * t * (3 - 2 * t);
}

// The sheet point on this pixel's ray and its distance in front of the wall, or null near an edge.
static (double X, double Y, double Gap)? Hit(int mode, int px, int py)
{
    double nx = (px + .5) / 96 - 1, ny = 1 - (py + .5) / 48;
    double x, y, gap;
    if (mode == Perspective)
    {
        double[] d = [nx * 3 / 8, ny * 1.5 / 8, -1];
        var t = 8.4 / (1 - .2 * d[0]);
        (x, y) = (t * d[0], t * d[1]);
        gap = (9 - t) * Math.Sqrt(d.Sum(c => c * c));
    }
    else
    {
        (x, y) = (3 * nx, 1.5 * ny);
        gap = .2 - (x + 3) * .2 + 1;
    }
    // Skip pixels whose center lies within a pixel of a sheet edge.
    if (Math.Abs(y) < 1.0 / 32 || Math.Abs(Math.Abs(y) - 1.5) < 1.0 / 16 || Math.Abs(Math.Abs(x) - 3) < 1.0 / 16)
        return null;
    return (x, y, gap);
}

double[]? Expected(int mode, int px, int py)
{
    if (Hit(mode, px, py) is not var (x, y, gap))
        return null;
    var back = wall.Select(Srgb).ToArray();
    if (Math.Abs(x) > 3 || Math.Abs(y) > 1.5)
        return back;
    var alpha = .5 * (y > 0 && mode != Hard ? Smoothstep(0, 1, gap) : 1);
    return [.. sheet.Zip(back, (s, w) => Srgb(s) * alpha + w * (1 - alpha))];
}

static bool Same(double[]? a, double[]? b) => a is null ? b is null : b is not null && a.SequenceEqual(b);

(int Checked, double Worst) Analytic(Rgb image, int mode, string label)
{
    var (count, worst) = (0, 0.0);
    for (var py = 0; py < Height; py++)
        for (var px = 0; px < Width; px++)
        {
            if (Expected(mode, px, py) is not { } target)
                continue;
            var (r, g, b) = image.Pixel(px, py);
            var error = new[] { Math.Abs(r - target[0]), Math.Abs(g - target[1]), Math.Abs(b - target[2]) }.Max();
            Check.That(error <= 2.6, (label, mode, px, py, string.Join(", ", target.Select(c => c.ToString("0.0"))), (r, g, b)));
            worst = Math.Max(worst, error);
            count++;
        }
    return (count, worst);
}

Dictionary<int, Rgb> Verify(string folder, JsonNode[] results, string? output, bool web, string quality)
{
    var host = (web ? "webgl" : "sdl") + "-" + quality;
    var shots = new Dictionary<int, Rgb>();
    var targets = new Dictionary<int, int>();
    Check.Equal(frames.Length, results.Length);
    for (var i = 0; i < frames.Length; i++)
    {
        var (mode, data) = (frames[i], results[i]);
        var rgb = RenderProbe.Frame(data, web, Path.Combine(folder, $"{quality}-{i}.png"), output, $"{host}-{i:00}");
        Check.That(rgb.Width == Width && rgb.Height == Height, (host, i));
        var actual = data["stages"]!.AsArray().Select(s => { var v = (string)s!; return char.ToUpperInvariant(v[0]) + v[1..]; }).ToArray();
        Check.That(actual.SequenceEqual(stages), (host, i, string.Join(", ", actual)));
        var count = (int)data["targets"]!;
        targets.TryAdd(mode, count);
        Check.That(count == targets[mode], (host, i, count, targets[mode]));
        if (shots.TryGetValue(mode, out var shot))
        {
            Check.That(shot.SameAs(rgb), (host, i, "repeat changed"));
            continue;
        }
        var (pixels, worst) = Analytic(rgb, mode, host);
        Console.WriteLine($"{host} frame {i}: {pixels} pixels within {worst:0.0}/255");
        shots[mode] = rgb;
    }
    // The camera depth target leaves with the last soft draw and returns with it.
    Check.That(targets[Hard] < targets[Soft], (host, targets[Hard], targets[Soft]));
    return shots;
}
