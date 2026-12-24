// Check 117 clustered lamps against point-light radiometry and compare SDL with the web.
// Usage: dotnet run tests/many-lights-smoke.cs -- [--out NEW_DIRECTORY]
// CI lighting: Match 117 clustered lamps with the analytic sum
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

// Odd dimensions put the world origin exactly at the middle pixel center.
const int Width = 225, Height = 161;
const double HeightAboveFloor = .6, Power = 2, Range = 1.25;
// 0: all lamps from above, 1: every third lamp dark, 2: perspective, 3: perspective with shadows.
int[] frames = [0, 1, 2, 3, 0];
var lamps = (from row in Enumerable.Range(0, 9) from column in Enumerable.Range(0, 13)
             select (X: column - 6, Z: row - 4, Channel: (column + row) % 3)).ToArray();
// Under lamps, between pairs, at four-lamp centers, and beyond the edge of the grid.
var probes = (from x in new double[] { -6, -2, 0, 3, 6 } from z in new double[] { -4, 0, 4 } select (X: x, Z: z))
    .Concat(new (double X, double Z)[] { (-5.5, -4), (.5, 1), (2.5, -2.5), (-1.5, 3.5), (6.75, 0), (0, -4.75) }).ToArray();

return await Check.Run(async () =>
{
    string? output = null;
    if (args is ["--out", var dir])
        Directory.CreateDirectory(output = Path.GetFullPath(dir));
    else
        Check.That(args.Length == 0, "usage: many-lights-smoke.cs [--out NEW_DIRECTORY]");
    using var scratch = new RenderProbe.Scratch("mantis-many-lights-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "many-lights", web: false);
    var stats = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(120),
        [Width.ToString(), Height.ToString(), .. frames.Select(f => f.ToString())]));
    Check.That(stats.Select(s => (int)s["faces"]!).SequenceEqual([0, 0, 0, 19, 0]), string.Join("\n", stats.Select(s => s.ToJsonString())));
    Check.That((int)stats[0]["lights"]! == 117 && (int)stats[1]["lights"]! == 78, (stats[0]["lights"], stats[1]["lights"]));
    RenderProbe.Build(browser, "many-lights", web: true);
    var results = (await RenderProbe.WebGpu(browser, "many-lights", [("hall", new { width = Width, height = Height, frames })]))["hall"]!.AsArray();
    Check.Equal(frames.Length, results.Count);
    int worst = 0, parity = 0;
    for (var i = 0; i < frames.Length; i++)
    {
        var (mode, result) = (frames[i], results[i]!);
        // The browser runs the same renderer, so its light counters match the desktop's.
        foreach (var (key, value) in stats[i].AsObject())
            Check.That(JsonNode.DeepEquals(result[key], value), (i, key, result[key]?.ToJsonString(), value?.ToJsonString()));
        var images = new Dictionary<string, Rgb>
        {
            ["sdl"] = Rgb.Load(Path.Combine(native, $"{i}.png")),
            ["web"] = Rgb.FromPng(Convert.FromBase64String((string)result["png"]!)),
        };
        foreach (var (name, image) in images)
        {
            Check.That(image.Width == Width && image.Height == Height, (name, image.Width, image.Height));
            if (output is not null)
                File.WriteAllBytes(Path.Combine(output, $"{name}-{i:00}.png"), name == "sdl"
                    ? File.ReadAllBytes(Path.Combine(native, $"{i}.png")) : Convert.FromBase64String((string)result["png"]!));
            if (mode > 1)
                continue;
            foreach (var point in probes)
            {
                var (r, g, b) = image.Pixel(Width / 2 + (int)Math.Round(16 * point.X), Height / 2 + (int)Math.Round(16 * point.Z));
                var target = Reference(point.X, point.Z, mode);
                var error = new[] { Math.Abs(r - target[0]), Math.Abs(g - target[1]), Math.Abs(b - target[2]) }.Max();
                Check.That(error <= 3, (name, i, mode, point, (r, g, b), string.Join(",", target)));
                worst = Math.Max(worst, error);
            }
        }
        var peak = images["sdl"].MaxChannelDifference(images["web"]);
        if (mode == 3)
        {
            // Software rasterizers round isolated grazing shadow texels differently.
            var stray = images["sdl"].CountPixelsDifferingBy(images["web"], 2);
            Check.That(peak <= 16 && stray <= Width * Height / 100, ("SDL vs web", i, mode, peak, stray));
        }
        else
        {
            parity = Math.Max(parity, peak);
            Check.That(peak <= 2, ("SDL vs web", i, mode, peak));
        }
        if (mode >= 2)
        {
            // Perspective frames must show many separate pools of colored light.
            var colors = images["sdl"].Colors().Keys.Count(c => Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B)) > 40);
            Check.That(colors > 500, (i, colors));
        }
    }
    Console.WriteLine($"{frames.Length} frames of {lamps.Length} lamps, {probes.Length} probes, max probe error {worst}/255, " +
        $"max unshadowed SDL and web difference {parity}/255, up to {stats.Max(s => (int)s["assignments"]!)} light-cluster pairs");
});

static int Encode(double radiance)
{
    var v = Math.Min(1, .65 * radiance);
    return (int)Math.Round(255 * (v <= .0031308 ? 12.92 * v : 1.055 * Math.Pow(v, 1 / 2.4) - .055));
}

int[] Reference(double x, double z, int mode)
{
    var camera = Hypot(x, 10, z);
    double Reflected(double lx, double ly, double lz)
    {
        // A .25 dielectric with roughness 1, as in the courtyard reference.
        var nv = 10 / camera;
        var vl = (-x * lx + 10 * ly - z * lz) / camera;
        var vh = Math.Sqrt((1 + vl) / 2);
        var fresnel = .04 + .96 * Math.Pow(1 - vh, 5);
        return ly * ((1 - fresnel) * .25 + fresnel / (2 * (nv + ly))) / Math.PI;
    }
    var daylight = .12 * .25 + Math.PI * Reflected(0, 1, 0);
    double[] pixel = [daylight, daylight, daylight];
    for (var index = 0; index < lamps.Length; index++)
    {
        var (lx, lz, channel) = lamps[index];
        if (mode == 1 && index % 3 == 0)
            continue;
        double dx = lx - x, dz = lz - z;
        var d = Hypot(dx, HeightAboveFloor, dz);
        if (d < Range)
        {
            var incoming = Power / (d * d) * Math.Pow(1 - Math.Pow(d / Range, 4), 2);
            pixel[channel] += incoming * Reflected(dx / d, HeightAboveFloor / d, dz / d);
        }
    }
    return [.. pixel.Select(Encode)];
}

static double Hypot(double a, double b, double c) => Math.Sqrt(a * a + b * b + c * c);
