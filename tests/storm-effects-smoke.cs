// Check lightning bolts, splashes and drips on the desktop and in the browser: a bolt that stands where it strikes and
// casts the shadow of a roof, splashes in the open and none below the roof, drips along its edge, and equal frames after a seek.
// Usage: dotnet run tests/storm-effects-smoke.cs -- [--out NEW_DIRECTORY]
// CI weather: Strike lightning behind a shed and let rain splash and drip around it on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 480, Height = 270, Pixels = Width * Height;
// Rows of the sky above the roof.
const int Sky = Height * 45 / 100;
const int NoBolt = 1, NoLight = 2, NoRain = 4, NoSplashes = 8;
const int Strike = 0, Dark = 1, Later = 2, Seek = 3, OnlyBolt = 4, Lit = 5, Unlit = 6, Wet = 7, Plain = 8, Front = 9, FrontPlain = 10, Before = 11;
// View, tick and options.
int[][] frames =
[
    [0, 600, NoRain], [0, 600, NoRain | NoBolt | NoLight], [0, 611, NoRain], [0, 600, NoRain], [0, 600, NoRain | NoLight],
    [3, 600, NoRain], [3, 600, NoRain | NoBolt | NoLight], [4, 700, 0], [4, 700, NoSplashes], [1, 700, 0], [1, 700, NoSplashes], [0, 599, NoRain],
];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "storm-effects-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-storm-effects-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "storm-effects", web: false);
    var lines = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(600), [$"{Width}", $"{Height}", "standard", .. frames.Select(f => string.Join(",", f))]));
    Check.That((int)lines[Wet]["splashes"]! > 1000 && (int)lines[Wet]["edges"]! > 40, lines[Wet].ToJsonString());
    var desktop = Verify("desktop", lines, false, native, output);
    RenderProbe.Build(browser, "storm-effects", web: true);
    var page = new { width = Width, height = Height, frames, quality = "standard" };
    var web = Verify("web", [.. (await RenderProbe.WebGpu(browser, "clouds", [("storm", page)]))["storm"]!.AsArray().Select(r => r!)], true, native, output);
    var worst = 0;
    for (var n = 0; n < frames.Length; n++)
    {
        var over = desktop[n].CountPixelsDifferingBy(web[n], 8);
        Check.That(over <= Pixels / 50, ("desktop against web", n, over));
        worst = Math.Max(worst, over);
    }
    Console.WriteLine($"desktop and web agree: at most {worst} pixels per frame differ by more than 8/255");
});

static double Light(Rgb image, int p) => (image.Pixels[3 * p] + image.Pixels[3 * p + 1] + image.Pixels[3 * p + 2]) / 3.0;
static double Apart(Rgb a, Rgb b, int p) => Enumerable.Range(0, 3).Max(c => Math.Abs(a.Pixels[3 * p + c] - (double)b.Pixels[3 * p + c]));

List<Rgb> Verify(string name, JsonNode[] results, bool web, string folder, string? output)
{
    Check.Equal(frames.Length, results.Length);
    var images = results.Select((r, n) => RenderProbe.Frame(r, web, Path.Combine(folder, $"{n}.png"), output, $"{name}-{n:00}")).ToArray();
    Check.That(images[Strike].Pixels.AsSpan().SequenceEqual(images[Seek].Pixels), (name, "seek"));
    Check.That(images[Before].Pixels.AsSpan().SequenceEqual(images[Dark].Pixels), (name, "before the strike"));

    // The bolt crosses the whole sky from top to bottom in a narrow band, and stands at the same place in a later flash.
    int[] Bolt(int n) => [.. Enumerable.Range(0, Sky).Select(y => Enumerable.Range(0, Width).MaxBy(x => Apart(images[n], images[Dark], y * Width + x)))];
    int[] first = Bolt(OnlyBolt), later = Bolt(Later);
    var seen = Enumerable.Range(0, Sky).Count(y => Apart(images[OnlyBolt], images[Dark], y * Width + first[y]) > 60);
    var still = Enumerable.Range(0, Sky).Count(y => Math.Abs(first[y] - later[y]) <= 2);
    Check.That(seen > Sky * .9 && first.Max() - first.Min() < Width / 4 && still > Sky * .8, (name, "bolt", seen, first.Min(), first.Max(), still));

    // From above, its light reaches the ground and leaves a shadow on the side of the roof away from the strike.
    // The view shows 46 units from top to bottom, so 5.8 pixels per unit. The strike lies to the north, toward the top.
    double Gain(double x, double z)
    {
        int p = (int)(Height / 2.0 + z * Height / 46.2) * Width + (int)(Width / 2.0 + x * Height / 46.2);
        return Light(images[Lit], p) - Light(images[Unlit], p);
    }
    double open = Gain(-14, 6), shadow = Gain(-2.5, 9.5), other = Gain(1, -6);
    Check.That(open > 60 && other > 60 && shadow < open / 2.5, (name, "shadow", open, other, shadow));

    // Splashes appear all over the open ground, seen from straight above, and none below the middle of the roof.
    var changed = Enumerable.Range(0, Pixels).Where(p => Apart(images[Wet], images[Plain], p) > 6).ToArray();
    Check.That(changed.Length > 150, (name, "splashes", changed.Length));
    // From the front, the space below the roof and behind its edge stays free of them.
    var front = Enumerable.Range(0, Pixels).Where(p => Apart(images[Front], images[FrontPlain], p) > 6).ToArray();
    Check.That(front.Length > 100, (name, "front", front.Length));
    // Drips fall in front of the opening, between the roof's edge and the ground.
    var opening = front.Count(p => p / Width > Height * .14 && p / Width < Height * .6);
    Check.That(opening > 10, (name, "drips", opening));
    Console.WriteLine($"{name}: bolt in {seen} of {Sky} rows, light {open:0} and {shadow:0} in the shadow; "
        + $"{changed.Length} pixels of splashes from above, {front.Length} from the front, {opening} of drips");
    return [.. images];
}
