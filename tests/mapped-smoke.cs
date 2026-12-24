// Check PBR maps, per-map sampling, alpha and shadow coverage on SDL and the web.
// Usage: dotnet run tests/mapped-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Compare independent samplers, UV channels, alpha coverage and image retirement
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Empty = 0, Grid = 1, Mip = 2, Shadow = 3, Local = 4, Away = 5;
int[] frames = [Empty, Grid, Grid, Mip, Mip, Grid, Shadow, Shadow, Local, Local, Empty, Grid, Empty,
    Grid, Away, Mip, Away, Grid, Empty];
(int R, int G, int B) blue = (0, 0, 255), red = (255, 0, 0), green = (0, 255, 0);
(int R, int G, int B)[] paint = [(198, 31, 22), (23, 205, 80), (34, 79, 218), (235, 175, 41)];
(int R, int G, int B)[] baseColor = [(180, 96, 61), (142, 110, 219), (40, 178, 203), (224, 157, 99)];
int[] alpha = [255, 64, 191, 128];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "mapped-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-mapped-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "mapped", web: false);
    var stats = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(90), [.. frames.Select(f => f.ToString())]));
    var first = Verify(native, stats, output, web: false);
    RenderProbe.Build(browser, "mapped", web: true);
    var results = (await RenderProbe.WebGpu(browser, "mapped", [("cards", new { frames })]))["cards"]!.AsArray();
    var second = Verify(browser, [.. results.Select(r => r!)], output, web: true);
    // The browser runs the same renderer, so its counters match the desktop's frame by frame.
    Check.That(JsonNode.DeepEquals(results, new JsonArray([.. stats.Select(s => s.DeepClone())])),
        (results.ToJsonString(), string.Join(",", stats.Select(s => s.ToJsonString()))));
    var worst = 0;
    foreach (var (mode, shot) in first)
    {
        worst = Math.Max(worst, shot.MaxChannelDifference(second[mode]));
        Check.That(worst <= 2, (mode, worst));
    }
    Console.WriteLine($"SDL and web passed {frames.Length} mapped frames, 60 peak material bytes, max RGB difference {worst}/255");
});

static double Linear(int value)
{
    var x = value / 255.0;
    return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4);
}

static int Srgb(double x) =>
    (int)Math.Round(255 * (x <= .0031308 ? 12.92 * x : 1.055 * Math.Pow(Math.Min(1, x), 1 / 2.4) - .055));

static int[] Channels((int R, int G, int B) c) => [c.R, c.G, c.B];

// Scalar GGX reference for the card using all five texture slots.
(int, int, int) FiveMaps(int x, int y, int q)
{
    static double[] Unit(params double[] v)
    {
        var length = Math.Sqrt(v.Sum(c => c * c));
        return [.. v.Select(c => c / length)];
    }
    static double Dot(double[] a, double[] b) => a.Zip(b, (i, j) => i * j).Sum();
    // The normal map has +U along X and +V along -Y. The sun is at +X.
    var n = Unit(.65 * (2 * 204 / 255.0 - 1), -.65 * (2 * 128 / 255.0 - 1), 2 * 230 / 255.0 - 1);
    var v = Unit(3 - (x + .5) / 32, (y + .5) / 32 - 1.5, 8);
    var h = Unit(1 + v[0], v[1], v[2]);
    double nl = n[0], nv = Dot(n, v), nh = Dot(n, h), vh = Dot(v, h);
    double metal = .7 * 192 / 255, rough = .8 * 153 / 255;
    var alpha2 = Math.Pow(rough, 4);
    double Masking(double c) => (Math.Sqrt(1 + alpha2 * (1 / (c * c) - 1)) - 1) / 2;
    var smith = 1 / (1 + Masking(nv) + Masking(nl));
    var specular = alpha2 / Math.Pow(1 - (1 - alpha2) * nh * nh, 2) * smith / (4 * nv * nl);
    var grazing = Math.Pow(1 - vh, 5);
    var fresnel = .04 + .96 * grazing;
    // One image, two sample spaces. AO uses linear red at UV1 and emission uses sRGB at UV0.
    var ao = .25 + .75 * paint[q ^ 2].R / 255.0;
    var rgb = Channels(baseColor[q]).Zip(Channels(paint[q]), (b8, glow) =>
    {
        var b = Linear(b8);
        var dielectric = (1 - fresnel) * b + fresnel * specular;
        var conductor = (b + (1 - b) * grazing) * specular;
        var direct = nl * ((1 - metal) * dielectric + metal * conductor);
        return Srgb(direct + .12 * b * (1 - metal) * ao + .15 * Linear(glow));
    }).ToArray();
    return (rgb[0], rgb[1], rgb[2]);
}

