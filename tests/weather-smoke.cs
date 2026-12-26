// Check rain, snow, wet surfaces, puddles and lightning on SDL and the web in a stone yard with a roof:
// open ground darkens and gains gloss while sheltered ground stays dry, wind drives rain under the roof's
// edge, puddles mirror the sky and ripple, snow lies on upward faces, falling rain and snow move with
// time and stop under cover, streaks, flakes and rings can be had apart, and a seeded storm repeats the same frame at the same tick.
// Usage: dotnet run tests/weather-smoke.cs -- [--out NEW_DIRECTORY] [--repeats TIMED_DRAWS_PER_FRAME]
// CI weather: Compare wet ground, shelters, puddles, snow, lightning and falling rain on Vulkan and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 240, Height = 160, Pixels = Width * Height;
const int DryV = 0, WetV = 1, PuddlesV = 2, SnowV = 3, FlashV = 4, RainV = 5, ClearV = 6, SnowfallV = 7, DrivenV = 8,
    TimelineV = 9, PorchV = 10, PorchClearV = 11, RipplesV = 12, OwnDropsV = 13, BlackDropsV = 14, BrightDropsV = 15,
    RingsOnlyV = 16, OwnFlakesV = 17, DownpourV = 18, FlurryV = 19, DeepV = 20, PaintedV = 21, PaintedSnowV = 22;
// variant, tick, wind along X, height of the eye above its usual place
int[][] frames =
[
    [DryV, 0, 0], [WetV, 0, 0], [PuddlesV, 0, 0], [SnowV, 0, 0], [FlashV, 0, 0],
    [ClearV, 0, 3], [RainV, 0, 3], [RainV, 3, 3], [RainV, 0, 3], [SnowfallV, 0, 0], [SnowfallV, 30, 0],
    [DrivenV, 0, 0], [WetV, 0, 6], [PuddlesV, 20, 0],
    [TimelineV, 0, 0], [TimelineV, 900, 0], [TimelineV, 900, 0], [TimelineV, 3600, 0],
    [PorchV, 0, 0], [PorchClearV, 0, 0], [RipplesV, 0, 0], [RipplesV, 20, 0],
    [OwnDropsV, 0, 3], [BlackDropsV, 0, 3], [BrightDropsV, 0, 3], [RingsOnlyV, 0, 3], [OwnFlakesV, 0, 0],
    [RainV, 0, 9], [OwnDropsV, 0, 9], [RainV, 0, 9, 40], [OwnDropsV, 0, 9, 40],
    [DownpourV, 0, 3], [FlurryV, 0, 0], [FlurryV, 30, 0], [DeepV, 0, 3],
    [PaintedV, 0, 3], [PaintedSnowV, 0, 0],
];
// The frames that each check reads, by their place in the list above.
const int Dry = 0, Wet = 1, Puddles = 2, Snow = 3, Flash = 4, Driven = 11;
Vector3D eye = new(0, 1.7, 7), target = new(0, .6, 0);
(Vector3D Lo, Vector3D Hi) roof = (new(-4, 2.6, -3.3), new(-.5, 2.8, 1));
(Vector3D Center, Vector3D Size) wall = (new(0, 2, -3.5), new(12, 4, .4));
const double RainSpeed = 9;

return await Check.Run(async () =>
{
    string? output = null;
    var repeats = 3;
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
            Check.That(false, "usage: weather-smoke.cs [--out NEW_DIRECTORY] [--repeats TIMED_DRAWS_PER_FRAME]");
    using var scratch = new RenderProbe.Scratch("mantis-weather-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "weather", web: false);
    var lines = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(900),
        [$"{Width}", $"{Height}", "review", $"{repeats}", .. frames.Select(f => string.Join(",", f))]));
    var sdl = Verify(native, lines, output, true);
    RenderProbe.Build(browser, "weather", web: true);
    var page = new { width = Width, height = Height, frames, repeats, quality = "review" };
    var web = Verify(native, [.. (await RenderProbe.WebGpu(browser, "weather", [("yard", page)]))["yard"]!.AsArray().Select(r => r!)], output, false);
    Parity(sdl, web);
});

