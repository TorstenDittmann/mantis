// Check DaySky on the desktop and in the browser at dawn, noon, dusk and night in a gray yard: sky colors, exposure
// and lit and shaded ground against the CPU model, the post's shadow away from the sun or moon, both discs where
// they belong with the moon's phase, clouds, light baked at noon, the same pixels after a seek, and no star trails
// under temporal anti-aliasing while the camera turns.
// Usage: dotnet run tests/daynight-smoke.cs -- [--out NEW_DIRECTORY]
// CI weather: Seek between dawn, noon, dusk and night and compare sky, light, exposure and shadows on Vulkan and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 320, Height = 180;
// Thousandths of an hour, clouds and haze in percent, heading, pitch, field of view, options. See the fixture.
(string Name, int[] Frame)[] frames =
[
    ("dawn", [5000, 0, 0, 40, 4, 60, 0]), ("noon", [12000, 0, 0, 60, 4, 60, 0]), ("dusk", [19300, 0, 0, -40, 4, 60, 0]),
    ("night", [24000, 0, 0, 0, 4, 60, 0]), ("overcast", [12000, 100, 0, 0, 4, 60, 0]), ("haze", [9000, 0, 60, 60, 10, 60, 0]),
    ("clouds", [19300, 45, 0, -40, 8, 60, 1]), ("sun", [12000, 0, 0, -1, 0, 6, 4]), ("moon", [22500, 0, 0, -2, 0, 6, 4]),
    // The moon rises half lit after midnight a week later.
    ("half-moon", [24 * 7 * 1000 + 27000, 0, 0, -2, 0, 6, 4]),
    ("noon-baked", [12000, 0, 0, 60, 4, 60, 2]), ("dusk-baked", [19300, 0, 0, -40, 4, 60, 2]),
    // Back to times that were drawn before, after other times filled the tables.
    ("night-again", [24000, 0, 0, 0, 4, 60, 0]), ("dawn-again", [5000, 0, 0, 40, 4, 60, 0]),
    // Eight frames of a turning camera with temporal anti-aliasing, eight at rest, and the same view without it.
    ("stars", [24000, 0, 0, 8, 30, 60, 0]),
    .. Enumerable.Range(1, 8).Select(i => ($"turn-{i}", new[] { 24000, 0, 0, i, 30, 60, 8 })),
    .. Enumerable.Range(1, 8).Select(i => ($"rest-{i}", new[] { 24000, 0, 0, 8, 30, 60, 8 })),
];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "daynight-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-daynight-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "daynight", web: false);
    var expected = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(600),
        [$"{Width}", $"{Height}", "review", .. frames.Select(f => string.Join(",", f.Frame))]));
    var desktop = Load(expected, false);
    Verify("desktop", desktop, expected);
    RenderProbe.Build(browser, "daynight", web: true);
    var page = new { width = Width, height = Height, frames = frames.Select(f => f.Frame), quality = "review" };
    var results = (await RenderProbe.WebGpu(browser, "daynight", [("yard", page)]))["yard"]!.AsArray();
    var web = Load([.. results.Select(r => r!)], true);
    Verify("browser", web, expected);
    foreach (var (name, _) in frames)
    {
        double difference = Difference(desktop[name], web[name]);
        Check.That(difference < 1, $"{name}: the desktop and the browser differ by {difference:0.00} of 255 on average");
    }
    Console.WriteLine($"{frames.Length} frames match the CPU sky and each other on both hosts");

    Dictionary<string, Rgb> Load(JsonNode[] results, bool web) => frames.Select((f, i) => (f.Name,
        Image: RenderProbe.Frame(results[i], web, Path.Combine(native, $"{i}.png"), output, (web ? "web-" : "native-") + f.Name)))
        .ToDictionary(p => p.Name, p => p.Image);
});

