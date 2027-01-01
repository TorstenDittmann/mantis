// Check camera views, render textures and lens effects on the desktop and the browser.
// Usage: dotnet run tests/views-smoke.cs -- [--out NEW_DIRECTORY] [--quality review|cinematic]...
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Plain = 0, Lensed = 1, Keep = 2, MainLens = 3, Self = 4, Empty = 5, Hdr = 6, Lit = 7, Picture = 8;
const int Left = 32, Top = 16, Size = 64;
int[] frames = [Plain, Plain, Lensed, Keep, MainLens, Self, Empty, Hdr, Hdr, Lit, Picture, Picture, Plain];
int[][] quadrants = [[200, 40, 30], [30, 180, 60], [40, 70, 210], [230, 170, 40]];
double[] blue = [0, 0, 255], magenta = [255, 0, 255];

return await Check.Run(async () =>
{
    string? output = null;
    var qualities = new List<string>();
    for (var i = 0; i < args.Length; i++)
    {
        if (args[i] == "--out" && i + 1 < args.Length && output is null)
        {
            output = Path.GetFullPath(args[++i]);
            Check.That(!Directory.Exists(output), $"{output} already exists");
            Directory.CreateDirectory(output);
        }
        else if (args[i] == "--quality" && i + 1 < args.Length && args[i + 1] is "review" or "cinematic")
            qualities.Add(args[++i]);
        else
            throw new CheckFailed("usage: views-smoke.cs [--out NEW_DIRECTORY] [--quality review|cinematic]...");
    }
    if (qualities.Count == 0)
        qualities = ["review", "cinematic"];
    using var scratch = new RenderProbe.Scratch("mantis-views-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "views", web: false);
    RenderProbe.Build(browser, "views", web: true);
    foreach (var quality in qualities)
    {
        var lines = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(120), [quality, .. frames.Select(f => f.ToString())]));
        var first = Verify(native, lines, output, "sdl", quality);
        var results = await RenderProbe.WebGpu(browser, "views", [("views", new { frames, quality })]);
        var second = Verify(browser, [.. results["views"]!.AsArray().Select(r => r!)], output, "webgl", quality);
        var worst = 0;
        foreach (var (mode, image) in first)
        {
            worst = Math.Max(worst, image.MaxChannelDifference(second[mode]));
            Check.That(worst <= 3, (quality, mode, worst));
        }
        Console.WriteLine($"The desktop and the browser passed {frames.Length} camera view frames at {quality} quality, max RGB difference {worst}/255");
    }
});

static double Linear(double value)
{
    var x = value / 255;
    return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4);
}

// Display byte after the HDR pass: exposure 1, fitted ACES curve, sRGB transfer.
static double Graded(double value)
{
    var x = Linear(value);
    x = Math.Clamp(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14), 0, 1);
    return 255 * (x <= .0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1 / 2.4) - .055);
}

// Checker texel (i, j) in 0..15. Odd cells hold half of the quadrant color.
double[] Texel(int i, int j)
{
    var color = quadrants[(i >= 8 ? 1 : 0) + 2 * (j >= 8 ? 1 : 0)];
    return [.. color.Select(c => (double)(c * ((i + j) % 2 == 0 ? 2 : 1) / 2))];
}

// Expected display color of view pixel (x, y), top row first.
double[] Feed(int x, int y, int mode)
{
    if (mode == Self)
        return magenta;
    if (mode is Lensed or Keep)
    {
        int bx = x / 8, by = y / 8;
        var color = Texel(2 * bx + 1, 2 * by + 1);
        var factor = by % 2 == 1 ? .5 : 1;
        double ox = (x + .5) / Size - .5, oy = (y + .5) / Size - .5;
        factor *= 1 - .5 * Math.Min(2 * (ox * ox + oy * oy), 1);
        return [.. color.Select(c => c * factor)];
    }
    return Texel(x / 4, y / 4);
}

double[] Expected(int x, int y, int mode)
{
    if (mode == Hdr)
    {
        // The view grades the card, then the world grades the monitor's emission again.
        var inside = Left <= x && x < Left + Size && Top <= y && y < Top + Size;
        return [.. Expected(x, y, Plain).Select(c => inside ? Graded(Math.Round(Graded(c))) : Graded(c))];
    }
    if (mode == Picture)
    {
        // The view keeps its own grade, because its lens pass tone maps. The interface shows it as it is.
        if (x is >= 104 and < 168 && y is >= 16 and < 80) return [.. Texel((x - 104) / 4, (y - 16) / 4).Select(Graded)];
        if (x is >= 8 and < 40 && y is >= 60 and < 92) return [.. Texel((x - 8 + 32) / 4, (y - 60 + 32) / 4).Select(c => Graded(c) / 2)];
        return [.. blue.Select(Graded)];
    }
    if (mode == MainLens)
    {
        int sx = x / 16 * 16 + 8, sy = y / 16 * 16 + 8;
        return [.. Expected(sx, sy, Plain).Select(c => c * ((y / 16) % 2 == 1 ? .5 : 1))];
    }
    if (mode != Empty && Left <= x && x < Left + Size && Top <= y && y < Top + Size)
        return Feed(x - Left, y - Top, mode);
    return blue;
}

