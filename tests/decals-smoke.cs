// Check projected decals across a corner, fading, attachment, eviction and wall removal on the desktop and the browser.
// Repeats every frame with resident surfaces, where a breakable wall takes its own marks away.
// Usage: dotnet run tests/decals-smoke.cs -- [--out NEW_DIRECTORY] [--measure]
// CI materials: Check projected decals across a corner, fades, eviction, wall removal and resident surfaces
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Full = 0, Fade = 1, Moved = 2, Evict = 3, Removed = 4, Rebuilt = 5;
// Resident frames add ten to the mode they must match. A resident wall never moves, so mode 2 has no twin. In the
// Across a single burn lies on pillar and wall. In Kept the wall is replaced and takes its marks over.
const int Resident = 10, Across = 16, Kept = 17;
const int Width = 192, Height = 96;
int[] frames = [Full, Fade, Moved, Evict, Removed, Rebuilt, Full,
    Resident + Full, Resident + Fade, Resident + Evict, Resident + Removed, Resident + Rebuilt, Across, Kept, Resident + Full];
double[][] stripes = [[220, 40, 40], [40, 200, 60], [40, 60, 220]];
double[] brown = [120, 80, 40], black = [0, 0, 0];
double[] pillar = [Srgb(.3), Srgb(.3), Srgb(.3)], wall = [Srgb(.5), Srgb(.5), Srgb(.5)];

return await Check.Run(async () =>
{
    bool measure = args.Contains("--measure");
    var output = RenderProbe.OutDirectory([.. args.Where(a => a != "--measure")], "decals-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-decals-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "decals", web: false);
    if (measure)
    {
        Console.Write(RenderProbe.Native(native, TimeSpan.FromSeconds(90), ["measure"]));
        return;
    }
    RenderProbe.Build(browser, "decals", web: true);
    var samples = new Dictionary<string, int>();
    foreach (var quality in new[] { "review", "cinematic" })
    {
        var results = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(90), [quality, .. frames.Select(f => f.ToString())]));
        samples[quality] = (int)results[0]["samples"]!;
        var first = Verify(native, results, output, false, quality);
        var pages = await RenderProbe.WebGpu(browser, "decals", [(quality, new { frames, quality })]);
        var second = Verify(browser, [.. pages[quality]!.AsArray().Select(r => r!)], output, true, quality);
        foreach (var (mode, image) in first)
        {
            // Only antialiased silhouettes and image edges may differ between the hosts.
            var edges = image.CountChanged(second[mode], 4);
            Check.That(edges <= 2 * Height, (quality, mode, edges));
        }
    }
    Check.That(samples["review"] == 1 && samples["cinematic"] > 1, (samples["review"], samples["cinematic"]));
    Console.WriteLine($"The desktop and the browser passed {frames.Length} decal frames with 1 and {samples["cinematic"]} samples");
});

static int Twin(int mode) => mode == Kept ? Full : mode - Resident;

static double Srgb(double x)
{
    x = Math.Clamp(x, 0, 1);
    return 255 * (x <= .0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1 / 2.4) - .055);
}

static double[] Blend(double[] source, double alpha, double[] destination) =>
    [.. source.Zip(destination, (s, d) => s * alpha + d * (1 - alpha))];

static bool Inside(double x, double y, double left, double right, double bottom, double top) =>
    left <= x && x < right && bottom <= y && y < top;

// The expected color at a world point on the z = 0 view plane.
double[] Color(int mode, double x, double y)
{
    if (mode == Across)
        return Inside(x, y, -1, 1, -.5, .5) && (Math.Abs(x + 1.5) < Math.Sqrt(2) || x >= .25) ? brown
            : Math.Abs(x + 1.5) < Math.Sqrt(2) ? pillar : x is >= .25 and < 3 ? wall : black;
    if (mode >= Resident) mode = Twin(mode);
    var shift = mode == Moved ? .25 : 0;
    // The pillar is a 2 x 2 square turned 45 degrees, so its silhouette spans the diagonal.
    if (Math.Abs(x + 1.5) < Math.Sqrt(2))
    {
        var stone = pillar;
        if (Inside(x, y, -2.5, -.5, -1, 1))
        {
            // The image keeps its proportions across both faces. The middle stripe covers the corner.
            var paint = stripes[(int)Math.Floor((x + 2.5) / 2 * 3)];
            stone = mode >= Evict ? Blend(paint, .5, stone) : paint;
        }
        return stone;
    }
    if (mode == Removed || !(.25 + shift <= x && x < 3 + shift))
        return black;
    var surface = wall;
    if (mode < Removed && Inside(x, y, 1 + shift, 2 + shift, -.5, .5))
        surface = mode == Fade ? Blend(brown, .5, surface) : brown;
    if (mode == Evict && Inside(x, y, 2.25, 2.75, -1, -.5))
        surface = stripes[(int)Math.Floor((x - 2.25) / .5 * 3)];
    return surface;
}

