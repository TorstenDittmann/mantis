// Check volumetric fog on SDL and the web at a sunlit doorway: light shafts against a ray-marched
// reference with analytic occlusion, every quality tier, cloud shadows in motion, smoke, a local
// light, scenes without a sun direction, HDR output, repeatability and the cost of each tier.
// Usage: dotnet run tests/atmosphere-smoke.cs -- [--out NEW_DIRECTORY] [--repeats TIMED_DRAWS_PER_FRAME]
// CI environments -c Release -- --repeats 0: Compare fog, light shafts and cloud shadows at a sunlit doorway with a reference on Vulkan and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 240, Height = 160;
const int Clear = 0, Fog = 1, Smoke = 2, Dark = 3, SunlessClear = 4, Sunless = 5, SunlessLamp = 6;
const int HalfScatter = 7, HalfLights = 8, NoScatter = 9, NoLights = 10;
const int SpotFog = 11, SpotClear = 12, LampClear = 13, SteppedLamp = 14, FaintVolume = 15, DenseLamps = 16;
const int DirectRow = 17, MaskedRow = 18;
// variant, steps (zero for the host tier), cascades, clouds, ticks, HDR, half resolution, temporal frames
int[][] frames =
[
    [Clear, 48, 1, 0, 0, 0], [Fog, 48, 1, 0, 0, 0], [Fog, 24, 1, 0, 0, 0], [Fog, 12, 1, 0, 0, 0],
    [Dark, 48, 1, 0, 0, 0], [Fog, 48, 0, 0, 0, 0], [Clear, 48, 0, 0, 0, 0],
    [Fog, 48, 1, 1, 0, 0], [Fog, 48, 1, 1, 1, 0], [Fog, 48, 1, 1, 120, 0], [Fog, 48, 1, 1, 0, 0],
    [Smoke, 48, 1, 0, 0, 0], [Clear, 48, 1, 0, 0, 1], [Fog, 48, 1, 0, 0, 1], [Fog, 0, 1, 0, 0, 0],
    [SunlessClear, 48, 0, 0, 0, 0], [Sunless, 48, 0, 0, 0, 0], [Sunless, 48, 0, 1, 0, 0], [SunlessLamp, 48, 0, 0, 0, 0],
    [HalfScatter, 48, 0, 0, 0, 0], [HalfLights, 48, 0, 0, 0, 0], [NoScatter, 48, 0, 0, 0, 0], [NoLights, 48, 0, 0, 0, 0],
    [Fog, 48, 1, 0, 0, 0, 1], [Fog, 24, 1, 0, 0, 0, 1], [Fog, 12, 1, 0, 0, 0, 1], [Smoke, 48, 1, 0, 0, 0, 1],
    [Fog, 48, 1, 1, 0, 1, 1], [Fog, 48, 1, 1, 0, 1], [SteppedLamp, 12, 0, 0, 0, 0, 0, 1], [SteppedLamp, 12, 0, 0, 0, 0, 0, 32], [SteppedLamp, 256, 0, 0, 0, 0],
    [SunlessLamp, 12, 0, 0, 0, 0], [LampClear, 0, 0, 0, 0, 0], [SpotFog, 12, 0, 0, 0, 0], [SpotClear, 0, 0, 0, 0, 0],
    [SunlessLamp, 12, 0, 0, 0, 0, 1], [SpotFog, 12, 0, 0, 0, 0, 1], [FaintVolume, 12, 0, 0, 0, 0],
    [DenseLamps, 48, 0, 0, 0, 0],
    [DirectRow, 24, 0, 0, 0, 0, 1], [MaskedRow, 24, 0, 0, 0, 0, 1],
    [MaskedRow, 24, 0, 0, 1, 0, 1], [DirectRow, 24, 0, 0, 1, 0, 1],
];
(int Steps, int Index)[] tiers = [(12, 3), (24, 2), (48, 1)];
// Reference blocks may differ from the GPU by this much per channel, in 8-bit steps, by step count.
var tolerance = new Dictionary<int, int> { [48] = 2, [24] = 3, [12] = 4 };
Vector3D eye = new(1.2, 1.7, 7), target = new(0, 1.4, 0);
var toSun = new Vector3D(-.35, .45, -1).Normalized();
(Vector3D Center, Vector3D Size)[] wall =
[
    (new(-3.5, 3, 0), new(5, 6, .4)), (new(3.5, 3, 0), new(5, 6, .4)), (new(0, 4.5, 0), new(2, 3, .4)),
];
const double Density = .06, Albedo = .9, G = .5, Distance = 40, Far = 60;
double[] ambient = [.02, .02, .025], indoor = [.1, .2, .2];
var (rays, forward) = Rays();
Model lampModel = LampReference(false), spotModel = LampReference(true);