// Unit view rays through every pixel center, rows from the top.
Vector3D[] Rays()
{
    var z = (eye - target).Normalized();
    var x = Vector3D.Cross(new(0, 1, 0), z).Normalized();
    var y = Vector3D.Cross(z, x);
    var ys = 1 / Math.Tan(Math.PI / 6);
    var xs = ys / ((double)Width / Height);
    var result = new Vector3D[Pixels];
    for (var j = 0; j < Height; j++)
        for (var i = 0; i < Width; i++)
        {
            double nx = (i + .5) / Width * 2 - 1, ny = 1 - (j + .5) / Height * 2;
            result[j * Width + i] = (x * (nx / xs) + y * (ny / ys) - z).Normalized();
        }
    return result;
}

// Entry distance into an axis-aligned box, infinity when missed. NaN from 0/0 misses, as in NumPy.
static double BoxHit(Vector3D origin, Vector3D direction, Vector3D lo, Vector3D hi)
{
    var (a, b) = ((lo - origin) / direction, (hi - origin) / direction);
    var near = Math.Max(Math.Max(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y)), Math.Min(a.Z, b.Z));
    var far = Math.Min(Math.Min(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y)), Math.Max(a.Z, b.Z));
    return near <= far && far > 0 ? Math.Max(near, 0) : double.PositiveInfinity;
}

static double Smoothstep(double a, double b, double x)
{
    var t = Math.Clamp((x - a) / (b - a), 0, 1);
    return t * t * (3 - 2 * t);
}

// Weather.Cover for the roof: follow a slanted drop up to the roof's underside.
double Cover(Vector3D point, double wind = 0)
{
    var (lo, hi) = roof;
    var h = lo.Y - point.Y;
    var x = point.X - wind / RainSpeed * h;
    var z = point.Z;
    var inside = Math.Min(Math.Min(x - lo.X, hi.X - x), Math.Min(z - lo.Z, hi.Z - z));
    var edge = .08 + .03 * h;
    return h >= 0 ? Smoothstep(-edge, edge, inside) : 0;
}

// Per pixel: the kind of surface first hit (0 sky, 1 ground, 2 wall, 3 roof) and the hit point.
(int[] Kind, Vector3D[] Points) Classify()
{
    var rays = Rays();
    var kind = new int[Pixels];
    var points = new Vector3D[Pixels];
    for (var p = 0; p < Pixels; p++)
    {
        var ray = rays[p];
        double[] hits =
        [
            1e9,
            ray.Y < 0 ? -eye.Y / ray.Y : double.PositiveInfinity,
            BoxHit(eye, ray, wall.Center - wall.Size * .5, wall.Center + wall.Size * .5),
            BoxHit(eye, ray, roof.Lo, roof.Hi),
        ];
        var best = 0;
        for (var k = 1; k < hits.Length; k++)
            if (hits[k] < hits[best])
                best = k;
        kind[p] = best;
        points[p] = eye + ray * (best > 0 ? hits[best] : 0);
    }
    return (kind, points);
}

Regions MakeRegions()
{
    var (kind, points) = Classify();
    // Keep a pixel margin away from edges between surfaces. The neighbours wrap around, as with np.roll.
    var inner = new bool[Pixels];
    for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
        {
            var same = true;
            for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                    same &= kind[((y - dy + Height) % Height) * Width + (x - dx + Width) % Width] == kind[y * Width + x];
            inner[y * Width + x] = same;
        }
    bool[] Mask(Func<int, bool> rule) => [.. Enumerable.Range(0, Pixels).Select(rule)];
    var near = Mask(p => kind[p] == 1 && inner[p] && (points[p] - eye).Length < 14);
    return new(kind, points, inner,
        Open: Mask(p => near[p] && Cover(points[p]) < 1e-3), Sheltered: Mask(p => near[p] && Cover(points[p]) > .999),
        Open6: Mask(p => near[p] && Cover(points[p], 6) < 1e-3), Sheltered6: Mask(p => near[p] && Cover(points[p], 6) > .999),
        Wall: Mask(p => kind[p] == 2 && inner[p] && points[p].Y > .3 && points[p].X > 0), Sky: Mask(p => kind[p] == 0 && inner[p]));
}

