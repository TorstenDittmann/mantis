// Check refraction, layered glass, depth, sorting and shadow cutouts on SDL and WebGPU.
// Usage: dotnet run tests/glass-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Compare refraction, layered glass, sorting and shadow cutouts through a window
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Window = 0, MoveA = 1, MoveB = 2, Cross = 3, Shadow = 4, Plain = 5;
int[] frames = [Window, MoveA, MoveB, Cross, Shadow, Plain, Window];
const int Width = 192, Height = 96;
double[][] stripes = [[200, 60, 40], [40, 90, 210]];
string[] allStages = ["Shadow", "Opaque", "Transparent", "PostProcess"];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "glass-smoke.cs");
    // Guard the reference itself: without the shift, many slab pixels would show the other stripe.
    var moved = 0;
    for (var py = 32; py < Height; py++)
        for (var px = 72; px < 120; px++)
            if (Wall((int)Math.Floor(Slab(px, py).Column)) != Wall(px))
                moved++;
    Check.That(moved > 400, moved);
    using var scratch = new RenderProbe.Scratch("mantis-glass-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "glass", web: false);
    RenderProbe.Build(browser, "glass", web: true);
    var samples = new Dictionary<string, int>();
    foreach (var quality in new[] { "review", "cinematic" })
    {
        var results = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(90), [quality, .. frames.Select(f => f.ToString())]));
        samples[quality] = (int)results[0]["samples"]!;
        var first = Verify(native, results, output, false, quality);
        var pages = await RenderProbe.WebGpu(browser, "glass", [(quality, new { frames, quality })]);
        var second = Verify(browser, [.. pages[quality]!.AsArray().Select(p => p!)], output, true, quality);
        foreach (var (mode, shot) in first)
        {
            // Antialiased slab edges may differ. Every analytic pixel already matched on both hosts.
            var edges = shot.Difference(second[mode]).CountAtLeast(3);
            Check.That(edges <= 2 * Height, (quality, mode, edges));
        }
    }
    // The resolve path is the one a multisampled world takes into the copy.
    Check.That(samples["review"] == 1 && samples["cinematic"] > 1, (samples["review"], samples["cinematic"]));
    Console.WriteLine($"SDL and WebGPU passed {frames.Length} glass frames with 1 and {samples["cinematic"]} samples");
});

static double Linear(double value)
{
    var x = value / 255;
    return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4);
}

static double Srgb(double x)
{
    x = Math.Clamp(x, 0, 1);
    return 255 * (x <= .0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1 / 2.4) - .055);
}

static double[] Unit(params double[] v)
{
    var length = Math.Sqrt(v.Sum(c => c * c));
    return [.. v.Select(c => c / length)];
}

static double Dot(double[] a, double[] b) => a.Zip(b, (i, j) => i * j).Sum();

static double[] Gray(double value) => [value, value, value];

static (double X, double Y) World(int px, int py, bool behind = false)
{
    var x = (px + .5) / 32 - 3;
    return (behind ? -x : x, 1.5 - (py + .5) / 32);
}

// The opaque stripe at a pixel column. Seen from behind, the mirrored wall swaps parity.
double[] Wall(int px, bool behind = false)
{
    var k = (int)(((long)Math.Floor((px + .5) / 16) % 2 + 2) % 2);
    return stripes[behind ? 1 - k : k];
}

// Transmission only: the sun grazes the pane and the diffuse term is fully replaced.
static double[] Transmitted(double[] tint, double[] background, double[] n, double[] v)
{
    var loss = .04 + .96 * Math.Pow(1 - Math.Clamp(Dot(n, v), 0, 1), 5);
    return [.. tint.Zip(background, (t, b) => Srgb(t * (1 - loss) * Linear(b)))];
}

static double[] Blend(double[] source, double alpha, double[] destination) =>
    [.. source.Zip(destination, (s, d) => s * alpha + d * (1 - alpha))];