return await Check.Run(async () =>
{
    string? output = null;
    var repeats = 5;
    for (var i = 0; i < args.Length; i++)
        if (args[i] == "--out" && i + 1 < args.Length)
        {
            output = Path.GetFullPath(args[++i]);
            Check.That(!Directory.Exists(output), $"{output} already exists");
            Directory.CreateDirectory(output);
        }
        else if (args[i] == "--repeats" && i + 1 < args.Length)
            repeats = int.Parse(args[++i]);
        else
            Check.That(false, "usage: atmosphere-smoke.cs [--out NEW_DIRECTORY] [--repeats TIMED_DRAWS_PER_FRAME]");
    var sun = Reference(1, ambient);
    var dark = Reference(0, ambient);
    var sunless = Reference(0, indoor);
    using var scratch = new RenderProbe.Scratch("mantis-atmosphere-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "atmosphere", web: false);
    var lines = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(900),
        [$"{Width}", $"{Height}", "review", $"{repeats}", .. frames.Select(f => string.Join(",", f))]));
    var sdl = Verify(native, lines, output, true, sun, dark, sunless);
    RenderProbe.Build(browser, "atmosphere", web: true);
    var page = new { width = Width, height = Height, frames, repeats, quality = "review" };
    var web = Verify(native, [.. (await RenderProbe.WebGpu(browser, "atmosphere", [("doorway", page)]))["doorway"]!.AsArray().Select(r => r!)],
        output, false, sun, dark, sunless);
    Parity(sdl, web);
});

// Unit view rays through every pixel center, rows from the top.
(Vector3D[] Rays, Vector3D Forward) Rays()
{
    var z = (eye - target).Normalized();
    var x = Vector3D.Cross(new(0, 1, 0), z).Normalized();
    var y = Vector3D.Cross(z, x);
    var ys = 1 / Math.Tan(Math.PI / 6);
    var xs = ys / ((double)Width / Height);
    var result = new Vector3D[Width * Height];
    for (var j = 0; j < Height; j++)
        for (var i = 0; i < Width; i++)
        {
            double nx = (i + .5) / Width * 2 - 1, ny = 1 - (j + .5) / Height * 2;
            result[j * Width + i] = (x * (nx / xs) + y * (ny / ys) - z).Normalized();
        }
    return (result, -z);
}

// Entry distance along direction into an axis-aligned box, infinity when missed. NaN from 0/0 misses, as in NumPy.
static double BoxHit(Vector3D origin, Vector3D direction, Vector3D center, Vector3D size)
{
    var (lo, hi) = (center - size * .5, center + size * .5);
    var (a, b) = ((lo - origin) / direction, (hi - origin) / direction);
    var near = Math.Max(Math.Max(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y)), Math.Min(a.Z, b.Z));
    var far = Math.Min(Math.Min(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y)), Math.Max(a.Z, b.Z));
    return near <= far && far > 0 ? Math.Max(near, 0) : double.PositiveInfinity;
}

// Marched length per pixel and whether it ends on geometry in the depth prepass.
(double Length, bool Solid) SurfaceAt(Vector3D ray)
{
    var t = ray.Y < 0 ? -eye.Y / ray.Y : double.PositiveInfinity;
    var p = eye + ray * (double.IsFinite(t) ? t : 0);
    var hit = Math.Abs(p.X) < 40 && Math.Abs(p.Z) < 40 ? t : double.PositiveInfinity;
    foreach (var (center, size) in wall)
        hit = Math.Min(hit, BoxHit(eye, ray, center, size));
    var far = Far / Vector3D.Dot(ray, forward);
    return (Math.Min(double.IsFinite(hit) ? hit : far, Distance), double.IsFinite(hit));
}