// Detail finer than a horizontal median of the given width, which removes smooth haze.
static double[] Fine(double[] d, int size = 9)
{
    var result = new double[d.Length];
    var window = new double[size];
    for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
        {
            for (var k = 0; k < size; k++)
                window[k] = d[y * Width + Math.Clamp(x - size / 2 + k, 0, Width - 1)];
            Array.Sort(window);
            result[y * Width + x] = d[y * Width + x] - window[size / 2];
        }
    return result;
}

static double[] Luminance(Rgb image) =>
    [.. Enumerable.Range(0, Pixels).Select(p => image.Pixels[p * 3] * .2126 + image.Pixels[p * 3 + 1] * .7152 + image.Pixels[p * 3 + 2] * .0722)];

// The largest channel difference at each pixel.
static int[] Change(Rgb a, Rgb b) =>
    [.. Enumerable.Range(0, Pixels).Select(p => Enumerable.Range(0, 3).Max(c => Math.Abs(a.Pixels[p * 3 + c] - b.Pixels[p * 3 + c])))];

static double Mean(double[] values, bool[] mask) => values.Where((_, p) => mask[p]).Average();

static int MaskedMax(int[] values, bool[] mask) => values.Where((_, p) => mask[p]).Max();

List<Rgb> Verify(string nativeDir, JsonNode[] results, string? output, bool native)
{
    var name = native ? "sdl" : "web";
    var a = new List<Rgb>();
    Check.Equal(frames.Length, results.Length);
    for (var n = 0; n < results.Length; n++)
    {
        var image = RenderProbe.Frame(results[n], !native, Path.Combine(nativeDir, $"{n}.png"), output, $"{name}-{n:00}");
        Check.That(image.Width == Width && image.Height == Height, (name, n, image.Width, image.Height));
        a.Add(image);
        var stages = results[n]["stages"]!.AsArray().Select(s => ((string)s!).ToLowerInvariant()).ToArray();
        var falling = frames[n][0] is RainV or ClearV or SnowfallV or TimelineV or PorchV or PorchClearV or >= OwnDropsV;
        Check.That(stages.Contains("atmosphere") == falling, (name, n, string.Join(",", stages)));
    }
    var lum = a.Select(Luminance).ToArray();
    var r = MakeRegions();
    var (o, s, wallMask) = (r.Open, r.Sheltered, r.Wall);
    Check.That(o.Count(m => m) > 1500 && s.Count(m => m) > 400 && wallMask.Count(m => m) > 800, (o.Count(m => m), s.Count(m => m), wallMask.Count(m => m)));
    var report = new List<string>();

    // Wet: open ground darkens by a porous factor, sheltered ground keeps its exact color and walls
    // darken less than the ground.
    var ratio = Mean(lum[Wet], o) / Mean(lum[Dry], o);
    var wallRatio = Mean(lum[Wet], wallMask) / Mean(lum[Dry], wallMask);
    var dryShelter = MaskedMax(Change(a[Wet], a[Dry]), s);
    Check.That(.45 < ratio && ratio < .85, (name, "wet ratio", ratio));
    Check.That(ratio < wallRatio && wallRatio < .97, (name, "wall ratio", wallRatio, ratio));
    Check.That(dryShelter <= 1, (name, "sheltered wet", dryShelter));
    report.Add($"wet ground {ratio:0.00}x, wall {wallRatio:0.00}x, sheltered max {dryShelter}/255");

    // Wind slants the rain: with 6 units/s the dry patch moves to where the slanted path predicts.
    var (windOpen, windShelter) = (r.Open6, r.Sheltered6);
    var overlap = Enumerable.Range(0, Pixels).Count(p => windShelter[p] && o[p]);
    Check.That(overlap > 100, (name, "slant overlap", overlap));
    var slanted = MaskedMax(Change(a[12], a[Dry]), windShelter);
    Check.That(slanted <= 1, (name, "slanted shelter", slanted));
    var slantedWet = Enumerable.Range(0, Pixels).Where(p => windOpen[p]).Average(p => lum[12][p] / Math.Max(lum[Dry][p], 1));
    Check.That(slantedWet < .85, (name, "slanted wet", slantedWet));

    // Wind-driven rain wets sheltered ground less than open ground.
    var driven = Mean(lum[Driven], s) / Mean(lum[Dry], s);
    Check.That(ratio < driven && driven < .95, (name, "driven", driven, ratio));
    report.Add($"driven under the roof {driven:0.00}x");

    // Puddles: part of the open ground turns to standing water, which mirrors the bright sky.
    var puddleChange = Change(a[Puddles], a[Wet]);
    var share = Enumerable.Range(0, Pixels).Where(p => o[p]).Average(p => puddleChange[p] > 6 ? 1.0 : 0);
    Check.That(.1 < share && share < .9, (name, "puddle share", share));
    Check.That(MaskedMax(puddleChange, s) <= 1, (name, "sheltered puddles", MaskedMax(puddleChange, s)));
    report.Add($"puddles cover {share:0%} of open ground");

    // Snow lies on the open ground, not under the roof, and only thinly on the wall.
    var gain = Mean(lum[Snow], o) - Mean(lum[Dry], o);
    var wallGain = Enumerable.Range(0, Pixels).Where(p => wallMask[p]).Average(p => Math.Abs(lum[Snow][p] - lum[Dry][p]));
    var snowShelter = MaskedMax(Change(a[Snow], a[Dry]), s);
    Check.That(gain > 40, (name, "snow gain", gain));
    Check.That(wallGain < 3, (name, "snow on wall", wallGain));
    Check.That(snowShelter <= 1, (name, "sheltered snow", snowShelter));
    report.Add($"snow +{gain:0} on open ground, {wallGain:0.0} on the wall");

    // Lightning brightens open ground more than sheltered ground.
    var openFlash = Mean(lum[Flash], o) - Mean(lum[Dry], o);
    var coverFlash = Mean(lum[Flash], s) - Mean(lum[Dry], s);
    Check.That(openFlash > 15 && 0 < coverFlash && coverFlash < openFlash / 2, (name, "flash", openFlash, coverFlash));
    report.Add($"lightning +{openFlash:0} open, +{coverFlash:0} sheltered");

    // Falling rain: thin streaks over the clear frame, apart from the smooth haze, moving between
    // ticks and repeating exactly at the same tick.
    var streaks = Fine([.. lum[6].Zip(lum[5], (x, y) => x - y)]).Count(v => v > 6);
    Check.That(streaks > 150, (name, "streaks", streaks));
    Check.That(a[6].SameAs(a[8]), (name, "rain repeat"));
    var moved = Change(a[7], a[6]).Count(v => v > 6);
    Check.That(moved > 100, (name, "rain motion", moved));
    var flakes = Fine([.. lum[9].Zip(lum[3], (x, y) => x - y)]).Count(v => v > 6);
    var flakesLater = Change(a[10], a[9]).Count(v => v > 6);
    Check.That(flakes > 150 && flakesLater > 100, (name, "snowfall", flakes, flakesLater));
    report.Add($"{streaks} streak px, {moved} moved after 3 ticks, {flakes} flake px");

    // The wind leans the streaks the same way however high the eye is above the ground. Compare how much of their
    // light goes on at the lower right with the lower left. Upright streaks and a jumble of them give zero.
    double Lean(int rain, int haze)
    {
        double right = 0, left = 0;
        var light = Fine([.. lum[rain].Zip(lum[haze], (x, y) => x - y)]);
        for (var y = 0; y < Height - 2; y++)
            for (var x = 2; x < Width - 2; x++)
                if (y * Width + x is var p && r.Sky[p] && r.Sky[p + 2 * Width - 2] && r.Sky[p + 2 * Width + 2])
                    (right, left) = (right + light[p] * light[p + 2 * Width + 2], left + light[p] * light[p + 2 * Width - 2]);
        return (right - left) / (Math.Abs(right) + Math.Abs(left));
    }
    var (low, high) = (Lean(27, 28), Lean(29, 30));
    report.Add($"streaks lean {low:0.00} near the ground and {high:0.00} above it");
    Check.That(low > .3 && Math.Abs(high / low - 1) < .25, (name, "lean from high up", low, high));

    // Without streaks the haze and the rings stay. Streaks only add light, so black ones change nothing
    // even in front of the bright wall, and a brighter drop color shows more of them.
    var (own, black, bright, ringsOnly) = (a[22], a[23], a[24], a[25]);
    Check.That(own.SameAs(black), (name, "streaks darken the picture", own.MaxChannelDifference(black)));
    var added = lum[6].Zip(lum[22], (x, y) => x - y).ToArray();
    Check.That(added.Min() >= -1.01, (name, "darkest streak", added.Min()));
    var brighter = lum[24].Zip(lum[22], (x, y) => x - y).Sum() / added.Sum();
    Check.That(brighter > 1.4, (name, "drop color", brighter));
    var hazed = Enumerable.Range(0, Pixels).Where(p => r.Sky[p]).Average(p => Math.Abs(lum[22][p] - lum[5][p]));
    Check.That(hazed > .3, (name, "haze without streaks", hazed));
    // A streak weight adds light to the same rain. Varied flakes have soft edges beside sharp ones, and still fall.
    var heavier = lum[31].Zip(lum[22], (x, y) => x - y).Sum() / added.Sum();
    Check.That(heavier > 1.4, (name, "streak weight", heavier));
    // Streaks with depth: before the eye they are fewer, shorter and clearer, so the picture has more light in fewer places.
    (double Clear, int Pixels) Drawn(int n) { var d = lum[n].Zip(lum[22], (x, y) => x - y).Where(v => v > 1).Order().ToArray(); return (d[d.Length * 98 / 100], d.Length); }
    var (deep, plain) = (Drawn(34), Drawn(6)); report.Add($"streaks with depth reach {deep.Clear:0} levels on {deep.Pixels} px, plain ones {plain.Clear:0} on {plain.Pixels}");
    Check.That(deep.Clear > 1.15 * plain.Clear && deep.Pixels < .95 * plain.Pixels, (name, "streak depth", deep, plain));
    var varied = Fine([.. lum[32].Zip(lum[3], (x, y) => x - y)]).Count(v => v > 6);
    var variedLater = Change(a[33], a[32]).Count(v => v > 6);
    Check.That(varied > 150 && variedLater > 100 && !a[32].SameAs(a[9]), (name, "flake variety", varied, variedLater));
    // Painted streaks are broader: more pixels of a streak have another one beside them.
    double Broad(int n)
    {
        int wet = 0, beside = 0;
        for (var p = 0; p < Pixels; p++) if (lum[n][p] - lum[22][p] > 8) { wet++; if (p % Width < Width - 1 && lum[n][p + 1] - lum[22][p + 1] > 8) beside++; }
        return beside / Math.Max(1.0, wet);
    }
    // Painted snow comes in groups: before the sky some blocks are full of flakes and others nearly empty.
    double Patchy(int n)
    {
        const int across = 20, down = 12;
        var blocks = new List<double>();
        for (var y = 0; y < 2 * down; y += down) for (var x = 0; x + across < Width; x += across)
            blocks.Add(Enumerable.Range(0, across * down).Count(k => { var p = (y + k / across) * Width + x + k % across; return Math.Abs(lum[n][p + 1] - lum[n][p]) > 12; }));
        var mean = blocks.Average();
        return Math.Sqrt(blocks.Average(b => (b - mean) * (b - mean))) / Math.Max(1, mean);
    }
    var (broad, thin, patchy, even) = (Broad(35), Broad(34), Patchy(36), Patchy(32));
    report.Add($"painted streaks have a neighbour at {broad:0.00} of their pixels against {thin:0.00}, painted snow varies by {patchy:0.00} between blocks against {even:0.00}");
    Check.That(broad > 1.3 * thin && patchy > 2 * even, (name, "painted weather", broad, thin, patchy, even));
    report.Add($"streak weight 1 adds {heavier:0.0}x the light, {varied} px of varied flakes");
    // Rings without rain: puddles move against the clear frame and everything else keeps its color.
    var ringed = Change(ringsOnly, a[5]);
    var alone = Enumerable.Range(0, Pixels).Count(p => ringed[p] > 3);
    var elsewhere = Enumerable.Range(0, Pixels).Where(p => r.Kind[p] != 1).Max(p => ringed[p]);
    Check.That(alone > 100 && elsewhere <= 1, (name, "rings alone", alone, elsewhere));
    var flakesOff = Fine([.. lum[26].Zip(lum[3], (x, y) => x - y)]).Count(v => v > 6);
    Check.That(flakesOff < flakes / 5, (name, "flakes off", flakesOff, flakes));
    report.Add($"drop color 3 adds {brighter:0.0}x the light, {alone} px of rings without rain");

    // Under a canopy over the whole yard nothing falls, nothing hazes and the ground stays dry.
    // Rain still hazes the sky above the canopy.
    var solid = Enumerable.Range(0, Pixels).Select(p => r.Kind[p] > 0 && (r.Points[p] - eye).Length < 20).ToArray();
    var porch = MaskedMax(Change(a[18], a[19]), solid);
    Check.That(porch <= 1, (name, "canopy", porch));
    var canopyDry = a[19].MaxChannelDifference(a[Dry]);
    Check.That(canopyDry <= 1, (name, "canopy dry", canopyDry));

    // Rain rings move on the puddles only. Still puddles do not change over time.
    Check.That(MaskedMax(Change(a[2], a[13]), solid) == 0, (name, "still puddles"));
    var ringChange = Change(a[21], a[20]);
    var rings = Enumerable.Range(0, Pixels).Select(p => ringChange[p] > 3 && solid[p]).ToArray();
    var ringCount = rings.Count(v => v);
    var dryRings = Enumerable.Range(0, Pixels).Count(p => rings[p] && puddleChange[p] <= 6 && r.Kind[p] == 1);
    Check.That(ringCount > 100 && dryRings < ringCount / 10, (name, "ripples", ringCount, dryRings));
    report.Add($"canopy keeps the yard dry, {ringCount} ripple px move");

    // The storm timeline: dry at tick 0, wet and raining at tick 900, the same twice, dried later.
    Check.That(a[15].SameAs(a[16]), (name, "timeline repeat"));
    var storm = Mean(lum[15], o) / Mean(lum[14], o);
    var after = Mean(lum[17], o) / Mean(lum[14], o);
    Check.That(storm < .85 && storm < after, (name, "timeline", storm, after));
    report.Add($"storm ground {storm:0.00}x at tick 900, {after:0.00}x at tick 3600");
    Console.WriteLine($"{name}: {string.Join("; ", report)}");
    double Ms(int n) => (double)results[n]["ms"]!;
    Console.WriteLine($"{name}: median frame ms at {Width}x{Height}: dry {Ms(Dry):0.00}, wet {Ms(Wet):0.00}, "
        + $"puddles {Ms(Puddles):0.00}, clear atmosphere {Ms(5):0.00}, rain {Ms(6):0.00}");
    return a;
}