static double[] Refract(double[] incident, double[] normal, double eta)
{
    var cosine = Dot(normal, incident);
    var k = 1 - eta * eta * (1 - cosine * cosine);
    return [.. incident.Zip(normal, (i, n) => eta * i - (eta * cosine + Math.Sqrt(k)) * n)];
}

// The copy of the opaque world seen from +Z: the occluder, the moving card or the wall.
double[] Opaque(int px, int py, int mode)
{
    if (16 <= px && px < 32 && 64 <= py && py < 80)
        return Gray(Srgb(.9));
    int? mover = mode switch { MoveA => 32, MoveB => 48, _ => null };
    if (mover is { } m && m <= px && px < m + 16 && 72 <= py && py < 88)
        return [Srgb(.95), Srgb(.85), Srgb(.1)];
    return Wall(px);
}

// The slab turns 30 degrees about Y through x = 0. Its 1.5-unit refracted ray moves the sample.
static (double[] N, double[] V, double Column, double Row) Slab(int px, int py)
{
    var (x, y) = World(px, py);
    double[] n = [.5, 0, Math.Sqrt(3) / 2];
    var v = Unit(-x, -y, 8 + x / Math.Sqrt(3));
    var ray = Refract([.. v.Select(c => -c)], n, 1 / 1.5);
    return (n, v, px + .5 + 32 * 1.5 * ray[0], py + .5 - 32 * 1.5 * ray[1]);
}

// Expected color seen from +Z, or null for pixels where nearest sampling is ambiguous.
double[]? Front(int px, int py, int mode)
{
    var (x, y) = World(px, py);
    if (py < 32)
        return Wall(px);
    if (px < 64)
    {
        // The occluder is in front of the thin pane, which then fails the depth test.
        if (16 <= px && px < 32 && 64 <= py && py < 80)
            return Gray(Srgb(.9));
        return Transmitted([1, .8, .6], Opaque(px, py, mode), [0, 0, 1], Unit(-x, -y, 8));
    }
    if (64 <= px && px < 68 || 124 <= px && px < 128)
        return Wall(px);
    if (px < 128)
    {
        if (!(72 <= px && px < 120))
            return null;
        var (n, v, column, row) = Slab(px, py);
        if (Math.Min(Math.Abs(column / 16 - Math.Round(column / 16)), Math.Abs(row / 8 - Math.Round(row / 8))) < .01)
            return null;
        return Transmitted([.9, .9, .9], Opaque((int)Math.Floor(column), (int)Math.Floor(row), mode), n, v);
    }
    var behind = Wall(px);
    var color = Blend(Transmitted([1, 1, 1], behind, [0, 0, 1], Unit(-x, -y, 9)), .4, behind);
    if (px < 176)
        color = Blend([Srgb(.8), 0, 0], .5, color);
    if (px >= 144)
        color = Blend([0, 0, Srgb(.8)], .5, color);
    return color;
}

// Seen from -Z, the tinted glass is nearest and draws last, over both layers.
double[] Back(int px, int py)
{
    if (py < 32 || px >= 64)
        return Wall(px, true);
    var (x, y) = World(px, py, true);
    var behind = Wall(px, true);
    var color = behind;
    if (px < 48)
        color = Blend([0, 0, Srgb(.8)], .5, color);
    if (px >= 16)
        color = Blend([Srgb(.8), 0, 0], .5, color);
    return Blend(Transmitted([1, 1, 1], behind, [0, 0, -1], Unit(-x, -y, -7)), .4, color);
}

// GGX on the grey receiver one unit behind the casters, lit from +X+Z or shadowed.
static double[] Receiver(int px, int py, bool lit)
{
    if (!lit)
        return Gray(Srgb(.12 * .4));
    var (x, y) = World(px, py);
    double[] n = [0, 0, 1];
    var light = Unit(1, 0, 1);
    var v = Unit(-x, -y, 9);
    var h = Unit([.. light.Zip(v, (a, b) => a + b)]);
    double nl = Dot(n, light), nv = Dot(n, v), nh = Dot(n, h), vh = Dot(v, h);
    const double Alpha2 = 1;
    static double Masking(double c) => (Math.Sqrt(1 + Alpha2 * (1 / (c * c) - 1)) - 1) / 2;
    var specular = Alpha2 / Math.Pow(1 - (1 - Alpha2) * nh * nh, 2) / (1 + Masking(nv) + Masking(nl)) / (4 * nv * nl);
    var fresnel = .04 + .96 * Math.Pow(1 - vh, 5);
    var direct = nl * ((1 - fresnel) * .4 + fresnel * specular);
    return Gray(Srgb(direct + .12 * .4));
}