// True where the sun reaches a point, testing the wall boxes.
bool Lit(Vector3D point) => wall.All(w => !double.IsFinite(BoxHit(point, toSun, w.Center, w.Size)));

// Scattered linear light and transmittance with a fine midpoint march of the same medium.
Model Reference(double sunScale, double[] ambient, int samples = 600)
{
    var scattered = new double[Width * Height * 3];
    var transmittance = new double[Width * Height];
    var visible = new double[Width * Height];
    Parallel.For(0, Width * Height, p =>
    {
        var ray = rays[p];
        var (length, _) = SurfaceAt(ray);
        var cosine = Vector3D.Dot(ray, toSun);
        var phase = (1 - G * G) / (4 * Math.PI * Math.Pow(1 + G * G - 2 * G * cosine, 1.5));
        var dt = length / samples;
        for (var k = 0; k < samples; k++)
        {
            var t = (k + .5) * dt;
            var sunlit = sunScale != 0 && Lit(eye + ray * t) ? 1 : 0;
            for (var c = 0; c < 3; c++)
                scattered[p * 3 + c] += Math.Exp(-Density * t) * Albedo * Density * (Math.PI * sunScale * phase * sunlit + ambient[c]) * dt;
        }
        transmittance[p] = Math.Exp(-Density * length);
        if (sunScale != 0)
        {
            var count = 0;
            for (var k = 0; k < 64; k++)
                count += Lit(eye + ray * ((k + .5) / 64 * length)) ? 1 : 0;
            visible[p] = count / 64.0;
        }
    });
    return new(scattered, transmittance, visible);
}

// Fog without sun round a point light or a spotlight, which match the fixture's lamp and spot.
Model LampReference(bool spot, int samples = 1000)
{
    var source = spot ? new Vector3D(2.5, 2.5, 3) : new Vector3D(2.5, 1, 3);
    var axis = new Vector3D(-.5, -1, .2).Normalized();
    double[] intensity = [4, 2, .6];
    const double range = 4;
    double falloff = spot ? .25 : 0, inner = Math.Cos(.4), outer = Math.Cos(.8);
    var scattered = new double[Width * Height * 3];
    var transmittance = new double[Width * Height];
    Parallel.For(0, Width * Height, p =>
    {
        var ray = rays[p];
        var dt = SurfaceAt(ray).Length / samples;
        var clear = 1.0;
        for (var k = 0; k < samples; k++)
        {
            var at = eye + ray * ((k + .5) * dt);
            var density = Density * Math.Exp(-falloff * Math.Max(at.Y, 0));
            var toward = source - at;
            var d2 = Vector3D.Dot(toward, toward);
            var light = 0.0;
            if (d2 < range * range)
            {
                toward = toward.Normalized();
                var cutoff = 1 - d2 * d2 / (range * range * range * range);
                light = cutoff * cutoff / Math.Max(d2, .01) * (1 - G * G)
                    / (4 * Math.PI * Math.Pow(1 + G * G - 2 * G * Vector3D.Dot(ray, toward), 1.5));
                if (spot)
                {
                    var x = Math.Clamp((-Vector3D.Dot(axis, toward) - outer) / (inner - outer), 0, 1);
                    light *= x * x * (3 - 2 * x);
                }
            }
            var fade = Math.Exp(-density * dt);
            for (var c = 0; c < 3; c++)
                scattered[p * 3 + c] += clear * Albedo * (indoor[c] + intensity[c] * light) * (1 - fade);
            clear *= fade;
        }
        transmittance[p] = clear;
    });
    return new(scattered, transmittance, []);
}

static double Srgb(double c)
{
    c = Math.Clamp(c, 0, 1);
    return c <= .0031308 ? 12.92 * c : 1.055 * Math.Pow(c, 1 / 2.4) - .055;
}