// The color at a pixel center, or null near an edge where rasterization may choose either side.
double[]? Expected(int mode, int px, int py)
{
    double[] At(double dx, double dy) => Color(mode, (px + .5 + dx) / 32 - 3, 1.5 - (py + .5 + dy) / 32);
    var center = At(0, 0);
    foreach (var dx in new[] { -.75, 0, .75 })
        foreach (var dy in new[] { -.75, 0, .75 })
            if (!At(dx, dy).SequenceEqual(center))
                return null;
    return center;
}

static double Error(Rgb image, int px, int py, double[] target)
{
    var (r, g, b) = image.Pixel(px, py);
    return new[] { Math.Abs(r - target[0]), Math.Abs(g - target[1]), Math.Abs(b - target[2]) }.Max();
}

(int Checked, double Worst) Analytic(Rgb image, int mode, string label)
{
    var (count, worst) = (0, 0.0);
    for (var py = 0; py < Height; py++)
        for (var px = 0; px < Width; px++)
        {
            if (Expected(mode, px, py) is not { } target)
                continue;
            var error = Error(image, px, py, target);
            Check.That(error <= 2.6, (label, mode, px, py, string.Join(", ", target.Select(c => c.ToString("0.0"))), image.Pixel(px, py)));
            worst = Math.Max(worst, error);
            count++;
        }
    return (count, worst);
}

// Both columns that meet at the pillar's corner show the middle stripe, with no gap or wall between.
void Seam(Rgb image, int mode)
{
    for (var py = 20; py < 76; py++)
        foreach (var px in new[] { 47, 48 })
        {
            var target = Expected(mode, px, py);
            Check.That(target is not null && !target.SequenceEqual(pillar), ("seam", px, py));
            Check.That(Error(image, px, py, target!) <= 2.6, ("seam", px, py, image.Pixel(px, py)));
        }
}

Dictionary<int, Rgb> Verify(string folder, JsonNode[] results, string? output, bool web, string quality)
{
    var host = (web ? "webgl" : "sdl") + "-" + quality;
    var shots = new Dictionary<int, Rgb>();
    Check.Equal(frames.Length, results.Length);
    for (var i = 0; i < frames.Length; i++)
    {
        var (mode, data) = (frames[i], results[i]);
        var rgb = RenderProbe.Frame(data, web, Path.Combine(folder, $"{quality}-{i}.png"), output, $"{host}-{i:00}");
        Check.That(rgb.Width == Width && rgb.Height == Height, (host, i));
        var stages = data["stages"]!.AsArray().Select(s => { var v = (string)s!; return char.ToUpperInvariant(v[0]) + v[1..]; }).ToArray();
        Check.That(stages.Contains("Transparent"), (host, i, string.Join(", ", stages)));
        if (shots.TryGetValue(mode, out var shot))
        {
            Check.That(shot.SameAs(rgb), (host, i, "repeat changed"));
            continue;
        }
        var (pixels, worst) = Analytic(rgb, mode, host);
        if (mode is not (Removed or Resident + Removed or Across))
            Seam(rgb, mode);
        // Only the order of rounding differs between a batch and a resident page.
        if (mode >= Resident && mode != Across && shots.TryGetValue(Twin(mode), out var twin))
            Check.That(rgb.CountChanged(twin, 2) <= 4, (host, i, "resident", rgb.CountChanged(twin, 2)));
        Console.WriteLine($"{host} frame {i}: {pixels} pixels within {worst:0.0}/255");
        shots[mode] = rgb;
    }
    return shots;
}
