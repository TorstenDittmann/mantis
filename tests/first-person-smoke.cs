// Check Batch.FirstPerson: a hand stays in front of a wall that reaches past it, while fog, occlusion, focus,
// temporal anti-aliasing and soft edges still see it where it is. Batch.ReceiveSunShadow keeps the sun's shadow off it, and
// PbrMaterial.TranslucencyDepth keeps the contact shadows of overlapping leaves off each other.
// Usage: dotnet run tests/first-person-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Draw first-person hands with a depth range of their own on Vulkan and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

const int Width = 192, Height = 128;
string[] shots = ["bare", "close", "close-own", "own", "plain", "full", "full-own", "full-fused", "full-fused-own", "sun", "contact", "contact-own",
    "sun-thin", "contact-thin", "sun-leaf", "contact-leaf", "sun-roof", "contact-roof-open", "sun-open", "sun-near", "contact-near",
    "sun-near-own", "contact-near-own"];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "first-person-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-first-person-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "first-person", web: false);
    RenderProbe.Build(browser, "first-person", web: true);
    foreach (var quality in new[] { "review", "cinematic" })
    {
        var lines = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(120), [quality, .. shots]));
        int samples = (int)lines[0]["samples"]!;
        Check.That(samples == (quality == "review" ? 1 : 4), (quality, samples));
        // Depth and motion only share a pass with one sample.
        Check.That((bool)lines[Array.IndexOf(shots, "full-fused-own")]["fused"]! == (samples == 1), lines[^1].ToJsonString());
        Verify("desktop", quality, [.. shots.Select(shot => File.ReadAllBytes(Path.Combine(native, $"{quality}-{shot}.png")))], output);
        var pages = await RenderProbe.WebGpu(browser, "first-person", [(quality, new { shots, quality })]);
        Verify("browser", quality, [.. pages[quality]!.AsArray().Select(png => Convert.FromBase64String((string)png!))], output);
    }
});

void Verify(string host, string quality, byte[][] pngs, string? output)
{
    if (output is not null)
        for (int i = 0; i < shots.Length; i++) File.WriteAllBytes(Path.Combine(output, $"{host}-{quality}-{shots[i]}.png"), pngs[i]);
    var images = shots.Zip(pngs).ToDictionary(p => p.First, p => Rgb.FromPng(p.Second));
    string label = $"{host} {quality}";

    // Red pixels are the hand's. Leave out its outline, which blends with what lies behind.
    bool Red(Rgb image, int x, int y) => image.Pixel(x, y) is var p && p.R > p.B + 40;
    var hand = (from y in Enumerable.Range(2, Height - 4) from x in Enumerable.Range(2, Width - 4)
        where (from dy in Enumerable.Range(-1, 3) from dx in Enumerable.Range(-1, 3) select Red(images["bare"], x + dx, y + dy)).All(red => red)
        select (x, y)).ToArray();
    Check.That(hand.Length > 800, (label, hand.Length));
    int Worst(string a, string b) => hand.Max(p => Difference(images[a].Pixel(p.x, p.y), images[b].Pixel(p.x, p.y)));

    // The wall stands between the eye and the hand.
    Check.That(hand.All(p => !Red(images["close"], p.x, p.y)), (label, "the wall should hide the hand"));
    int through = Worst("bare", "close-own");
    Check.That(through <= 1, (label, "the wall reaches through the hand", through));
    Check.That(Enumerable.Range(0, Width).All(x => !Red(images["close-own"], x, 4)), (label, "the wall is gone"));

    // With nothing in the way, no pass may tell the difference.
    foreach (var (a, b) in new[] { ("plain", "own"), ("full", "full-own"), ("full-fused", "full-fused-own") })
    {
        int off = images[a].CountPixelsDifferingBy(images[b], 3);
        Check.That(off <= Width * Height / 300, (label, a, b, off, images[a].MaxChannelDifference(images[b])));
        Console.WriteLine($"{label}: {b} differs from {a} in {off} pixels, at most by {images[a].MaxChannelDifference(images[b])}/255");
    }
    Check.That(images["full"].CountPixelsDifferingBy(images["plain"], 8) > Width * Height / 4, (label, "the passes that read depth do nothing"));

    // Contact shadows do not touch the hand.
    int touched = Worst("sun", "contact"), free = Worst("sun", "contact-own");
    Check.That(free <= 1 && touched > 8, (label, "contact shadows", touched, free));
    // The hand throws none on the wall behind it either. Blue pixels are the wall's.
    var wall = (from y in Enumerable.Range(0, Height) from x in Enumerable.Range(0, Width)
        where new[] { "sun-near", "sun-near-own" }.All(shot => images[shot].Pixel(x, y) is var p && p.R <= p.B) select (x, y)).ToArray();
    int Shaded(string a, string b) => wall.Count(p => Difference(images[a].Pixel(p.x, p.y), images[b].Pixel(p.x, p.y)) > 2);
    int thrown = Shaded("sun-near", "contact-near"), left = Shaded("sun-near-own", "contact-near-own");
    Check.That(left == 0 && thrown > 50, (label, "contact shadows of the hand on the wall", thrown, left));
    // Two leaves that overlap within their depth do not blacken each other.
    int black = Worst("sun-thin", "contact-thin"), clear = Worst("sun-leaf", "contact-leaf");
    Check.That(clear <= 1 && black > 8, (label, "contact shadows between leaves", black, clear));
    // Neither the roof nor the hand itself shades a batch without the sun's shadow.
    int shaded = Worst("sun-open", "sun-roof"), open = Worst("sun-open", "contact-roof-open");
    Check.That(open <= 1 && shaded > 30, (label, "the sun's shadow", shaded, open));
    Console.WriteLine($"{label}: contact shadows change a leaf by {clear}/255, without its depth by {black}/255; a roof changes a batch " +
        $"without the sun's shadow by {open}/255, others by {shaded}/255");
    Console.WriteLine($"{label}: the hand holds {hand.Length} pixels in front of the wall, contact shadows change it by {free}/255, without its own depth by {touched}/255");
}

static int Difference((byte R, byte G, byte B) a, (byte R, byte G, byte B) b) =>
    Math.Max(Math.Max(Math.Abs(a.R - b.R), Math.Abs(a.G - b.G)), Math.Abs(a.B - b.B));