// Interior pixels of each shadow region. The glass casts none, the leaf only where opaque.
static double[]? Shadows(int px, int py)
{
    if (84 <= px && px < 108 && 8 <= py && py < 88)
        return Receiver(px, py, true);
    if (148 <= px && px < 156 && 8 <= py && py < 88)
        return Receiver(px, py, false);
    foreach (var (left, top, solid) in new[] { (20, 52, true), (36, 52, false), (20, 68, false), (36, 68, true) })
        if (left <= px && px < left + 8 && top <= py && py < top + 8)
            return Receiver(px, py, !solid);
    if (168 <= px && px < 188 && 8 <= py && py < 88)
        return Receiver(px, py, true);
    return null;
}

double[]? Expected(int mode, int px, int py) => mode switch
{
    Plain => Wall(px),
    Cross => Back(px, py),
    Shadow => Shadows(px, py),
    _ => Front(px, py, mode),
};

(int Checked, double Worst) VerifyFrame(Rgb image, int mode, string label)
{
    var (count, worst) = (0, 0.0);
    for (var py = 0; py < Height; py++)
        for (var px = 0; px < Width; px++)
        {
            if (Expected(mode, px, py) is not { } target)
                continue;
            var (r, g, b) = image.Pixel(px, py);
            var error = Math.Max(Math.Max(Math.Abs(r - target[0]), Math.Abs(g - target[1])), Math.Abs(b - target[2]));
            Check.That(error <= 2.6, (label, mode, px, py, string.Join(",", target.Select(t => Math.Round(t, 1))), (r, g, b)));
            worst = Math.Max(worst, error);
            count++;
        }
    return (count, worst);
}

Dictionary<int, Rgb> Verify(string folder, JsonNode[] results, string? output, bool web, string quality)
{
    var host = (web ? "webgpu" : "sdl") + "-" + quality;
    var shots = new Dictionary<int, Rgb>();
    var targets = new Dictionary<int, int>();
    Check.Equal(frames.Length, results.Length);
    for (var i = 0; i < frames.Length; i++)
    {
        var (mode, data) = (frames[i], results[i]);
        var rgb = RenderProbe.Frame(data, web, Path.Combine(folder, $"{quality}-{i}.png"), output, $"{host}-{i:00}");
        Check.That(rgb.Width == Width && rgb.Height == Height, (host, i, rgb.Width, rgb.Height));
        var stages = data["stages"]!.AsArray().Select(s => (string)s!).Select(s => char.ToUpperInvariant(s[0]) + s[1..]).ToArray();
        // Transmissive panes copy the opaque world. Blended layers alone need no copy.
        Check.That(stages.SequenceEqual(mode != Plain ? allStages : allStages[..2]), (host, i, string.Join(",", stages)));
        var count = (int)data["targets"]!;
        targets.TryAdd(mode, count);
        Check.That(count == targets[mode], (host, i, count, targets[mode]));
        if (shots.TryGetValue(mode, out var shot))
        {
            Check.That(shot.SameAs(rgb), (host, i, "repeat changed"));
            continue;
        }
        var (pixels, worst) = VerifyFrame(rgb, mode, host);
        Console.WriteLine($"{host} frame {i}: {pixels} pixels within {worst:0.0}/255");
        shots[mode] = rgb;
    }
    // The copy and the post target leave with the last transmissive pane and return with it.
    Check.That(targets[Plain] < targets[Window], (host, targets[Plain], targets[Window]));
    return shots;
}