double Pixels(Rgb image, int mode, string host)
{
    var worst = 0.0;
    for (var y = 0; y < 96; y++)
        for (var x = 0; x < 192; x++)
        {
            var want = Expected(x, y, mode);
            var (r, g, b) = image.Pixel(x, y);
            var error = new[] { Math.Abs(want[0] - r), Math.Abs(want[1] - g), Math.Abs(want[2] - b) }.Max();
            worst = Math.Max(worst, error);
            Check.That(error <= (mode is Hdr or Picture ? 4 : 3), (host, mode, x, y, string.Join(",", want.Select(c => c.ToString("0.0"))), (r, g, b)));
        }
    return worst;
}

Dictionary<int, Rgb> Verify(string folder, JsonNode[] results, string? output, string host, string quality)
{
    var shots = new Dictionary<int, Rgb>();
    Check.Equal(frames.Length, results.Length);
    for (var i = 0; i < frames.Length; i++)
    {
        var (mode, data) = (frames[i], results[i]);
        var rgb = RenderProbe.Frame(data, host == "webgl", Path.Combine(folder, $"{i}.png"), output, $"{host}-{quality}-{i:00}");
        Check.That(rgb.Width == 192 && rgb.Height == 96, (host, i));
        Check.That((int)data["textures"]!["renderTextures"]! == (mode == Empty ? 0 : 1), (host, i, data.ToJsonString()));
        if (host == "sdl")
            Check.That(((int)data["quality"]!["samples"]! > 1) == (quality == "cinematic"), (i, data.ToJsonString()));
        var viewing = mode is not (Keep or Empty);
        var passes = data["passes"]!.AsObject();
        foreach (var counter in new[] { "drawCalls", "triangles" })
            Check.Equal((long)data[counter]!, passes.Sum(p => (long?)p.Value?[counter] ?? 0));
        var lights = data["localLights"]!;
        var views = lights["viewBytes"]!.AsArray();
        Check.Equal(viewing ? 1 : 0, views.Count);
        Check.Equal(0, lights["reflectionBytes"]!.AsArray().Count);
        int main = (int)lights["mainBytes"]!, total = (int)lights["bytes"]!;
        Check.Equal(main + views.Sum(v => (int)v!), total);
        Check.That(total <= (long)data["transfers"]!["textureBytes"]!, (host, i, lights));
        if (mode != Lit) Check.Equal(0, total);
        var stages = data["stages"]!.AsArray().Select(s => ((string)s!).ToLowerInvariant()).ToList();
        Check.That(stages.Contains("views") == viewing, (host, i, data.ToJsonString()));
        if (viewing)
        {
            Check.That(stages.IndexOf("shadow") < stages.IndexOf("views") && stages.IndexOf("views") < stages.IndexOf("opaque"), (host, i, string.Join(",", stages)));
            // The checkered card and the lens pass. Each view skips the monitor that samples it. SELF draws only
            // the lens pass: its view sees nothing but the monitor, and culling drops the card outside the view.
            Check.That((int)passes["views"]!["drawCalls"]! == (mode == Self ? 1 : 2), (host, i, data.ToJsonString()));
        }
        if (mode == Lit)
        {
            // A red point light in front of the card reaches the view through its own clusters.
            // Both cameras upload the light record. Only the view needs the cluster indices.
            Check.That(main > 0 && (int)views[0]! > main, (host, i, lights));
            // The card has a diffuse base here, so only red rises, most near the center.
            var (r, g, _) = rgb.Pixel(Left + 29, Top + 34); // A dark blue cell next to the light.
            var plain = Expected(Left + 29, Top + 34, Plain);
            Check.That(r - plain[0] > g - plain[1] + 30, (host, (r, g), string.Join(",", plain)));
        }
        else
            Pixels(rgb, mode, host);
        if (shots.TryGetValue(mode, out var shot))
            Check.That(shot.SameAs(rgb), (host, i, "repeat changed"));
        shots[mode] = rgb;
    }
    return shots;
}