void Parity(List<Rgb> sdl, List<Rgb> web)
{
    var worst = 0;
    for (var n = 0; n < sdl.Count; n++)
    {
        var over = sdl[n].CountPixelsDifferingBy(web[n], 6);
        // The rasterizers differ (lavapipe and SwiftShader): thin streaks round to different pixels.
        var limit = Pixels / (frames[n][0] is RainV or SnowfallV or TimelineV or RipplesV or BrightDropsV or DownpourV or FlurryV or DeepV or PaintedV or PaintedSnowV ? 25 : 100);
        Check.That(over <= limit, ("SDL vs web", n, string.Join(",", frames[n]), over, sdl[n].MaxChannelDifference(web[n])));
        worst = Math.Max(worst, over);
    }
    Console.WriteLine($"SDL and web agree: at most {worst} pixels per frame differ by more than 6/255");
}

record Regions(int[] Kind, Vector3D[] Points, bool[] Inner, bool[] Open, bool[] Sheltered, bool[] Open6, bool[] Sheltered6, bool[] Wall, bool[] Sky);

readonly record struct Vector3D(double X, double Y, double Z)
{
    public static Vector3D operator +(Vector3D a, Vector3D b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Vector3D operator -(Vector3D a, Vector3D b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static Vector3D operator *(Vector3D a, double s) => new(a.X * s, a.Y * s, a.Z * s);
    public static Vector3D operator /(Vector3D a, Vector3D b) => new(a.X / b.X, a.Y / b.Y, a.Z / b.Z);
    public static Vector3D Cross(Vector3D a, Vector3D b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
    public Vector3D Normalized() => this * (1 / Length);
}