static double Difference(Rgb a, Rgb b)
{
    double sum = 0;
    for (var i = 0; i < a.Pixels.Length; i++) sum += Math.Abs(a.Pixels[i] - b.Pixels[i]);
    return sum / a.Pixels.Length;
}

static double[] At(Rgb image, JsonNode place)
{
    Check.That((bool)place["front"]!, "a measured point lies behind the camera");
    int x = (int)(double)place["x"]!, y = (int)(double)place["y"]!;
    Check.That(x is >= 0 and < Width && y is >= 0 and < Height, $"a measured point falls outside the image: {x}, {y}");
    var (r, g, b) = image.Pixel(x, y);
    return [r, g, b];
}

static double Apart(double[] a, double[] b) => a.Zip(b, (x, y) => Math.Abs(x - y)).Max();

static double Gap(double[] a, JsonNode b) => Enumerable.Range(0, 3).Max(c => Math.Abs(a[c] - (double)b[c]!));

void Verify(string host, Dictionary<string, Rgb> images, JsonNode[] expected)
{
    var facts = frames.Select((f, i) => (f.Name, Facts: expected[i])).ToDictionary(p => p.Name, p => p.Facts);
    foreach (var name in new[] { "dawn", "noon", "dusk", "night", "overcast", "haze" })
    {
        var (image, fact) = (images[name], facts[name]);
        // Stars may cover a few points at night. The yard hides some points near the horizon everywhere.
        var gaps = fact["grid"]!.AsArray().Where(p => (int)p!["y"]! < Height * .55)
            .Select(p => { var (r, g, b) = image.Pixel((int)p!["x"]!, (int)p["y"]!); return Gap([r, g, b], p["color"]!); }).Order().ToArray();
        Check.That(gaps.Length > 100, $"{name}: only {gaps.Length} sky points");
        double worst = gaps[(int)(gaps.Length * (name == "night" ? .9 : .98))];
        Check.That(worst < 2.5, $"{host} {name}: the sky is off by {worst:0.0} of 255");

        double lit = fact["beside"]!.AsArray().Max(p => Gap(At(image, p!), fact["lit"]!));
        // A low sun ahead also gives the floor a wide highlight that the expected color leaves out.
        Check.That(lit < (name is "dawn" or "dusk" ? 45 : 9), $"{host} {name}: lit ground is off by {lit:0.0} of 255");
        double shaded = 0;
        if (name is not "overcast")
        {
            shaded = Gap(At(image, fact["shadow"]!), fact["shaded"]!);
            Check.That(shaded < 12, $"{host} {name}: the shadow is not opposite the light, or off by {shaded:0.0} of 255");
        }
        Console.WriteLine($"{host} {name}: exposure {(double)fact["exposure"]!:0.00} stops, sky within {worst:0.0}, lit ground {lit:0.0}, shadow {shaded:0.0}");
    }
    double Stops(string name) => (double)facts[name]["exposure"]!;
    Check.That(Stops("night") > Stops("dusk") && Stops("dusk") > Stops("noon") && Stops("dawn") > Stops("noon"), "exposure does not follow the light");
    Check.That((bool)facts["night"]["moonlit"]! && !(bool)facts["dusk"]["moonlit"]!, "the moon should light the night only");

    foreach (var (name, body, radius) in new[] { ("sun", "sun", .00465), ("moon", "moon", .00465 * 1.6), ("half-moon", "moon", .00465 * 1.6) })
    {
        // The disc stands out from the sky around it.
        var image = images[name];
        double area = 0, sumX = 0, sumY = 0;
        var (r, g, b) = image.Pixel(4, Height / 2);
        double around = r + g + b;
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
            {
                if (Math.Abs(x - Width / 2) > 30 || Math.Abs(y - Height / 2) > 30) continue;
                var (pr, pg, pb) = image.Pixel(x, y);
                if (pr + pg + pb < around + .5 * (765 - around)) continue;
                (area, sumX, sumY) = (area + 1, sumX + x + .5, sumY + y + .5);
            }
        double pixels = radius / (2 * Math.Tan(3 * Math.PI / 180)) * Height, full = Math.PI * pixels * pixels;
        double phase = name == "half-moon" ? (double)facts[name]["phase"]! : 1;
        Console.WriteLine($"{host} {name}: {area / full:0.00} of the disc is bright, phase {phase:0.00}");
        Check.That(Math.Abs(area / full - phase) < .2, $"{host} {name}: {area / full:0.00} of the disc is bright");
        double dx = sumX / area - (double)facts[name][body]!["x"]!, dy = sumY / area - (double)facts[name][body]!["y"]!;
        if (name == "half-moon")
        {
            // The lit side faces the sun, which has yet to rise in the east, to the left of a rising moon.
            var sun = facts[name]["sun"]!;
            double side = (bool)sun["front"]! ? 1 : -1;
            double sx = side * ((double)sun["x"]! - Width / 2.0), sy = side * ((double)sun["y"]! - Height / 2.0);
            double cosine = (dx * sx + dy * sy) / Math.Sqrt((dx * dx + dy * dy) * (sx * sx + sy * sy));
            Check.That(cosine > .95, $"{host}: the moon's lit side does not face the sun, cosine {cosine:0.00}");
        }
        else Check.That(Math.Sqrt(dx * dx + dy * dy) < 1, $"{host} {name}: the disc is off by {dx:0.0}, {dy:0.0} pixels");
    }

    // A cloud layer covers part of the clear dusk.
    double covered = Difference(images["clouds"].Crop(0, 0, Width, Height / 2), images["dusk"].Crop(0, 0, Width, Height / 2));
    Check.That(covered > 5, $"{host}: the cloud layer changes the sky by only {covered:0.0}");
    // Open ground with light baked at noon looks as it does under the live sky, at noon and at dusk.
    foreach (var name in new[] { "noon", "dusk" })
    {
        var (live, baked) = (images[name], images[name + "-baked"]);
        double gap = facts[name]["beside"]!.AsArray().Max(p => Apart(At(live, p!), At(baked, p!)));
        double dark = Apart(At(live, facts[name]["shadow"]!), At(baked, facts[name]["shadow"]!));
        Console.WriteLine($"{host} {name} with light baked at noon: lit ground within {gap:0.0}, shadow {dark:0.0}");
        Check.That(gap < 6 && dark < 8, $"{host} {name}: ground with baked light is off by {gap:0.0}, in shadow {dark:0.0}");
    }
    foreach (var name in new[] { "night", "dawn" })
        Check.That(images[name].Pixels.AsSpan().SequenceEqual(images[name + "-again"].Pixels), $"{host}: {name} differs after a seek");

    var stars = images["stars"];
    int Bright(Rgb image) => Enumerable.Range(0, Width * Height / 2).Count(i => Level(image, i % Width, i / Width) > 100);
    int trails = 0;
    for (var y = 3; y < Height - 3; y++)
        for (var x = 3; x < Width - 3; x++)
        {
            double most = 0;
            for (var k = 0; k < 49; k++) most = Math.Max(most, Level(stars, x + k % 7 - 3, y + k / 7 - 3));
            if (Level(images["turn-8"], x, y) > most + 8) trails++;
        }
    Console.WriteLine($"{host}: {trails} pixels of star trails after a turn, {Bright(images["rest-8"])} bright star pixels at rest, {Bright(stars)} without temporal anti-aliasing");
    Check.That(trails < 20, $"{host}: stars leave trails while the camera turns");
    Check.That(Bright(stars) > 40 && Bright(images["rest-8"]) > Bright(stars) / 5, $"{host}: temporal anti-aliasing removes the stars");

    static double Level(Rgb image, int x, int y)
    {
        var (r, g, b) = image.Pixel(x, y);
        return (r + g + b) / 3.0;
    }
}