// The display-space blend of the LDR world, in 8-bit units.
static double[] Composite(double[] clear, Model model)
{
    var result = new double[clear.Length];
    for (var p = 0; p < model.Transmittance.Length; p++)
    {
        var t = model.Transmittance[p];
        var coverage = 1 - t;
        for (var c = 0; c < 3; c++)
        {
            var fog = Srgb(model.Scattered[p * 3 + c] / Math.Max(coverage, 1e-6)) * coverage;
            result[p * 3 + c] = 255 * (clear[p * 3 + c] / 255 * t + fog);
        }
    }
    return result;
}

// The mean of each 4x4 block, per channel.
static double[] Blocks(double[] values, int channels, int size = 4)
{
    int w = Width / size, h = Height / size;
    var result = new double[w * h * channels];
    for (var y = 0; y < h * size; y++)
        for (var x = 0; x < w * size; x++)
            for (var c = 0; c < channels; c++)
                result[((y / size) * w + x / size) * channels + c] += values[(y * Width + x) * channels + c] / (size * size);
    return result;
}

// Blocks whose pixels all end on the same kind of surface at a similar length.
bool[] UniformBlocks()
{
    var keys = new double[Width * Height * 2];
    var squares = new double[keys.Length];
    for (var p = 0; p < Width * Height; p++)
    {
        var (length, solid) = SurfaceAt(rays[p]);
        (keys[p * 2], keys[p * 2 + 1]) = (length, solid ? 1 : 0);
        (squares[p * 2], squares[p * 2 + 1]) = (length * length, solid ? 1 : 0);
    }
    var (mean, meanSquare) = (Blocks(keys, 2), Blocks(squares, 2));
    return [.. Enumerable.Range(0, mean.Length / 2).Select(k =>
        meanSquare[k * 2] - mean[k * 2] * mean[k * 2] < .25 && (mean[k * 2 + 1] == 0 || mean[k * 2 + 1] == 1))];
}

// The largest channel difference of each block, where the mask holds.
static double[] BlockErrors(double[] actual, double[] expected, bool[] mask) =>
    [.. mask.Select((m, k) => (m, k)).Where(p => p.m).Select(p =>
        Enumerable.Range(0, 3).Max(c => Math.Abs(actual[p.k * 3 + c] - expected[p.k * 3 + c])))];

// The pixel whose view ray points closest to a world point.
(int X, int Y) Project(Vector3D point)
{
    var d = (point - eye).Normalized();
    var best = 0;
    for (var p = 1; p < rays.Length; p++)
        if (Vector3D.Dot(rays[p], d) > Vector3D.Dot(rays[best], d))
            best = p;
    return (best % Width, best / Width);
}

static double[] Floats(Rgb image) => [.. image.Pixels.Select(v => (double)v)];

static double PixelMax(double[] a, double[] b, int p) => Enumerable.Range(0, 3).Max(c => Math.Abs(a[p * 3 + c] - b[p * 3 + c]));