// Sample all four texel centers in each 32x32 card, away from depth edges.
void Pixels(Rgb image, int mode, string host)
{
    if (mode == Empty)
    {
        for (var y = 0; y < image.Height; y++)
            for (var x = 0; x < image.Width; x++)
                Check.That(image.Pixel(x, y) == (0, 0, 255), (host, x, y));
        return;
    }
    if (mode == Local)
    {
        // Halfway to the point light, a card's projected shadow doubles in size.
        // The left card blocks all four quadrants and the right blocks only lower left.
        var ambient = Srgb(.12 * .4);
        foreach (var y in new[] { 32, 64 })
            foreach (var x in new[] { 16, 48, 80, 112, 144, 176 })
            {
                var blocked = x is 48 or 80 || (x == 112 && y == 64);
                var (r, g, b) = image.Pixel(x, y);
                Check.That(Math.Abs(g - ambient) <= 2 && Math.Abs(b - ambient) <= 2, (host, x, y, g, b));
                Check.That(blocked ? Math.Abs(r - ambient) <= 2 : r > 140, (host, x, y, blocked, r));
            }
        return;
    }
    var average = Enumerable.Range(0, 3).Select(c => Srgb(paint.Sum(p => Linear(Channels(p)[c])) / 4)).ToArray();
    var mean = (average[0], average[1], average[2]);
    for (var q = 0; q < 4; q++)
    {
        int u = 8 + 16 * (q % 2), v = 8 + 16 * (q / 2);
        void Row(int j, params (int R, int G, int B)[] colors)
        {
            for (var i = 0; i < colors.Length; i++)
            {
                var expected = colors[i];
                var actual = image.Pixel(32 * i + u, 32 * j + v);
                var peak = Math.Max(Math.Max(Math.Abs(expected.R - actual.R), Math.Abs(expected.G - actual.G)), Math.Abs(expected.B - actual.B));
                Check.That(peak <= 2, (host, mode, "card", i, j, "quadrant", q, expected, actual));
            }
        }
        (int, int, int) Gray(double x) => (Srgb(x), Srgb(x), Srgb(x));
        if (mode == Shadow)
        {
            // UV1 flips V, and the mirrored model also flips U. Only opaque casts a solid shadow.
            bool[] blocked = [q == 2, q == 2, false, q == 3, true, false];
            Row(0, [.. blocked.Select(s => Gray(s ? .048 : .442))]);
            Row(1, [.. Enumerable.Repeat(Gray(.442), 6)]);
            Row(2, [.. Enumerable.Repeat(Gray(.442), 6)]);
            continue;
        }
        // UV0, UV1, repeat, mirror both, clamp, mirror U only.
        Row(0, paint[q], paint[q ^ 2], paint[q], paint[q ^ 3], paint[1], paint[q ^ 1]);
        Row(1, blue, paint[q], paint[q ^ 1], blue, q == 2 ? red : blue, red);
        // LDR blending uses three independent opacity factors and sampled alpha.
        var redAlpha = (int)Math.Round(Math.Pow(.77, 3) * alpha[q]);
        var dim = Channels(baseColor[q]).Select(c => Srgb(.12 * Linear(c))).ToArray();
        Row(2, (redAlpha, 255 - redAlpha, 0), green, FiveMaps(64 + u, 64 + v, q),
            (dim[0], dim[1], dim[2]), mean, mode == Mip ? mean : paint[0]);
    }
}

Dictionary<int, Rgb> Verify(string folder, JsonNode[] results, string? output, bool web)
{
    var host = web ? "web" : "sdl";
    var shots = new Dictionary<int, Rgb>();
    int? previous = null;
    var hasMip = false;
    Check.Equal(frames.Length, results.Length);
    for (var i = 0; i < frames.Length; i++)
    {
        var (mode, data) = (frames[i], results[i].AsObject());
        var rgb = RenderProbe.Frame(data, web, Path.Combine(folder, $"{i}.png"), output, $"{host}-{i:00}");
        Check.That(rgb.Width == 192 && rgb.Height == 96, (host, i, rgb.Width, rgb.Height));
        // Three RGBA 2x2 textures, two 1x1 data maps, and an optional 1x1 mip.
        // The mip stays resident after changing the sampler back to nearest.
        // Both kinds of shadow scene retain only the grid's coverage texture.
        var live = mode == Empty ? 0 : mode is Grid or Mip or Away ? 5 : 1;
        hasMip = mode == Mip || (mode is Grid or Away && hasMip);
        var expected = mode == Away ? 0 : live switch { 0 => 0, 1 => 16, _ => 56 + (hasMip ? 4 : 0) };
        Check.That((int)data["bytes"]! == expected, (host, i, data.ToJsonString()));
        Check.That((int)data["faces"]! == (mode == Local ? 6 : 0), (host, i, data.ToJsonString()));
        if (i > 0 && (mode == previous || mode is Empty or Away || previous is Mip or Away && mode == Grid))
            Check.That((int)data["upload"]! == 0, (host, i, data.ToJsonString()));
        if (previous is Grid or Away && mode == Mip) // Even a retained texture must be upgraded.
            Check.That((int)data["upload"]! == 16, (host, i, data.ToJsonString()));
        previous = mode;
        if (web)
        {
            // Live WebGPU textures: material images, one of them with a generated mip chain.
            var mipped = hasMip && live == 5 ? 1 : 0;
            var pair = ((int)data["live"]!, (int)data["mipped"]!);
            data.Remove("live");
            data.Remove("mipped");
            Check.That(pair == (live, mipped), (i, data.ToJsonString(), live, mipped));
        }
        if (mode == Away) mode = Empty;
        if (shots.TryGetValue(mode, out var shot))
            Check.That(shot.SameAs(rgb), (host, i, "repeat changed"));
        else
        {
            Pixels(rgb, mode, host);
            shots[mode] = rgb;
        }
    }
    return shots;
}