List<Rgb> Verify(string nativeDir, JsonNode[] results, string? output, bool native, Model model, Model dark, Model sunless)
{
    var name = native ? "sdl" : "web";
    var images = new List<Rgb>();
    Check.Equal(frames.Length, results.Length);
    for (var n = 0; n < results.Length; n++)
    {
        var result = results[n];
        var image = RenderProbe.Frame(result, !native, Path.Combine(nativeDir, $"{n}.png"), output, $"{name}-{n:00}");
        Check.That(image.Width == Width && image.Height == Height, (name, n, image.Width, image.Height));
        images.Add(image);
        var frame = frames[n];
        var fog = frame[0] is not (Clear or SunlessClear or SpotClear or LampClear);
        var stages = result["stages"]!.AsArray().Select(s => ((string)s!).ToLowerInvariant()).ToList();
        // Fog reads the opaque pass's depth, so it needs no prepass.
        Check.That(stages.Contains("atmosphere") == fog && !stages.Contains("depth"), (name, n, string.Join(",", stages)));
        if (fog)
        {
            Check.That(stages.IndexOf("atmosphere") > stages.IndexOf("opaque"), (name, string.Join(",", stages)));
            Check.That((int)result["steps"]! == (frame[1] == 0 ? 12 : frame[1]), (name, n, (int)result["steps"]!));
        }
    }
    var arrays = images.Select(Floats).ToArray();
    var mask = UniformBlocks();
    var reports = new List<string>();
    var expectedSun = Blocks(Composite(arrays[0], model), 3);
    foreach (var (steps, index) in tiers)
    {
        var error = BlockErrors(Blocks(arrays[index], 3), expectedSun, mask).Max();
        Check.That(error <= tolerance[steps], (name, steps, error));
        reports.Add($"{steps} steps max {error:0.00}");
    }
    // Without sun scattering the same medium only dims and adds ambient light.
    var darkError = BlockErrors(Blocks(arrays[4], 3), Blocks(Composite(arrays[0], dark), 3), mask).Max();
    Check.That(darkError <= tolerance[48], (name, "dark", darkError));
    reports.Add($"no sun {darkError:0.00}");
    // Shafts: blocks whose rays cross sunlit fog are brighter than the shadowed fog beside them.
    var (lit, shadowed) = (Blocks(arrays[1], 3), Blocks(arrays[4], 3));
    var v = Blocks(model.Visible, 1);
    var gain = Enumerable.Range(0, mask.Length).Select(k => Enumerable.Range(0, 3).Average(c => lit[k * 3 + c] - shadowed[k * 3 + c])).ToArray();
    var shafts = gain.Where((_, k) => mask[k] && v[k] > .2).ToArray();
    var shade = gain.Where((_, k) => mask[k] && v[k] < .02).ToArray();
    Check.That(shafts.Length > 40 && shade.Length > 40 && shafts.Min() > shade.Max() + 2,
        (name, shafts.Length, shade.Length, shafts.DefaultIfEmpty().Min(), shade.DefaultIfEmpty().Max()));
    // The single map and its own clear frame give the same shafts.
    var single = BlockErrors(Blocks(arrays[5], 3), Blocks(Composite(arrays[6], model), 3), mask).Max();
    Check.That(single <= tolerance[48] + 1, (name, "single map", single));
    reports.Add($"single map {single:0.00}");

    // Clouds shadow the sunlit floor and the shafts, move with time and repeat exactly.
    var (clouded, still, later, repeat) = (arrays[7], arrays[8], arrays[9], arrays[10]);
    Check.That(clouded.SequenceEqual(repeat), (name, "repeat"));
    var pixels = Width * Height;
    var shaded = Enumerable.Range(0, pixels).Select(p => Enumerable.Range(0, 3).Max(c => arrays[1][p * 3 + c] - clouded[p * 3 + c])).ToArray();
    var cloudShadow = shaded.Count(s => s > 8);
    Check.That(cloudShadow > 500 && shaded.Count(s => s < -2) == 0, (name, "cloud shadow", cloudShadow));
    var tick = Enumerable.Range(0, pixels).Select(p => PixelMax(still, clouded, p)).ToArray();
    var moved = Enumerable.Range(0, pixels).Select(p => PixelMax(later, clouded, p)).ToArray();
    Check.That(tick.Average() < .25 && tick.Max() <= 24, (name, "one tick", tick.Average(), tick.Max()));
    var (movedCount, tickCount) = (moved.Count(m => m > 8), tick.Count(t => t > 8));
    Check.That(movedCount > 10 * Math.Max(1, tickCount), (name, "motion", movedCount, tickCount));

    // Smoke darkens the volume and the lantern lights the fog around it.
    var smoke = arrays[11];
    var center = Project(new(-2, 1.2, 3));
    var light = Project(new(2.5, 1, 3));
    Check.That(PixelMax(smoke, arrays[0], center.Y * Width + center.X) > 12, (name, "smoke"));
    double[] Around(double[] image) => [.. Enumerable.Range(0, 3).Select(c =>
        Enumerable.Range(light.Y - 3, 7).SelectMany(y => Enumerable.Range(light.X - 3, 7).Select(x => image[(y * Width + x) * 3 + c])).Average())];
    var (near, plain) = (Around(smoke), Around(arrays[0]));
    Check.That(near[0] > plain[0] + 10 && near[0] - plain[0] > near[2] - plain[2], (name, "lantern", string.Join(",", near), string.Join(",", plain)));

    // A zero sun direction leaves the sky's and the lamps' light in the fog, and clouds cast no shadow.
    var sunlessError = BlockErrors(Blocks(arrays[16], 3), Blocks(Composite(arrays[15], sunless), 3), mask).Max();
    Check.That(sunlessError <= tolerance[48], (name, "zero sun", sunlessError));
    reports.Add($"zero sun {sunlessError:0.00}");
    var clouds = Enumerable.Range(0, pixels).Where(p => SurfaceAt(rays[p]).Solid).Count(p => PixelMax(arrays[17], arrays[16], p) > 1);
    Check.That(clouds <= pixels / 1000, (name, "zero sun clouds", clouds));
    var (lamp, unlamped) = (Around(arrays[18]), Around(arrays[16]));
    Check.That(lamp[0] > unlamped[0] + 10, (name, "zero sun lamp", string.Join(",", lamp), string.Join(",", unlamped)));

    // A light's own scatter multiplies the shared scale and leaves the light on surfaces alone.
    double Apart(int a, int b) => Enumerable.Range(0, pixels).Max(p => PixelMax(arrays[a], arrays[b], p));
    Check.That(Apart(19, 20) <= 1 && Apart(21, 22) <= 1, (name, "scatter", Apart(19, 20), Apart(21, 22)));
    // Full, half and no scatter each brighten fewer pixels. The fog right at the lamp is already saturated.
    int Brighter(int a, int b) => Enumerable.Range(0, pixels).Count(p => Enumerable.Range(0, 3).Max(c => arrays[a][p * 3 + c] - arrays[b][p * 3 + c]) > 4);
    var (full, half) = (Brighter(18, 19), Brighter(19, 21));
    Check.That(full > 1000 && half > 1000, (name, "scatter order", full, half));

    // HDR fogs the linear world before grading.
    var hdr = Enumerable.Range(0, pixels).Count(p => PixelMax(arrays[13], arrays[12], p) > 20);
    Check.That(hdr > 2000, (name, "hdr", hdr));
    Check.That((string?)results[13]["format"] == "rgba16f", (name, (string?)results[13]["format"]));
    // Half resolution holds the same reference, and keeps the edges of the wall, smoke, clouds and HDR.
    foreach (var (steps, index) in new[] { (48, 23), (24, 24), (12, 25) })
    {
        var error = BlockErrors(Blocks(arrays[index], 3), expectedSun, mask).Max();
        // A block holds four rays instead of sixteen, so it averages less of the noise between steps.
        Check.That(error <= tolerance[steps] + 1, (name, "half resolution", steps, error));
        reports.Add($"half resolution {steps} steps max {error:0.00}");
    }
    foreach (var (half2, full2) in new[] { (23, 1), (26, 11), (27, 28) })
    {
        var apart = Enumerable.Range(0, pixels).Select(p => PixelMax(arrays[half2], arrays[full2], p)).ToArray();
        var over = apart.Count(a => a > 8);
        Check.That(over <= pixels / 200 && apart.Average() < 1.5, (name, "half resolution", half2, over, apart.Average(), apart.Max()));
        reports.Add($"half against full {over} px over 8, mean {apart.Average():0.00}");
    }

    // A lamp's glow without volumes is summed for each lamp, so few steps match the reference for every pixel.
    foreach (var (kind, index, clear, expected) in new[]
        { ("lamp", 32, 33, lampModel), ("spot", 34, 35, spotModel), ("half resolution lamp", 36, 33, lampModel), ("half resolution spot", 37, 35, spotModel) })
    {
        var composite = Composite(arrays[clear], expected);
        var errors = Enumerable.Range(0, pixels).Select(p => PixelMax(arrays[index], composite, p)).ToArray();
        var over = errors.Count(e => e > 4);
        Check.That(over <= pixels / 500 && errors.Average() < 1, (name, kind, over, errors.Average(), errors.Max()));
        reports.Add($"{kind} {over} px over 4, mean {errors.Average():0.00}");
    }

    // A volume that fades in or comes into view must not make the halos jump.
    var faint = Enumerable.Range(0, pixels).Max(p => PixelMax(arrays[38], arrays[32], p));
    Check.That(faint <= 1, (name, "faint volume", faint));

    // Splitting one lamp across many overlapping lights must count each contribution once.
    var dense = images[39].MaxChannelDifference(images[18]);
    Check.That(dense <= 1, (name, "dense overlapping lamps", dense));
    foreach (var (direct, masked) in new[] { (40, 41), (43, 42) })
    {
        int difference = images[direct].MaxChannelDifference(images[masked]);
        Check.That(difference <= 1, (name, "tiled lamps across camera cut", masked, difference));
    }

    // Inside a volume the lamps are stepped. Twelve steps show as a grid in the lamp's core. Temporal anti-aliasing moves them and averages it away.
    double Grid(double[] image) => Enumerable.Range(light.Y - 4, 9).SelectMany(y => Enumerable.Range(light.X - 4, 9).Select(x =>
        PixelMax(image, arrays[31], y * Width + x))).Average();
    var (grid, smooth) = (Grid(arrays[29]), Grid(arrays[30]));
    Check.That(grid > 4 && smooth < .65 * grid, (name, "lamp grid", grid, smooth));
    reports.Add($"lamp grid {grid:0.00}, with temporal anti-aliasing {smooth:0.00}");

    Console.WriteLine($"{name}: reference blocks {mask.Count(m => m)}: {string.Join(", ", reports)}");
    Console.WriteLine($"{name}: shafts {shafts.Length} blocks brighter by >= {shafts.Min():0.0} than {shade.Length} shaded; "
        + $"cloud shadow {cloudShadow} px; one tick changed {tickCount} px, two seconds {movedCount} px");
    if ((double)results[0]["ms"]! > 0) Console.WriteLine($"{name}: median frame ms at {Width}x{Height}: none {(double)results[0]["ms"]!:0.00}, "
        + string.Join(", ", tiers.Select(t => $"{t.Steps} steps {(double)results[t.Index]["ms"]!:0.00}")));
    return images;
}

void Parity(List<Rgb> sdl, List<Rgb> web)
{
    var worst = 0;
    for (var n = 0; n < sdl.Count; n++)
    {
        var over = sdl[n].CountPixelsDifferingBy(web[n], 6);
        // Both run the same WebGPU renderer, but the rasterizers differ (lavapipe and SwiftShader).
        // Shadow edges and the single map's acne on the floor differ by texel ties already without fog.
        Check.That(over <= Width * Height / 100, ("SDL vs web", n, string.Join(",", frames[n]), over, sdl[n].MaxChannelDifference(web[n])));
        worst = Math.Max(worst, over);
    }
    Console.WriteLine($"SDL and web agree: at most {worst} pixels per frame differ by more than 6/255");
}

record Model(double[] Scattered, double[] Transmittance, double[] Visible);

readonly record struct Vector3D(double X, double Y, double Z)
{
    public static Vector3D operator +(Vector3D a, Vector3D b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Vector3D operator -(Vector3D a, Vector3D b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static Vector3D operator -(Vector3D a) => new(-a.X, -a.Y, -a.Z);
    public static Vector3D operator *(Vector3D a, double s) => new(a.X * s, a.Y * s, a.Z * s);
    public static Vector3D operator /(Vector3D a, Vector3D b) => new(a.X / b.X, a.Y / b.Y, a.Z / b.Z);
    public static double Dot(Vector3D a, Vector3D b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    public static Vector3D Cross(Vector3D a, Vector3D b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    public Vector3D Normalized() => this * (1 / Math.Sqrt(Dot(this, this)));
}
